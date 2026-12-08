using System.Diagnostics;
using System.Net;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Monitoring.Application.DTOs;
using NGO.PMS.Monitoring.Application.Services;
using NGO.PMS.Monitoring.Domain.Enums;
using NGO.PMS.SharedKernel.Api;
using NGO.PMS.SharedKernel.Exceptions;

namespace NGO.PMS.API.Middleware;

/// <summary>
/// Global exception handler that maps domain exceptions to standardized HTTP responses.
/// </summary>
public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;
    private readonly IEventIngestionChannel _channel;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger,
        IEventIngestionChannel channel)
    {
        _logger = logger;
        _channel = channel;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, response) = exception switch
        {
            ValidationException validationEx => (
                HttpStatusCode.BadRequest,
                (object)new
                {
                    success = false,
                    code = "VALIDATION_ERROR",
                    message = validationEx.Message,
                    detail = validationEx.Message,
                    errors = validationEx.Errors,
                    errorDetails = validationEx.Errors
                        .SelectMany(kv => kv.Value.Select(msg => new ApiError("VALIDATION_ERROR", msg, kv.Key)))
                        .ToList()
                }),

            NotFoundException notFoundEx => (
                HttpStatusCode.NotFound,
                (object)new
                {
                    success = false,
                    code = "NOT_FOUND",
                    message = notFoundEx.Message,
                    detail = notFoundEx.Message,
                    errorDetails = new[] { new ApiError("NOT_FOUND", notFoundEx.Message) }
                }),

            ConflictException conflictEx => (
                HttpStatusCode.Conflict,
                (object)new
                {
                    success = false,
                    code = conflictEx.Code,
                    message = conflictEx.Message,
                    detail = conflictEx.Message,
                    errorDetails = new[] { new ApiError(conflictEx.Code, conflictEx.Message) }
                }),

            AccountLockedException lockedEx => (
                HttpStatusCode.Locked,
                (object)new
                {
                    success = false,
                    code = "ACCOUNT_LOCKED",
                    message = lockedEx.Message,
                    detail = lockedEx.Message,
                    lockedUntil = lockedEx.LockedUntil,
                    errorDetails = new[] { new ApiError("ACCOUNT_LOCKED", lockedEx.Message) }
                }),

            ForbiddenException forbiddenEx => (
                HttpStatusCode.Forbidden,
                (object)new
                {
                    success = false,
                    code = "FORBIDDEN",
                    message = forbiddenEx.Message,
                    detail = forbiddenEx.Message,
                    errorDetails = new[] { new ApiError("FORBIDDEN", forbiddenEx.Message) }
                }),

            BusinessRuleException businessEx => (
                (HttpStatusCode)422,
                (object)new
                {
                    success = false,
                    code = "BUSINESS_RULE_VIOLATION",
                    message = businessEx.Message,
                    detail = businessEx.Message,
                    errorDetails = new[] { new ApiError("BUSINESS_RULE_VIOLATION", businessEx.Message) }
                }),

            UnauthorizedAccessException unauthEx => (
                HttpStatusCode.Unauthorized,
                (object)new
                {
                    success = false,
                    code = "INVALID_CREDENTIALS",
                    message = string.IsNullOrWhiteSpace(unauthEx.Message) ? "Authentication required." : unauthEx.Message,
                    detail = string.IsNullOrWhiteSpace(unauthEx.Message) ? "Authentication required." : unauthEx.Message,
                    errorDetails = new[] { new ApiError("INVALID_CREDENTIALS", string.IsNullOrWhiteSpace(unauthEx.Message) ? "Authentication required." : unauthEx.Message) }
                }),

            // Domain entities throw these for business-rule violations instead of BusinessRuleException
            InvalidOperationException invalidOpEx => (
                (HttpStatusCode)422,
                (object)new
                {
                    success = false,
                    code = "BUSINESS_RULE_VIOLATION",
                    message = invalidOpEx.Message,
                    detail = invalidOpEx.Message,
                    errorDetails = new[] { new ApiError("BUSINESS_RULE_VIOLATION", invalidOpEx.Message) }
                }),

            KeyNotFoundException keyEx => (
                HttpStatusCode.NotFound,
                (object)new
                {
                    success = false,
                    code = "NOT_FOUND",
                    message = keyEx.Message,
                    detail = keyEx.Message,
                    errorDetails = new[] { new ApiError("NOT_FOUND", keyEx.Message) }
                }),

            DbUpdateConcurrencyException => (
                HttpStatusCode.Conflict,
                (object)new
                {
                    success = false,
                    code = "CONCURRENCY_CONFLICT",
                    message = "The record was modified by another user. Please reload and try again.",
                    detail = "Optimistic concurrency conflict detected.",
                    errorDetails = new[] { new ApiError("CONCURRENCY_CONFLICT", "The record was modified by another user. Please reload and try again.") }
                }),

            ArgumentException argEx => (
                HttpStatusCode.BadRequest,
                (object)new
                {
                    success = false,
                    code = "VALIDATION_ERROR",
                    message = argEx.Message,
                    detail = argEx.Message,
                    errorDetails = new[] { new ApiError("VALIDATION_ERROR", argEx.Message) }
                }),

            OperationCanceledException => (
                HttpStatusCode.BadRequest,
                (object)new
                {
                    success = false,
                    code = "REQUEST_CANCELLED",
                    message = "The request was cancelled.",
                    detail = "The request was cancelled by the client.",
                    errorDetails = new[] { new ApiError("REQUEST_CANCELLED", "The request was cancelled.") }
                }),

        _ => (
                HttpStatusCode.InternalServerError,
                (object)new
                {
                    success = false,
                    code = "INTERNAL_ERROR",
                    message = "An unexpected error occurred.",
                    detail = "An unexpected error occurred.",
                    errorDetails = new[] { new ApiError("INTERNAL_ERROR", "An unexpected error occurred.") }
                })
        };

        // Emit to monitoring — skip cancellations and errors already captured by MonitoringBehavior
        if (exception is not OperationCanceledException and not TaskCanceledException
            && Activity.Current?.GetTagItem("monitoring.captured") as string != "true")
        {
            EmitToChannel(httpContext, exception, (int)statusCode);
        }

        if (statusCode == HttpStatusCode.InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception: {Message}", exception.Message);
        }
        else
        {
            _logger.LogWarning(exception, "Handled exception ({StatusCode}): {Message}",
                (int)statusCode, exception.Message);
        }

        httpContext.Response.StatusCode = (int)statusCode;
        await httpContext.Response.WriteAsJsonAsync(response, cancellationToken);
        return true;
    }

    private void EmitToChannel(HttpContext ctx, Exception exception, int statusCode)
    {
        try
        {
            var module = ctx.Request.RouteValues["controller"] as string ?? "Unknown";
            var endpoint = ctx.Request.Path.Value;
            var fingerprint = ErrorFingerprinter.Compute(
                exception.GetType().Name, module, endpoint);

            var severity = statusCode >= 500 ? IncidentSeverity.High : IncidentSeverity.Low;
            var category = statusCode >= 500
                ? SystemEventCategory.Exception
                : SystemEventCategory.HttpError;

            _channel.TryWrite(new SystemEventDto
            {
                Fingerprint = fingerprint,
                EventCategory = category,
                Severity = severity,
                TraceId = Activity.Current?.TraceId.ToString() ?? string.Empty,
                SpanId = Activity.Current?.SpanId.ToString() ?? string.Empty,
                Module = module,
                Endpoint = endpoint,
                HttpStatusCode = statusCode,
                ExceptionType = exception.GetType().FullName,
                ErrorMessage = exception.Message,
                StackTrace = statusCode >= 500 ? exception.StackTrace : null,
                OccurredAt = DateTimeOffset.UtcNow
            });
        }
        catch
        {
            // Never block request handling
        }
    }
}
