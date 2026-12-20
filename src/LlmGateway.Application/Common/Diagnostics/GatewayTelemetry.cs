using System.Diagnostics;

namespace LlmGateway.Application.Common.Diagnostics;

/// <summary>
/// Gateway-level tracing. Per-call GenAI spans and token/latency metrics come from the
/// Microsoft.Extensions.AI OpenTelemetry middleware under the same <see cref="SourceName"/>.
/// </summary>
public static class GatewayTelemetry
{
    public const string SourceName = "LlmGateway";

    public static readonly ActivitySource ActivitySource = new(SourceName);

    public static string CurrentTraceId() =>
        Activity.Current?.TraceId.ToHexString() ?? ActivityTraceId.CreateRandom().ToHexString();
}
