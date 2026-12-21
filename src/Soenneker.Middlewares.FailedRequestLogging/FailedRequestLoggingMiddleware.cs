using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Soenneker.Constants.Apis;
using Soenneker.Middlewares.FailedRequestLogging.Abstract;
using System;
using System.Threading.Tasks;

namespace Soenneker.Middlewares.FailedRequestLogging;

/// <inheritdoc cref="IFailedRequestLoggingMiddleware" />
public sealed class FailedRequestLoggingMiddleware : IFailedRequestLoggingMiddleware
{
    private static readonly Action<ILogger, string, PathString, int, string, Exception?> _logFailure =
        LoggerMessage.Define<string, PathString, int, string>(LogLevel.Warning, default,
            "Request {Method} {Path} failed before reaching a controller with status code {StatusCode}. Trace: {TraceIdentifier}",
            new LogDefineOptions { SkipEnabledCheck = true });

    private readonly RequestDelegate _next;
    private readonly ILogger<FailedRequestLoggingMiddleware> _logger;

    public FailedRequestLoggingMiddleware(RequestDelegate next, ILogger<FailedRequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task Invoke(HttpContext context)
    {
        await _next(context);

        int statusCode = context.Response.StatusCode;
        if (statusCode is not (StatusCodes.Status400BadRequest or StatusCodes.Status404NotFound or StatusCodes.Status405MethodNotAllowed) ||
            !_logger.IsEnabled(LogLevel.Warning))
            return;

        if (context.Items.TryGetValue(ApiConstants.ControllerHitFlag, out object? controllerHit) && controllerHit is true)
            return;

        _logFailure(_logger, context.Request.Method, context.Request.Path, statusCode, context.TraceIdentifier, null);
    }
}
