using System.Globalization;
using System.Net;
using System.Text.Json;
using TubeMind.Api.Models;
using TubeMind.Api.Services.Interfaces;

namespace TubeMind.Api.Services;

/// <summary>
/// Retrieves timestamped captions from the configured RapidAPI provider.
/// Supports a root transcript array or an object containing transcript / data.transcript.
/// </summary>
public sealed class RapidApiTranscriptProvider(HttpClient client, IConfiguration configuration) : ITranscriptProvider
{
    public async Task<IReadOnlyList<TranscriptCue>> GetTranscriptAsync(string videoId, CancellationToken ct)
    {
        var key = configuration["RapidApi:Key"];
        var host = configuration["RapidApi:Host"] ?? "get-youtube-transcript.p.rapidapi.com";
        if (string.IsNullOrWhiteSpace(key) || key.StartsWith("REPLACE_WITH_"))
            throw new InvalidOperationException("Configure RapidApi:Key on the backend.");

        using var request = new HttpRequestMessage(
            HttpMethod.Get, $"transcript?video_id={Uri.EscapeDataString(videoId)}&format=json");
        request.Headers.Add("X-RapidAPI-Key", key);
        request.Headers.Add("X-RapidAPI-Host", host);

        using var response = await client.SendAsync(request, ct);
        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.UnprocessableEntity)
            throw new TranscriptUnavailableException("No transcript is available for this video.");
        if (response.StatusCode == HttpStatusCode.TooManyRequests)
            throw new TranscriptUnavailableException("Transcript provider rate limit reached. Try later.");
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var json = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        var array = FindTranscriptArray(json.RootElement);
        if (array is null)
            throw new TranscriptUnavailableException("The transcript API returned an unexpected JSON structure.");

        var cues = new List<TranscriptCue>();
        foreach (var item in array.Value.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object) continue;
            if (!item.TryGetProperty("text", out var textProperty)) continue;
            var text = textProperty.GetString()?.Trim();
            if (string.IsNullOrWhiteSpace(text)) continue;

            var start = GetNumber(item, "start");
            var duration = GetNumber(item, "duration");
            if (start < 0 || duration < 0) continue;
            cues.Add(new TranscriptCue(start, duration, text));
        }

        if (cues.Count == 0)
            throw new TranscriptUnavailableException("No readable caption cues were returned.");

        return cues.OrderBy(cue => cue.StartSeconds).ToArray();
    }

    private static JsonElement? FindTranscriptArray(JsonElement root)
    {
        if (root.ValueKind == JsonValueKind.Array) return root;
        if (root.ValueKind != JsonValueKind.Object) return null;
        if (root.TryGetProperty("transcript", out var transcript) && transcript.ValueKind == JsonValueKind.Array)
            return transcript;
        if (root.TryGetProperty("data", out var data)) return FindTranscriptArray(data);
        return null;
    }

    private static double GetNumber(JsonElement item, string name)
    {
        if (!item.TryGetProperty(name, out var property)) return 0;
        if (property.ValueKind == JsonValueKind.Number && property.TryGetDouble(out var number)) return number;
        if (property.ValueKind == JsonValueKind.String &&
            double.TryParse(property.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out number))
            return number;
        return 0;
    }
}

public sealed class TranscriptUnavailableException(string message) : Exception(message);
