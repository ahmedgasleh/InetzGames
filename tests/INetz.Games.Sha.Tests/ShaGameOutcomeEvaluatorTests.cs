using INetz.Games.Sha.Actions;
using INetz.Games.Sha.Board;
using INetz.Games.Sha.Engine;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;
using INetz.Games.Sha.Results;

namespace INetz.Games.Sha.Tests;

public class ShaGameOutcomeEvaluatorTests
{
    private readonly ShaGameEngine _engine = new();

    [Fact]
    public void DoesNotEvaluateMovementLossesDuringPlacementInitialOrPendingCapture()
    {
        var newGame = ShaGameState.CreateNew(ShaPlayerId.PlayerOne);
        var onePiecePlacement = _engine.PlacePiece(
            newGame,
            new ShaPlacementAction(ShaPlayerId.PlayerOne, ShaPosition.Parse("A1")));
        var initialCapture = CreateThreePieceBlockedState(
            ShaPlayerId.PlayerOne,
            ShaGamePhase.InitialCapture);
        var pendingCapture = CreateThreePieceBlockedState(
            ShaPlayerId.PlayerOne,
            ShaGamePhase.PendingCapture);

        Assert.Same(ShaGameOutcome.Ongoing, ShaGameOutcomeEvaluator.Evaluate(newGame));
        Assert.Same(ShaGameOutcome.Ongoing, ShaGameOutcomeEvaluator.Evaluate(onePiecePlacement.State));
        Assert.Same(ShaGameOutcome.Ongoing, ShaGameOutcomeEvaluator.Evaluate(initialCapture));
        Assert.Same(ShaGameOutcome.Ongoing, ShaGameOutcomeEvaluator.Evaluate(pendingCapture));
        Assert.Equal(ShaGamePhase.PendingCapture, pendingCapture.Phase);
        Assert.Equal(ShaPlayerId.PlayerOne, pendingCapture.CurrentPlayer);
    }

    [Theory]
    [InlineData(ShaPlayerId.PlayerOne)]
    [InlineData(ShaPlayerId.PlayerTwo)]
    public void ThreePieceBlockedPlayerLosesAtNormalMovementTurnStart(ShaPlayerId blockedPlayer)
    {
        var state = CreateThreePieceBlockedState(blockedPlayer, ShaGamePhase.NormalMovement);

        var outcome = ShaGameOutcomeEvaluator.Evaluate(state);

        Assert.True(outcome.IsCompleted);
        Assert.Equal(blockedPlayer.Opponent(), outcome.Winner);
        Assert.Equal(blockedPlayer, outcome.Loser);
        Assert.Equal(ShaGameOutcomeReason.ThreePiecesAndNoLegalMove, outcome.Reason);
        Assert.Same(ShaGameOutcome.Ongoing, state.Outcome);
        Assert.Equal(ShaGamePhase.NormalMovement, state.Phase);
    }

    [Fact]
    public void ThreePiecePlayerWithLegalMovementMayContinue()
    {
        var state = CreateState(
            ShaPlayerId.PlayerOne,
            [
                ("A1", ShaPlayerId.PlayerOne),
                ("D1", ShaPlayerId.PlayerOne),
                ("G1", ShaPlayerId.PlayerOne),
                ("A4", ShaPlayerId.PlayerTwo)
            ]);

        Assert.NotEmpty(_engine.GetLegalMovementActions(state));
        Assert.Same(ShaGameOutcome.Ongoing, ShaGameOutcomeEvaluator.Evaluate(state));
    }

    [Fact]
    public void MoreThanThreeBlockedPiecesAwaitDecisionWithoutDiagnostic()
    {
        var state = CreateState(
            ShaPlayerId.PlayerOne,
            [
                ("A1", ShaPlayerId.PlayerOne),
                ("D1", ShaPlayerId.PlayerOne),
                ("G1", ShaPlayerId.PlayerOne),
                ("A7", ShaPlayerId.PlayerOne),
                ("A4", ShaPlayerId.PlayerTwo),
                ("D2", ShaPlayerId.PlayerTwo),
                ("G4", ShaPlayerId.PlayerTwo),
                ("D7", ShaPlayerId.PlayerTwo)
            ]);

        Assert.Empty(_engine.GetLegalMovementActions(state));
        Assert.Same(ShaGameOutcome.Ongoing, ShaGameOutcomeEvaluator.Evaluate(state));
        Assert.Equal(ShaJareOodanStatus.AwaitingDecision, state.JareOodan);
        Assert.Null(ShaGameOutcomeEvaluator.GetDiagnostic(state));
        Assert.Same(ShaGameOutcome.Ongoing, state.Outcome);
        Assert.Equal(ShaPlayerId.PlayerOne, state.CurrentPlayer);
        Assert.Equal(ShaGamePhase.NormalMovement, state.Phase);
    }

