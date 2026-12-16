using Tenuki.Commons;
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
        var entry = GameLobbyEntry.Create(lobby, new(ownerToken.ComputeHash(), []));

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

        var updatedLobby = lobby.Select(_ => challengeAdded) with
        {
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

        var updatedLobby = lobby.Select(_ => challengeRejected) with
        {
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

        var updatedLobby = lobby.Select(_ => started);

        return await StartGameAsync(updatedLobby, lobby.State.Revision, cancellationToken);
    }

    private async Task<AcceptChallengeOutcome> StartGameAsync(
        GameLobbyEntry<GameLobbyState.Started> gameLobby,
        long previousRevision,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var result = StartedGame.Create(gameLobby, timeProvider.GetUtcNow());

        if (!result.TryGetValue(out var startedGame))
        {
            return new AcceptChallengeOutcome.Failure(result.Errors);
        }

        return !await store.StartAsync(startedGame, previousRevision, cancellationToken)
            ? new AcceptChallengeOutcome.Conflict()
            : new AcceptChallengeOutcome.Created(gameLobby.State.ToDescription());
    }
}
