using System.Text.Json;
using Tenuki.Commons;
using Tenuki.Server.Http.Models;
using Tenuki.Server.Json;

namespace Tenuki.Server.Tests.Clients;

public sealed class GameClient(HttpClient httpClient, JsonSerializerOptions jsonOptions)
{
    public Task<HttpResponseMessage> PostGameCommandAsync(
        PostGameCommandRequest request,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        return httpClient.PostAsJsonAsync(
            "api/games/command",
            request,
            jsonOptions,
            cancellationToken
        );
    }

    public Task<HttpResponseMessage> GetGameAsync(
        GameId gameId,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        return httpClient.GetAsync($"api/games/{gameId}", cancellationToken);
    }

    public Task<HttpResponseMessage> GetLiveGamesAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return httpClient.GetAsync("api/games/live", cancellationToken);
    }
}