    [Fact]
    public void PendingCaptureWithoutOpponentPiecesHasAnUnresolvedDiagnostic()
    {
        var state = CreateState(
            ShaPlayerId.PlayerOne,
            [
                ("A1", ShaPlayerId.PlayerOne),
                ("D1", ShaPlayerId.PlayerOne),
                ("G1", ShaPlayerId.PlayerOne)
            ],
            phase: ShaGamePhase.PendingCapture,
            playerTwoCaptured: ShaPlayer.InitialPieceAllocation);

        Assert.Empty(_engine.GetLegalCapturePositions(state));
        Assert.Equal(
            ShaGameDiagnostic.PendingCaptureTargetsUnavailable,
            ShaGameOutcomeEvaluator.GetDiagnostic(state));
        Assert.Same(ShaGameOutcome.Ongoing, ShaGameOutcomeEvaluator.Evaluate(state));
        Assert.Same(ShaGameOutcome.Ongoing, state.Outcome);
        Assert.Equal(ShaPlayerId.PlayerOne, state.CurrentPlayer);
        Assert.Equal(ShaGamePhase.PendingCapture, state.Phase);
    }

    [Fact]
    public void NonCapturingMoveCompletesGameWhenOpponentHasThreeBlockedPieces()
    {
        var state = CreateState(
            ShaPlayerId.PlayerOne,
            [
                ("D2", ShaPlayerId.PlayerOne),
                ("D3", ShaPlayerId.PlayerOne),
                ("C4", ShaPlayerId.PlayerOne),
                ("E4", ShaPlayerId.PlayerOne),
                ("D5", ShaPlayerId.PlayerOne),
                ("C3", ShaPlayerId.PlayerTwo),
                ("E3", ShaPlayerId.PlayerTwo),
                ("C5", ShaPlayerId.PlayerTwo)
            ]);

        var result = _engine.MovePiece(
            state,
            new ShaMovementAction(
                ShaPlayerId.PlayerOne,
                ShaPosition.Parse("D2"),
                ShaPosition.Parse("D1")));

        Assert.True(result.IsSuccess);
        Assert.Equal(ShaGamePhase.Completed, result.State.Phase);
        Assert.True(result.State.Outcome.IsCompleted);
        Assert.Equal(ShaPlayerId.PlayerOne, result.State.Outcome.Winner);
        Assert.Equal(ShaPlayerId.PlayerTwo, result.State.Outcome.Loser);
        Assert.Equal(
            ShaGameOutcomeReason.ThreePiecesAndNoLegalMove,
            result.State.Outcome.Reason);
        Assert.Equal(ShaPlayerId.PlayerTwo, result.State.CurrentPlayer);
        Assert.Null(result.State.PendingCapturePlayer);
        Assert.Same(ShaGameOutcome.Ongoing, state.Outcome);
        Assert.Equal(ShaGamePhase.NormalMovement, state.Phase);
        AssertPieceConservation(result.State);
    }

    [Fact]
    public void PendingCaptureIsResolvedBeforeCheckingOpponentBlockade()
    {
        var state = CreateCaptureScenario(blockedAfterCapture: true);
        var movement = _engine.MovePiece(
            state,
            new ShaMovementAction(
                ShaPlayerId.PlayerOne,
                ShaPosition.Parse("D2"),
                ShaPosition.Parse("D1")));

        Assert.True(movement.IsSuccess);
        Assert.Equal(ShaGamePhase.PendingCapture, movement.State.Phase);
        Assert.Same(ShaGameOutcome.Ongoing, movement.State.Outcome);
        Assert.Same(ShaGameOutcome.Ongoing, ShaGameOutcomeEvaluator.Evaluate(movement.State));
        Assert.Equal(ShaPlayerId.PlayerOne, movement.State.CurrentPlayer);

        var result = _engine.CapturePiece(
            movement.State,
            new ShaCaptureAction(ShaPlayerId.PlayerOne, ShaPosition.Parse("G7")));

        Assert.True(result.IsSuccess);
        Assert.Equal(ShaGamePhase.Completed, result.State.Phase);
        Assert.Equal(ShaPlayerId.PlayerOne, result.State.Outcome.Winner);
        Assert.Equal(ShaPlayerId.PlayerTwo, result.State.Outcome.Loser);
        Assert.Equal(
            ShaGameOutcomeReason.ThreePiecesAndNoLegalMove,
            result.State.Outcome.Reason);
        Assert.Equal(3, result.State.PlayerTwo.PiecesOnBoard);
        Assert.Equal(1, result.State.PlayerTwo.CapturedPieceCount);
        Assert.Null(result.State.PendingCapturePlayer);
        AssertPieceConservation(result.State);
    }

