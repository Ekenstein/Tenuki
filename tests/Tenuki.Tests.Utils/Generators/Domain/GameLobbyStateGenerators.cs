using FsCheck.Fluent;
using Tenuki.Commons;
using Tenuki.Services.Logic.GameLobby;

namespace Tenuki.Tests.Utils.Generators.Domain;

public static class GameLobbyStateGenerators
{
    public static Gen<GameLobbyState.Waiting> Waiting =>
        from id in GameIdGenerators.Any
        from settings in GameLobbySettingsGenerators.Valid
        from revision in Gen.Choose(0, 1000)
        from challenges in Gen.ArrayOf(GameChallengeGenerators.Valid)
        select new GameLobbyState.Waiting(
            id,
            settings,
            [.. challenges.DistinctBy(x => x.Id)],
            revision
        );

    public static Gen<GameLobbyState.Started> Started =>
        from waiting in Waiting.Where(x => !x.Challenges.IsEmpty)
        from challenge in Gen.Elements(waiting.Challenges.ToArray())
        from randomColor in PlayerColorGenerators.Any
        select GameLobbyLogic.AcceptChallenge(waiting, challenge.Id, randomColor).AssertNoFailure();

    public static Gen<GameLobbyState> Any =>
        Gen.OneOf(Waiting.Select(x => (GameLobbyState)x), Started.Select(x => (GameLobbyState)x));
}
