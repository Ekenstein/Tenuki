using FsCheck.Experimental;
using FsCheck.Xunit;
using Tenuki.Commons;
using Tenuki.Protocol;
using Tenuki.Services.Logic.Game;
using Tenuki.Services.Tests.Generators;
using Tenuki.Tests.Utils.Generators.Domain;
using Xunit;

namespace Tenuki.Services.Tests.Logic.Game;

[Properties(Arbitrary = [typeof(Arbitraries)])]
public sealed class GameLogicTests
{
    [Property]
    public void Successful_Stone_Move_Alternates_Player(LegalStoneScenario scenario)
    {
        var outcome = GameLogic.ApplyGameCommand(scenario.State, scenario.Command, scenario.Now);

        var applied = Assert.IsType<GameCommandOutcome.Applied>(outcome);

        Assert.Equal(scenario.State.NextPlayer.Opponent, applied.State.NextPlayer);
    }

    [Property]
    public void Successful_Stone_Move_Places_Stone(LegalStoneScenario scenario)
    {
        var outcome = GameLogic.ApplyGameCommand(scenario.State, scenario.Command, scenario.Now);

        var applied = Assert.IsType<GameCommandOutcome.Applied>(outcome);

        Assert.Contains(applied.State.CurrentBoard.Position, stone =>
            stone.Point == scenario.Command.Point && stone.Color == scenario.Command.Color
        );
    }

    [Property]
    public void Successful_Stone_Move_Preserves_Game_Identity(LegalStoneScenario scenario)
    {
        var outcome = GameLogic.ApplyGameCommand(scenario.State, scenario.Command, scenario.Now);

        var applied = Assert.IsType<GameCommandOutcome.Applied>(outcome);

        Assert.Equal(scenario.State.Id, applied.State.Id);
        Assert.Equal(scenario.State.Settings, applied.State.Settings);
    }

    [Property]
    public void Placing_A_Stone_On_Opponents_Turn_Is_Rejected(LegalStoneScenario scenario)
    {
        var outcome = GameLogic.ApplyGameCommand(scenario.State, scenario.Command, scenario.Now);
        var applied = Assert.IsType<GameCommandOutcome.Applied>(outcome);

        var rejected = Assert.IsType<GameCommandOutcome.Rejected>(
            GameLogic.ApplyGameCommand(applied.State, scenario.Command, scenario.Now)
        );
        Assert.Contains(GameLogicErrors.NotPlayerTurn, rejected.Errors);
    }

    [Property]
    public void Successful_Stone_Move_Increments_Revision(LegalStoneScenario scenario)
    {
        var outcome = GameLogic.ApplyGameCommand(scenario.State, scenario.Command, scenario.Now);
        var applied = Assert.IsType<GameCommandOutcome.Applied>(outcome);
        Assert.Equal(scenario.State.Revision + 1, applied.State.Revision);
    }

    [Property]
    public void Placing_Stone_On_Occupied_Point_Is_Rejected(LegalStoneScenario scenario)
    {
        var outcome = GameLogic.ApplyGameCommand(scenario.State, scenario.Command, scenario.Now);

        var applied = Assert.IsType<GameCommandOutcome.Applied>(outcome);

        var nextCommand = scenario.Command with { Color = applied.State.NextPlayer };

        var secondOutcome = GameLogic.ApplyGameCommand(applied.State, nextCommand, scenario.Now);

        var rejected = Assert.IsType<GameCommandOutcome.Rejected>(secondOutcome);
        Assert.Contains(GameLogicErrors.PointOccupied, rejected.Errors);
    }

    [Property]
    public void Successful_Stone_Move_Adds_At_Most_One_Stone(LegalStoneScenario scenario)
    {
        var outcome = GameLogic.ApplyGameCommand(scenario.State, scenario.Command, scenario.Now);

        var applied = Assert.IsType<GameCommandOutcome.Applied>(outcome);

        var before = scenario.State.CurrentBoard.Position.Count;
        var after = applied.State.CurrentBoard.Position.Count;

        Assert.True(
            after <= before + 1,
            $"Expected at most {before + 1} stones, but found {after}."
        );
    }

