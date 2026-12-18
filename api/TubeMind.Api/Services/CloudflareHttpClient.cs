using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace TubeMind.Api.Services;

public sealed class CloudflareHttpClient(HttpClient client, IConfiguration configuration)
{
    public string AccountId => configuration["Cloudflare:AccountId"]
        ?? throw new InvalidOperationException("Cloudflare AccountId is missing.");

    public Task<JsonDocument> PostJsonAsync(string path, object body, CancellationToken ct) =>
        SendAsync(path, JsonContent.Create(body), ct);

    public async Task<JsonDocument> SendAsync(string path, HttpContent body, CancellationToken ct)
    {
        var token = configuration["Cloudflare:ApiToken"];
        if (string.IsNullOrWhiteSpace(token) || token.StartsWith("REPLACE_WITH_"))
            throw new InvalidOperationException("Configure Cloudflare:ApiToken.");
        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = body;
        using var response = await client.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        var json = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        if (!json.RootElement.GetProperty("success").GetBoolean())
        {
            json.Dispose();
            throw new InvalidOperationException("Cloudflare operation failed.");
        }
        return json;
    }
}
