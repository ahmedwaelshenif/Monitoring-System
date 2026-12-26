using Application.Interfaces.Services;
using Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Application.Extensions;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IRegistrationRequestService, RegistrationRequestService>();
        services.AddScoped<IVisitorService, VisitorService>();
        services.AddScoped<IDashboardAccountService, DashboardAccountService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IEntryLogService, EntryLogService>();
        services.AddScoped<ILabService, LabService>();
        services.AddScoped<ICameraService, CameraService>();
        services.AddScoped<IWarningService, WarningService>();

        return services;
    }
}
