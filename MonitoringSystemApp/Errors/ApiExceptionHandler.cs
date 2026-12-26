using Application.Common.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace MonitoringSystemApp.Errors;

public sealed class ApiExceptionHandler : IExceptionHandler
{
    private readonly ILogger<ApiExceptionHandler> _logger;

    public ApiExceptionHandler(ILogger<ApiExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (status, title, detail) = exception switch
        {
            UnauthorizedAccessException =>
                (StatusCodes.Status401Unauthorized, "Unauthorized", exception.Message),

            ForbiddenException =>
                (StatusCodes.Status403Forbidden, "Forbidden", exception.Message),

            KeyNotFoundException =>
                (StatusCodes.Status404NotFound, "Resource not found", exception.Message),

            ArgumentException =>
                (StatusCodes.Status400BadRequest, "Invalid request", exception.Message),

            ConflictException =>
                (StatusCodes.Status409Conflict, "Conflict", exception.Message),

            BusinessRuleException =>
                (StatusCodes.Status400BadRequest, "Request cannot be completed", exception.Message),

            InvalidOperationException =>
                (StatusCodes.Status400BadRequest, "Request cannot be completed", "The requested operation could not be completed."),

            _ => (0, null, null)
        };

        // Unknown errors are left to ASP.NET's default error handling.
        if (status == 0)
            return false;

        if (exception is InvalidOperationException)
            _logger.LogError(exception, "Unhandled InvalidOperationException for {Method} {Path}.",
                httpContext.Request.Method, httpContext.Request.Path);

        httpContext.Response.StatusCode = status;

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail
        };

        var problemDetailsService =
            httpContext.RequestServices.GetRequiredService<IProblemDetailsService>();

        await problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem
        });

        return true;
    }
}
