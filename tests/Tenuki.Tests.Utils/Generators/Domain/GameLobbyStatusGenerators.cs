using FsCheck.Fluent;
using Tenuki.Commons;

namespace Tenuki.Tests.Utils.Generators.Domain;

public static class GameLobbyStatusGenerators
{
    public static Gen<GameLobbyStatus> Any => Gen.Elements(Enum.GetValues<GameLobbyStatus>());
}
