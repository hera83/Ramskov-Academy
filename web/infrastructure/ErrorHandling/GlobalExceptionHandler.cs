using Microsoft.AspNetCore.Diagnostics;

namespace web.Infrastructure.ErrorHandling;

public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // Appen har ingen services med egen exception, så alle uhåndterede fejl er 500.
        // Request.Path er allerede skrevet om til /Home/Error. Den oprindelige sti ligger i featuren.
        var path = httpContext.Features.Get<IExceptionHandlerPathFeature>()?.Path ?? httpContext.Request.Path.Value;
        logger.LogError(exception, "Unhandled exception while processing {Method} {Path}", httpContext.Request.Method, path);

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;

        // false: UseExceptionHandler viser fejlsiden.
        return ValueTask.FromResult(false);
    }
}
