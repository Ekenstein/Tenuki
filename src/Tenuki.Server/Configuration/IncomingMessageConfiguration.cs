using Tenuki.Server.BackgroundServices;
using Tenuki.Server.Messaging;
using Tenuki.Server.Options;
using Tenuki.Server.Redis;

namespace Tenuki.Server.Configuration;

internal static class IncomingMessageConfiguration
{
    public static void AddIncomingMessaging(this IServiceCollection services)
    {
        services.AddSingleton(RedisStreamSettings.Default);
        services.AddSingleton<RedisIncomingMessageReader>();
        services.AddSingleton<IncomingMessageDispatcher>();

        services
            .AddOptions<IncomingMessageDispatchOptions>()
            .BindConfiguration("GameNotifications")
            .ValidateOnStart();

        services
            .AddOptions<IncomingMessageRecoveryOptions>()
            .BindConfiguration("GameNotificationRecovery")
            .ValidateOnStart();

        services.AddHostedService<IncomingMessageDispatchBackgroundService>();
        services.AddHostedService<IncomingMessageRecoveryBackgroundService>();
    }
}
