using TubeMind.Api.Contracts;
using TubeMind.Api.Models;

namespace TubeMind.Api.Services.Interfaces;

public interface ITranscriptProvider
{
    Task<IReadOnlyList<TranscriptCue>> GetTranscriptAsync(string videoId, CancellationToken ct);
}

public interface ITranscriptChunker
{
    IReadOnlyList<TranscriptChunk> CreateChunks(IReadOnlyList<TranscriptCue> cues);
}

public interface IGeminiService
{
    Task<float[]> EmbedAsync(string text, CancellationToken ct);
    Task<string> AnswerAsync(string question, string context, CancellationToken ct);
}

public interface IVectorStore
{
    Task UpsertAsync(string videoId, IReadOnlyList<TranscriptChunk> chunks, CancellationToken ct);
    Task<IReadOnlyList<(int chunkId, double score)>> SearchAsync(string videoId, float[] vector, int topK, CancellationToken ct);
}

public interface ITranscriptRepository
{
    Task<bool> ExistsAsync(string videoId, CancellationToken ct);
    Task SaveAsync(string videoId, IReadOnlyList<TranscriptChunk> chunks, CancellationToken ct);
    Task<IReadOnlyDictionary<int, TranscriptChunk>> GetAsync(string videoId, IEnumerable<int> ids, CancellationToken ct);
}

public interface ITranscriptObjectStore
{
    Task SaveAsync(string videoId, IReadOnlyList<TranscriptCue> cues, CancellationToken ct);
}

public interface IVideoService
{
    Task<IndexVideoResponse> IndexAsync(IndexVideoRequest request, CancellationToken ct);
    Task<AskQuestionResponse?> AskAsync(AskQuestionRequest request, CancellationToken ct);
}
