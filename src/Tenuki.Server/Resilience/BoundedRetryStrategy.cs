using Microsoft.Extensions.Options;
using Tenuki.Server.Options;
using Tenuki.Services.Application;

namespace Tenuki.Server.Resilience;

internal sealed class BoundedRetryStrategy(IOptions<BoundedRetryStrategyOptions> options)
    : IConcurrencyRetryStrategy
{
    public async Task<T> ExecuteAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        Predicate<T> shouldRetry,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var remainingRetries = options.Value.MaxRetries;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var result = await operation(cancellationToken);
            if (remainingRetries <= 0 || !shouldRetry(result))
            {
                return result;
            }

            remainingRetries--;
        }
    }
}
