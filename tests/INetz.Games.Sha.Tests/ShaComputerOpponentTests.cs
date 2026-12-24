using INetz.Games.Sha.Actions;
using INetz.Games.Sha.Board;
using INetz.Games.Sha.ComputerOpponent;
using INetz.Games.Sha.Engine;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;
using INetz.Games.Sha.Results;
using Xunit.Abstractions;

namespace INetz.Games.Sha.Tests;

public sealed class ShaComputerOpponentTests(ITestOutputHelper output)
{
    private readonly ShaGameEngine _engine = new();

    [Fact]
    public void WrongTurnDoesNotConsumeTheSeededPlacementChoice()
    {
        var state = ShaGameState.CreateNew(ShaPlayerId.PlayerTwo);
        var opponent = new BasicShaComputerOpponent(17);
        Assert.False(opponent.TrySelectAction(state, ShaPlayerId.PlayerOne, out var rejected));
        Assert.Null(rejected);
        Assert.True(opponent.TrySelectAction(state, state.CurrentPlayer, out var first));
        Assert.True(new BasicShaComputerOpponent(17).TrySelectAction(state, state.CurrentPlayer, out var replay));
        Assert.Equal(Assert.IsType<ShaPlacementAction>(first).Position,
            Assert.IsType<ShaPlacementAction>(replay).Position);
    }

    [Fact]
    public void MissingPendingCaptureTargetsLeaveDiagnosticAndTurnIntact()
    {
        var start = ShaGameState.CreateNew(ShaPlayerId.PlayerOne);
        var state = new ShaGameState(ShaBoardState.Empty, start.PlayerOne, start.PlayerTwo,
            start.StartingPlayer, start.CurrentPlayer, ShaGamePhase.PendingCapture,
            pendingCapturePlayer: start.CurrentPlayer);
        AssertNoAction(new BasicShaComputerOpponent(31), state);
        Assert.Equal(ShaGameDiagnostic.PendingCaptureTargetsUnavailable,
            ShaGameOutcomeEvaluator.GetDiagnostic(state));
    }

    [Theory]
    [InlineData(17, ShaPlayerId.PlayerOne, 222, ShaGameOutcomeReason.FewerThanThreePieces)]
    [InlineData(59, ShaPlayerId.PlayerTwo, 160, ShaGameOutcomeReason.ThreePiecesAndNoLegalMove)]
    public void BothComputerPlayersReachConfirmedOutcomesAndStop(
        int seed, ShaPlayerId starter, int expectedCount, ShaGameOutcomeReason reason)
    {
        var (state, count) = Simulate(seed, starter, 2000);
        Assert.Equal(expectedCount, count);
        Assert.True(state.Outcome.IsCompleted);
        Assert.Equal(reason, state.Outcome.Reason);
    }

    [Fact]
    public void Seed31StopsAfterBothInitialCapturesWithoutSkippingBlockedPlayer()
    {
        var (state, count) = Simulate(31, ShaPlayerId.PlayerTwo, 2000);
        Assert.Equal(26, count);
        Assert.Equal(ShaGamePhase.NormalMovement, state.Phase);
        Assert.Equal(ShaPlayerId.PlayerTwo, state.CurrentPlayer);
        Assert.Equal(11, state.PlayerTwo.PiecesOnBoard);
        Assert.False(state.Outcome.IsCompleted);
        Assert.Equal(ShaJareOodanStatus.AwaitingDecision, state.JareOodan);
        Assert.Null(ShaGameOutcomeEvaluator.GetDiagnostic(state));
        Assert.True(new BasicShaComputerOpponent(31).TrySelectAction(state, state.CurrentPlayer, out var action));
        Assert.IsType<ShaRequestOpeningAction>(action);
    }

    [Fact]
    public void TestLimitDoesNotEndTheGame()
    {
        var (state, count) = Simulate(17, ShaPlayerId.PlayerOne, 30);
        Assert.Equal(30, count);
        Assert.False(state.Outcome.IsCompleted);
        Assert.Null(ShaGameOutcomeEvaluator.GetDiagnostic(state));
        Assert.True(new BasicShaComputerOpponent(1).TrySelectAction(state, state.CurrentPlayer, out _));
    }

    private (ShaGameState State, int Count) Simulate(int seed, ShaPlayerId starter, int limit)
    {
        IShaComputerOpponent opponent = new BasicShaComputerOpponent(seed);
        var state = ShaGameState.CreateNew(starter);
        var count = 0;
        var phases = new HashSet<ShaGamePhase>();
        while (count < limit && !state.Outcome.IsCompleted &&
               state.JareOodan != ShaJareOodanStatus.AwaitingDecision &&
               ShaGameOutcomeEvaluator.GetDiagnostic(state) is null)
        {
            var before = ShaStateInvariantAssertions.Snapshot(state);
            Assert.False(opponent.TrySelectAction(state, state.CurrentPlayer.Opponent(), out var rejected));
            Assert.Null(rejected);
            Assert.True(opponent.TrySelectAction(state, state.CurrentPlayer, out var action));
            Assert.Equal(before, ShaStateInvariantAssertions.Snapshot(state));
            Assert.Equal(state.CurrentPlayer, action.ActingPlayer);
            phases.Add(state.Phase);
            var result = ExecuteLegalAction(state, action);
            Assert.True(result.IsSuccess, result.Error.ToString());
            Assert.Equal(before, ShaStateInvariantAssertions.Snapshot(state));
            state = result.State;
            count++;
        }

        var diagnostic = ShaGameOutcomeEvaluator.GetDiagnostic(state);
        output.WriteLine($"Seed {seed}, actions {count}/{limit}, outcome {state.Outcome.Reason}, diagnostic {diagnostic}");
        if (state.Outcome.IsCompleted || diagnostic is not null)
        {
            AssertNoAction(opponent, state);
        }

        if (state.Outcome.IsCompleted)
        {
            Assert.Contains(ShaGamePhase.InitialCapture, phases);
            Assert.Contains(ShaGamePhase.NormalMovement, phases);
            Assert.Contains(ShaGamePhase.PendingCapture, phases);
        }

        return (state, count);
    }

    private ShaActionResult ExecuteLegalAction(ShaGameState state, ShaGameAction action)
    {
        switch (state.Phase)
        {
            case ShaGamePhase.Placement:
                var placement = Assert.IsType<ShaPlacementAction>(action);
                Assert.Contains(placement.Position, _engine.GetLegalPlacementPositions(state));
                return _engine.PlacePiece(state, placement);

            case ShaGamePhase.InitialCapture:
            case ShaGamePhase.PendingCapture:
                var capture = Assert.IsType<ShaCaptureAction>(action);
                Assert.Contains(capture.Position, _engine.GetLegalCapturePositions(state));
                Assert.Equal(state.CurrentPlayer.Opponent(), state.Board.GetOccupant(capture.Position));
                return _engine.CapturePiece(state, capture);

            default:
                Assert.Equal(ShaGamePhase.NormalMovement, state.Phase);
                var move = Assert.IsType<ShaMovementAction>(action);
                Assert.Contains(_engine.GetLegalMovementActions(state),
                    legal => legal.From == move.From && legal.To == move.To);
                return _engine.MovePiece(state, move);
        }
    }

    private static void AssertNoAction(IShaComputerOpponent opponent, ShaGameState state)
    {
        var before = ShaStateInvariantAssertions.Snapshot(state);
        Assert.False(opponent.TrySelectAction(state, state.CurrentPlayer, out var action));
        Assert.Null(action);
        Assert.Equal(before, ShaStateInvariantAssertions.Snapshot(state));
    }
}
