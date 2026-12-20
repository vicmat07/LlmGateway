using LlmGateway.Application.Features.Usage.Queries.GetUsageSummary;
using LlmGateway.WebApi.Common;
using Microsoft.AspNetCore.Mvc;

namespace LlmGateway.WebApi.Controllers;

public sealed class UsageController : ApiControllerBase
{
    /// <summary>Token and cost totals for the calling tenant over [from, to).</summary>
    [HttpGet("summary")]
    [ProducesResponseType<UsageSummaryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UsageSummaryDto>> GetSummary(
        [FromQuery] DateTimeOffset from,
        [FromQuery] DateTimeOffset to,
        CancellationToken cancellationToken) =>
        ToActionResult(await Sender.Send(new GetUsageSummaryQuery(from, to), cancellationToken));
}
