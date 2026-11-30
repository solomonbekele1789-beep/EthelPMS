using MediatR;
using Microsoft.Extensions.Logging;

namespace NGO.PMS.SharedKernel.Behaviors;

/// <summary>
/// MediatR pipeline behavior that retries transient failures (DbException, HttpRequestException)
/// up to <see cref="MaxAttempts"/> times with exponential back-off.
///
/// Only idempotent operations (queries and commands that implement
/// <see cref="IRetryable"/>) are retried to avoid duplicate side-effects.
///
/// Transient exceptions: Npgsql.NpgsqlException (connection), TimeoutException,
/// TaskCanceledException, HttpRequestException.
/// </summary>
public sealed class RetryBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private const int MaxAttempts = 3;

    private readonly ILogger<RetryBehavior<TRequest, TResponse>> _logger;

    public RetryBehavior(ILogger<RetryBehavior<TRequest, TResponse>> logger)
        => _logger = logger;

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        // Only retry requests that explicitly opt in via the IRetryable marker
        if (request is not IRetryable)
            return await next();

        var attempt = 0;
        while (true)
        {
            try
            {
                return await next();
            }
            catch (Exception ex) when (IsTransient(ex) && attempt < MaxAttempts - 1)
            {
                attempt++;
                var delay = TimeSpan.FromMilliseconds(100 * Math.Pow(2, attempt)); // 200ms, 400ms
                _logger.LogWarning(ex,
                    "Transient failure on attempt {Attempt}/{MaxAttempts} for {RequestType}. Retrying in {Delay}ms.",
                    attempt, MaxAttempts, typeof(TRequest).Name, delay.TotalMilliseconds);

                await Task.Delay(delay, cancellationToken);
            }
        }
    }

    private static bool IsTransient(Exception ex) => ex switch
    {
        TimeoutException                              => true,
        TaskCanceledException tce when !tce.CancellationToken.IsCancellationRequested => true,
        HttpRequestException                          => true,
        _ when ex.GetType().Name.Contains("NpgsqlException") => true, // avoid hard dep on Npgsql
        _ => false
    };
}

/// <summary>
/// Marker interface. Implement on queries (and idempotent commands) to allow
/// <see cref="RetryBehavior{TRequest,TResponse}"/> to retry transient failures.
/// Do NOT implement on state-changing commands to avoid duplicate writes.
/// </summary>
public interface IRetryable { }
