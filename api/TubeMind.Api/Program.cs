using Microsoft.AspNetCore.RateLimiting;
using TubeMind.Api.Services;
using TubeMind.Api.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();

builder.Services.AddHttpClient<ITranscriptProvider, RapidApiTranscriptProvider>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["RapidApi:BaseUrl"]
        ?? "https://get-youtube-transcript.p.rapidapi.com/");
    client.Timeout = TimeSpan.FromSeconds(60);
});

builder.Services.AddHttpClient<IGeminiService, GeminiService>(client =>
{
    client.BaseAddress = new Uri("https://generativelanguage.googleapis.com/");
    client.Timeout = TimeSpan.FromSeconds(90);
});

builder.Services.AddHttpClient<CloudflareHttpClient>(client =>
{
    client.BaseAddress = new Uri("https://api.cloudflare.com/client/v4/");
    client.Timeout = TimeSpan.FromSeconds(60);
});

builder.Services.AddSingleton<ITranscriptChunker, TranscriptChunker>();
builder.Services.AddScoped<IVectorStore, CloudflareVectorStore>();
builder.Services.AddScoped<ITranscriptRepository, D1TranscriptRepository>();
builder.Services.AddScoped<ITranscriptObjectStore, R2TranscriptObjectStore>();
builder.Services.AddScoped<IVideoService, VideoService>();

builder.Services.AddCors(options => options.AddPolicy("frontend", policy =>
    policy.WithOrigins(builder.Configuration["FrontendOrigin"] ?? "http://localhost:4200")
        .AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddFixedWindowLimiter("public", limiter =>
    {
        limiter.PermitLimit = 10;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
    });
});

var app = builder.Build();
app.UseExceptionHandler();
app.UseCors("frontend");
app.UseRateLimiter();
app.MapHealthChecks("/health");
app.MapControllers().RequireRateLimiting("public");
app.Run();
