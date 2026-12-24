using INetz.Games.Sha.Actions;
using INetz.Games.Sha.Board;
using INetz.Games.Sha.ComputerOpponent;
using INetz.Games.Sha.Engine;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;
using static INetz.Games.Sha.Enums.ShaPlayerId;
using static INetz.Games.Sha.Tests.JareAnalysis;

namespace INetz.Games.Sha.Tests;

/// <summary>Exhaustive whole-turn oracle without pruning, path cuts or move ordering.</summary>
public sealed class ShaReferenceSearchTests
{
    private static readonly ShaHeuristicWeights MobilityOnly = new(0, 0, 120, 0, 0, 0, 1, 0, 0, 0, 0);
    private int _edges;

    private static ShaGameState Play(string cells)
    {
        var state = ShaGameState.CreateNew(PlayerTwo);
        foreach (var cell in cells.Split(' '))
            state = Apply(state, new ShaPlacementAction(state.CurrentPlayer, ShaPosition.Parse(cell)));
        return state;
    }

    private static long Estimate(ShaGameState state, ShaPlayerId root)
    {
        if (state.Outcome.IsCompleted) return state.Outcome.Winner == root ? long.MaxValue : long.MinValue;
        int Value(ShaPlayerId seat) => state.Board.GetOccupiedPositions(seat)
            .Sum(p => ShaBoardConnectivity.GetNeighbors(p).Count(state.Board.IsEmpty))
            - 120 * state.GetPlayer(seat).CapturedPieceCount;
        return Value(root) - Value(root.Opponent());
    }

    private IEnumerable<ShaGameAction> Choices(ShaGameState state)
    {
        var seat = state.CurrentPlayer;
        if (state.JareOodan == ShaJareOodanStatus.AwaitingDecision)
            return [new ShaRequestOpeningAction(seat)];
        return state.Phase switch
        {
            ShaGamePhase.Placement => GameEngine.GetLegalPlacementPositions(state)
                .Select(p => new ShaPlacementAction(seat, p)),
            ShaGamePhase.NormalMovement => GameEngine.GetLegalMovementActions(state),
            _ => GameEngine.GetLegalCapturePositions(state).Select(p => new ShaCaptureAction(seat, p))
        };
    }

    private long Branch(ShaGameState state, ShaGameAction action, ShaPlayerId root, int depth)
    {
        _edges++;
        var child = Apply(state, action);
        if (action is ShaRequestOpeningAction || child.Phase == ShaGamePhase.PendingCapture ||
            (action is ShaCaptureAction && child.Phase == ShaGamePhase.InitialCapture))
            return Exhaust(child, root, depth);

        if (child.Outcome.IsCompleted || (depth == 1 && child.Phase != ShaGamePhase.InitialCapture))
            return Estimate(child, root);
        return Exhaust(child, root, Math.Max(1, depth - 1));
    }

    private long Exhaust(ShaGameState state, ShaPlayerId root, int depth)
    {
        var values = Choices(state).Select(action => Branch(state, action, root, depth));
        return state.CurrentPlayer == root ? values.Max() : values.Min();
    }

    private void Compare(ShaGameState state, int depth, bool expectPruning)
    {
        var root = state.CurrentPlayer;
        var expected = Exhaust(state, root, depth);
        var examined = _edges;
        var options = new ShaSearchOptions(depth, 50000, TacticalWeights: MobilityOnly, RepeatOpeningCost: 0);
        var selector = new AdvancedShaComputerOpponent(options);
        Assert.True(selector.TrySelectAction(state, root, out var chosen, out var stats));
        Assert.Equal(expected, stats.Score);
        Assert.Equal(expected, Branch(state, chosen, root, depth));
        Assert.Equal(depth, stats.CompletedDepth);
        Assert.False(stats.UsedFallback);
        if (expectPruning)
        {
            Assert.True(stats.Prunings > 0);
            Assert.True(stats.Nodes < examined);
        }
    }

    [Fact]
    public void AlphaBetaMatchesExhaustivePlacementAndPrunesBranches() =>
        Compare(Play("A1 D1 G1 B2"), 2, true);

    [Fact]
    public void OpposingInitialCaptureIsMinimizedInsideOneDepth()
    {
        var initial = Play("D7 A7 A4 B2 F2 C5 B6 G7 E5 F4 D1 E4 F6 B4 C4 C3 D6 G1 E3 D2 D5 D3 A1 G4");
        Assert.All(initial.InitialCaptureEntitlements, e => Assert.True(e.WasGranted));
        Compare(initial, 1, true);
    }

    [Fact]
    public void OpeningRequestChangesTheMaximizingSeatWithoutSpendingDepth()
    {
        var placed = Play("A7 G1 G7 A1 C5 E5 C3 F6 B2 F2 B6 E3 D5 G4 A4 D6 C4 D3 D7 E4 F4 D1 B4 D2");
        var red = Apply(placed, new ShaCaptureAction(PlayerTwo, ShaPosition.Parse("E4")));
        var blocked = Apply(red, new ShaCaptureAction(PlayerOne, ShaPosition.Parse("F4")));
        Assert.Equal(ShaJareOodanStatus.AwaitingDecision, blocked.JareOodan);
        Compare(blocked, 2, false);
    }
}
