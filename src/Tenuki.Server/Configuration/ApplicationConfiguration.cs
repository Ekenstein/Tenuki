using Tenuki.Server.Options;
using Tenuki.Server.Redis;
using Tenuki.Server.Resilience;
using Tenuki.Services.Application;
using Tenuki.Services.Application.Game;
using Tenuki.Services.Application.GameLobby;

namespace Tenuki.Server.Configuration;

internal static class ApplicationConfiguration
{
    public static void AddTenukiApplication(this IServiceCollection services)
    {
        services.AddSingleton(IIdGenerator.Default);
        services
            .AddOptions<BoundedRetryStrategyOptions>()
            .BindConfiguration("ConcurrencyRetry")
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IConcurrencyRetryStrategy, BoundedRetryStrategy>();

        services.AddSingleton<GameService>();
        services.AddSingleton<GameLobbyService>();

        services.AddSingleton<IGameStore, RedisGameStore>();
        services.AddSingleton<IGameLobbyStore, RedisGameLobbyStore>();
    }
}
