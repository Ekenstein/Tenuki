using System.Text.Json;
using Tenuki.Commons;
using Tenuki.Server.Http.Models;

namespace Tenuki.Server.Tests.Clients;

public sealed class GameClient(HttpClient httpClient, JsonSerializerOptions jsonOptions)
{
    public Task<HttpResponseMessage> PostGameCommandAsync(
        GameId gameId,
        PostGameCommandRequest command,
        string? token,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var request = new HttpRequestMessage(HttpMethod.Post, $"api/games/{gameId}/command")
        {
            Content = JsonContent.Create(command, options: jsonOptions),
        };

        if (token != null)
        {
            AddOwnerToken(request, token);
        }

        return httpClient.SendAsync(request, cancellationToken);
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

    private static void AddOwnerToken(HttpRequestMessage request, string ownerToken)
    {
        request.Headers.Authorization = new("Bearer", ownerToken);
    }
}
