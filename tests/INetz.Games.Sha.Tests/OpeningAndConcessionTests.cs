using INetz.Games.Sha.Actions;
using INetz.Games.Sha.Board;
using INetz.Games.Sha.ComputerOpponent;
using INetz.Games.Sha.Engine;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;
using static INetz.Games.Sha.Enums.ShaPlayerId;
using INetz.Games.Sha.Results;
using static INetz.Games.Sha.Tests.JareAnalysis;

namespace INetz.Games.Sha.Tests;

public sealed class OpeningAndConcessionTests
{
    // First case of the historical 07C-1 index, replayed from an empty board.
    private static ShaGameState Blocked()
    {
        var state = ShaGameState.CreateNew(PlayerOne);
        var strategic = new StrategicShaComputerOpponent();
        var basic = new BasicShaComputerOpponent(1);
        for (var n = 0; n < 27; n++)
        {
            IShaComputerOpponent selector = state.CurrentPlayer == PlayerOne ? strategic : basic;
            Assert.True(selector.TrySelectAction(state, state.CurrentPlayer, out var action));
            if (n == 26)
            {
                Assert.IsType<ShaMovementAction>(action);
                Assert.Equal(ShaJareOodanStatus.None, state.JareOodan);
            }
            state = Apply(state, action);
        }
        Assert.Equal(ShaJareOodanStatus.AwaitingDecision, state.JareOodan);
        Assert.Equal(PlayerTwo, state.BlockedPlayer);
        Assert.Equal(PlayerOne, state.OpeningPlayer);
        return state;
    }

    private static ShaGameState Request(ShaGameState blocked) =>
        Apply(blocked, new ShaRequestOpeningAction(blocked.CurrentPlayer));

    private static ShaMovementAction Move(string from, string to) =>
        new(PlayerOne, ShaPosition.Parse(from), ShaPosition.Parse(to));

    private static void Reject(ShaGameState original, ShaActionResult result, ShaActionError error)
    {
        Assert.False(result.IsSuccess);
        Assert.Equal(error, result.Error);
        Assert.Same(original, result.State);
    }

    [Fact]
    public void RequestsRequireTheBlockedSeatAndCannotInterruptACapture()
    {
        var start = ShaGameState.CreateNew(PlayerOne);
        var wrong = new ShaRequestOpeningAction(PlayerOne);
        Reject(start, GameEngine.RequestOpening(start, wrong), ShaActionError.IncorrectGamePhase);
        Reject(start, GameEngine.Concede(start, new ShaConcedeAction(PlayerOne)), ShaActionError.IncorrectGamePhase);
        var blocked = Blocked();
        Reject(blocked, GameEngine.RequestOpening(blocked, wrong), ShaActionError.WrongPlayer);
        var opening = Request(blocked);
        Assert.Same(blocked.Board, opening.Board);
        Assert.Same(blocked.PlayerOne, opening.PlayerOne);
        Assert.Same(blocked.PlayerTwo, opening.PlayerTwo);
        Assert.Equal(blocked.InitialCaptureEntitlements.ToArray(), opening.InitialCaptureEntitlements.ToArray());
        Reject(opening, GameEngine.RequestOpening(opening, wrong), ShaActionError.IncorrectGamePhase);
        Reject(opening, GameEngine.MovePiece(opening, Move("D3", "D1")), ShaActionError.PositionsNotDirectlyConnected);
        var pending = Apply(opening, Move("A1", "D1"));
        Assert.Equal(ShaJareOodanStatus.OpeningCapture, pending.JareOodan);
        Assert.Equal(PlayerTwo, pending.BlockedPlayer);
        Assert.Equal(PlayerOne, pending.PendingCapturePlayer);
        Assert.Equal(PlayerOne, pending.CurrentPlayer);
        Reject(pending, GameEngine.RequestOpening(pending, wrong), ShaActionError.IncorrectGamePhase);
        Reject(pending, GameEngine.MovePiece(pending, Move("D1", "A1")), ShaActionError.CapturePending);
        Reject(pending, GameEngine.CapturePiece(pending, new ShaCaptureAction(PlayerTwo, ShaPosition.Parse("D1"))),
            ShaActionError.WrongPlayer);
    }

