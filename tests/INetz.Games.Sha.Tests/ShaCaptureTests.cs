using INetz.Games.Sha.Actions;
using INetz.Games.Sha.Board;
using INetz.Games.Sha.Engine;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;
using INetz.Games.Sha.Results;
using INetz.Games.Sha.Rules;

namespace INetz.Games.Sha.Tests;

public class ShaCaptureTests
{
    private static readonly string[] PlacementPlayerOnePositions =
    [
        "A1", "G1", "B2", "F2", "A7", "E4",
        "C5", "D5", "B6", "F6", "D3", "E5"
    ];

    private static readonly string[] PlacementPlayerTwoPositions =
    [
        "D6", "D2", "C3", "E3", "A4", "B4",
        "D1", "F4", "G4", "D7", "G7", "C4"
    ];

    private readonly ShaGameEngine _engine = new();

    [Theory]
    [InlineData(ShaPlayerId.PlayerOne)]
    [InlineData(ShaPlayerId.PlayerTwo)]
    public void BothInitialEntitlementsAreConsumedInFormationOrder(
        ShaPlayerId firstCapturePlayer)
    {
        var state = CreateInitialCaptureState(
            firstCapturePlayer,
            ShaPlayerId.PlayerOne,
            [ShaPlayerId.PlayerOne, ShaPlayerId.PlayerTwo],
            firstCapturePlayer);
        var secondCapturePlayer = firstCapturePlayer.Opponent();
        var firstTarget = firstCapturePlayer == ShaPlayerId.PlayerOne ? "G7" : "A1";

        var firstCapture = _engine.CapturePiece(
            state,
            new ShaCaptureAction(firstCapturePlayer, ShaPosition.Parse(firstTarget)));

        Assert.True(firstCapture.IsSuccess);
        Assert.Equal(ShaGamePhase.InitialCapture, firstCapture.State.Phase);
        Assert.Equal(secondCapturePlayer, firstCapture.State.CurrentPlayer);
        Assert.Null(firstCapture.State.PendingCapturePlayer);
        Assert.True(GetEntitlement(firstCapture.State, firstCapturePlayer).WasUsed);
        Assert.False(GetEntitlement(firstCapture.State, secondCapturePlayer).WasUsed);
        Assert.Equal(firstCapturePlayer, firstCapture.State.FirstFormationPlayer);
        AssertPieceConservation(firstCapture.State);

        var secondTarget = secondCapturePlayer == ShaPlayerId.PlayerOne ? "G7" : "A1";
        var secondCapture = _engine.CapturePiece(
            firstCapture.State,
            new ShaCaptureAction(secondCapturePlayer, ShaPosition.Parse(secondTarget)));

        Assert.True(secondCapture.IsSuccess);
        Assert.Equal(ShaGamePhase.NormalMovement, secondCapture.State.Phase);
        Assert.Equal(firstCapturePlayer, secondCapture.State.CurrentPlayer);
        Assert.All(
            secondCapture.State.InitialCaptureEntitlements,
            entitlement => Assert.True(entitlement.WasUsed));
        Assert.Equal(firstCapturePlayer, secondCapture.State.FirstFormationPlayer);
        AssertPieceConservation(secondCapture.State);

        var reused = _engine.CapturePiece(
            secondCapture.State,
            new ShaCaptureAction(secondCapturePlayer, ShaPosition.Parse(secondTarget)));
        AssertRejectedWithoutChangingState(
            secondCapture.State,
            reused,
            ShaActionError.IncorrectGamePhase);
    }

    [Theory]
    [InlineData(ShaPlayerId.PlayerOne)]
    [InlineData(ShaPlayerId.PlayerTwo)]
    public void SoleInitialEntitlementTransitionsDirectlyToOpponentsMovementTurn(
        ShaPlayerId qualifyingPlayer)
    {
        var state = CreateInitialCaptureState(
            qualifyingPlayer,
            ShaPlayerId.PlayerTwo,
            [qualifyingPlayer],
            qualifyingPlayer);
        var target = qualifyingPlayer == ShaPlayerId.PlayerOne ? "G7" : "A1";

        var result = _engine.CapturePiece(
            state,
            new ShaCaptureAction(qualifyingPlayer, ShaPosition.Parse(target)));

        Assert.True(result.IsSuccess);
        Assert.Equal(ShaGamePhase.NormalMovement, result.State.Phase);
        Assert.Equal(qualifyingPlayer.Opponent(), result.State.CurrentPlayer);
        Assert.True(GetEntitlement(result.State, qualifyingPlayer).WasUsed);
        Assert.False(GetEntitlement(result.State, qualifyingPlayer.Opponent()).WasGranted);
        AssertPieceConservation(result.State);
    }