    [Property]
    public void Existing_Stones_Never_Change_Color(LegalStoneScenario scenario)
    {
        var outcome = GameLogic.ApplyGameCommand(scenario.State, scenario.Command, scenario.Now);

        var applied = Assert.IsType<GameCommandOutcome.Applied>(outcome);

        var before = scenario.State.CurrentBoard.Position;
        var after = applied.State.CurrentBoard.Position;

        foreach (var stone in before)
        {
            var oppositeStone = stone with { Color = stone.Color.Opponent };

            Assert.DoesNotContain(oppositeStone, after);
        }
    }

    [Property]
    public void Captures_Never_Decrease(LegalStoneScenario scenario)
    {
        var outcome = GameLogic.ApplyGameCommand(scenario.State, scenario.Command, scenario.Now);

        var applied = Assert.IsType<GameCommandOutcome.Applied>(outcome);

        var before = scenario.State.CurrentBoard;
        var after = applied.State.CurrentBoard;

        Assert.True(after.BlackCaptures >= before.BlackCaptures);
        Assert.True(after.WhiteCaptures >= before.WhiteCaptures);
    }

    [Property]
    public void Successful_Stone_Move_Never_Increases_Opponent_Captures(LegalStoneScenario scenario)
    {
        var outcome = GameLogic.ApplyGameCommand(scenario.State, scenario.Command, scenario.Now);

        var applied = Assert.IsType<GameCommandOutcome.Applied>(outcome);

        var before = scenario.State.CurrentBoard;
        var after = applied.State.CurrentBoard;

        switch (scenario.Command.Color)
        {
            case PlayerColor.Black:
                Assert.Equal(before.WhiteCaptures, after.WhiteCaptures);
                break;

            case PlayerColor.White:
                Assert.Equal(before.BlackCaptures, after.BlackCaptures);
                break;
        }
    }

    [Property]
    public void Stone_Outside_Board_Is_Rejected(OutOfBoundsPoint point)
    {
        var now = DateTimeOffset.UnixEpoch;

        var result = GameLogic.CreateGame(GameId.NewId(), GameSettings.Default, now);

        Assert.True(result.TryGetValue(out var state));

        var command = new GameCommand.Stone(CommandId.NewId(), state.NextPlayer, point.Value);

        var outcome = GameLogic.ApplyGameCommand(state, command, now);

        var rejected = Assert.IsType<GameCommandOutcome.Rejected>(outcome);

        Assert.Contains(GameLogicErrors.StoneOutOfBounds, rejected.Errors);
    }

    [Property]
    public void Successful_Stone_Move_Is_Always_Within_Board(LegalStoneScenario scenario)
    {
        var outcome = GameLogic.ApplyGameCommand(scenario.State, scenario.Command, scenario.Now);

        var applied = Assert.IsType<GameCommandOutcome.Applied>(outcome);

        var size = scenario.State.Settings.BoardSize;

        Assert.All(applied.State.CurrentBoard.Position, stone =>
        {
            Assert.InRange(stone.Point.X, 0, size - 1);
            Assert.InRange(stone.Point.Y, 0, size - 1);
        });
    }

    [Property]
    public void Removed_Stones_Are_Accounted_For(LegalStoneScenario scenario)
    {
        var outcome = GameLogic.ApplyGameCommand(scenario.State, scenario.Command, scenario.Now);

        var applied = Assert.IsType<GameCommandOutcome.Applied>(outcome);

        var before = scenario.State.CurrentBoard;
        var after = applied.State.CurrentBoard;

        var removed = before.Position.Except(after.Position);

        var removedBlack = removed.Count(s => s.Color == PlayerColor.Black);
        var removedWhite = removed.Count(s => s.Color == PlayerColor.White);

        Assert.Equal(removedBlack, after.WhiteCaptures - before.WhiteCaptures);

        Assert.Equal(removedWhite, after.BlackCaptures - before.BlackCaptures);
    }

    [Property]
    public void Successful_Stone_Move_Preserves_Placed_Stone(LegalStoneScenario scenario)
    {
        var outcome = GameLogic.ApplyGameCommand(scenario.State, scenario.Command, scenario.Now);

        var applied = Assert.IsType<GameCommandOutcome.Applied>(outcome);

        Assert.Contains(
            new Stone(scenario.Command.Color, scenario.Command.Point),
            applied.State.CurrentBoard.Position
        );
    }

