using System.Text.Json;
using Xunit.Sdk;

namespace Tenuki.Tests.Utils;

public static class HttpContentAssertions
{
    public static async Task<T> AssertJsonContentAsync<T>(
        this HttpContent content,
        JsonSerializerOptions jsonOptions,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var json = await content.ReadAsStringAsync(cancellationToken);
        return JsonSerializer.Deserialize<T>(json, jsonOptions)
            ?? throw FailException.ForFailure($"Failed to deserialize JSON content: {json}");
    }
}