    [Theory]
    [InlineData(ShaPlayerId.PlayerOne)]
    [InlineData(ShaPlayerId.PlayerTwo)]
    public void FallbackInitialCaptureReturnsMovementToPlacementStarter(
        ShaPlayerId startingPlayer)
    {
        var fallbackPlayer = startingPlayer.Opponent();
        var state = CreateInitialCaptureState(
            fallbackPlayer,
            startingPlayer,
            [],
            firstFormationPlayer: null,
            fallbackPlayer: fallbackPlayer);
        var target = fallbackPlayer == ShaPlayerId.PlayerOne ? "G7" : "A1";

        var result = _engine.CapturePiece(
            state,
            new ShaCaptureAction(fallbackPlayer, ShaPosition.Parse(target)));

        Assert.True(result.IsSuccess);
        Assert.Equal(ShaGamePhase.NormalMovement, result.State.Phase);
        Assert.Equal(startingPlayer, result.State.CurrentPlayer);
        Assert.Null(result.State.FirstFormationPlayer);
        Assert.True(GetEntitlement(result.State, fallbackPlayer).GrantedByFallback);
        Assert.True(GetEntitlement(result.State, fallbackPlayer).WasUsed);
        AssertPieceConservation(result.State);
    }

    [Fact]
    public void InitialEntitlementSurvivesCaptureOfItsFormationPiece()
    {
        var state = CreateInitialCaptureState(
            ShaPlayerId.PlayerOne,
            ShaPlayerId.PlayerOne,
            [ShaPlayerId.PlayerOne, ShaPlayerId.PlayerTwo],
            ShaPlayerId.PlayerOne);

        Assert.Contains(
            new ShaFormation(
                ShaPosition.Parse("C5"),
                ShaPosition.Parse("D5"),
                ShaPosition.Parse("E5")),
            ShaFormationEvaluator.GetCompletedFormations(
                state.Board,
                ShaPlayerId.PlayerTwo));

        var firstCapture = _engine.CapturePiece(
            state,
            new ShaCaptureAction(ShaPlayerId.PlayerOne, ShaPosition.Parse("D5")));

        Assert.True(firstCapture.IsSuccess);
        Assert.DoesNotContain(
            new ShaFormation(
                ShaPosition.Parse("C5"),
                ShaPosition.Parse("D5"),
                ShaPosition.Parse("E5")),
            ShaFormationEvaluator.GetCompletedFormations(
                firstCapture.State.Board,
                ShaPlayerId.PlayerTwo));
        Assert.Equal(ShaGamePhase.InitialCapture, firstCapture.State.Phase);
        Assert.Equal(ShaPlayerId.PlayerTwo, firstCapture.State.CurrentPlayer);
        Assert.True(GetEntitlement(firstCapture.State, ShaPlayerId.PlayerTwo).WasGranted);
        Assert.False(GetEntitlement(firstCapture.State, ShaPlayerId.PlayerTwo).WasUsed);

        var secondCapture = _engine.CapturePiece(
            firstCapture.State,
            new ShaCaptureAction(ShaPlayerId.PlayerTwo, ShaPosition.Parse("A1")));

        Assert.True(secondCapture.IsSuccess);
        Assert.Equal(ShaGamePhase.NormalMovement, secondCapture.State.Phase);
        Assert.True(GetEntitlement(secondCapture.State, ShaPlayerId.PlayerTwo).WasUsed);
        AssertPieceConservation(secondCapture.State);
    }

    [Fact]
    public void CaptureRemovesExactlyOneOpponentAndPreservesTheOriginalState()
    {
        var state = CreateInitialCaptureState(
            ShaPlayerId.PlayerOne,
            ShaPlayerId.PlayerOne,
            [ShaPlayerId.PlayerOne],
            ShaPlayerId.PlayerOne);
        var target = ShaPosition.Parse("G7");
        var originalPieceCount = GetTotalBoardPieces(state);

        var result = _engine.CapturePiece(
            state,
            new ShaCaptureAction(ShaPlayerId.PlayerOne, target));

        Assert.True(result.IsSuccess);
        Assert.Equal(originalPieceCount - 1, GetTotalBoardPieces(result.State));
        Assert.Null(result.State.Board.GetOccupant(target));
        Assert.Equal(ShaPlayerId.PlayerTwo, state.Board.GetOccupant(target));
        Assert.Equal(12, result.State.PlayerOne.PiecesOnBoard);
        Assert.Equal(11, result.State.PlayerTwo.PiecesOnBoard);
        Assert.Equal(0, result.State.PlayerOne.CapturedPieceCount);
        Assert.Equal(1, result.State.PlayerTwo.CapturedPieceCount);
        Assert.False(GetEntitlement(state, ShaPlayerId.PlayerOne).WasUsed);
        Assert.True(GetEntitlement(result.State, ShaPlayerId.PlayerOne).WasUsed);
        Assert.Equal(0, state.PlayerTwo.CapturedPieceCount);
        Assert.Equal(24, GetTotalBoardPieces(state));
        AssertPieceConservation(result.State);
    }