    [Property]
    public void Successful_Stone_Move_Stores_Previous_Position_Hash(LegalStoneScenario scenario)
    {
        var outcome = GameLogic.ApplyGameCommand(scenario.State, scenario.Command, scenario.Now);

        var applied = Assert.IsType<GameCommandOutcome.Applied>(outcome);

        Assert.Equal(scenario.State.CurrentBoard.Hash, applied.State.PreviousPositionHash);
    }

    [Property]
    public void Successful_Stone_Move_Never_Recreates_Immediately_Previous_Position(
        LegalStoneScenario scenario
    )
    {
        var outcome = GameLogic.ApplyGameCommand(scenario.State, scenario.Command, scenario.Now);

        var applied = Assert.IsType<GameCommandOutcome.Applied>(outcome);

        if (scenario.State.GetPreviousPosition() is { } previousPosition)
        {
            var currentPosition = applied.State.CurrentBoard.Position;
            Assert.False(previousPosition.Position.SetEquals(currentPosition));
        }
    }

    [Property]
    public void Immediate_Ko_Recapture_Is_Rejected(KoScenario scenario)
    {
        var command = new GameCommand.Stone(
            CommandId.NewId(),
            scenario.Stone.Color,
            scenario.Stone.Point
        );

        var outcome = GameLogic.ApplyGameCommand(scenario.State, command, scenario.Now);

        var rejected = Assert.IsType<GameCommandOutcome.Rejected>(outcome);

        Assert.Contains(GameLogicErrors.PositionIsRepeating, rejected.Errors);
    }

    [Property]
    public void Resigning_Always_Makes_Opponent_The_Winner(LegalStoneScenario scenario)
    {
        var state = scenario.State;
        var resigningPlayer = state.NextPlayer;

        var outcome = GameLogic.ApplyGameCommand(
            state,
            new GameCommand.Resign(CommandId.NewId(), resigningPlayer),
            scenario.Now
        );

        var applied = Assert.IsType<GameCommandOutcome.Applied>(outcome);

        var result = Assert.IsType<GameResult.Resign>(applied.State.Result);

        Assert.Equal(resigningPlayer.Opponent, result.Winner);
    }

    [Property]
    public void Resigning_Never_Changes_Board(LegalStoneScenario scenario)
    {
        var state = scenario.State;

        var outcome = GameLogic.ApplyGameCommand(
            state,
            new GameCommand.Resign(CommandId.NewId(), state.NextPlayer),
            scenario.Now
        );

        var applied = Assert.IsType<GameCommandOutcome.Applied>(outcome);

        Assert.Equal(state.CurrentBoard, applied.State.CurrentBoard);
    }

    [Property]
    public void Resigning_Prevents_Further_Stone_Moves(LegalStoneScenario scenario)
    {
        var state = scenario.State;

        var resign = GameLogic.ApplyGameCommand(
            state,
            new GameCommand.Resign(CommandId.NewId(), state.NextPlayer),
            scenario.Now
        );

        var resignedState = Assert.IsType<GameCommandOutcome.Applied>(resign).State;

        var outcome = GameLogic.ApplyGameCommand(resignedState, scenario.Command, scenario.Now);

        var rejected = Assert.IsType<GameCommandOutcome.Rejected>(outcome);

        Assert.Contains(GameLogicErrors.GameAlreadyFinished, rejected.Errors);
        Assert.Equal(resignedState, rejected.State);
    }

    [Property]
    public void Resigning_Prevents_Further_Passes(LegalStoneScenario scenario)
    {
        var state = scenario.State;

        var resign = GameLogic.ApplyGameCommand(
            state,
            new GameCommand.Resign(CommandId.NewId(), state.NextPlayer),
            scenario.Now
        );

        var resignedState = Assert.IsType<GameCommandOutcome.Applied>(resign).State;

        var outcome = GameLogic.ApplyGameCommand(
            resignedState,
            new GameCommand.Pass(CommandId.NewId(), scenario.Command.Color),
            scenario.Now
        );

        var rejected = Assert.IsType<GameCommandOutcome.Rejected>(outcome);

        Assert.Contains(GameLogicErrors.GameAlreadyFinished, rejected.Errors);
        Assert.Equal(resignedState, rejected.State);
    }

