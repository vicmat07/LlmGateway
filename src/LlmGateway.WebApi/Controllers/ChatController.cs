using LlmGateway.Application.Features.Chat.Commands.CreateChatCompletion;
using LlmGateway.WebApi.Common;
using LlmGateway.WebApi.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LlmGateway.WebApi.Controllers;

public sealed class ChatController : ApiControllerBase
{
    /// <summary>Unified chat completion endpoint; the gateway routes to a provider that serves the requested model.</summary>
    [HttpPost("completions")]
    [EnableRateLimiting(RateLimitingExtensions.PerTenantPolicy)]
    [ProducesResponseType<ChatCompletionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ChatCompletionResponse>> CreateCompletion(
        [FromBody] CreateChatCompletionCommand command,
        CancellationToken cancellationToken) => ToActionResult(await Sender.Send(command, cancellationToken));
}
