using System.Collections.Immutable;
using System.Net;
using Tenuki.Commons;
using Tenuki.Server.Http.Models;
using Tenuki.Tests.Utils;
using Xunit;
using Xunit.Sdk;

namespace Tenuki.Server.Tests.Fixtures;

public static class ServerFixtureExtensions
{
    extension(ServerFixture fixture)
    {
        public async Task<Result<GameState>> CreateGameAsync(
            GameLobbySettings settings,
            CancellationToken cancellationToken
        )
        {
            cancellationToken.ThrowIfCancellationRequested();
            var lobby = await fixture.PostGameLobbyAsync(settings, cancellationToken);
            if (!lobby.TryGetValue(out var lobbyState))
            {
                return new Failure(lobby.Errors);
            }

            var challenge = await fixture.PostChallengeAsync(
                lobbyState.Id,
                settings,
                cancellationToken
            );
            if (!challenge.TryGetValue(out var challengeState))
            {
                return new Failure(challenge.Errors);
            }

            await fixture.PostAcceptChallengeAsync(
                lobbyState.Id,
                challengeState.ChallengeId,
                lobbyState.OwnerToken,
                cancellationToken
            );

            return new Success<GameState>(
                await fixture.GetGameAsync(lobbyState.Id, cancellationToken)
            );
        }

        public async Task<GameLobbyState> GetGameLobbyAsync(
            GameId id,
            CancellationToken cancellationToken
        )
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var response = await fixture.GameLobbies.GetGameLobbyAsync(id, cancellationToken);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return await response.Content.AssertJsonContentAsync<GameLobbyState>(cancellationToken);
        }

        public async Task PostAcceptChallengeAsync(
            GameId gameId,
            ChallengeId challengeId,
            string? ownerToken,
            CancellationToken cancellationToken
        )
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var response = await fixture.GameLobbies.PostAcceptChallengeAsync(
                gameId,
                challengeId,
                ownerToken,
                cancellationToken
            );

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }

        public async Task<Result<PostGameChallengeResponse>> PostChallengeAsync(
            GameId gameId,
            GameLobbySettings challenge,
            CancellationToken cancellationToken
        )
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var response = await fixture.GameLobbies.PostChallengeAsync(
                gameId,
                challenge,
                cancellationToken
            );

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var errors = await response.Content.AssertJsonContentAsync<ImmutableList<Error>>(
                    cancellationToken
                );
                return new Failure(errors);
            }

            if (response.StatusCode == HttpStatusCode.OK)
            {
                var challengeResponse =
                    await response.Content.AssertJsonContentAsync<PostGameChallengeResponse>(
                        cancellationToken
                    );
                return new Success<PostGameChallengeResponse>(challengeResponse);
            }

            throw FailException.ForFailure(
                $"Expected either OK or BadRequest response, but got: {response.StatusCode}"
            );
        }

        public async Task<Result<PostGameLobbyResponse>> PostGameLobbyAsync(
            GameLobbySettings settings,
            CancellationToken cancellationToken
        )
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var response = await fixture.GameLobbies.PostGameLobbyAsync(
                settings,
                cancellationToken
            );

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var errors = await response.Content.AssertJsonContentAsync<ImmutableList<Error>>(
                    cancellationToken
                );
                return new Failure(errors);
            }

            if (response.StatusCode == HttpStatusCode.Created)
            {
                var lobbyResponse =
                    await response.Content.AssertJsonContentAsync<PostGameLobbyResponse>(
                        cancellationToken
                    );
                return new Success<PostGameLobbyResponse>(lobbyResponse);
            }

            throw FailException.ForFailure(
                $"Expected either Created or BadRequest response, but got: {response.StatusCode}"
            );
        }

        public async Task<Result<PostGameCommandResponse>> PostGameCommandAsync(
            PostGameCommandRequest request,
            CancellationToken cancellationToken
        )
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var response = await fixture.Games.PostGameCommandAsync(
                request,
                cancellationToken
            );

            if (response.StatusCode == HttpStatusCode.OK)
            {
                var commandResponse =
                    await response.Content.AssertJsonContentAsync<PostGameCommandResponse>(
                        cancellationToken
                    );
                return new Success<PostGameCommandResponse>(commandResponse);
            }

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var errors = await response.Content.AssertJsonContentAsync<ImmutableList<Error>>(
                    cancellationToken
                );
                return new Failure(errors);
            }

            throw FailException.ForFailure(
                $"Expected either OK or BadRequest response, but got: {response.StatusCode}"
            );
        }

        public async Task<GameState> GetGameAsync(
            GameId gameId,
            CancellationToken cancellationToken
        )
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var response = await fixture.Games.GetGameAsync(gameId, cancellationToken);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            return await response.Content.AssertJsonContentAsync<GameState>(cancellationToken);
        }

        public async Task<GetGamesResponse> GetLiveGamesAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var response = await fixture.Games.GetLiveGamesAsync(cancellationToken);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return await response.Content.AssertJsonContentAsync<GetGamesResponse>(
                cancellationToken
            );
        }
    }
}
