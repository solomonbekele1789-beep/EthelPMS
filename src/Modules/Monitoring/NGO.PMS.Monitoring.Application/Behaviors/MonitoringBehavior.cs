using System.Diagnostics;
using MediatR;
using NGO.PMS.Monitoring.Application.DTOs;
using NGO.PMS.Monitoring.Application.Services;
using NGO.PMS.Monitoring.Domain.Enums;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Monitoring.Application.Behaviors;

public sealed class MonitoringBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IEventIngestionChannel _channel;
    private readonly ICurrentUserService _currentUser;
    private static readonly TimeSpan SlowHandlerThreshold = TimeSpan.FromSeconds(3);

    public MonitoringBehavior(IEventIngestionChannel channel, ICurrentUserService currentUser)
    {
        _channel = channel;
        _currentUser = currentUser;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var start = Stopwatch.GetTimestamp();

        try
        {
            var response = await next();

            var elapsed = Stopwatch.GetElapsedTime(start);
            if (elapsed > SlowHandlerThreshold)
                CaptureSlowHandler(request, elapsed);

            return response;
        }
        catch (Exception ex) when (ShouldCapture(ex))
        {
            CaptureException(ex, request);
            Activity.Current?.SetTag("monitoring.captured", "true");
            throw;
        }
    }

    private static bool ShouldCapture(Exception ex)
        => ex is not OperationCanceledException and not TaskCanceledException;

    private void CaptureException(Exception ex, TRequest request)
    {
        try
        {
            var module = ExtractModule(request);
            var fingerprint = ErrorFingerprinter.Compute(ex.GetType().Name, module, null);
            var severity = ClassifySeverity(ex);

            var dto = new SystemEventDto
            {
                TenantId = _currentUser.IsAuthenticated ? _currentUser.OrganizationId : null,
                Fingerprint = fingerprint,
                EventCategory = SystemEventCategory.Exception,
                Severity = severity,
                TraceId = Activity.Current?.TraceId.ToString() ?? string.Empty,
                SpanId = Activity.Current?.SpanId.ToString() ?? string.Empty,
                Module = module,
                ExceptionType = ex.GetType().FullName,
                ErrorMessage = ex.Message,
                StackTrace = ex.StackTrace,
                OccurredAt = DateTimeOffset.UtcNow
            };

            _channel.TryWrite(dto);
        }
        catch
        {
            // Monitoring must never throw
        }
    }

    private void CaptureSlowHandler(TRequest request, TimeSpan elapsed)
    {
        try
        {
            var module = ExtractModule(request);
            var fingerprint = ErrorFingerprinter.Compute("SlowHandler", module, null);

            var dto = new SystemEventDto
            {
                TenantId = _currentUser.IsAuthenticated ? _currentUser.OrganizationId : null,
                Fingerprint = fingerprint,
                EventCategory = SystemEventCategory.SlowQuery,
                Severity = IncidentSeverity.Low,
                TraceId = Activity.Current?.TraceId.ToString() ?? string.Empty,
                SpanId = Activity.Current?.SpanId.ToString() ?? string.Empty,
                Module = module,
                ErrorMessage = $"Handler {typeof(TRequest).Name} took {elapsed.TotalSeconds:F1}s",
                OccurredAt = DateTimeOffset.UtcNow
            };

            _channel.TryWrite(dto);
        }
        catch
        {
            // Monitoring must never throw
        }
    }

    private static string ExtractModule(TRequest request)
    {
        var ns = request.GetType().Namespace ?? string.Empty;
        var parts = ns.Split('.');
        return parts.Length >= 3 ? parts[2] : typeof(TRequest).Name;
    }

    private static IncidentSeverity ClassifySeverity(Exception ex) => ex switch
    {
        OutOfMemoryException => IncidentSeverity.Critical,
        StackOverflowException => IncidentSeverity.Critical,
        Microsoft.EntityFrameworkCore.DbUpdateException => IncidentSeverity.High,
        UnauthorizedAccessException => IncidentSeverity.Medium,
        _ => IncidentSeverity.Medium
    };
}
