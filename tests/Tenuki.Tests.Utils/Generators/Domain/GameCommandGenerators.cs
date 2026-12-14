using FsCheck.Fluent;
using Tenuki.Protocol;

namespace Tenuki.Tests.Utils.Generators.Domain;

public static class GameCommandGenerators
{
    private static Gen<GameCommand.Pass> AnyPassCommandGen =>
        from id in CommandIdGenerators.Any
        from color in PlayerColorGenerators.Any
        select new GameCommand.Pass(id, color);

    private static Gen<GameCommand.Resign> AnyResignCommandGen =>
        from id in CommandIdGenerators.Any
        from color in PlayerColorGenerators.Any
        select new GameCommand.Resign(id, color);

    private static Gen<GameCommand.Stone> AnyStoneCommandGen =>
        from id in CommandIdGenerators.Any
        from color in PlayerColorGenerators.Any
        from point in PointGenerators.Any
        select new GameCommand.Stone(id, color, point);

    private static Gen<GameCommand.RequestUndo> AnyRequestUndoGen =>
        from id in CommandIdGenerators.Any
        from color in PlayerColorGenerators.Any
        select new GameCommand.RequestUndo(id, color);

    private static Gen<GameCommand.AcceptUndo> AnyAcceptUndoGen =>
        from id in CommandIdGenerators.Any
        from color in PlayerColorGenerators.Any
        select new GameCommand.AcceptUndo(id, color);

    private static Gen<GameCommand.RejectUndo> AnyRejectUndoGen =>
        from id in CommandIdGenerators.Any
        from color in PlayerColorGenerators.Any
        select new GameCommand.RejectUndo(id, color);

    private static Gen<GameCommand.MarkDeadStones> AnyMarkDeadStonesGen =>
        from id in CommandIdGenerators.Any
        from color in PlayerColorGenerators.Any
        from points in Gen.ArrayOf(PointGenerators.Any)
        select new GameCommand.MarkDeadStones(id, color, [.. points]);

    private static Gen<GameCommand.UnmarkDeadStones> AnyUnmarkDeadStonesGen =>
        from id in CommandIdGenerators.Any
        from color in PlayerColorGenerators.Any
        from points in Gen.ArrayOf(PointGenerators.Any)
        select new GameCommand.UnmarkDeadStones(id, color, [.. points]);

    private static Gen<GameCommand.AcceptScore> AnyAcceptScoreGen =>
        from id in CommandIdGenerators.Any
        from color in PlayerColorGenerators.Any
        select new GameCommand.AcceptScore(id, color);

    private static Gen<GameCommand.ResumePlay> AnyResumePlayGen =>
        from id in CommandIdGenerators.Any
        from color in PlayerColorGenerators.Any
        select new GameCommand.ResumePlay(id, color);

    public static Gen<GameCommand> Any =>
        Gen.OneOf(
            AnyPassCommandGen.Select(x => (GameCommand)x),
            AnyStoneCommandGen.Select(x => (GameCommand)x),
            AnyResignCommandGen.Select(x => (GameCommand)x),
            AnyRequestUndoGen.Select(x => (GameCommand)x),
            AnyAcceptUndoGen.Select(x => (GameCommand)x),
            AnyRejectUndoGen.Select(x => (GameCommand)x),
            AnyMarkDeadStonesGen.Select(x => (GameCommand)x),
            AnyUnmarkDeadStonesGen.Select(x => (GameCommand)x),
            AnyAcceptScoreGen.Select(x => (GameCommand)x),
            AnyResumePlayGen.Select(x => (GameCommand)x)
        );
}