    [Fact]
    public void LegalOpeningCaptureCanRestoreOrRequireANewRequest()
    {
        var pending = Apply(Request(Blocked()), Move("A1", "D1"));
        var snapshot = ShaStateInvariantAssertions.Snapshot(pending);
        var restored = Apply(pending, new ShaCaptureAction(PlayerOne, ShaPosition.Parse("B2")));
        var again = Apply(pending, new ShaCaptureAction(PlayerOne, ShaPosition.Parse("A4")));
        Assert.Equal(snapshot, ShaStateInvariantAssertions.Snapshot(pending));
        foreach (var end in new[] { restored, again })
        {
            Assert.Equal(PlayerTwo, end.CurrentPlayer);
            Assert.Null(end.PendingCapturePlayer);
            Assert.Equal(pending.PlayerTwo.CapturedPieceCount + 1, end.PlayerTwo.CapturedPieceCount);
            Assert.Null(ShaStateInvariantAssertions.FindViolation(end, GameEngine));
        }
        Assert.Equal(ShaJareOodanStatus.None, restored.JareOodan);
        Assert.NotEmpty(GameEngine.GetLegalMovementActions(restored));
        Assert.Equal(ShaJareOodanStatus.AwaitingDecision, again.JareOodan);
        Assert.Equal(ShaJareOodanStatus.OpeningMovement, Request(again).JareOodan);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OpponentsRequestAndPreferACompleteOpening(bool strategic)
    {
        IShaComputerOpponent selector = strategic ? new StrategicShaComputerOpponent() : new BasicShaComputerOpponent(2);
        var state = Blocked();
        foreach (var status in new[] { ShaJareOodanStatus.AwaitingDecision,
                     ShaJareOodanStatus.OpeningMovement, ShaJareOodanStatus.OpeningCapture })
        {
            Assert.Equal(status, state.JareOodan);
            Assert.False(selector.TrySelectAction(state, state.CurrentPlayer.Opponent(), out _));
            Assert.True(selector.TrySelectAction(state, state.CurrentPlayer, out var action));
            state = Apply(state, action);
        }
        Assert.Equal(PlayerTwo, state.CurrentPlayer);
        Assert.NotEmpty(GameEngine.GetLegalMovementActions(state));
    }

    [Theory]
    [InlineData(PlayerOne)]
    [InlineData(PlayerTwo)]
    public void OnlyTheConcedingSeatLosesAndWinnerStartsFresh(ShaPlayerId seat)
    {
        var blocked = Blocked();
        var opening = Request(blocked);
        var pending = Apply(opening, Move("A1", "D1"));
        var restored = Apply(pending, new ShaCaptureAction(PlayerOne, ShaPosition.Parse("B2")));
        var initial = ShaGameState.CreateNew(PlayerOne);
        foreach (var cell in ShaBoardDefinition.PlayablePositions)
        {
            initial = Apply(initial, new ShaPlacementAction(initial.CurrentPlayer, cell));
        }
        foreach (var state in new[] { initial, blocked, opening, pending, restored })
        {
            var snapshot = ShaStateInvariantAssertions.Snapshot(state);
            var concession = new ShaConcedeAction(seat);
            var result = GameEngine.Concede(state, concession);
            Assert.True(result.IsSuccess);
            var final = result.State;
            Assert.Equal(snapshot, ShaStateInvariantAssertions.Snapshot(state));
            Assert.Same(state.Board, final.Board);
            Assert.Same(state.PlayerOne, final.PlayerOne);
            Assert.Same(state.PlayerTwo, final.PlayerTwo);
            Assert.Equal(state.InitialCaptureEntitlements.ToArray(), final.InitialCaptureEntitlements.ToArray());
            Assert.Equal(ShaGameOutcomeReason.Concession, final.Outcome.Reason);
            Assert.Equal(seat, final.Outcome.Loser);
            Assert.Equal(seat.Opponent(), final.Outcome.Winner);
            Assert.Equal(ShaJareOodanStatus.None, final.JareOodan);
            Assert.Null(final.PendingCapturePlayer);
            Assert.Null(ShaStateInvariantAssertions.FindViolation(final, GameEngine));
            Reject(final, GameEngine.Concede(final, concession), ShaActionError.GameCompleted);
            Reject(final, GameEngine.RequestOpening(final, new ShaRequestOpeningAction(seat)), ShaActionError.GameCompleted);
            Reject(final, GameEngine.MovePiece(final, Move("A1", "D1")), ShaActionError.GameCompleted);
            Reject(final, GameEngine.PlacePiece(final, new ShaPlacementAction(seat, ShaPosition.Parse("A1"))),
                ShaActionError.GameCompleted);
            Reject(final, GameEngine.CapturePiece(final, new ShaCaptureAction(seat, ShaPosition.Parse("A1"))),
                ShaActionError.GameCompleted);
            var fresh = ShaGameState.CreateNew(Assert.IsType<ShaPlayerId>(final.Outcome.Winner));
            Assert.Equal(seat.Opponent(), fresh.CurrentPlayer);
            Assert.Equal(0, fresh.PlacementProgress);
            Assert.False(fresh.Outcome.IsCompleted);
        }
    }
}
