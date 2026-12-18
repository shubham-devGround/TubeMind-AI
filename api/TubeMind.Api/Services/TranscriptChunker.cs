using System.Text;
using TubeMind.Api.Models;
using TubeMind.Api.Services.Interfaces;

namespace TubeMind.Api.Services;

public sealed class TranscriptChunker : ITranscriptChunker
{
    private const int MaxChunkCharacters = 850;

    public IReadOnlyList<TranscriptChunk> CreateChunks(IReadOnlyList<TranscriptCue> cues)
    {
        var chunks = new List<TranscriptChunk>();
        var buffer = new StringBuilder();
        double startSeconds = 0;

        foreach (var cue in cues)
        {
            if (buffer.Length == 0) startSeconds = cue.StartSeconds;
            if (buffer.Length > 0 && buffer.Length + cue.Text.Length > MaxChunkCharacters)
            {
                chunks.Add(new TranscriptChunk(chunks.Count + 1, startSeconds, buffer.ToString().Trim()));
                buffer.Clear();
                startSeconds = cue.StartSeconds;
            }
            buffer.Append(cue.Text).Append(' ');
        }

        if (buffer.Length > 0)
            chunks.Add(new TranscriptChunk(chunks.Count + 1, startSeconds, buffer.ToString().Trim()));
        return chunks;
    }
}
