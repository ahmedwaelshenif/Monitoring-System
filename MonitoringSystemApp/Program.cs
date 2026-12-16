using Application.Common;
using Application.Common.Time;
using Application.Interfaces.Services;
using Domain.Entities;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MonitoringSystemApp.Errors;

var builder = WebApplication.CreateBuilder(args);



// Add services to the container.

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new UtcDateTimeJsonConverter());
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

// ExceptionHandler
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

if (app.Environment.IsDevelopment() && builder.Configuration.GetValue("SeedData:Enabled", true))
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();

    var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<DashboardAccount>>();
    var imageStorage = scope.ServiceProvider.GetRequiredService<IImageStorage>();
    var demoPassword = builder.Configuration["SeedData:DemoPassword"] ?? "DevSeed!Only2026";
    await DevelopmentDataSeeder.SeedAsync(db, passwordHasher, demoPassword, imageStorage);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseExceptionHandler();

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

var password = builder.Configuration["EmailSettings:Password"];

Console.WriteLine(
    string.IsNullOrEmpty(password)
        ? "Email password not configured"
        : "Email password loaded successfully"
);

app.Run();
