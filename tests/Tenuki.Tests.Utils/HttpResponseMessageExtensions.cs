using System.Collections.Immutable;
using System.Text.Json;

namespace Tenuki.Tests.Utils;

public static class HttpResponseMessageExtensions
{
    public static Task<ImmutableList<Error>> GetErrorsAsync(
        this HttpResponseMessage response,
        JsonSerializerOptions jsonOptions,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        return response.Content.AssertJsonContentAsync<ImmutableList<Error>>(
            jsonOptions,
            cancellationToken
        );
    }
}
