using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using Tenuki.Commons;
using Tenuki.Server.Extensions;
using Tenuki.Server.Messaging;
using Tenuki.Services.Application.GameLobby;

namespace Tenuki.Server.Redis;

internal sealed class RedisGameLobbyStore(
    IConnectionMultiplexer redis,
    RedisStreamSettings streamSettings,
    IOptions<JsonOptions> jsonOptions
) : IGameLobbyStore
{
    public async Task<bool> CreateAsync(
        GameLobbyEntry<GameLobbyState.Waiting> lobby,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = redis.GetDatabase();
        var transaction = db.CreateTransaction();

        var key = RedisConstants.GameLobbyKey(lobby.State.GameId);
        var gameKeyDoesNotExist = Condition.KeyNotExists(key);

        transaction.AddCondition(gameKeyDoesNotExist);
        var addGameLobby = transaction.HashSetAsync(
            key,
            lobby.ToHashEntries(jsonOptions.Value.SerializerOptions)
        );

        var notifyGameLobbyAdded = transaction.QueueAsync(
            new IncomingMessage.GameLobbyAdded(
                new(
                    lobby.State.GameId,
                    lobby.State.Revision,
                    lobby.State.Settings,
                    GameLobbyStatus.Waiting
                )
            ),
            streamSettings,
            jsonOptions.Value.SerializerOptions,
            cancellationToken
        );

        if (!await transaction.ExecuteAsync().WaitAsync(cancellationToken))
        {
            return false;
        }

        await Task.WhenAll(addGameLobby, notifyGameLobbyAdded).WaitAsync(cancellationToken);

        return true;
    }

    public async Task<GameLobbyEntry<GameLobbyState>?> GetAsync(
        GameId gameId,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = redis.GetDatabase();
        var hashEntries = await db.HashGetAllAsync(RedisConstants.GameLobbyKey(gameId))
            .WaitAsync(cancellationToken);
        if (hashEntries.Length <= 0)
        {
            return null;
        }

        return RedisGameLobbyEntry.FromEntries(hashEntries, jsonOptions.Value.SerializerOptions);
    }

    public async Task<bool> UpdateAsync(
        GameLobbyEntry<GameLobbyState.Waiting> lobby,
        long expectedRevision,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = redis.GetDatabase();
        var transaction = db.CreateTransaction();

        var updatedGameLobby = UpdateGameLobbyAsync(
            transaction,
            lobby,
            expectedRevision,
            cancellationToken
        );

        if (!await transaction.ExecuteAsync().WaitAsync(cancellationToken))
        {
            return false;
        }

        await updatedGameLobby.WaitAsync(cancellationToken);
        return true;
    }

    private Task UpdateGameLobbyAsync<TState>(
        ITransaction transaction,
        GameLobbyEntry<TState> lobby,
        long expectedRevision,
        CancellationToken cancellationToken
    )
        where TState : GameLobbyState
    {
        cancellationToken.ThrowIfCancellationRequested();
        var key = RedisConstants.GameLobbyKey(lobby.State.GameId);
        var keyExist = Condition.KeyExists(key);
        transaction.AddCondition(keyExist);
        HasExpectedRevision(transaction, key, expectedRevision);

        return Task.WhenAll(
            transaction.QueueAsync(
                new IncomingMessage.GameLobbyChanged(lobby.State),
                streamSettings,
                jsonOptions.Value.SerializerOptions,
                cancellationToken
            ),
            transaction.QueueAsync(
                new IncomingMessage.GameLobbyDescriptionChanged(lobby.State.ToDescription()),
                streamSettings,
                jsonOptions.Value.SerializerOptions,
                cancellationToken
            ),
            transaction.HashSetAsync(key, lobby.ToHashEntries(jsonOptions.Value.SerializerOptions))
        );
    }

    public async Task<bool> StartAsync(
        StartedGame startedGame,
        long expectedRevision,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var db = redis.GetDatabase();
        var transaction = db.CreateTransaction();

        var gameKey = RedisConstants.GameKey(startedGame.Lobby.State.GameId);

        var gameKeyDoesNotExistCondition = Condition.KeyNotExists(gameKey);

        transaction.AddCondition(gameKeyDoesNotExistCondition);

        var updateGameLobby = UpdateGameLobbyAsync(
            transaction,
            startedGame.Lobby,
            expectedRevision,
            cancellationToken
        );
        var addGame = transaction.HashSetAsync(
            gameKey,
            startedGame.Game.ToHashEntries(jsonOptions.Value.SerializerOptions)
        );

        if (await transaction.ExecuteAsync().WaitAsync(cancellationToken))
        {
            await Task.WhenAll(addGame, updateGameLobby).WaitAsync(cancellationToken);
            return true;
        }

        return false;
    }

    public async Task<bool> RemoveAsync(
        GameId gameId,
        long expectedRevision,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = redis.GetDatabase();
        var transaction = db.CreateTransaction();
        var gameKey = RedisConstants.GameLobbyKey(gameId);

        HasExpectedRevision(transaction, gameKey, expectedRevision);

        var removeGameLobby = transaction.KeyDeleteAsync(gameKey).WaitAsync(cancellationToken);

        if (await transaction.ExecuteAsync().WaitAsync(cancellationToken))
        {
            await removeGameLobby.WaitAsync(cancellationToken);
            return true;
        }

        return false;
    }

    private static void HasExpectedRevision(
        ITransaction transaction,
        RedisKey gameKey,
        long expectedRevision
    )
    {
        var revisionEqualsExpectedRevision = Condition.HashEqual(
            gameKey,
            RedisGameLobbyEntry.RevisionEntryName,
            expectedRevision
        );

        transaction.AddCondition(revisionEqualsExpectedRevision);
    }
}