    [Fact]
    public void NormalCaptureClearsPendingStateAndEndsTheCapturersTurn()
    {
        var state = CreateMovementReadyState();
        var move = _engine.MovePiece(
            state,
            new ShaMovementAction(
                ShaPlayerId.PlayerOne,
                ShaPosition.Parse("D5"),
                ShaPosition.Parse("D6")));
        Assert.True(move.IsSuccess);
        Assert.Equal(ShaGamePhase.PendingCapture, move.State.Phase);

        var target = ShaPosition.Parse("G7");
        var pendingBoard = move.State.Board;
        var beforeTargetCount = pendingBoard.GetPieceCount(ShaPlayerId.PlayerTwo);
        var legalTargets = _engine.GetLegalCapturePositions(move.State);
        Assert.Contains(ShaPosition.Parse("C4"), legalTargets);
        Assert.All(legalTargets, position => Assert.Equal(
            ShaPlayerId.PlayerTwo,
            move.State.Board.GetOccupant(position)));
        Assert.All(legalTargets, position => Assert.True(_engine.CapturePiece(
            move.State,
            new ShaCaptureAction(ShaPlayerId.PlayerOne, position)).IsSuccess));

        var result = _engine.CapturePiece(
            move.State,
            new ShaCaptureAction(ShaPlayerId.PlayerOne, target));

        Assert.True(result.IsSuccess);
        Assert.Null(result.State.Board.GetOccupant(target));
        Assert.Equal(ShaPlayerId.PlayerTwo, pendingBoard.GetOccupant(target));
        Assert.Equal(beforeTargetCount - 1,
            result.State.Board.GetPieceCount(ShaPlayerId.PlayerTwo));
        Assert.Equal(move.State.PlayerTwo.CapturedPieceCount + 1,
            result.State.PlayerTwo.CapturedPieceCount);
        Assert.Equal(move.State.PlayerOne.PiecesOnBoard,
            result.State.PlayerOne.PiecesOnBoard);
        Assert.Equal(ShaGamePhase.NormalMovement, result.State.Phase);
        Assert.Null(result.State.PendingCapturePlayer);
        Assert.Equal(ShaPlayerId.PlayerTwo, result.State.CurrentPlayer);
        Assert.Equal(move.State.InitialCaptureEntitlements,
            result.State.InitialCaptureEntitlements);
        Assert.False(result.State.Outcome.IsCompleted);
        AssertPieceConservation(result.State);

        var immediateMove = _engine.MovePiece(
            result.State,
            new ShaMovementAction(
                ShaPlayerId.PlayerOne,
                ShaPosition.Parse("D6"),
                ShaPosition.Parse("D5")));
        AssertRejectedWithoutChangingState(
            result.State,
            immediateMove,
            ShaActionError.WrongPlayer);

        var immediateCapture = _engine.CapturePiece(
            result.State,
            new ShaCaptureAction(ShaPlayerId.PlayerOne, ShaPosition.Parse("D7")));
        AssertRejectedWithoutChangingState(
            result.State,
            immediateCapture,
            ShaActionError.IncorrectGamePhase);
    }

