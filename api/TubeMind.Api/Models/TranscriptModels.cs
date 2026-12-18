namespace TubeMind.Api.Models;

public sealed record TranscriptCue(double StartSeconds, double DurationSeconds, string Text);

public sealed record TranscriptChunk(int Id, double StartSeconds, string Text)
{
    public float[] Embedding { get; set; } = [];
}
