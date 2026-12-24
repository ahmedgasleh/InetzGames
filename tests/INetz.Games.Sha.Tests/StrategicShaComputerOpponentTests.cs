using INetz.Games.Sha.Actions;
using INetz.Games.Sha.Board;
using INetz.Games.Sha.ComputerOpponent;
using INetz.Games.Sha.Engine;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;
using static INetz.Games.Sha.Enums.ShaPlayerId;

namespace INetz.Games.Sha.Tests;

public sealed class StrategicShaComputerOpponentTests
{
    private readonly ShaGameEngine _engine = new();
    private static readonly ShaHeuristicWeights Zero = new(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);

    [Fact]
    public void FirstLineEarnsOneEntitlementEvenWhenAnotherLineFollows()
    {
        var state = Place("A1 B2 D1 E3");
        var placement = Select<ShaPlacementAction>(state);
        Assert.Equal(P("G1"), placement.Position);
        state = _engine.PlacePiece(state, placement).State;
        Assert.Equal(PlayerOne, state.FirstFormationPlayer);
        Assert.Equal(ShaGamePhase.Placement, state.Phase);
        state = Place("C3 A4 F6 A7", state);
        Assert.Single(state.InitialCaptureEntitlements, e => e.PlayerId == PlayerOne && e.WasGranted);
        Assert.Equal(2, Rules.ShaFormationEvaluator.GetCompletedFormations(state.Board, PlayerOne).Count);
        Assert.Empty(_engine.GetLegalCapturePositions(state));
    }

    [Fact]
    public void PlacementDeniesOpponentsFirstLine()
    {
        var state = Place("B2 A1 E5 D1");
        Assert.Equal(P("G1"), Select<ShaPlacementAction>(state).Position);
    }

    [Fact]
    public void EqualScoresUseEngineOrderAndMobilityPrefersMoreExits()
    {
        var state = ShaGameState.CreateNew(PlayerOne);
        var first = _engine.GetLegalPlacementPositions(state)[0];
        Assert.Equal(first, Select<ShaPlacementAction>(state, Zero).Position);
        Assert.Equal(first, Select<ShaPlacementAction>(state, Zero).Position);
        var mobile = Select<ShaPlacementAction>(state, Zero with { Mobility = 1 });
        Assert.Equal(4, ShaBoardConnectivity.GetNeighbors(mobile.Position).Count);
    }

    [Fact]
    public void InitialCaptureUsesTheActualEntitledSeat()
    {
        var state = Place("D7 A7 A4 B2 F2 C5 B6 G7 E5 F4 D1 E4 F6 B4 C4 C3 D6 G1 E3 D2 D5 D3 A1 G4",
            ShaGameState.CreateNew(PlayerTwo));
        for (var i = 0; i < 2; i++)
        {
            Assert.Equal(ShaGamePhase.InitialCapture, state.Phase);
            var capture = Select<ShaCaptureAction>(state);
            Assert.Contains(capture.Position, _engine.GetLegalCapturePositions(state));
            var result = _engine.CapturePiece(state, capture);
            Assert.True(result.IsSuccess);
            state = result.State;
        }
        Assert.Equal(ShaGamePhase.NormalMovement, state.Phase);
    }

    [Fact]
    public void RecurringMoveAndReturnEachEarnASeparateCapture()
    {
        var state = Fixture("C5 D5 E5 B6 F6", "A1 G1 B2 F2 G7");
        var move = Select<ShaMovementAction>(state);
        Assert.Equal((P("D5"), P("D6")), (move.From, move.To));
        var pending = _engine.MovePiece(state, move).State;
        Assert.Equal(ShaGamePhase.PendingCapture, pending.Phase);
        var reply = _engine.CapturePiece(pending, new ShaCaptureAction(PlayerOne, P("G7"))).State;
        var next = _engine.MovePiece(reply, new ShaMovementAction(PlayerTwo, P("A1"), P("A4")));
        Assert.True(next.IsSuccess);
        var restore = Select<ShaMovementAction>(next.State);
        Assert.Equal((P("D6"), P("D5")), (restore.From, restore.To));
        Assert.Equal(ShaGamePhase.PendingCapture, _engine.MovePiece(next.State, restore).State.Phase);
    }

    [Fact]
    public void WinningCaptureContinuationOverridesTiedPositionalScores()
    {
        var state = Fixture("D1 G4 A4 D2 F2 B4 C5 E5 D6", "A1 G1 B2 G7");
        var move = Select<ShaMovementAction>(state, Zero);
        // Multiple lines win here. A selector ignoring the continuation
        // would take the first legal move under the all-zero weights.
        var first = _engine.GetLegalMovementActions(state)[0];
        Assert.Equal(ShaGamePhase.NormalMovement, _engine.MovePiece(state, first).State.Phase);
        Assert.NotEqual((first.From, first.To), (move.From, move.To));
        var pending = _engine.MovePiece(state, move).State;
        Assert.Equal(ShaGamePhase.PendingCapture, pending.Phase);
        var capture = Select<ShaCaptureAction>(pending, Zero);
        Assert.Equal(P("G7"), capture.Position);
        var final = _engine.CapturePiece(pending, capture).State;
        Assert.Equal(PlayerOne, final.Outcome.Winner);
        Assert.Equal(ShaGameOutcomeReason.ThreePiecesAndNoLegalMove, final.Outcome.Reason);
        AssertStops(final);
    }

