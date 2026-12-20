using System.Net;
using LlmGateway.WebApi.IntegrationTests.Infrastructure;

namespace LlmGateway.WebApi.IntegrationTests;

public class HealthTests(GatewayApiFactory factory) : IClassFixture<GatewayApiFactory>
{
    [DockerFact]
    public async Task Health_endpoint_returns_ok()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/health", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