    [Fact]
    public void CaptureFromFourToThreeContinuesWhenOpponentHasLegalMovement()
    {
        var state = CreateCaptureScenario(blockedAfterCapture: false);
        var movement = _engine.MovePiece(
            state,
            new ShaMovementAction(
                ShaPlayerId.PlayerOne,
                ShaPosition.Parse("D2"),
                ShaPosition.Parse("D1")));
        Assert.Equal(ShaGamePhase.PendingCapture, movement.State.Phase);

        var result = _engine.CapturePiece(
            movement.State,
            new ShaCaptureAction(ShaPlayerId.PlayerOne, ShaPosition.Parse("G7")));

        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.State.PlayerTwo.PiecesOnBoard);
        Assert.Equal(ShaGamePhase.NormalMovement, result.State.Phase);
        Assert.Equal(ShaPlayerId.PlayerTwo, result.State.CurrentPlayer);
        Assert.NotEmpty(_engine.GetLegalMovementActions(result.State));
        Assert.Same(ShaGameOutcome.Ongoing, result.State.Outcome);
        AssertPieceConservation(result.State);
    }

    [Fact]
    public void ThreePiecePlayerCannotJumpEvenWhenOutcomeRemainsOngoing()
    {
        var state = CreateState(
            ShaPlayerId.PlayerOne,
            [
                ("A1", ShaPlayerId.PlayerOne),
                ("D1", ShaPlayerId.PlayerOne),
                ("F2", ShaPlayerId.PlayerOne),
                ("G7", ShaPlayerId.PlayerTwo)
            ]);

        var result = _engine.MovePiece(
            state,
            new ShaMovementAction(
                ShaPlayerId.PlayerOne,
                ShaPosition.Parse("A1"),
                ShaPosition.Parse("G1")));

        Assert.False(result.IsSuccess);
        Assert.Equal(ShaActionError.PositionsNotDirectlyConnected, result.Error);
        Assert.Same(state, result.State);
        Assert.Same(ShaGameOutcome.Ongoing, state.Outcome);
    }

    [Fact]
    public void CompletedOutcomeIsIdempotentAndAllActionsAreUnavailable()
    {
        var outcome = ShaGameOutcome.CreateCompleted(
            ShaPlayerId.PlayerOne,
            ShaGameOutcomeReason.FewerThanThreePieces);
        var state = CreateState(
            ShaPlayerId.PlayerOne,
            [
                ("A1", ShaPlayerId.PlayerOne),
                ("G7", ShaPlayerId.PlayerTwo)
            ],
            phase: ShaGamePhase.Completed,
            outcome: outcome);

        Assert.Same(outcome, ShaGameOutcomeEvaluator.Evaluate(state));
        Assert.Same(outcome, ShaGameOutcomeEvaluator.Evaluate(state));
        Assert.Null(ShaGameOutcomeEvaluator.GetDiagnostic(state));
        Assert.Empty(_engine.GetLegalPlacementPositions(state));
        Assert.Empty(_engine.GetLegalMovementActions(state));
        Assert.Empty(_engine.GetLegalCapturePositions(state));

        AssertRejectedWithCompletedError(
            state,
            _engine.PlacePiece(
                state,
                new ShaPlacementAction(ShaPlayerId.PlayerOne, ShaPosition.Parse("D1"))));
        AssertRejectedWithCompletedError(
            state,
            _engine.MovePiece(
                state,
                new ShaMovementAction(
                    ShaPlayerId.PlayerOne,
                    ShaPosition.Parse("A1"),
                    ShaPosition.Parse("D1"))));
        AssertRejectedWithCompletedError(
            state,
            _engine.CapturePiece(
                state,
                new ShaCaptureAction(ShaPlayerId.PlayerOne, ShaPosition.Parse("G7"))));
        Assert.Same(outcome, state.Outcome);
        Assert.Equal(ShaPlayerId.PlayerTwo, state.Outcome.Loser);
        Assert.Equal(ShaGamePhase.Completed, state.Phase);
        Assert.Equal(ShaPlayerId.PlayerTwo, state.Board.GetOccupant(ShaPosition.Parse("G7")));
    }

    private static ShaGameState CreateThreePieceBlockedState(
        ShaPlayerId blockedPlayer,
        ShaGamePhase phase)
    {
        var opponent = blockedPlayer.Opponent();
        return CreateState(
            blockedPlayer,
            [
                ("A1", blockedPlayer),
                ("D1", blockedPlayer),
                ("G1", blockedPlayer),
                ("A4", opponent),
                ("D2", opponent),
                ("G4", opponent)
            ],
            phase: phase);
    }

    private static ShaGameState CreateCaptureScenario(bool blockedAfterCapture)
    {
        var pieces = new List<(string Position, ShaPlayerId Player)>
        {
            ("A1", ShaPlayerId.PlayerOne),
            ("G1", ShaPlayerId.PlayerOne),
            ("D2", ShaPlayerId.PlayerOne),
            ("C4", ShaPlayerId.PlayerOne),
            ("E4", ShaPlayerId.PlayerOne),
            ("D5", ShaPlayerId.PlayerOne),
            ("C3", ShaPlayerId.PlayerTwo),
            ("E3", ShaPlayerId.PlayerTwo),
            ("C5", ShaPlayerId.PlayerTwo),
            ("G7", ShaPlayerId.PlayerTwo)
        };
        if (blockedAfterCapture)
        {
            pieces.Add(("D3", ShaPlayerId.PlayerOne));
        }

        return CreateState(ShaPlayerId.PlayerOne, pieces);
    }

    private static ShaGameState CreateState(
        ShaPlayerId currentPlayer,
        IEnumerable<(string Position, ShaPlayerId Player)> pieces,
        ShaGamePhase phase = ShaGamePhase.NormalMovement,
        int playerOneCaptured = 0,
        int playerTwoCaptured = 0,
        ShaGameOutcome? outcome = null)
    {
        var board = new ShaBoardState(pieces.Select(
            piece => new KeyValuePair<ShaPosition, ShaPlayerId>(
                ShaPosition.Parse(piece.Position),
                piece.Player)));
        var playerOneOnBoard = board.GetPieceCount(ShaPlayerId.PlayerOne);
        var playerTwoOnBoard = board.GetPieceCount(ShaPlayerId.PlayerTwo);
        ShaPlayerId? pendingCapturePlayer = phase == ShaGamePhase.PendingCapture
            ? currentPlayer
            : null;
        var gameOutcome = outcome
            ?? (phase == ShaGamePhase.Completed
                ? ShaGameOutcome.CreateCompleted(
                    currentPlayer.Opponent(),
                    ShaGameOutcomeReason.FewerThanThreePieces)
                : ShaGameOutcome.Ongoing);

        return new ShaGameState(
            board,
            new ShaPlayer(
                ShaPlayerId.PlayerOne,
                ShaPlayer.InitialPieceAllocation - playerOneOnBoard - playerOneCaptured,
                playerOneCaptured),
            new ShaPlayer(
                ShaPlayerId.PlayerTwo,
                ShaPlayer.InitialPieceAllocation - playerTwoOnBoard - playerTwoCaptured,
                playerTwoCaptured),
            ShaPlayerId.PlayerOne,
            currentPlayer,
            phase,
            pendingCapturePlayer: pendingCapturePlayer,
            outcome: gameOutcome);
    }

    private static void AssertPieceConservation(ShaGameState state)
    {
        foreach (var player in state.Players)
        {
            Assert.Equal(
                ShaPlayer.InitialPieceAllocation,
                player.PiecesNotYetPlaced + player.PiecesOnBoard + player.CapturedPieceCount);
        }
    }

    private static void AssertRejectedWithCompletedError(
        ShaGameState originalState,
        ShaActionResult result)
    {
        Assert.False(result.IsSuccess);
        Assert.Equal(ShaActionError.GameCompleted, result.Error);
        Assert.Same(originalState, result.State);
    }
}
