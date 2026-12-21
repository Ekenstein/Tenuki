namespace Tenuki.Services.Application;

public interface IConcurrencyRetryStrategy
{
    Task<T> ExecuteAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        Predicate<T> shouldRetry,
        CancellationToken cancellationToken
    );
}
