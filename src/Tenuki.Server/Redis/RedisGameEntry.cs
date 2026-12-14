using System.Text.Json;
using StackExchange.Redis;
using Tenuki.Commons;
using Tenuki.Services.Application.Game;

namespace Tenuki.Server.Redis;

internal static class RedisGameEntry
{
    public static readonly RedisValue GameIdEntryName = "gameId";
    public static readonly RedisValue RevisionEntryName = "revision";
    public static readonly RedisValue OwnershipEntryName = "ownership";
    public static readonly RedisValue MetadataEntryName = "metadata";

    public static HashEntry[] ToHashEntries(
        this GameEntry gameEntry,
        JsonSerializerOptions jsonOptions
    ) =>
        [
            new(GameIdEntryName, gameEntry.State.Id.ToString()),
            new(RevisionEntryName, gameEntry.State.Revision),
            new(OwnershipEntryName, JsonSerializer.Serialize(gameEntry.Ownership, jsonOptions)),
            new(MetadataEntryName, JsonSerializer.Serialize(gameEntry.State, jsonOptions)),
        ];

    public static GameEntry FromEntries(HashEntry[] entries, JsonSerializerOptions jsonOptions)
    {
        var valuesByName = entries.ToDictionary(x => x.Name, x => x.Value);
        var metadata = valuesByName[MetadataEntryName].ToString();
        var ownership = valuesByName[OwnershipEntryName].ToString();

        return new(
            JsonSerializer.Deserialize<GameState>(metadata, jsonOptions)
                ?? throw new InvalidOperationException(
                    "Failed to deserialize game state from Redis."
                ),
            JsonSerializer.Deserialize<GameOwnership>(ownership, jsonOptions)
                ?? throw new InvalidOperationException(
                    "Failed to deserialize ownership from Redis."
                )
        );
    }
}
