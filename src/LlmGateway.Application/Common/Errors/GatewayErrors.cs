using LlmGateway.Domain.Common;

namespace LlmGateway.Application.Common.Errors;

public static class TenantErrors
{
    public static readonly Error Missing = Error.Unauthorized("Tenant.Missing", "The request does not identify a tenant.");
    public static readonly Error NotFound = Error.Unauthorized("Tenant.NotFound", "The tenant does not exist.");
    public static readonly Error Inactive = Error.Forbidden("Tenant.Inactive", "The tenant is deactivated.");
}

public static class BudgetErrors
{
    public static readonly Error Exhausted = Error.Forbidden("Budget.Exhausted", "The tenant's usage budget for the current period is exhausted.");
}

public static class RoutingErrors
{
    public static Error ModelNotFound(string model) =>
        Error.NotFound("Routing.ModelNotFound", $"No enabled provider serves model '{model}'.");

    public static readonly Error AllProvidersFailed =
        Error.Unavailable("Routing.AllProvidersFailed", "Every provider that serves this model failed.");

    public static Error ProviderNotConfigured(string providerName) =>
        Error.Unavailable("Routing.ProviderNotConfigured", $"No connection is configured for provider '{providerName}'.");
}