    [Property]
    public void Resigning_Increments_Revision_Exactly_Once(LegalStoneScenario scenario)
    {
        var state = scenario.State;

        var outcome = GameLogic.ApplyGameCommand(
            state,
            new GameCommand.Resign(CommandId.NewId(), state.NextPlayer),
            scenario.Now
        );

        var applied = Assert.IsType<GameCommandOutcome.Applied>(outcome);

        Assert.Equal(state.Revision + 1, applied.State.Revision);
    }

    [Property]
    public void Resigning_Preserves_Game_Identity_And_Settings(LegalStoneScenario scenario)
    {
        var state = scenario.State;

        var outcome = GameLogic.ApplyGameCommand(
            state,
            new GameCommand.Resign(CommandId.NewId(), state.NextPlayer),
            scenario.Now
        );

        var applied = Assert.IsType<GameCommandOutcome.Applied>(outcome);

        Assert.Equal(state.Id, applied.State.Id);
        Assert.Equal(state.Settings, applied.State.Settings);
    }

    [Property]
    public void Player_Can_Resign_When_Its_Not_Their_Turn(LegalStoneScenario scenario)
    {
        var state = scenario.State;
        var resigningPlayer = state.NextPlayer.Opponent;

        var outcome = GameLogic.ApplyGameCommand(
            state,
            new GameCommand.Resign(CommandId.NewId(), resigningPlayer),
            scenario.Now
        );

        var applied = Assert.IsType<GameCommandOutcome.Applied>(outcome);
        var result = Assert.IsType<GameResult.Resign>(applied.State.Result);

        Assert.Equal(state.NextPlayer, result.Winner);
    }

    [Property]
    public void Ko_Recapture_Is_Legal_After_Intervening_Moves(KoScenario scenario)
    {
        var state = scenario.State;
        var now = scenario.Now;

        var interveningMove = GameLogic.ApplyGameCommand(
            state,
            new GameCommand.Stone(CommandId.NewId(), state.NextPlayer, scenario.InterveningPoint),
            now
        );

        var afterInterveningMove = Assert.IsType<GameCommandOutcome.Applied>(interveningMove).State;

        var pass = GameLogic.ApplyGameCommand(
            afterInterveningMove,
            new GameCommand.Pass(CommandId.NewId(), afterInterveningMove.NextPlayer),
            now
        );

        var afterPass = Assert.IsType<GameCommandOutcome.Applied>(pass).State;

        var recapture = GameLogic.ApplyGameCommand(
            afterPass,
            new GameCommand.Stone(CommandId.NewId(), scenario.Stone.Color, scenario.Stone.Point),
            now
        );

        Assert.IsType<GameCommandOutcome.Applied>(recapture);
    }

    [Property(Arbitrary = [typeof(GameStateGenerators)])]
    public void Can_Not_Pass_On_Opponents_Turn(GameState state)
    {
        var outcome = GameLogic.ApplyGameCommand(
            state,
            new GameCommand.Pass(CommandId.NewId(), state.NextPlayer.Opponent),
            DateTimeOffset.UnixEpoch
        );

        var rejected = Assert.IsType<GameCommandOutcome.Rejected>(outcome);

        Assert.Contains(GameLogicErrors.NotPlayerTurn, rejected.Errors);
        Assert.Equal(state, rejected.State);
    }

    [Property(Arbitrary = [typeof(GameStateGenerators)])]
    public void Passing_Alternates_Player_Turn(GameState state)
    {
        var outcome = GameLogic.ApplyGameCommand(
            state,
            new GameCommand.Pass(CommandId.NewId(), state.NextPlayer),
            DateTimeOffset.UnixEpoch
        );

        var accepted = Assert.IsType<GameCommandOutcome.Applied>(outcome);
        Assert.Equal(state.NextPlayer.Opponent, accepted.State.NextPlayer);
    }

