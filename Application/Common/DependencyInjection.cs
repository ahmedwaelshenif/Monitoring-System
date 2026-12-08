using Application.Interfaces.Services;
using Application.Services;
using Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Application.Common;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IRegistrationRequestService, RegistrationRequestService>();
        services.AddScoped<IVisitorService, VisitorService>();
        services.AddScoped<IDashboardAccountService, DashboardAccountService>();
        services.AddScoped<IEntryLogService, EntryLogService>();
        services.AddScoped<ILabService, LabService>();
        services.AddScoped<IWarningService, WarningService>();
        services.AddScoped<IPasswordHasher<DashboardAccount>, PasswordHasher<DashboardAccount>>();

        return services;
    }
}
