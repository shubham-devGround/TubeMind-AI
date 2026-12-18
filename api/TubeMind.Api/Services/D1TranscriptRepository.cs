using System.Text.Json;
using TubeMind.Api.Models;
using TubeMind.Api.Services.Interfaces;

namespace TubeMind.Api.Services;

public sealed class D1TranscriptRepository(CloudflareHttpClient client, IConfiguration configuration) : ITranscriptRepository
{
    private string Path => $"accounts/{client.AccountId}/d1/database/{configuration["Cloudflare:D1DatabaseId"]}/query";

    private Task<JsonDocument> QueryAsync(string sql, object[] parameters, CancellationToken ct) =>
        client.PostJsonAsync(Path, new { sql, @params = parameters }, ct);

    private static IEnumerable<JsonElement> Rows(JsonDocument document) =>
        document.RootElement.GetProperty("result")[0].GetProperty("results").EnumerateArray();

    public async Task<bool> ExistsAsync(string videoId, CancellationToken ct)
    {
        using var response = await QueryAsync(
            "SELECT video_id FROM videos WHERE video_id = ? LIMIT 1", [videoId], ct);
        return Rows(response).Any();
    }

    public async Task SaveAsync(string videoId, IReadOnlyList<TranscriptChunk> chunks, CancellationToken ct)
    {
        using var videoResult = await QueryAsync(
            "INSERT INTO videos (video_id, chunk_count) VALUES (?, ?)",
            [videoId, chunks.Count], ct);

        foreach (var chunk in chunks)
        {
            using var result = await QueryAsync(
                "INSERT INTO chunks (video_id, chunk_id, start_seconds, text) VALUES (?, ?, ?, ?)",
                [videoId, chunk.Id, chunk.StartSeconds, chunk.Text], ct);
        }
    }

    public async Task<IReadOnlyDictionary<int, TranscriptChunk>> GetAsync(
        string videoId, IEnumerable<int> ids, CancellationToken ct)
    {
        var selected = ids.Distinct().ToArray();
        if (selected.Length == 0) return new Dictionary<int, TranscriptChunk>();
        var placeholders = string.Join(",", selected.Select(_ => "?"));
        var parameters = new object[] { videoId }.Concat(selected.Cast<object>()).ToArray();
        using var response = await QueryAsync(
            $"SELECT chunk_id, start_seconds, text FROM chunks WHERE video_id = ? AND chunk_id IN ({placeholders})",
            parameters, ct);
        return Rows(response).Select(row => new TranscriptChunk(
            row.GetProperty("chunk_id").GetInt32(),
            row.GetProperty("start_seconds").GetDouble(),
            row.GetProperty("text").GetString() ?? ""))
            .ToDictionary(chunk => chunk.Id);
    }
}