    [Property]
    public void Two_Consecutive_Passes_Initiate_Counting(LegalStoneScenario scenario)
    {
        var state = scenario.State;

        var firstPass = GameLogic.ApplyGameCommand(
            state,
            new GameCommand.Pass(CommandId.NewId(), state.NextPlayer),
            scenario.Now
        );

        var applied = Assert.IsType<GameCommandOutcome.Applied>(firstPass);

        var secondPass = GameLogic.ApplyGameCommand(
            applied.State,
            new GameCommand.Pass(CommandId.NewId(), applied.State.NextPlayer),
            scenario.Now
        );

        Assert.NotNull(Assert.IsType<GameCommandOutcome.Applied>(secondPass).State.Counting);
    }

    [Property]
    public void Rejected_Stone_Move_Preserves_Previous_Position_Hash(LegalStoneScenario scenario)
    {
        var outcome = GameLogic.ApplyGameCommand(scenario.State, scenario.Command, scenario.Now);

        var applied = Assert.IsType<GameCommandOutcome.Applied>(outcome);

        var state = applied.State;

        var command = scenario.Command with
        {
            CommandId = CommandId.NewId(),
            Color = state.NextPlayer,
        };

        var rejected = Assert.IsType<GameCommandOutcome.Rejected>(
            GameLogic.ApplyGameCommand(state, command, scenario.Now)
        );

        Assert.Contains(GameLogicErrors.PointOccupied, rejected.Errors);

        Assert.Equal(state.PreviousPositionHash, rejected.State.PreviousPositionHash);
    }

    [Property]
    public void Undo_Restores_Previous_Position_Hash(LegalStoneScenario scenario)
    {
        var originalState = scenario.State;

        var move = GameLogic.ApplyGameCommand(originalState, scenario.Command, scenario.Now);

        var afterMove = Assert.IsType<GameCommandOutcome.Applied>(move).State;

        var request = GameLogic.ApplyGameCommand(
            afterMove,
            new GameCommand.RequestUndo(CommandId.NewId(), scenario.Command.Color),
            scenario.Now
        );

        var afterRequest = Assert.IsType<GameCommandOutcome.Applied>(request).State;

        var accept = GameLogic.ApplyGameCommand(
            afterRequest,
            new GameCommand.AcceptUndo(CommandId.NewId(), scenario.Command.Color.Opponent),
            scenario.Now
        );

        var afterUndo = Assert.IsType<GameCommandOutcome.Applied>(accept).State;

        Assert.Equal(originalState.PreviousPositionHash, afterUndo.PreviousPositionHash);
    }

    [Property]
    public void Passing_Stores_Previous_Position_Hash(LegalStoneScenario scenario)
    {
        var state = scenario.State;

        var outcome = GameLogic.ApplyGameCommand(
            state,
            new GameCommand.Pass(CommandId.NewId(), state.NextPlayer),
            scenario.Now
        );

        var applied = Assert.IsType<GameCommandOutcome.Applied>(outcome);

        Assert.Equal(state.CurrentBoard.Hash, applied.State.PreviousPositionHash);
    }

    [Property]
    public void Passing_Preserves_Board_Position(LegalStoneScenario scenario)
    {
        var state = scenario.State;

        var outcome = GameLogic.ApplyGameCommand(
            state,
            new GameCommand.Pass(CommandId.NewId(), state.NextPlayer),
            scenario.Now
        );

        var applied = Assert.IsType<GameCommandOutcome.Applied>(outcome);

        Assert.Equal(state.CurrentBoard, applied.State.CurrentBoard);
    }

    [Property]
    public void Undo_Restores_Previous_Board_Position(LegalStoneScenario scenario)
    {
        var state = scenario.State;
        var now = scenario.Now;

        var afterMove = Assert
            .IsType<GameCommandOutcome.Applied>(
                GameLogic.ApplyGameCommand(state, scenario.Command, now)
            )
            .State;

        var undoRequested = Assert
            .IsType<GameCommandOutcome.Applied>(
                GameLogic.ApplyGameCommand(
                    afterMove,
                    new GameCommand.RequestUndo(CommandId.NewId(), scenario.Command.Color),
                    now
                )
            )
            .State;

        var undoAccepted = Assert
            .IsType<GameCommandOutcome.Applied>(
                GameLogic.ApplyGameCommand(
                    undoRequested,
                    new GameCommand.AcceptUndo(CommandId.NewId(), scenario.Command.Color.Opponent),
                    now
                )
            )
            .State;

        Assert.Equal(state.CurrentBoard.Hash, undoAccepted.CurrentBoard.Hash);
    }