    [Fact]
    public void CaptureQueriesReturnAllOpponentPiecesInReadOnlyBoardOrder()
    {
        var state = CreateInitialCaptureState(
            ShaPlayerId.PlayerOne,
            ShaPlayerId.PlayerOne,
            [ShaPlayerId.PlayerOne],
            ShaPlayerId.PlayerOne);

        var positions = _engine.GetLegalCapturePositions(state);

        Assert.Equal(
            new[] { "E4", "F4", "G4", "C5", "D5", "E5", "B6", "D6", "F6", "A7", "D7", "G7" },
            positions.Select(position => position.ToString()));
        Assert.DoesNotContain(ShaPosition.Parse("A1"), positions);
        Assert.Contains(ShaPosition.Parse("D5"), positions);
        Assert.Equal(24, GetTotalBoardPieces(state));
        Assert.Equal(0, state.PlayerTwo.CapturedPieceCount);

        foreach (var position in positions)
        {
            Assert.True(_engine.CapturePiece(
                state,
                new ShaCaptureAction(ShaPlayerId.PlayerOne, position)).IsSuccess);
        }

        var mutableView = Assert.IsAssignableFrom<IList<ShaPosition>>(positions);
        Assert.Throws<NotSupportedException>(() => mutableView[0] = ShaPosition.Parse("A1"));
    }

    [Fact]
    public void CaptureQueriesReturnNoTargetsOutsideAnEligibleCapturePhase()
    {
        var placement = ShaGameState.CreateNew(ShaPlayerId.PlayerOne);
        var unentitledInitial = CreateInitialCaptureState(
            ShaPlayerId.PlayerOne,
            ShaPlayerId.PlayerOne,
            []);
        var normalMovement = CreateMovementReadyState();
        var completed = CreateCompletedState();

        Assert.Empty(_engine.GetLegalCapturePositions(placement));
        Assert.Empty(_engine.GetLegalCapturePositions(unentitledInitial));
        Assert.Empty(_engine.GetLegalCapturePositions(normalMovement));
        Assert.Empty(_engine.GetLegalCapturePositions(completed));
    }

    [Fact]
    public void CaptureQueriesReturnNoTargetsWhenOpponentHasNoPiecesWithoutSkippingTurn()
    {
        var state = CreatePendingCaptureStateWithoutOpponentPieces();

        Assert.Empty(_engine.GetLegalCapturePositions(state));
        var result = _engine.CapturePiece(
            state,
            new ShaCaptureAction(ShaPlayerId.PlayerOne, ShaPosition.Parse("B2")));

        AssertRejectedWithoutChangingState(
            state,
            result,
            ShaActionError.NoAvailableCaptureTarget);
        Assert.Equal(ShaPlayerId.PlayerOne, result.State.CurrentPlayer);
        Assert.Equal(ShaGamePhase.PendingCapture, result.State.Phase);
        Assert.False(result.State.Outcome.IsCompleted);
    }

