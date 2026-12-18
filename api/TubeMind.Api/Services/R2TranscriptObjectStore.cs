using System.Text.Json;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using TubeMind.Api.Models;
using TubeMind.Api.Services.Interfaces;

namespace TubeMind.Api.Services;

public sealed class R2TranscriptObjectStore(IConfiguration configuration) : ITranscriptObjectStore
{
    public async Task SaveAsync(string videoId, IReadOnlyList<TranscriptCue> cues, CancellationToken ct)
    {
        var accountId = configuration["Cloudflare:AccountId"];
        var credentials = new BasicAWSCredentials(
            configuration["R2:AccessKeyId"], configuration["R2:SecretAccessKey"]);
        using var client = new AmazonS3Client(credentials, new AmazonS3Config
        {
            ServiceURL = $"https://{accountId}.r2.cloudflarestorage.com",
            ForcePathStyle = true
        });
        await using var stream = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(cues));
        await client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = configuration["R2:Bucket"],
            Key = $"transcripts/{videoId}.json",
            InputStream = stream,
            ContentType = "application/json",
            DisablePayloadSigning = true,
            DisableDefaultChecksumValidation = true
        }, ct);
    }
}