    [Property]
    public void Undone_Stone_Move_Can_Be_Replayed(LegalStoneScenario scenario)
    {
        var afterMove = Assert
            .IsType<GameCommandOutcome.Applied>(
                GameLogic.ApplyGameCommand(scenario.State, scenario.Command, scenario.Now)
            )
            .State;

        var undoRequested = Assert
            .IsType<GameCommandOutcome.Applied>(
                GameLogic.ApplyGameCommand(
                    afterMove,
                    new GameCommand.RequestUndo(CommandId.NewId(), scenario.Command.Color),
                    scenario.Now
                )
            )
            .State;

        var undoAccepted = Assert
            .IsType<GameCommandOutcome.Applied>(
                GameLogic.ApplyGameCommand(
                    undoRequested,
                    new GameCommand.AcceptUndo(CommandId.NewId(), scenario.Command.Color.Opponent),
                    scenario.Now
                )
            )
            .State;

        var afterUndo = Assert
            .IsType<GameCommandOutcome.Applied>(
                GameLogic.ApplyGameCommand(
                    undoAccepted,
                    new GameCommand.Stone(
                        CommandId.NewId(),
                        scenario.Command.Color,
                        scenario.Command.Point
                    ),
                    scenario.Now
                )
            )
            .State;

        Assert.Equivalent(afterMove.CurrentBoard, afterUndo.CurrentBoard);
    }

    [Property]
    public void Undo_Restores_Previous_Player_Turn(LegalStoneScenario scenario)
    {
        var afterMove = Assert
            .IsType<GameCommandOutcome.Applied>(
                GameLogic.ApplyGameCommand(scenario.State, scenario.Command, scenario.Now)
            )
            .State;

        var undoRequested = Assert
            .IsType<GameCommandOutcome.Applied>(
                GameLogic.ApplyGameCommand(
                    afterMove,
                    new GameCommand.RequestUndo(CommandId.NewId(), scenario.Command.Color),
                    scenario.Now
                )
            )
            .State;

        var undoAccepted = Assert
            .IsType<GameCommandOutcome.Applied>(
                GameLogic.ApplyGameCommand(
                    undoRequested,
                    new GameCommand.AcceptUndo(CommandId.NewId(), scenario.Command.Color.Opponent),
                    scenario.Now
                )
            )
            .State;

        Assert.Equal(scenario.State.NextPlayer, undoAccepted.NextPlayer);
    }

    [Property]
    public void Undo_Restores_Ko_Restriction(KoScenario scenario)
    {
        var state = scenario.State;
        var intervene = Assert
            .IsType<GameCommandOutcome.Applied>(
                GameLogic.ApplyGameCommand(
                    state,
                    new GameCommand.Stone(
                        CommandId.NewId(),
                        state.NextPlayer,
                        scenario.InterveningPoint
                    ),
                    scenario.Now
                )
            )
            .State;

        var undoRequested = Assert
            .IsType<GameCommandOutcome.Applied>(
                GameLogic.ApplyGameCommand(
                    intervene,
                    new GameCommand.RequestUndo(CommandId.NewId(), state.NextPlayer),
                    scenario.Now
                )
            )
            .State;

        var undoAccepted = Assert
            .IsType<GameCommandOutcome.Applied>(
                GameLogic.ApplyGameCommand(
                    undoRequested,
                    new GameCommand.AcceptUndo(CommandId.NewId(), state.NextPlayer.Opponent),
                    scenario.Now
                )
            )
            .State;

        var outcome = GameLogic.ApplyGameCommand(
            undoAccepted,
            new GameCommand.Stone(CommandId.NewId(), scenario.Stone.Color, scenario.Stone.Point),
            scenario.Now
        );

        var rejected = Assert.IsType<GameCommandOutcome.Rejected>(outcome);
        Assert.Contains(GameLogicErrors.PositionIsRepeating, rejected.Errors);
    }
}
