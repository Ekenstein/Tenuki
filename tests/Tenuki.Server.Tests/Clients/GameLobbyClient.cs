using System.Text.Json;
using Tenuki.Commons;
using Tenuki.Server.Json;

namespace Tenuki.Server.Tests.Clients;

public sealed class GameLobbyClient(HttpClient httpClient, JsonSerializerOptions jsonOptions)
{
    public Task<HttpResponseMessage> PostGameLobbyAsync(
        GameLobbySettings settings,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        return httpClient.PostAsJsonAsync(
            "api/game-lobbies",
            settings,
            jsonOptions,
            cancellationToken
        );
    }

    public Task<HttpResponseMessage> GetGameLobbyAsync(
        GameId gameId,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/game-lobbies/{gameId}");

        return httpClient.SendAsync(request, cancellationToken);
    }

    public Task<HttpResponseMessage> DeleteGameLobbyAsync(
        GameId gameId,
        string? ownerToken,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"api/game-lobbies/{gameId}");
        if (!string.IsNullOrWhiteSpace(ownerToken))
        {
            AddOwnerToken(request, ownerToken);
        }
        return httpClient.SendAsync(request, cancellationToken);
    }

    public Task<HttpResponseMessage> PostChallengeAsync(
        GameId gameId,
        GameLobbySettings challenge,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        return httpClient.PostAsJsonAsync(
            $"api/game-lobbies/{gameId}/challenge",
            challenge,
            jsonOptions,
            cancellationToken
        );
    }

    public Task<HttpResponseMessage> DeleteChallengeAsync(
        GameId gameId,
        ChallengeId challengeId,
        string? ownerToken,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var request = new HttpRequestMessage(
            HttpMethod.Delete,
            $"api/game-lobbies/{gameId}/challenge/{challengeId}"
        );
        if (!string.IsNullOrWhiteSpace(ownerToken))
        {
            AddOwnerToken(request, ownerToken);
        }

        return httpClient.SendAsync(request, cancellationToken);
    }

    public Task<HttpResponseMessage> PostAcceptChallengeAsync(
        GameId gameId,
        ChallengeId challengeId,
        string? ownerToken,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"api/game-lobbies/{gameId}/challenge/{challengeId}/accept"
        );
        if (!string.IsNullOrWhiteSpace(ownerToken))
        {
            AddOwnerToken(request, ownerToken);
        }

        return httpClient.SendAsync(request, cancellationToken);
    }

    private static void AddOwnerToken(HttpRequestMessage request, string ownerToken)
    {
        request.Headers.Authorization = new("Bearer", ownerToken);
    }
}
