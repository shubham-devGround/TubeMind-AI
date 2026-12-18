using Microsoft.AspNetCore.Mvc;
using TubeMind.Api.Contracts;
using TubeMind.Api.Services;
using TubeMind.Api.Services.Interfaces;

namespace TubeMind.Api.Controllers;

[ApiController]
[Route("api/videos")]
public sealed class VideosController(IVideoService service) : ControllerBase
{
    [HttpPost("index")]
    public async Task<ActionResult<IndexVideoResponse>> Index(
        [FromBody] IndexVideoRequest request, CancellationToken ct)
    {
        try { return Ok(await service.IndexAsync(request, ct)); }
        catch (ArgumentException exception) { return BadRequest(new { error = exception.Message }); }
        catch (TranscriptUnavailableException exception) { return UnprocessableEntity(new { error = exception.Message }); }
        catch (InvalidOperationException exception) when (exception.Message.StartsWith("Video already indexed"))
        {
            return Conflict(new { error = exception.Message });
        }
    }
}
