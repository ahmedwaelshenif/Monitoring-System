using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace MonitoringSystemApp.Errors;

public sealed class ApiExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (status, title) = exception switch
        {
            KeyNotFoundException =>
                (StatusCodes.Status404NotFound, "Resource not found"),

            ArgumentException =>
                (StatusCodes.Status400BadRequest, "Invalid request"),

            ConflictException =>
                (StatusCodes.Status409Conflict, "Conflict"),

            BusinessRuleException =>
                (StatusCodes.Status400BadRequest, "Request cannot be completed"),

            InvalidOperationException =>
                (StatusCodes.Status400BadRequest, "Request cannot be completed"), ///// for database operations

            _ => (0, null)
        };

        // Unknown errors are left to ASP.NET's default error handling.
        if (status == 0)
            return false;

        httpContext.Response.StatusCode = status;

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = exception.Message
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

public sealed class ConflictException(string message) : Exception(message);

public sealed class BusinessRuleException(string message) : Exception(message);