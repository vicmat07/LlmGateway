using FluentValidation;
using LlmGateway.Application.Common.Behaviors;
using LlmGateway.Application.Common.Routing;
using LlmGateway.Application.Common.Usage;
using Microsoft.Extensions.DependencyInjection;

namespace LlmGateway.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

        services.AddScoped<IModelRouter, ModelRouter>();
        services.AddScoped<ITenantUsageService, TenantUsageService>();

        return services;
    }
}
