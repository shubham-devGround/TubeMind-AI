using Microsoft.AspNetCore.Mvc;
using TubeMind.Api.Contracts;
using TubeMind.Api.Services.Interfaces;

namespace TubeMind.Api.Controllers;

[ApiController]
[Route("api/chat")]
public sealed class ChatController(IVideoService service) : ControllerBase
{
    [HttpPost("ask")]
    public async Task<ActionResult<AskQuestionResponse>> Ask(
        [FromBody] AskQuestionRequest request, CancellationToken ct)
    {
        var response = await service.AskAsync(request, ct);
        return response is null
            ? NotFound(new { error = "Index the video first." })
            : Ok(response);
    }
}
