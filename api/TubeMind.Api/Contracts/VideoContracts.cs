using System.ComponentModel.DataAnnotations;

namespace TubeMind.Api.Contracts;

public sealed record IndexVideoRequest(
    [Required, Url] string YouTubeUrl);

public sealed record IndexVideoResponse(string VideoId, int ChunkCount, string Message);

public sealed record AskQuestionRequest(
    [Required, RegularExpression("^[A-Za-z0-9_-]{11}$")] string VideoId,
    [Required, MaxLength(1000)] string Question);

public sealed record SourceMatch(int ChunkId, double StartSeconds, string Text, double Score);

public sealed record AskQuestionResponse(string Answer, IReadOnlyList<SourceMatch> Sources);
