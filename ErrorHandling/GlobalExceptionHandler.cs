using Microsoft.AspNetCore.Diagnostics;
using WarDudeTaskApi.DTOs;

namespace WarDudeTaskApi.ErrorHandling;

public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is BadHttpRequestException badRequest)
        {
            httpContext.Response.StatusCode = badRequest.StatusCode;

            await httpContext.Response.WriteAsJsonAsync(
                new ApiResponse<object?>(
                    "Invalid HTTP request.",
                    false
                ),
                cancellationToken
            );

            return true;
        }

        _logger.LogError(
            exception,
            "An unexpected error occurred. Trace ID: {TraceId}",
            httpContext.TraceIdentifier
        );

        httpContext.Response.StatusCode =
            StatusCodes.Status500InternalServerError;

        await httpContext.Response.WriteAsJsonAsync(
            new ApiResponse<object?>(
                "An unexpected error occurred.",
                false
            ),
            cancellationToken
        );

        return true;
    }
}
