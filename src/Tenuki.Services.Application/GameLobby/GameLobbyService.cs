using Tenuki.Commons;
using Tenuki.Services.Application.Game;
using Tenuki.Services.Logic.Game;
using Tenuki.Services.Logic.GameLobby;

namespace Tenuki.Services.Application.GameLobby;

public sealed class GameLobbyService(
    IGameLobbyStore store,
    IIdGenerator idGenerator,
    Random random,
    TimeProvider timeProvider
)
{
    public async Task<CreateGameLobbyOutcome> CreateGameLobbyAsync(
        GameLobbySettings settings,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var gameId = GameId.NewId(idGenerator);
        var result = GameLobbyLogic.CreateLobby(gameId, settings);
        if (!result.TryGetValue(out var lobby))
        {
            return new CreateGameLobbyOutcome.Failure(result.Errors);
        }

        var ownerToken = SecretToken.Generate();
        var entry = new GameLobbyEntry(lobby, new(ownerToken.ComputeHash(), []));

        return !await store.CreateAsync(entry, cancellationToken)
            ? new CreateGameLobbyOutcome.Conflict()
            : new CreateGameLobbyOutcome.Created(gameId, ownerToken);
    }

    public async Task<RemoveGameLobbyOutcome> RemoveGameLobbyAsync(
        GameId gameId,
        SecretToken ownerToken,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var lobby = await store.GetAsync(gameId, cancellationToken);
        if (lobby == null)
        {
            return new RemoveGameLobbyOutcome.NotFound(gameId);
        }

        if (!lobby.Ownership.IsOwner(ownerToken))
        {
            return new RemoveGameLobbyOutcome.Forbidden();
        }

        if (lobby.State is not GameLobbyState.Waiting)
        {
            return new RemoveGameLobbyOutcome.Failure([
                GameLobbyServiceErrors.CanNotRemoveStartedGame,
            ]);
        }

        return !await store.RemoveAsync(gameId, lobby.State.Revision, cancellationToken)
            ? new RemoveGameLobbyOutcome.RevisionMismatch()
            : new RemoveGameLobbyOutcome.Success();
    }

    public async Task<GameLobbyState?> GetGameLobbyAsync(
        GameId gameId,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var entry = await store.GetAsync(gameId, cancellationToken);
        return entry?.State;
    }

    public async Task<AddChallengeOutcome> AddChallengeAsync(
        GameId gameId,
        GameLobbySettings proposedSettings,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var lobby = await store.GetAsync(gameId, cancellationToken);
        if (lobby == null)
        {
            return new AddChallengeOutcome.NotFound(gameId);
        }

        var challengeId = ChallengeId.NewId(idGenerator);
        var challenge = new GameChallenge(challengeId, proposedSettings);

        var result = GameLobbyLogic.AddChallenge(lobby.State, challenge);
        if (!result.TryGetValue(out var challengeAdded))
        {
            return new AddChallengeOutcome.Failure(result.Errors);
        }

        var ownerToken = SecretToken.Generate();

        var updatedLobby = lobby with
        {
            State = challengeAdded,
            Ownership = lobby.Ownership.AddChallenger(challengeId, ownerToken),
        };

        return !await store.UpdateAsync(updatedLobby, lobby.State.Revision, cancellationToken)
            ? new AddChallengeOutcome.Conflict()
            : new AddChallengeOutcome.Added(challenge.Id, ownerToken);
    }

    public async Task<RemoveChallengeOutcome> RemoveChallengeAsync(
        GameId gameId,
        ChallengeId challengeId,
        SecretToken ownerToken,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var lobby = await store.GetAsync(gameId, cancellationToken);
        if (lobby == null)
        {
            return new RemoveChallengeOutcome.NotFound(gameId);
        }

        if (
            !lobby.Ownership.IsOwner(ownerToken)
            && !lobby.Ownership.IsChallengeOwner(challengeId, ownerToken)
        )
        {
            return new RemoveChallengeOutcome.Forbidden();
        }

        var result = GameLobbyLogic.RemoveChallenge(lobby.State, challengeId);
        if (!result.TryGetValue(out var challengeRejected))
        {
            return new RemoveChallengeOutcome.Failure(result.Errors);
        }

        var updatedLobby = lobby with
        {
            State = challengeRejected,
            Ownership = lobby.Ownership.RemoveChallenger(challengeId),
        };

        return !await store.UpdateAsync(updatedLobby, lobby.State.Revision, cancellationToken)
            ? new RemoveChallengeOutcome.Conflict()
            : new RemoveChallengeOutcome.Applied();
    }

    public async Task<AcceptChallengeOutcome> AcceptChallengeAsync(
        GameId gameId,
        ChallengeId challengeId,
        SecretToken ownerToken,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var lobby = await store.GetAsync(gameId, cancellationToken);
        if (lobby == null)
        {
            return new AcceptChallengeOutcome.NotFound(gameId);
        }

        if (!lobby.Ownership.IsOwner(ownerToken))
        {
            return new AcceptChallengeOutcome.Forbidden();
        }

        var randomColor = random.Next(2) == 0 ? PlayerColor.Black : PlayerColor.White;

        var accepted = GameLobbyLogic.AcceptChallenge(lobby.State, challengeId, randomColor);
        if (!accepted.TryGetValue(out var started))
        {
            return new AcceptChallengeOutcome.Failure(accepted.Errors);
        }

        if (!lobby.Ownership.Challengers.TryGetValue(challengeId, out var challengerTokenHash))
        {
            throw new InvalidOperationException($"Missing ownership for challenge '{challengeId}'");
        }

        var updatedLobby = lobby with
        {
            State = started,
            Ownership = lobby.Ownership.ClearChallengers(),
        };
        var gameOwnership = CreateGameOwnership(
            started.OwnerColor,
            lobby.Ownership.Owner,
            challengerTokenHash
        );

        return await StartGameAsync(
            updatedLobby,
            gameOwnership,
            lobby.State.Revision,
            cancellationToken
        );
    }

    private static GameOwnership CreateGameOwnership(
        PlayerColor ownerColor,
        SecretTokenHash ownerTokenHash,
        SecretTokenHash challengerTokenHash
    ) =>
        ownerColor switch
        {
            PlayerColor.Black => new(ownerTokenHash, challengerTokenHash),
            PlayerColor.White => new(challengerTokenHash, ownerTokenHash),
            _ => throw new ArgumentOutOfRangeException(
                nameof(ownerColor),
                $"Could not recognize the owner color '{ownerColor}'"
            ),
        };

    private async Task<AcceptChallengeOutcome> StartGameAsync(
        GameLobbyEntry gameLobby,
        GameOwnership gameOwnership,
        long previousRevision,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var result = GameLogic.CreateGame(
            gameLobby.State.GameId,
            gameLobby.State.Settings.GameSettings,
            timeProvider.GetUtcNow()
        );
        if (!result.TryGetValue(out var gameState))
        {
            return new AcceptChallengeOutcome.Failure(result.Errors);
        }

        var game = new GameEntry(gameState, gameOwnership);

        return !await store.StartAsync(gameLobby, game, previousRevision, cancellationToken)
            ? new AcceptChallengeOutcome.Conflict()
            : new AcceptChallengeOutcome.Created(gameLobby.State.ToDescription());
    }
}
