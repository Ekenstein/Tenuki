using Tenuki.Protocol;
using Tenuki.Server.Json;
using Tenuki.Server.Messaging;
using Tenuki.Server.SignalR;

namespace Tenuki.Server.Configuration;

internal static class SignalRConfiguration
{
    public static void AddTenukiSignalR(
        this IServiceCollection services,
        IHostEnvironment environment
    )
    {
        services
            .AddSignalR(options =>
            {
                options.EnableDetailedErrors = environment.IsDevelopment();
            })
            .AddJsonProtocol(options =>
                JsonUtils.ConfigureOptions(options.PayloadSerializerOptions)
            );

        services.AddChannel<GameMessage, GameChannel>();
        services.AddChannel<LobbyMessage, LobbyChannel>();
        services.AddChannel<GameLobbyMessage, GameLobbyChannel>();
    }

    private static void AddChannel<TMessage, TChannel>(this IServiceCollection services)
        where TChannel : class, IMessageBroadcaster<TMessage>
    {
        services.AddSingleton<TChannel>();

        services.AddSingleton<IMessageBroadcaster<TMessage>>(provider =>
            provider.GetRequiredService<TChannel>()
        );
    }
}
