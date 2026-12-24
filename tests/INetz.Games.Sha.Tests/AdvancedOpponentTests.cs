using INetz.Games.Sha.Actions;
using INetz.Games.Sha.Board;
using INetz.Games.Sha.ComputerOpponent;
using INetz.Games.Sha.Engine;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;
using static INetz.Games.Sha.Enums.ShaPlayerId;
using static INetz.Games.Sha.Tests.JareAnalysis;

namespace INetz.Games.Sha.Tests;

public sealed class AdvancedOpponentTests
{
    private static readonly ShaHeuristicWeights Neutral = new(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
    private static readonly ShaSearchOptions One = new(MaxDepth: 1, MaxNodes: 2000);

    private static ShaPosition P(string cell) => ShaPosition.Parse(cell);

    // Tactical fixtures balance the two allocations with captured pieces, no reserves.
    private static ShaGameState Board(string own, string other, bool pending = false)
    {
        var pieces = new[] { (own, PlayerOne), (other, PlayerTwo) }
            .SelectMany(pair => pair.Item1.Split(' ').Select(c => KeyValuePair.Create(P(c), pair.Item2)));
        var board = new ShaBoardState(pieces);
        ShaPlayer Player(ShaPlayerId id) => new(id, 0, ShaPlayer.InitialPieceAllocation - board.GetPieceCount(id));
        return new ShaGameState(board, Player(PlayerOne), Player(PlayerTwo), PlayerOne, PlayerOne,
            pending ? ShaGamePhase.PendingCapture : ShaGamePhase.NormalMovement,
            pendingCapturePlayer: pending ? PlayerOne : null);
    }

    private static (T Action, ShaSearchStatistics Stats) Choose<T>(ShaGameState state, ShaSearchOptions options,
        CancellationToken token = default) where T : ShaGameAction
    {
        var before = ShaStateInvariantAssertions.Snapshot(state);
        var opponent = new AdvancedShaComputerOpponent(options);
        Assert.False(opponent.TrySelectAction(state, state.CurrentPlayer.Opponent(), out _));
        Assert.True(opponent.TrySelectAction(state, state.CurrentPlayer, out var action, out var stats, token));
        Assert.Equal(state.CurrentPlayer, action.ActingPlayer);
        Apply(state, action);
        Assert.Equal(before, ShaStateInvariantAssertions.Snapshot(state));
        Assert.InRange(stats.Nodes, 0, options.MaxNodes);
        return (Assert.IsType<T>(action), stats);
    }

    [Fact]
    public void PartialIterationKeepsExactlyTheCompletedPlacementResult()
    {
        var state = ShaGameState.CreateNew(PlayerTwo);
        var (expected, full) = Choose<ShaPlacementAction>(state, One);
        Assert.Equal(24, full.Nodes);
        Assert.Equal(ShaSearchStop.DepthLimit, full.Stop);
        var partial = One with { MaxDepth = 4, MaxNodes = 32 };
        for (var i = 0; i < 2; i++)
        {
            var (action, stats) = Choose<ShaPlacementAction>(state, partial);
            Assert.Equal(expected.Position, action.Position);
            Assert.Equal(full.Score, stats.Score);
            Assert.Equal(32, stats.Nodes);
            Assert.Equal(1, stats.CompletedDepth);
            Assert.Equal(ShaSearchStop.NodeLimit, stats.Stop);
            Assert.False(stats.UsedFallback);
        }
    }

    [Theory]
    [InlineData(ShaSearchStop.Cancelled)]
    [InlineData(ShaSearchStop.TimeLimit)]
    [InlineData(ShaSearchStop.NodeLimit)]
    public void InterruptedBeforeDepthOneValidatesFallback(ShaSearchStop stop)
    {
        var options = stop switch
        {
            ShaSearchStop.NodeLimit => One with { MaxNodes = 1 },
            ShaSearchStop.TimeLimit => One with { TimeBudget = TimeSpan.Zero },
            _ => One
        };
        var state = ShaGameState.CreateNew(PlayerOne);
        var (choice, stats) = Choose<ShaPlacementAction>(state, options, new CancellationToken(stop == ShaSearchStop.Cancelled));
        Assert.Equal(stop, stats.Stop);
        Assert.True(stats.UsedFallback);
        Assert.Null(stats.Score);
        Assert.Equal(0, stats.CompletedDepth);
        Assert.Equal(GameEngine.GetLegalPlacementPositions(state)[0], choice.Position);
    }

    [Fact]
    public void OneTurnIncludesWinningCaptureAndOnlyReturnsTheMovement()
    {
        var state = Board("D1 G4 A4 D2 F2 B4 C5 E5 D6", "A1 G1 B2 G7");
        var (move, stats) = Choose<ShaMovementAction>(state, One with { TacticalWeights = Neutral });
        Assert.Equal(long.MaxValue, stats.Score);
        Assert.Equal(ShaSearchStop.ProvenOutcome, stats.Stop);
        var pending = Apply(state, move);
        Assert.Equal(ShaGamePhase.PendingCapture, pending.Phase);
        Assert.Equal(PlayerOne, pending.CurrentPlayer);
        var (capture, _) = Choose<ShaCaptureAction>(pending, One);
        Assert.Equal(P("G7"), capture.Position);
        var end = Apply(pending, capture);
        Assert.Equal(PlayerOne, end.Outcome.Winner);
        Assert.False(new AdvancedShaComputerOpponent().TrySelectAction(end, end.CurrentPlayer, out var rejected, out var ended));
        Assert.Null(rejected);
        Assert.Equal(ShaSearchStop.NoAction, ended.Stop);
    }

    [Fact]
    public void SecondTurnBlocksAWinningReplyMissedByOneTurn()
    {
        var state = Board("D3 A1 F6", "B2 F2 D1 G7");
        var shallow = One with { TacticalWeights = Neutral };
        var (quiet, _) = Choose<ShaMovementAction>(state, shallow);
        var exposed = Apply(state, quiet);
        var losing = GameEngine.GetLegalMovementActions(exposed)
            .Select(m => Apply(exposed, m)).SelectMany(CaptureEnds);
        Assert.Contains(losing, end => end.Outcome.Winner == PlayerTwo);

        var (defense, stats) = Choose<ShaMovementAction>(state, shallow with { MaxDepth = 2 });
        Assert.Equal(2, stats.CompletedDepth);
        Assert.Equal((P("D3"), P("D2")), (defense.From, defense.To));
        var safe = Apply(state, defense);
        Assert.DoesNotContain(GameEngine.GetLegalMovementActions(safe).Select(m => Apply(safe, m))
            .SelectMany(CaptureEnds), end => end.Outcome.Winner == PlayerTwo);
    }

    [Theory]
    [InlineData("C5 D5 E5 B6 F6", "A1 G1 B2 F2 G7", "D5", "D6")]
    [InlineData("A1 D1 G1 E4 F4", "A7 B2 F2 B6 G7", "G1", "G4")]
    public void RecurrenceIsAHeuristicAndNotAVictory(string own, string other, string from, string to)
    {
        var state = Board(own, other);
        var (move, stats) = Choose<ShaMovementAction>(state, One);
        Assert.Equal((P(from), P(to)), (move.From, move.To));
        Assert.Equal(ShaSearchStop.DepthLimit, stats.Stop);
        Assert.Equal(ShaGamePhase.PendingCapture, Apply(state, move).Phase);
    }

    [Fact]
    public void DefensiveCaptureDisruptsAnOpposingFormation()
    {
        var state = Board("C5 D5 E5 B6 F6", "A1 C3 E3 D2", true);
        var (capture, _) = Choose<ShaCaptureAction>(state, One with { MaxDepth = 2 });
        Assert.NotEqual(P("A1"), capture.Position);
        var reply = Apply(state, capture);
        Assert.DoesNotContain(GameEngine.GetLegalMovementActions(reply), m =>
            Apply(reply, m).Phase == ShaGamePhase.PendingCapture);
    }

    [Fact]
    public void ARequestPreservesTheHelperThroughTheOpeningCapture()
    {
        var state = ShaGameState.CreateNew(PlayerOne);
        var basic = new BasicShaComputerOpponent(1);
        var strategic = new StrategicShaComputerOpponent();
        for (var i = 0; i < 27; i++)
            state = Apply(state, Select(state, state.CurrentPlayer == PlayerOne ? strategic : basic, ""));
        Assert.Equal(PlayerTwo, state.BlockedPlayer);
        var (request, stats) = Choose<ShaRequestOpeningAction>(state, One);
        Assert.Equal(1, stats.CompletedDepth);
        Assert.True(stats.Nodes > 1);
        var granted = Apply(state, request);
        var pending = Apply(granted, Choose<ShaMovementAction>(granted, One).Action);
        Assert.Equal(ShaJareOodanStatus.OpeningCapture, pending.JareOodan);
        Assert.Equal(PlayerOne, pending.CurrentPlayer);
        var end = Apply(pending, Choose<ShaCaptureAction>(pending, One).Action);
        Assert.Equal(PlayerTwo, end.CurrentPlayer);
        Assert.NotEmpty(GameEngine.GetLegalMovementActions(end));
        var alternate = Apply(granted, new ShaMovementAction(PlayerOne, P("A1"), P("D1")));
        var repeated = Apply(alternate, new ShaCaptureAction(PlayerOne, P("A4")));
        Assert.Equal(ShaJareOodanStatus.AwaitingDecision, repeated.JareOodan);
        Choose<ShaRequestOpeningAction>(repeated, One);
    }

    [Fact]
    public void MovementCycleCutsOnlyTheSearchPath()
    {
        var state = Board("A1 G1 A7 G7", "B2 F2 B6 F6");
        var (_, stats) = Choose<ShaMovementAction>(state,
            new(MaxDepth: 5, MaxNodes: 30000, TacticalWeights: Neutral));
        Assert.True(stats.Repetitions > 0);
        Assert.True(stats.Prunings > 0);
        Assert.False(state.Outcome.IsCompleted);
        Assert.Equal(ShaSearchStop.DepthLimit, stats.Stop);
    }

    [Fact]
    public void AnInterruptedCaptureBranchCannotPublishAPartialScore()
    {
        var pending = Board("C5 D5 E5", "A1 G1 B2 F2 G7", true);
        var (action, stats) = Choose<ShaCaptureAction>(pending, One with { MaxNodes = 2 });
        Assert.True(stats.UsedFallback);
        Assert.Equal(0, stats.CompletedDepth);
        Assert.Equal(2, stats.Nodes);
        Assert.Null(stats.Score);
        Assert.Equal(GameEngine.GetLegalCapturePositions(pending)[0], action.Position);
    }

    [Fact]
    public void TargetlessCapturePreservesDiagnosticAndHasNoFallback()
    {
        var start = ShaGameState.CreateNew(PlayerOne);
        var state = new ShaGameState(start.Board, start.PlayerOne, start.PlayerTwo,
            PlayerOne, PlayerOne, ShaGamePhase.PendingCapture, pendingCapturePlayer: PlayerOne);
        var selector = new AdvancedShaComputerOpponent();
        Assert.False(selector.TrySelectAction(state, PlayerOne, out var action, out var stats));
        Assert.Null(action);
        Assert.False(stats.UsedFallback);
        Assert.Equal(ShaGameDiagnostic.PendingCaptureTargetsUnavailable,
            ShaGameOutcomeEvaluator.GetDiagnostic(state));
    }

    [Theory]
    [InlineData(ShaSearchEvaluation.Strategic)]
    [InlineData(ShaSearchEvaluation.CornerAware)]
    [InlineData(ShaSearchEvaluation.Combined)]
    public void FixedBudgetReplaysIdenticalScoresAndMoves(ShaSearchEvaluation mode)
    {
        var state = Board("C5 D5 E5 B6 F6", "A1 G1 B2 F2 G7");
        var options = ShaSearchOptions.Standard with { Evaluation = mode };
        var (a, first) = Choose<ShaMovementAction>(state, options);
        var (b, second) = Choose<ShaMovementAction>(state, options);
        Assert.Equal((a.From, a.To), (b.From, b.To));
        Assert.Equal(first with { Elapsed = TimeSpan.Zero }, second with { Elapsed = TimeSpan.Zero });
    }

    [Fact]
    public void FactoryPreservesBaselinesAndDoesNotAcceptUnsafeBounds()
    {
        Assert.IsType<BasicShaComputerOpponent>(ShaOpponentFactory.Create(ShaDifficulty.Beginner));
        Assert.IsType<StrategicShaComputerOpponent>(ShaOpponentFactory.Create(ShaDifficulty.Intermediate));
        Assert.IsType<AdvancedShaComputerOpponent>(ShaOpponentFactory.Create(ShaDifficulty.Advanced));
        Assert.Throws<ArgumentOutOfRangeException>(() => new AdvancedShaComputerOpponent(new(MaxDepth: 13)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new AdvancedShaComputerOpponent(new(MaxNodes: -1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new AdvancedShaComputerOpponent(new(TimeBudget: TimeSpan.FromTicks(-1))));
    }
}
