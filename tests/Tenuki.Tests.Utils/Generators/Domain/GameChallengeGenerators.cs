using FsCheck.Fluent;
using Tenuki.Commons;

namespace Tenuki.Tests.Utils.Generators.Domain;

public static class GameChallengeGenerators
{
    public static Gen<GameChallenge> Valid =>
        from id in ChallengeIdGenerators.Any
        from settings in GameLobbySettingsGenerators.Valid
        select new GameChallenge(id, settings);
}
