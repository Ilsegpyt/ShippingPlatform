using System.Security.Claims;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Api.Infrastructure.ExceptionHandling;

/// <summary>
/// Last-resort handler: logs any exception not handled by the specific handlers
/// and returns a safe 500 ProblemDetails with the request's traceId.
/// </summary>
public sealed class UnhandledExceptionHandler(
    ILogger<UnhandledExceptionHandler> logger,
    IHostEnvironment environment)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var traceId = httpContext.TraceIdentifier;
        var userId = httpContext.User.Identity?.IsAuthenticated == true
            ? httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier)
              ?? httpContext.User.FindFirstValue("sub")
            : null;

        logger.LogError(
            exception,
            "Unhandled exception | {Method} {Path} | TraceId: {TraceId} | UserId: {UserId}",
            httpContext.Request.Method,
            httpContext.Request.Path.Value,
            traceId,
            userId);

        // Client disconnected or response already sent: nothing safe to write.
        if (httpContext.Response.HasStarted)
            return true;

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "An unexpected error occurred.",
            Instance = httpContext.Request.Path
        };
        problem.Extensions["traceId"] = traceId;

        if (environment.IsDevelopment())
            problem.Detail = exception.ToString();

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;

        await httpContext.Response.WriteAsJsonAsync(
            problem,
            options: null,
            contentType: "application/problem+json",
            cancellationToken: cancellationToken);

        return true;
    }
}
