using System.Text;
using System.Text.Json;
using TubeMind.Api.Models;
using TubeMind.Api.Services.Interfaces;

namespace TubeMind.Api.Services;

public sealed class CloudflareVectorStore(CloudflareHttpClient client, IConfiguration configuration) : IVectorStore
{
    private string Prefix => $"accounts/{client.AccountId}/vectorize/v2/indexes/{configuration["Cloudflare:VectorIndex"]}";

    public async Task UpsertAsync(string videoId, IReadOnlyList<TranscriptChunk> chunks, CancellationToken ct)
    {
        foreach (var batch in chunks.Chunk(100))
        {
            var ndjson = string.Join("
", batch.Select(chunk => JsonSerializer.Serialize(new
            {
                id = $"{videoId}-{chunk.Id}",
                values = chunk.Embedding,
                @namespace = videoId
            }))) + "
";
            using var content = new StringContent(ndjson, Encoding.UTF8, "application/x-ndjson");
            using var response = await client.SendAsync($"{Prefix}/upsert", content, ct);
        }
    }

    public async Task<IReadOnlyList<(int chunkId, double score)>> SearchAsync(
        string videoId, float[] vector, int topK, CancellationToken ct)
    {
        using var response = await client.PostJsonAsync($"{Prefix}/query", new
        {
            vector,
            topK,
            @namespace = videoId,
            returnMetadata = "none"
        }, ct);

        var matches = new List<(int chunkId, double score)>();
        foreach (var match in response.RootElement.GetProperty("result")
                     .GetProperty("matches").EnumerateArray())
        {
            var id = match.GetProperty("id").GetString() ?? "";
            if (!id.StartsWith(videoId + "-", StringComparison.Ordinal) ||
                !int.TryParse(id[(videoId.Length + 1)..], out var chunkId)) continue;
            matches.Add((chunkId, match.GetProperty("score").GetDouble()));
        }
        return matches;
    }
}
