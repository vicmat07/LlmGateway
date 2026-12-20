using LlmGateway.Application.Features.Providers.Queries.GetProviders;
using LlmGateway.WebApi.Common;
using Microsoft.AspNetCore.Mvc;

namespace LlmGateway.WebApi.Controllers;

public sealed class ProvidersController : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ProviderDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProviderDto>>> GetProviders(CancellationToken cancellationToken) =>
        ToActionResult(await Sender.Send(new GetProvidersQuery(), cancellationToken));
}
