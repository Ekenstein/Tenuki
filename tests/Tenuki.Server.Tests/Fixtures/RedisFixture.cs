using System.Text.Json;
using InMemoryEmulator.Redis;
using StackExchange.Redis;
using Tenuki.Server.Json;
using Xunit;

namespace Tenuki.Server.Tests.Fixtures;

public sealed class RedisFixture : IAsyncLifetime
{
    private InMemoryRedisResult? _redis;

    public JsonSerializerOptions JsonOptions { get; } =
        new JsonSerializerOptions().Apply(JsonUtils.ConfigureOptions);

    public IConnectionMultiplexer Connection =>
        _redis?.Multiplexer
        ?? throw new InvalidOperationException("Redis has not been initialized.");

    public ValueTask DisposeAsync() => _redis?.DisposeAsync() ?? ValueTask.CompletedTask;

    public async ValueTask InitializeAsync()
    {
        _redis = await InMemoryRedis.CreateAsync();
    }
}
