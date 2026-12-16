using Microsoft.Extensions.DependencyInjection;
using Turnos.Application.Services;

namespace Turnos.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<AuthService>();
        services.AddScoped<CatalogService>();
        services.AddScoped<AppointmentService>();
        return services;
    }
}
