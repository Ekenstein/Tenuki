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
        public async Task<Result<CreatedGame>> CreateGameAsync(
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

            var startedLobby = Assert.IsType<GameLobbyState.Started>(
                await fixture.GetGameLobbyAsync(lobbyState.Id, cancellationToken)
            );
            var game = await fixture.GetGameAsync(lobbyState.Id, cancellationToken);

            var (blackToken, whiteToken) = startedLobby.OwnerColor switch
            {
                PlayerColor.Black => (lobbyState.OwnerToken, challengeState.ChallengerToken),
                PlayerColor.White => (challengeState.ChallengerToken, lobbyState.OwnerToken),
                _ => throw new InvalidOperationException(
                    "Failed to resolve owner color of the started game"
                ),
            };

            return new Success<CreatedGame>(
                new(
                    State: game,
                    OwnerToken: lobbyState.OwnerToken,
                    ChallengerToken: challengeState.ChallengerToken,
                    BlackToken: blackToken,
                    WhiteToken: whiteToken
                )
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
            return await response.Content.AssertJsonContentAsync<GameLobbyState>(
                fixture.JsonOptions,
                cancellationToken
            );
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
                    fixture.JsonOptions,
                    cancellationToken
                );
                return new Failure(errors);
            }

            if (response.StatusCode == HttpStatusCode.OK)
            {
                var challengeResponse =
                    await response.Content.AssertJsonContentAsync<PostGameChallengeResponse>(
                        fixture.JsonOptions,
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
                    fixture.JsonOptions,
                    cancellationToken
                );
                return new Failure(errors);
            }

            if (response.StatusCode == HttpStatusCode.Created)
            {
                var lobbyResponse =
                    await response.Content.AssertJsonContentAsync<PostGameLobbyResponse>(
                        fixture.JsonOptions,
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
                        fixture.JsonOptions,
                        cancellationToken
                    );
                return new Success<PostGameCommandResponse>(commandResponse);
            }

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var errors = await response.Content.AssertJsonContentAsync<ImmutableList<Error>>(
                    fixture.JsonOptions,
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

            return await response.Content.AssertJsonContentAsync<GameState>(
                fixture.JsonOptions,
                cancellationToken
            );
        }

        public async Task<GetGamesResponse> GetLiveGamesAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var response = await fixture.Games.GetLiveGamesAsync(cancellationToken);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return await response.Content.AssertJsonContentAsync<GetGamesResponse>(
                fixture.JsonOptions,
                cancellationToken
            );
        }
    }
}
