using Tenuki.Server.BackgroundServices;
using Tenuki.Server.Options;
using Tenuki.Server.Redis;
using Tenuki.Services.Application;
using Tenuki.Services.Application.Game;

namespace Tenuki.Server.Configuration;

internal static class PresenceConfiguration
{
    public static void AddPresence(this IServiceCollection services)
    {
        services
            .AddOptions<GamePresenceOptions>()
            .BindConfiguration("GamePresence")
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services
            .AddOptions<ConnectionPresenceOptions>()
            .BindConfiguration("ConnectionPresence")
            .ValidateOnStart();

        services.AddSingleton<IGamePresence, RedisGamePresence>();
        services.AddSingleton<IConnectionPresence, RedisConnectionPresence>();

        services.AddSingleton<ConnectionRegistry>();
        services.AddSingleton<ConnectionPresenceRefresher>();

        services.AddHostedService<ConnectionPresenceBackgroundService>();
    }
}