    [Theory]
    [InlineData(ShaPlayerId.PlayerOne)]
    [InlineData(ShaPlayerId.PlayerTwo)]
    public void CaptureBelowThreeCompletesTheGameForEitherCapturingPlayer(
        ShaPlayerId capturingPlayer)
    {
        var losingPlayer = capturingPlayer.Opponent();
        var board = new ShaBoardState(
        [
            Entry("C5", capturingPlayer),
            Entry("D5", capturingPlayer),
            Entry("E5", capturingPlayer),
            Entry("A1", losingPlayer),
            Entry("D1", losingPlayer),
            Entry("G1", losingPlayer)
        ]);
        var state = new ShaGameState(
            board,
            new ShaPlayer(ShaPlayerId.PlayerOne, 9),
            new ShaPlayer(ShaPlayerId.PlayerTwo, 9),
            ShaPlayerId.PlayerOne,
            capturingPlayer,
            ShaGamePhase.PendingCapture,
            pendingCapturePlayer: capturingPlayer);

        var result = _engine.CapturePiece(
            state,
            new ShaCaptureAction(capturingPlayer, ShaPosition.Parse("A1")));

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.State.GetPlayer(losingPlayer).PiecesOnBoard);
        Assert.Equal(1, result.State.GetPlayer(losingPlayer).CapturedPieceCount);
        Assert.True(result.State.Outcome.IsCompleted);
        Assert.Equal(capturingPlayer, result.State.Outcome.Winner);
        Assert.Equal(losingPlayer, result.State.Outcome.Loser);
        Assert.Equal(
            ShaGameOutcomeReason.FewerThanThreePieces,
            result.State.Outcome.Reason);
        Assert.Equal(ShaGamePhase.Completed, result.State.Phase);
        Assert.Equal(losingPlayer, result.State.CurrentPlayer);
        Assert.Null(result.State.PendingCapturePlayer);
        Assert.Equal(losingPlayer, state.Board.GetOccupant(ShaPosition.Parse("A1")));
        Assert.Null(result.State.Board.GetOccupant(ShaPosition.Parse("A1")));
        AssertPieceConservation(result.State);
    }

    [Theory]
    [InlineData(ShaActionError.NoCaptureEntitlement)]
    [InlineData(ShaActionError.CaptureTargetNotOpponent)]
    [InlineData(ShaActionError.InvalidOrNonPlayablePosition)]
    public void RejectsInvalidInitialCaptureTargetsWithoutChangingState(
        ShaActionError expectedError)
    {
        var state = CreateInitialCaptureState(
            ShaPlayerId.PlayerOne,
            ShaPlayerId.PlayerOne,
            expectedError == ShaActionError.NoCaptureEntitlement
                ? []
                : [ShaPlayerId.PlayerOne],
            expectedError == ShaActionError.NoCaptureEntitlement
                ? null
                : ShaPlayerId.PlayerOne);
        var position = expectedError switch
        {
            ShaActionError.CaptureTargetNotOpponent => "A1",
            ShaActionError.InvalidOrNonPlayablePosition => "D4",
            _ => "G7"
        };

        var result = _engine.CapturePiece(
            state,
            new ShaCaptureAction(ShaPlayerId.PlayerOne, ShaPosition.Parse(position)));

        AssertRejectedWithoutChangingState(state, result, expectedError);
    }

    [Fact]
    public void RejectsCaptureByWrongPlayerDuringInitialCapture()
    {
        var state = CreateInitialCaptureState(
            ShaPlayerId.PlayerOne,
            ShaPlayerId.PlayerOne,
            [ShaPlayerId.PlayerOne],
            ShaPlayerId.PlayerOne);

        var result = _engine.CapturePiece(
            state,
            new ShaCaptureAction(ShaPlayerId.PlayerTwo, ShaPosition.Parse("A1")));

        AssertRejectedWithoutChangingState(state, result, ShaActionError.WrongPlayer);
    }

    [Fact]
    public void RejectsReuseOfAConsumedInitialEntitlement()
    {
        var state = CreateInitialCaptureState(
            ShaPlayerId.PlayerOne,
            ShaPlayerId.PlayerOne,
            [ShaPlayerId.PlayerOne],
            ShaPlayerId.PlayerOne,
            usedPlayers: [ShaPlayerId.PlayerOne]);

        var result = _engine.CapturePiece(
            state,
            new ShaCaptureAction(ShaPlayerId.PlayerOne, ShaPosition.Parse("G7")));

        AssertRejectedWithoutChangingState(state, result, ShaActionError.NoCaptureEntitlement);
    }

    [Fact]
    public void RejectsCaptureDuringPlacementNormalMovementAndAfterCompletion()
    {
        var placement = ShaGameState.CreateNew(ShaPlayerId.PlayerOne);
        var movement = CreateMovementReadyState();
        var completed = CreateCompletedState();

        AssertRejectedWithoutChangingState(
            placement,
            _engine.CapturePiece(
                placement,
                new ShaCaptureAction(ShaPlayerId.PlayerOne, ShaPosition.Parse("A1"))),
            ShaActionError.IncorrectGamePhase);
        AssertRejectedWithoutChangingState(
            movement,
            _engine.CapturePiece(
                movement,
                new ShaCaptureAction(ShaPlayerId.PlayerOne, ShaPosition.Parse("G7"))),
            ShaActionError.IncorrectGamePhase);
        AssertRejectedWithoutChangingState(
            completed,
            _engine.CapturePiece(
                completed,
                new ShaCaptureAction(ShaPlayerId.PlayerOne, ShaPosition.Parse("G7"))),
            ShaActionError.GameCompleted);
    }

    [Fact]
    public void RejectsCaptureOfAnEmptyPosition()
    {
        var state = CreateInitialCaptureState(
            ShaPlayerId.PlayerOne,
            ShaPlayerId.PlayerOne,
            [ShaPlayerId.PlayerOne, ShaPlayerId.PlayerTwo],
            ShaPlayerId.PlayerOne);
        var firstCapture = _engine.CapturePiece(
            state,
            new ShaCaptureAction(ShaPlayerId.PlayerOne, ShaPosition.Parse("G7")));

        var result = _engine.CapturePiece(
            firstCapture.State,
            new ShaCaptureAction(ShaPlayerId.PlayerTwo, ShaPosition.Parse("G7")));

        AssertRejectedWithoutChangingState(
            firstCapture.State,
            result,
            ShaActionError.EmptyCapturePosition);
    }

    [Fact]
    public void RecurringFormationAllowsAnotherCaptureAfterTheOpponentsLegalTurn()
    {
        var state = CreateMovementReadyState();
        var firstMove = _engine.MovePiece(
            state,
            new ShaMovementAction(
                ShaPlayerId.PlayerOne,
                ShaPosition.Parse("D5"),
                ShaPosition.Parse("D6")));
        Assert.Equal(ShaGamePhase.PendingCapture, firstMove.State.Phase);
        Assert.Contains(
            new ShaFormation(
                ShaPosition.Parse("B6"),
                ShaPosition.Parse("D6"),
                ShaPosition.Parse("F6")),
            ShaFormationEvaluator.GetCompletedFormations(
                firstMove.State.Board,
                ShaPlayerId.PlayerOne));

        var firstCapture = _engine.CapturePiece(
            firstMove.State,
            new ShaCaptureAction(ShaPlayerId.PlayerOne, ShaPosition.Parse("G7")));
        Assert.Equal(ShaGamePhase.NormalMovement, firstCapture.State.Phase);
        Assert.Equal(ShaPlayerId.PlayerTwo, firstCapture.State.CurrentPlayer);

        var opponentMove = _engine.MovePiece(
            firstCapture.State,
            new ShaMovementAction(
                ShaPlayerId.PlayerTwo,
                ShaPosition.Parse("D7"),
                ShaPosition.Parse("G7")));
        Assert.True(opponentMove.IsSuccess);
        Assert.Equal(ShaPlayerId.PlayerOne, opponentMove.State.CurrentPlayer);
        Assert.Equal(ShaGamePhase.NormalMovement, opponentMove.State.Phase);

        var restoredMove = _engine.MovePiece(
            opponentMove.State,
            new ShaMovementAction(
                ShaPlayerId.PlayerOne,
                ShaPosition.Parse("D6"),
                ShaPosition.Parse("D5")));
        Assert.True(restoredMove.IsSuccess);
        Assert.Equal(ShaGamePhase.PendingCapture, restoredMove.State.Phase);
        Assert.Contains(
            new ShaFormation(
                ShaPosition.Parse("C5"),
                ShaPosition.Parse("D5"),
                ShaPosition.Parse("E5")),
            ShaFormationEvaluator.GetCompletedFormations(
                restoredMove.State.Board,
                ShaPlayerId.PlayerOne));

        var secondCapture = _engine.CapturePiece(
            restoredMove.State,
            new ShaCaptureAction(ShaPlayerId.PlayerOne, ShaPosition.Parse("A4")));

        Assert.True(secondCapture.IsSuccess);
        Assert.Equal(ShaGamePhase.NormalMovement, secondCapture.State.Phase);
        Assert.Equal(ShaPlayerId.PlayerTwo, secondCapture.State.CurrentPlayer);
        Assert.Equal(3, secondCapture.State.PlayerTwo.CapturedPieceCount);
        Assert.False(secondCapture.State.Outcome.IsCompleted);
        AssertPieceConservation(secondCapture.State);
    }

    [Fact]
    public void OpponentCanFormAndCaptureTheStrategicPieceThatDisruptsRecurringFormation()
    {
        var state = CreateMovementReadyState();
        var firstMove = _engine.MovePiece(
            state,
            new ShaMovementAction(
                ShaPlayerId.PlayerOne,
                ShaPosition.Parse("D5"),
                ShaPosition.Parse("D6")));
        var firstCapture = _engine.CapturePiece(
            firstMove.State,
            new ShaCaptureAction(ShaPlayerId.PlayerOne, ShaPosition.Parse("G7")));

        var opponentMillMove = _engine.MovePiece(
            firstCapture.State,
            new ShaMovementAction(
                ShaPlayerId.PlayerTwo,
                ShaPosition.Parse("D2"),
                ShaPosition.Parse("D3")));
        Assert.True(opponentMillMove.IsSuccess);
        Assert.Equal(ShaGamePhase.PendingCapture, opponentMillMove.State.Phase);
        Assert.Contains(
            new ShaFormation(
                ShaPosition.Parse("C3"),
                ShaPosition.Parse("D3"),
                ShaPosition.Parse("E3")),
            ShaFormationEvaluator.GetCompletedFormations(
                opponentMillMove.State.Board,
                ShaPlayerId.PlayerTwo));

        var disruptionCapture = _engine.CapturePiece(
            opponentMillMove.State,
            new ShaCaptureAction(ShaPlayerId.PlayerTwo, ShaPosition.Parse("D6")));

        Assert.True(disruptionCapture.IsSuccess);
        Assert.Null(disruptionCapture.State.Board.GetOccupant(ShaPosition.Parse("D6")));
        Assert.Equal(ShaGamePhase.NormalMovement, disruptionCapture.State.Phase);
        Assert.Equal(ShaPlayerId.PlayerOne, disruptionCapture.State.CurrentPlayer);
        Assert.False(disruptionCapture.State.Outcome.IsCompleted);
        Assert.Equal(2, disruptionCapture.State.PlayerOne.CapturedPieceCount);

        var cannotRestore = _engine.MovePiece(
            disruptionCapture.State,
            new ShaMovementAction(
                ShaPlayerId.PlayerOne,
                ShaPosition.Parse("D6"),
                ShaPosition.Parse("D5")));
        AssertRejectedWithoutChangingState(
            disruptionCapture.State,
            cannotRestore,
            ShaActionError.EmptySourcePosition);
        Assert.Equal(ShaGamePhase.NormalMovement, disruptionCapture.State.Phase);
        Assert.False(disruptionCapture.State.Outcome.IsCompleted);
        AssertPieceConservation(disruptionCapture.State);
    }

    private ShaGameState CreateMovementReadyState()
    {
        var state = ShaGameState.CreateNew(ShaPlayerId.PlayerOne);
        for (var index = 0; index < PlacementPlayerOnePositions.Length; index++)
        {
            state = RequireSuccess(_engine.PlacePiece(
                state,
                new ShaPlacementAction(
                    ShaPlayerId.PlayerOne,
                    ShaPosition.Parse(PlacementPlayerOnePositions[index]))));
            state = RequireSuccess(_engine.PlacePiece(
                state,
                new ShaPlacementAction(
                    ShaPlayerId.PlayerTwo,
                    ShaPosition.Parse(PlacementPlayerTwoPositions[index]))));
        }

        Assert.Equal(ShaGamePhase.InitialCapture, state.Phase);
        Assert.Equal(ShaPlayerId.PlayerOne, state.CurrentPlayer);
        Assert.Equal(ShaPlayerId.PlayerOne, state.FirstFormationPlayer);
        Assert.All(state.InitialCaptureEntitlements, entitlement => Assert.True(entitlement.WasGranted));

        state = RequireSuccess(_engine.CapturePiece(
            state,
            new ShaCaptureAction(ShaPlayerId.PlayerOne, ShaPosition.Parse("D6"))));
        Assert.Equal(ShaGamePhase.InitialCapture, state.Phase);
        Assert.Equal(ShaPlayerId.PlayerTwo, state.CurrentPlayer);

        state = RequireSuccess(_engine.CapturePiece(
            state,
            new ShaCaptureAction(ShaPlayerId.PlayerTwo, ShaPosition.Parse("D3"))));
        Assert.Equal(ShaGamePhase.NormalMovement, state.Phase);
        Assert.Equal(ShaPlayerId.PlayerOne, state.CurrentPlayer);
        Assert.Equal(1, state.PlayerOne.CapturedPieceCount);
        Assert.Equal(1, state.PlayerTwo.CapturedPieceCount);
        AssertPieceConservation(state);
        return state;
    }

    private static ShaGameState CreateInitialCaptureState(
        ShaPlayerId currentPlayer,
        ShaPlayerId startingPlayer,
        IReadOnlyCollection<ShaPlayerId> formedPlayers,
        ShaPlayerId? firstFormationPlayer = null,
        ShaPlayerId? fallbackPlayer = null,
        IReadOnlyCollection<ShaPlayerId>? usedPlayers = null)
    {
        var board = new ShaBoardState(ShaBoardDefinition.PlayablePositions
            .Select((position, index) => Entry(
                position,
                index < ShaPlayer.InitialPieceAllocation
                    ? ShaPlayerId.PlayerOne
                    : ShaPlayerId.PlayerTwo)));

        return new ShaGameState(
            board,
            new ShaPlayer(ShaPlayerId.PlayerOne, piecesNotYetPlaced: 0),
            new ShaPlayer(ShaPlayerId.PlayerTwo, piecesNotYetPlaced: 0),
            startingPlayer,
            currentPlayer,
            ShaGamePhase.InitialCapture,
            CreateEntitlements(formedPlayers, firstFormationPlayer, fallbackPlayer, usedPlayers));
    }

    private static ShaInitialCaptureEntitlement[] CreateEntitlements(
        IReadOnlyCollection<ShaPlayerId> formedPlayers,
        ShaPlayerId? firstFormationPlayer,
        ShaPlayerId? fallbackPlayer,
        IReadOnlyCollection<ShaPlayerId>? usedPlayers)
    {
        return
        [
            CreateEntitlement(ShaPlayerId.PlayerOne),
            CreateEntitlement(ShaPlayerId.PlayerTwo)
        ];

        ShaInitialCaptureEntitlement CreateEntitlement(ShaPlayerId playerId)
        {
            var formed = formedPlayers.Contains(playerId);
            var fallback = fallbackPlayer == playerId;
            return new ShaInitialCaptureEntitlement(
                playerId,
                formedDuringPlacement: formed,
                formedFirstDuringPlacement: firstFormationPlayer == playerId,
                wasGranted: formed || fallback,
                grantedByFallback: fallback,
                wasUsed: usedPlayers?.Contains(playerId) == true);
        }
    }

    private static ShaGameState CreatePendingCaptureStateWithoutOpponentPieces()
    {
        var board = new ShaBoardState(
        [
            Entry("A1", ShaPlayerId.PlayerOne),
            Entry("D1", ShaPlayerId.PlayerOne),
            Entry("G1", ShaPlayerId.PlayerOne)
        ]);

        return new ShaGameState(
            board,
            new ShaPlayer(ShaPlayerId.PlayerOne, piecesNotYetPlaced: 9),
            new ShaPlayer(
                ShaPlayerId.PlayerTwo,
                piecesNotYetPlaced: 0,
                capturedPieceCount: ShaPlayer.InitialPieceAllocation),
            ShaPlayerId.PlayerOne,
            ShaPlayerId.PlayerOne,
            ShaGamePhase.PendingCapture,
            pendingCapturePlayer: ShaPlayerId.PlayerOne);
    }

    private static ShaGameState CreateCompletedState()
    {
        var board = new ShaBoardState(
        [
            Entry("A1", ShaPlayerId.PlayerOne),
            Entry("G7", ShaPlayerId.PlayerTwo)
        ]);

        return new ShaGameState(
            board,
            new ShaPlayer(ShaPlayerId.PlayerOne, piecesNotYetPlaced: 11),
            new ShaPlayer(ShaPlayerId.PlayerTwo, piecesNotYetPlaced: 11),
            ShaPlayerId.PlayerOne,
            ShaPlayerId.PlayerOne,
            ShaGamePhase.Completed,
            outcome: ShaGameOutcome.CreateCompleted(
                ShaPlayerId.PlayerOne,
                ShaGameOutcomeReason.FewerThanThreePieces));
    }

    private static ShaInitialCaptureEntitlement GetEntitlement(
        ShaGameState state,
        ShaPlayerId playerId)
    {
        return state.InitialCaptureEntitlements.Single(entitlement => entitlement.PlayerId == playerId);
    }

    private static ShaGameState RequireSuccess(ShaActionResult result)
    {
        Assert.True(result.IsSuccess, $"Expected action success but received {result.Error}.");
        return result.State;
    }

    private static KeyValuePair<ShaPosition, ShaPlayerId> Entry(
        string position,
        ShaPlayerId playerId)
    {
        return Entry(ShaPosition.Parse(position), playerId);
    }

    private static KeyValuePair<ShaPosition, ShaPlayerId> Entry(
        ShaPosition position,
        ShaPlayerId playerId)
    {
        return new KeyValuePair<ShaPosition, ShaPlayerId>(position, playerId);
    }

    private static int GetTotalBoardPieces(ShaGameState state)
    {
        return state.Board.GetPieceCount(ShaPlayerId.PlayerOne)
            + state.Board.GetPieceCount(ShaPlayerId.PlayerTwo);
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

    private static void AssertRejectedWithoutChangingState(
        ShaGameState originalState,
        ShaActionResult result,
        ShaActionError expectedError)
    {
        Assert.False(result.IsSuccess);
        Assert.Equal(expectedError, result.Error);
        Assert.Same(originalState, result.State);
        Assert.Same(originalState.Board, result.State.Board);
        Assert.Same(originalState.PlayerOne, result.State.PlayerOne);
        Assert.Same(originalState.PlayerTwo, result.State.PlayerTwo);
        Assert.Equal(originalState.StartingPlayer, result.State.StartingPlayer);
        Assert.Equal(originalState.CurrentPlayer, result.State.CurrentPlayer);
        Assert.Equal(originalState.Phase, result.State.Phase);
        Assert.Equal(originalState.PendingCapturePlayer, result.State.PendingCapturePlayer);
        Assert.Same(originalState.Outcome, result.State.Outcome);
        Assert.Equal(originalState.InitialCaptureEntitlements, result.State.InitialCaptureEntitlements);
    }
}
