using System.Text;
using TubeMind.Api.Contracts;
using TubeMind.Api.Helpers;
using TubeMind.Api.Services.Interfaces;

namespace TubeMind.Api.Services;

public sealed class VideoService(
    ITranscriptProvider transcriptProvider,
    ITranscriptChunker chunker,
    IGeminiService gemini,
    IVectorStore vectors,
    ITranscriptRepository repository,
    ITranscriptObjectStore objectStore) : IVideoService
{
    public async Task<IndexVideoResponse> IndexAsync(IndexVideoRequest request, CancellationToken ct)
    {
        if (!YouTubeUrlParser.TryGetVideoId(request.YouTubeUrl, out var videoId))
            throw new ArgumentException("Invalid YouTube URL.");
        if (await repository.ExistsAsync(videoId, ct))
            throw new InvalidOperationException("Video already indexed. You can ask questions about it.");

        var cues = await transcriptProvider.GetTranscriptAsync(videoId, ct);
        var chunks = chunker.CreateChunks(cues);
        if (chunks.Count == 0) throw new ArgumentException("The transcript contains no readable text.");
        if (chunks.Count > 120) throw new ArgumentException("Video transcript is too long for synchronous indexing (120 chunks maximum).");

        foreach (var chunk in chunks)
            chunk.Embedding = await gemini.EmbedAsync(chunk.Text, ct);

        await objectStore.SaveAsync(videoId, cues, ct);
        await repository.SaveAsync(videoId, chunks, ct);
        await vectors.UpsertAsync(videoId, chunks, ct);

        return new IndexVideoResponse(videoId, chunks.Count, "Transcript fetched and indexed successfully.");
    }

    public async Task<AskQuestionResponse?> AskAsync(AskQuestionRequest request, CancellationToken ct)
    {
        if (!await repository.ExistsAsync(request.VideoId, ct)) return null;
        var questionVector = await gemini.EmbedAsync(request.Question, ct);
        var matches = await vectors.SearchAsync(request.VideoId, questionVector, 5, ct);
        var chunkLookup = await repository.GetAsync(request.VideoId, matches.Select(match => match.chunkId), ct);
        var sources = matches.Where(match => chunkLookup.ContainsKey(match.chunkId))
            .Select(match => new SourceMatch(match.chunkId, chunkLookup[match.chunkId].StartSeconds,
                chunkLookup[match.chunkId].Text, match.score)).ToArray();
        var context = new StringBuilder();
        foreach (var source in sources)
            context.AppendLine($"[Chunk {source.ChunkId} at {source.StartSeconds:F0}s] {source.Text}");
        var answer = await gemini.AnswerAsync(request.Question, context.ToString(), ct);
        return new AskQuestionResponse(answer, sources);
    }
}
