using System.Collections.Immutable;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using Tenuki.Commons;
using Tenuki.Protocol;
using Tenuki.Server.Messaging;
using Tenuki.Services.Application.Game;

namespace Tenuki.Server.Redis;

internal sealed class RedisGameStore(
    IConnectionMultiplexer connection,
    RedisStreamSettings streamSettings,
    IOptions<JsonOptions> jsonOptions
) : IGameStore
{
    public async Task<GameEntry?> GetAsync(GameId gameId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = connection.GetDatabase();
        var hashEntries = await db.HashGetAllAsync(RedisConstants.GameKey(gameId))
            .WaitAsync(cancellationToken);
        if (hashEntries.Length <= 0)
        {
            return null;
        }

        return RedisGameEntry.FromEntries(hashEntries, jsonOptions.Value.SerializerOptions);
    }

    public async Task<bool> UpdateAsync(
        GameEntry game,
        long expectedRevision,
        ImmutableList<GameCommand> committedCommands,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var gameKey = RedisConstants.GameKey(game.State.Id);

        var db = connection.GetDatabase();
        var transaction = db.CreateTransaction();

        transaction.AddCondition(
            Condition.HashEqual(gameKey, RedisGameEntry.RevisionEntryName, expectedRevision)
        );

        var updatedGame = transaction.HashSetAsync(
            gameKey,
            game.ToHashEntries(jsonOptions.Value.SerializerOptions)
        );
        var notifyGameChanged = transaction.QueueAsync(
            new IncomingMessage.GameChanged(
                new(game.State.Id, game.State.Settings, game.State.Revision),
                committedCommands
            ),
            streamSettings,
            jsonOptions.Value.SerializerOptions,
            cancellationToken
        );

        if (!await transaction.ExecuteAsync().WaitAsync(cancellationToken))
        {
            return false;
        }

        await Task.WhenAll(updatedGame, notifyGameChanged).WaitAsync(cancellationToken);
        return true;
    }
}
