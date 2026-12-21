using FsCheck.Xunit;
using Tenuki.Commons;
using Tenuki.Services.Logic.GameLobby;
using Tenuki.Services.Tests.Generators;
using Tenuki.Tests.Utils;
using Tenuki.Tests.Utils.Generators.Domain;
using Xunit;

namespace Tenuki.Services.Tests.Logic.GameLobby;

[Properties(Arbitrary = [typeof(Arbitraries)])]
public sealed class GameLobbyLogicTests
{
    [Property(Arbitrary = [typeof(GameSettingsGenerators), typeof(ColorPreferenceGenerators)])]
    public bool CreateLobby_Rejects_Invalid_GameSettings(
        InvalidGameSettings settings,
        ColorPreference colorPreference
    )
    {
        var lobbySettings = new GameLobbySettings(settings.GameSettings, colorPreference);
        var result = GameLobbyLogic.CreateLobby(GameId.NewId(), lobbySettings);
        return !result.IsSuccess && result.Errors.Contains(settings.ExpectedError);
    }

    [Property]
    public bool Add_Challenge_Adds_The_New_Challenge_To_The_Lobby(
        GameLobbyStateWithUniqueChallenge lobbyAndChallenge
    )
    {
        var (lobby, challenge) = lobbyAndChallenge;
        var result = GameLobbyLogic.AddChallenge(lobby, challenge);
        return result.TryGetValue(out var updatedLobby)
            && updatedLobby.Challenges.SequenceEqual(lobby.Challenges.Add(challenge))
            && updatedLobby.GameId == lobby.GameId
            && updatedLobby.Settings == lobby.Settings;
    }

    [Property]
    public bool Add_Challenge_Rejects_Duplicate_Id(
        GameLobbyStateWithDuplicateChallenge lobbyAndChallenge
    )
    {
        var (lobby, challenge) = lobbyAndChallenge;
        var result = GameLobbyLogic.AddChallenge(lobby, challenge);
        return !result.IsSuccess
            && result.Errors.Contains(GameLobbyLogicErrors.ChallengeAlreadyExist);
    }

    [Property(Arbitrary = [typeof(GameSettingsGenerators), typeof(ColorPreferenceGenerators)])]
    public bool Add_Challenge_Rejects_Invalid_GameSettings(
        GameSettings validSettings,
        ColorPreference colorPreference,
        InvalidGameSettings invalidSettings
    )
    {
        var lobbySettings = new GameLobbySettings(validSettings, colorPreference);
        var lobby = GameLobbyLogic.CreateLobby(GameId.NewId(), lobbySettings).AssertNoFailure();
        var challenge = new GameChallenge(
            ChallengeId.NewId(),
            lobbySettings with
            {
                GameSettings = invalidSettings.GameSettings,
            }
        );
        var result = GameLobbyLogic.AddChallenge(lobby, challenge);
        return !result.IsSuccess && result.Errors.Contains(invalidSettings.ExpectedError);
    }

    [Property]
    public bool Add_Challenge_Rejects_Existing_Challenge(
        GameLobbyStateWithExistingChallenge lobbyAndChallenge
    )
    {
        var (lobby, challenge) = lobbyAndChallenge;
        var result = GameLobbyLogic.AddChallenge(lobby, challenge);

        return !result.IsSuccess
            && result.Errors.Contains(GameLobbyLogicErrors.ChallengeAlreadyExist);
    }

    [Property]
    public bool Reject_Challenge_Only_Removes_The_Corresponding_Challenge(
        GameLobbyStateWithExistingChallenge lobbyAndChallenge
    )
    {
        var (lobby, challenge) = lobbyAndChallenge;
        var result = GameLobbyLogic.RemoveChallenge(lobby, challenge.Id);
        return result.TryGetValue(out var updatedLobby)
            && updatedLobby.Challenges.SequenceEqual(
                lobby.Challenges.Where(x => x.Id != challenge.Id)
            )
            && updatedLobby.GameId == lobby.GameId
            && updatedLobby.Settings == lobby.Settings;
    }

    [Property]
    public bool Reject_Challenge_Fails_If_Challenge_Does_Not_Exist(
        GameLobbyStateWithUniqueChallenge lobbyAndChallenge
    )
    {
        var (lobby, challenge) = lobbyAndChallenge;
        var result = GameLobbyLogic.RemoveChallenge(lobby, challenge.Id);
        return !result.IsSuccess && result.Errors.Contains(GameLobbyLogicErrors.ChallengeNotFound);
    }

    [Property]
    public bool Accept_Challenge_Fails_If_Challenge_Does_Not_Exist(
        GameLobbyStateWithUniqueChallenge lobbyAndChallenge
    )
    {
        var (lobby, challenge) = lobbyAndChallenge;
        var result = GameLobbyLogic.AcceptChallenge(lobby, challenge.Id, PlayerColor.Black);
        return !result.IsSuccess && result.Errors.Contains(GameLobbyLogicErrors.ChallengeNotFound);
    }

    [Property]
    public bool Accept_Challenge_Starts_Game_With_Proposed_Settings(
        GameLobbyStateWithExistingChallenge lobbyAndChallenge
    )
    {
        var (lobby, challenge) = lobbyAndChallenge;
        var result = GameLobbyLogic.AcceptChallenge(lobby, challenge.Id, PlayerColor.Black);
        return result.TryGetValue(out var updatedLobby)
            && updatedLobby.AcceptedChallengeId == challenge.Id
            && updatedLobby.GameId == lobby.GameId
            && updatedLobby.Settings == challenge.ProposedSettings;
    }

    [Property]
    public bool Add_Challenge_Fails_When_Game_Is_Started(
        GameLobbyState.Started lobby,
        GameChallenge challenge
    )
    {
        var result = GameLobbyLogic.AddChallenge(lobby, challenge);
        return !result.IsSuccess && result.Errors.Contains(GameLobbyLogicErrors.GameAlreadyStarted);
    }

    [Property]
    public bool Reject_Challenge_Fails_When_Game_Is_Started(
        GameLobbyState.Started lobby,
        GameChallenge challenge
    )
    {
        var result = GameLobbyLogic.RemoveChallenge(lobby, challenge.Id);
        return !result.IsSuccess && result.Errors.Contains(GameLobbyLogicErrors.GameAlreadyStarted);
    }

    [Property]
    public bool Accept_Challenge_Fails_When_Game_Is_Started(
        GameLobbyState.Started lobby,
        GameChallenge challenge
    )
    {
        var result = GameLobbyLogic.AcceptChallenge(lobby, challenge.Id, PlayerColor.Black);
        return !result.IsSuccess && result.Errors.Contains(GameLobbyLogicErrors.GameAlreadyStarted);
    }

    [Property(Arbitrary = [typeof(PlayerColorGenerators)])]
    public void Accept_Challenge_Resolves_Owner_Color_According_To_Color_Preference(
        GameLobbyStateWithExistingChallenge lobbyAndChallenge,
        PlayerColor randomColor
    )
    {
        var (state, challenge) = lobbyAndChallenge;

        var expectedColor = challenge.ProposedSettings.ColorPreference switch
        {
            ColorPreference.OwnerTakesBlack => PlayerColor.Black,
            ColorPreference.OwnerTakesWhite => PlayerColor.White,
            ColorPreference.Random => randomColor,
        };

        var started = GameLobbyLogic
            .AcceptChallenge(state, challenge.Id, randomColor)
            .AssertNoFailure();

        Assert.Equal(expectedColor, started.OwnerColor);
    }
}