    [Fact]
    public void CaptureBreaksOpponentsRecurringArrangementEvenInsideACompletedLine()
    {
        var state = Fixture("A1 D1 G1", "B2 C5 D5 E5 B6 F6", true);
        var capture = Select<ShaCaptureAction>(state, Zero with { RecurringLine = 1 });
        Assert.NotEqual(P("B2"), capture.Position);
        Assert.Contains(capture.Position, _engine.GetLegalCapturePositions(state));
        Assert.Contains(capture.Position, new[] { P("C5"), P("D5"), P("E5") });
    }

    [Fact]
    public void ProtectsRecurringLineAgainstLegalCaptureReply()
    {
        var state = Fixture("C5 D5 E5 B6 F6", "A1 C3 E3 D2", true);
        var careless = Select<ShaCaptureAction>(state, Zero);
        Assert.Equal(P("A1"), careless.Position);
        var reply = _engine.CapturePiece(state, careless).State;
        var threat = _engine.MovePiece(reply, new ShaMovementAction(PlayerTwo, P("D2"), P("D3")));
        Assert.True(threat.IsSuccess);
        Assert.Contains(P("D5"), _engine.GetLegalCapturePositions(threat.State));
        var safe = Select<ShaCaptureAction>(state, Zero with { DisruptionRisk = 1 });
        Assert.NotEqual(careless.Position, safe.Position);
    }

    [Fact]
    public void PrefersMobilityAndRequestsAnOpeningWhenBlocked()
    {
        var state = Fixture("D1 A4 G4 D7 C5 D5 E5", "A1 G1 A7 G7 F2", true);
        var blocked = _engine.CapturePiece(state, new ShaCaptureAction(PlayerOne, P("F2"))).State;
        Assert.Equal(ShaJareOodanStatus.AwaitingDecision, blocked.JareOodan);
        Assert.Null(ShaGameOutcomeEvaluator.GetDiagnostic(blocked));
        Select<ShaRequestOpeningAction>(blocked);
        var capture = Select<ShaCaptureAction>(state, Zero with { TrappedPiece = 100 });
        Assert.NotEqual(P("F2"), capture.Position);
        Assert.Equal(ShaJareOodanStatus.None, _engine.CapturePiece(state, capture).State.JareOodan);
    }

    [Fact]
    public void NoProposalForUnavailableCaptureTargets()
    {
        var state = Fixture("A1 D1 G1", "", true);
        Assert.Equal(ShaGameDiagnostic.PendingCaptureTargetsUnavailable,
            ShaGameOutcomeEvaluator.GetDiagnostic(state));
        AssertStops(state);
    }

    private static T Select<T>(ShaGameState state, ShaHeuristicWeights? weights = null)
        where T : ShaGameAction
    {
        var snapshot = ShaStateInvariantAssertions.Snapshot(state);
        var opponent = new StrategicShaComputerOpponent(weights);
        Assert.False(opponent.TrySelectAction(state, state.CurrentPlayer.Opponent(), out var rejected));
        Assert.Null(rejected);
        Assert.True(opponent.TrySelectAction(state, state.CurrentPlayer, out var action));
        Assert.Equal(snapshot, ShaStateInvariantAssertions.Snapshot(state));
        Assert.Equal(state.CurrentPlayer, action.ActingPlayer);
        return Assert.IsType<T>(action);
    }

    private static void AssertStops(ShaGameState state)
    {
        var opponent = new StrategicShaComputerOpponent();
        Assert.False(opponent.TrySelectAction(state, state.CurrentPlayer, out var action));
        Assert.Null(action);
    }

    private ShaGameState Place(string sequence, ShaGameState? start = null)
    {
        var state = start ?? ShaGameState.CreateNew(PlayerOne);
        foreach (var position in sequence.Split(' '))
        {
            var result = _engine.PlacePiece(state, new ShaPlacementAction(state.CurrentPlayer, P(position)));
            Assert.True(result.IsSuccess);
            state = result.State;
        }
        return state;
    }

    private static ShaPosition P(string position) => ShaPosition.Parse(position);

    // Synthetic post-placement snapshots: unique playable cells, no reserves,
    // missing pieces captured, pending seat matches the player with a line.
    private static ShaGameState Fixture(string own, string other, bool pending = false)
    {
        static IEnumerable<KeyValuePair<ShaPosition, ShaPlayerId>> Pieces(string cells, ShaPlayerId player) =>
            cells.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(cell => KeyValuePair.Create(P(cell), player));

        var board = new ShaBoardState(Pieces(own, PlayerOne).Concat(Pieces(other, PlayerTwo)));
        ShaPlayer Player(ShaPlayerId id) => new(id, 0, ShaPlayer.InitialPieceAllocation - board.GetPieceCount(id));
        return new ShaGameState(board, Player(PlayerOne), Player(PlayerTwo), PlayerOne, PlayerOne,
            pending ? ShaGamePhase.PendingCapture : ShaGamePhase.NormalMovement,
            pendingCapturePlayer: pending ? PlayerOne : null);
    }
}
