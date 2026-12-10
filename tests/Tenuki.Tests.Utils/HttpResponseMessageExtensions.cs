using System.Collections.Immutable;

namespace Tenuki.Tests.Utils;

public static class HttpResponseMessageExtensions
{
    public static Task<ImmutableList<Error>> GetErrorsAsync(
        this HttpResponseMessage response,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        return response.Content.AssertJsonContentAsync<ImmutableList<Error>>(cancellationToken);
    }
}
