using INetz.Games.Sha.Actions;
using INetz.Games.Sha.Board;
using INetz.Games.Sha.Engine;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;
using INetz.Games.Sha.Results;
using INetz.Games.Sha.Rules;

namespace INetz.Games.Sha.Tests;

public class ShaMovementTests
{
    private static readonly string[] DoubleFormationPlayerOnePositions =
    [
        "C5", "E5", "B6", "F6", "D5",
        "A1", "G1", "B2", "F2", "E3", "A7", "G7"
    ];

    private static readonly string[] DoubleFormationPlayerTwoPositions =
    [
        "D1", "D2", "C3", "D3", "A4", "B4",
        "C4", "E4", "F4", "G4", "D7"
    ];

    private static readonly string[] DoubleFormationAfterCapturePlayerTwoPositions =
    [
        "D1", "D2", "C3", "A4", "B4",
        "C4", "E4", "F4", "G4", "D7"
    ];

    private readonly ShaGameEngine _engine = new();

    [Theory]
    [InlineData("A1", "D1")]
    [InlineData("A1", "A4")]
    public void ExecutesDirectHorizontalAndVerticalMovementAcrossLightSquares(
        string source,
        string destination)
    {
        var state = CreateState(
        [
            ("A1", ShaPlayerId.PlayerOne),
            ("C3", ShaPlayerId.PlayerTwo),
            ("C5", ShaPlayerId.PlayerTwo),
            ("E5", ShaPlayerId.PlayerTwo)
        ]);

        var result = _engine.MovePiece(
            state,
            new ShaMovementAction(
                ShaPlayerId.PlayerOne,
                ShaPosition.Parse(source),
                ShaPosition.Parse(destination)));

        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
        Assert.Null(result.State.Board.GetOccupant(ShaPosition.Parse(source)));
        Assert.Equal(ShaPlayerId.PlayerOne, result.State.Board.GetOccupant(ShaPosition.Parse(destination)));
        Assert.Equal(1, result.State.Board.GetPieceCount(ShaPlayerId.PlayerOne));
        Assert.Equal(state.PlayerOne.PiecesNotYetPlaced, result.State.PlayerOne.PiecesNotYetPlaced);
        Assert.Equal(state.PlayerOne.CapturedPieceCount, result.State.PlayerOne.CapturedPieceCount);
        Assert.Equal(ShaGamePhase.NormalMovement, result.State.Phase);
        Assert.Equal(ShaPlayerId.PlayerTwo, result.State.CurrentPlayer);
        Assert.Null(result.State.PendingCapturePlayer);

        Assert.Equal(ShaPlayerId.PlayerOne, state.Board.GetOccupant(ShaPosition.Parse(source)));
        Assert.Null(state.Board.GetOccupant(ShaPosition.Parse(destination)));
    }

    [Fact]
    public void RejectsWrongPlayerAndMovingAnotherPlayersPiece()
    {
        var state = CreateState(
            [
                ("A1", ShaPlayerId.PlayerOne),
                ("G7", ShaPlayerId.PlayerTwo)
            ]);

        var wrongTurn = _engine.MovePiece(
            state,
            new ShaMovementAction(
                ShaPlayerId.PlayerTwo,
                ShaPosition.Parse("G7"),
                ShaPosition.Parse("D7")));
        var otherPiece = _engine.MovePiece(
            state,
            new ShaMovementAction(
                ShaPlayerId.PlayerOne,
                ShaPosition.Parse("G7"),
                ShaPosition.Parse("G4")));

        AssertRejectedWithoutChangingState(state, wrongTurn, ShaActionError.WrongPlayer);
        AssertRejectedWithoutChangingState(
            state,
            otherPiece,
            ShaActionError.SourcePieceNotOwnedByActingPlayer);
    }

    [Fact]
    public void RejectsMovingFromAnEmptyPosition()
    {
        var state = CreateState([("G7", ShaPlayerId.PlayerTwo)]);

        var result = _engine.MovePiece(
            state,
            new ShaMovementAction(
                ShaPlayerId.PlayerOne,
                ShaPosition.Parse("A1"),
                ShaPosition.Parse("D1")));

        AssertRejectedWithoutChangingState(state, result, ShaActionError.EmptySourcePosition);
    }

    [Fact]
    public void RejectsMovingToAnOccupiedPosition()
    {
        var state = CreateState(
        [
            ("A1", ShaPlayerId.PlayerOne),
            ("D1", ShaPlayerId.PlayerTwo)
        ]);

        var result = _engine.MovePiece(
            state,
            new ShaMovementAction(
                ShaPlayerId.PlayerOne,
                ShaPosition.Parse("A1"),
                ShaPosition.Parse("D1")));

        AssertRejectedWithoutChangingState(state, result, ShaActionError.OccupiedPosition);
    }

    [Theory]
    [InlineData("D4", "A1")]
    [InlineData("A1", "D4")]
    public void RejectsNonPlayableMovementEndpoints(string source, string destination)
    {
        var state = CreateState([("A1", ShaPlayerId.PlayerOne)]);

        var result = _engine.MovePiece(
            state,
            new ShaMovementAction(
                ShaPlayerId.PlayerOne,
                ShaPosition.Parse(source),
                ShaPosition.Parse(destination)));

        AssertRejectedWithoutChangingState(
            state,
            result,
            ShaActionError.InvalidOrNonPlayablePosition);
    }

    [Fact]
    public void RejectsMovingToTheSamePosition()
    {
        var state = CreateState([("A1", ShaPlayerId.PlayerOne)]);

        var result = _engine.MovePiece(
            state,
            new ShaMovementAction(
                ShaPlayerId.PlayerOne,
                ShaPosition.Parse("A1"),
                ShaPosition.Parse("A1")));

        AssertRejectedWithoutChangingState(state, result, ShaActionError.SamePosition);
    }

    [Theory]
    [InlineData("A1", "B2")]
    [InlineData("A1", "G1")]
    [InlineData("D3", "D5")]
    public void RejectsDiagonalJumpAndCentreCrossing(
        string source,
        string destination)
    {
        var state = CreateState([(source, ShaPlayerId.PlayerOne)]);

        var result = _engine.MovePiece(
            state,
            new ShaMovementAction(
                ShaPlayerId.PlayerOne,
                ShaPosition.Parse(source),
                ShaPosition.Parse(destination)));

        AssertRejectedWithoutChangingState(
            state,
            result,
            ShaActionError.PositionsNotDirectlyConnected);
    }

    [Fact]
    public void RejectsJumpingOverAnOccupiedPlayablePosition()
    {
        var state = CreateState(
        [
            ("A1", ShaPlayerId.PlayerOne),
            ("D1", ShaPlayerId.PlayerTwo)
        ]);

        var result = _engine.MovePiece(
            state,
            new ShaMovementAction(
                ShaPlayerId.PlayerOne,
                ShaPosition.Parse("A1"),
                ShaPosition.Parse("G1")));

        AssertRejectedWithoutChangingState(
            state,
            result,
            ShaActionError.PositionsNotDirectlyConnected);
    }

    [Theory]
    [InlineData(ShaGamePhase.Placement, ShaActionError.IncorrectGamePhase)]
    [InlineData(ShaGamePhase.InitialCapture, ShaActionError.IncorrectGamePhase)]
    [InlineData(ShaGamePhase.PendingCapture, ShaActionError.CapturePending)]
    [InlineData(ShaGamePhase.Completed, ShaActionError.GameCompleted)]
    public void RejectsMovementOutsideNormalMovementPhase(
        ShaGamePhase phase,
        ShaActionError expectedError)
    {
        var state = CreateState(
            [("A1", ShaPlayerId.PlayerOne)],
            phase: phase);

        var result = _engine.MovePiece(
            state,
            new ShaMovementAction(
                ShaPlayerId.PlayerOne,
                ShaPosition.Parse("A1"),
                ShaPosition.Parse("D1")));

        AssertRejectedWithoutChangingState(state, result, expectedError);
    }

    [Theory]
    [InlineData("A4", "A1", "D1", "G1")]
    [InlineData("B4", "A4", "A1", "A7")]
    [InlineData("D1", "D2", "B2", "F2")]
    [InlineData("A4", "B4", "B2", "B6")]
    [InlineData("D2", "D3", "C3", "E3")]
    [InlineData("B4", "C4", "C3", "C5")]
    [InlineData("E3", "D3", "D1", "D2")]
    [InlineData("B2", "B4", "A4", "C4")]
    public void NewFormationCreatesPendingCapture(
        string source,
        string destination,
        string firstFormationPosition,
        string secondFormationPosition)
    {
        var state = CreateState(
        [
            (source, ShaPlayerId.PlayerOne),
            (firstFormationPosition, ShaPlayerId.PlayerOne),
            (secondFormationPosition, ShaPlayerId.PlayerOne)
        ]);

        var result = _engine.MovePiece(
            state,
            new ShaMovementAction(
                ShaPlayerId.PlayerOne,
                ShaPosition.Parse(source),
                ShaPosition.Parse(destination)));

        Assert.True(result.IsSuccess);
        Assert.Equal(ShaGamePhase.PendingCapture, result.State.Phase);
        Assert.Equal(ShaPlayerId.PlayerOne, result.State.CurrentPlayer);
        Assert.Equal(ShaPlayerId.PlayerOne, result.State.PendingCapturePlayer);
        Assert.Equal(
            state.Board.GetPieceCount(ShaPlayerId.PlayerOne),
            result.State.Board.GetPieceCount(ShaPlayerId.PlayerOne));
        Assert.Equal(state.PlayerOne.PiecesNotYetPlaced, result.State.PlayerOne.PiecesNotYetPlaced);
        Assert.Equal(state.PlayerOne.CapturedPieceCount, result.State.PlayerOne.CapturedPieceCount);
        Assert.DoesNotContain(ShaPosition.Parse(destination), result.State.Board.GetEmptyPositions());
        Assert.Equal(
            ShaPlayerId.PlayerOne,
            result.State.Board.GetOccupant(ShaPosition.Parse(destination)));
        Assert.Equal(
            ShaPlayerId.PlayerOne,
            state.Board.GetOccupant(ShaPosition.Parse(source)));
        Assert.Null(state.Board.GetOccupant(ShaPosition.Parse(destination)));
    }

    [Fact]
    public void BreakingAFormationWithoutCreatingAnotherEndsTheTurn()
    {
        var state = CreateState(
        [
            ("C5", ShaPlayerId.PlayerOne),
            ("D5", ShaPlayerId.PlayerOne),
            ("E5", ShaPlayerId.PlayerOne),
            ("A1", ShaPlayerId.PlayerTwo),
            ("D1", ShaPlayerId.PlayerTwo),
            ("G1", ShaPlayerId.PlayerTwo)
        ]);

        var result = _engine.MovePiece(
            state,
            new ShaMovementAction(
                ShaPlayerId.PlayerOne,
                ShaPosition.Parse("D5"),
                ShaPosition.Parse("D6")));

        Assert.Equal(ShaGamePhase.NormalMovement, result.State.Phase);
        Assert.Null(result.State.PendingCapturePlayer);
        Assert.Equal(ShaPlayerId.PlayerTwo, result.State.CurrentPlayer);
        Assert.Empty(ShaFormationEvaluator.GetCompletedFormations(
            result.State.Board,
            ShaPlayerId.PlayerOne));

        var consecutiveMove = _engine.MovePiece(
            result.State,
            new ShaMovementAction(
                ShaPlayerId.PlayerOne,
                ShaPosition.Parse("D6"),
                ShaPosition.Parse("D5")));
        AssertRejectedWithoutChangingState(
            result.State,
            consecutiveMove,
            ShaActionError.WrongPlayer);
    }

    [Fact]
    public void AllowsLegalMovementWithThreePiecesWithoutEvaluatingAnOutcome()
    {
        var state = CreateState(
        [
            ("A1", ShaPlayerId.PlayerOne),
            ("D1", ShaPlayerId.PlayerOne),
            ("F2", ShaPlayerId.PlayerOne),
            ("C3", ShaPlayerId.PlayerTwo),
            ("C5", ShaPlayerId.PlayerTwo),
            ("E5", ShaPlayerId.PlayerTwo)
        ]);

        var result = _engine.MovePiece(
            state,
            new ShaMovementAction(
                ShaPlayerId.PlayerOne,
                ShaPosition.Parse("A1"),
                ShaPosition.Parse("A4")));

        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.State.Board.GetPieceCount(ShaPlayerId.PlayerOne));
        Assert.Equal(ShaGamePhase.NormalMovement, result.State.Phase);
        Assert.Equal(ShaPlayerId.PlayerTwo, result.State.CurrentPlayer);
        Assert.False(result.State.Outcome.IsCompleted);
    }

    [Fact]
    public void UnchangedFormationAndOpponentsFormationDoNotCreatePendingCapture()
    {
        var state = CreateState(
        [
            ("A1", ShaPlayerId.PlayerOne),
            ("D1", ShaPlayerId.PlayerOne),
            ("G1", ShaPlayerId.PlayerOne),
            ("B2", ShaPlayerId.PlayerOne),
            ("A7", ShaPlayerId.PlayerTwo),
            ("D7", ShaPlayerId.PlayerTwo),
            ("G7", ShaPlayerId.PlayerTwo)
        ]);

        var result = _engine.MovePiece(
            state,
            new ShaMovementAction(
                ShaPlayerId.PlayerOne,
                ShaPosition.Parse("B2"),
                ShaPosition.Parse("D2")));

        Assert.Equal(ShaGamePhase.NormalMovement, result.State.Phase);
        Assert.Null(result.State.PendingCapturePlayer);
        Assert.Equal(ShaPlayerId.PlayerTwo, result.State.CurrentPlayer);
        Assert.Single(ShaFormationEvaluator.GetCompletedFormations(
            result.State.Board,
            ShaPlayerId.PlayerOne));
        Assert.Single(ShaFormationEvaluator.GetCompletedFormations(
            result.State.Board,
            ShaPlayerId.PlayerTwo));
    }

    [Fact]
    public void MovementPreservesInitialCaptureHistory()
    {
        var history = CreateInitialCaptureHistory();
        var state = CreateState(
            [
                ("A1", ShaPlayerId.PlayerOne),
                ("G7", ShaPlayerId.PlayerTwo)
            ],
            initialCaptureEntitlements: history);

        var result = _engine.MovePiece(
            state,
            new ShaMovementAction(
                ShaPlayerId.PlayerOne,
                ShaPosition.Parse("A1"),
                ShaPosition.Parse("D1")));

        Assert.Equal(state.InitialCaptureEntitlements.Count, result.State.InitialCaptureEntitlements.Count);
        Assert.Equal(
            state.InitialCaptureEntitlements.Select(FormatEntitlement),
            result.State.InitialCaptureEntitlements.Select(FormatEntitlement));
    }

    [Fact]
    public void DoubleFormationStrategyCreatesCaptureEntitlementsOnBothMoves()
    {
        var initialState = CreateState(
            DoubleFormationPlayerOnePositions
                .Select(position => (position, ShaPlayerId.PlayerOne))
                .Concat(DoubleFormationPlayerTwoPositions
                    .Select(position => (position, ShaPlayerId.PlayerTwo))),
            playerTwoCaptured: 1,
            initialCaptureEntitlements: CreateInitialCaptureHistory());

        Assert.Null(initialState.Board.GetOccupant(ShaPosition.Parse("D6")));
        var firstMove = _engine.MovePiece(
            initialState,
            new ShaMovementAction(
                ShaPlayerId.PlayerOne,
                ShaPosition.Parse("D5"),
                ShaPosition.Parse("D6")));

        Assert.Equal(ShaGamePhase.PendingCapture, firstMove.State.Phase);
        Assert.Equal(ShaPlayerId.PlayerOne, firstMove.State.PendingCapturePlayer);
        Assert.Equal(1, firstMove.State.PlayerTwo.CapturedPieceCount);
        Assert.Contains(
            new ShaFormation(
                ShaPosition.Parse("B6"),
                ShaPosition.Parse("D6"),
                ShaPosition.Parse("F6")),
            ShaFormationEvaluator.GetCompletedFormations(
                firstMove.State.Board,
                ShaPlayerId.PlayerOne));
        Assert.DoesNotContain(
            new ShaFormation(
                ShaPosition.Parse("C5"),
                ShaPosition.Parse("D5"),
                ShaPosition.Parse("E5")),
            ShaFormationEvaluator.GetCompletedFormations(
                firstMove.State.Board,
                ShaPlayerId.PlayerOne));

        var blockedFollowUp = _engine.MovePiece(
            firstMove.State,
            new ShaMovementAction(
                ShaPlayerId.PlayerOne,
                ShaPosition.Parse("D6"),
                ShaPosition.Parse("D5")));
        AssertRejectedWithoutChangingState(
            firstMove.State,
            blockedFollowUp,
            ShaActionError.CapturePending);

        var afterCaptureAndOpponentTurn = CreateState(
            DoubleFormationPlayerOnePositions
                .Where(position => position != "D5")
                .Append("D6")
                .Select(position => (position, ShaPlayerId.PlayerOne))
                .Concat(DoubleFormationAfterCapturePlayerTwoPositions
                    .Select(position => (position, ShaPlayerId.PlayerTwo))),
            playerTwoCaptured: 2,
            initialCaptureEntitlements: CreateInitialCaptureHistory());
        var restoredMove = _engine.MovePiece(
            afterCaptureAndOpponentTurn,
            new ShaMovementAction(
                ShaPlayerId.PlayerOne,
                ShaPosition.Parse("D6"),
                ShaPosition.Parse("D5")));

        Assert.Equal(ShaGamePhase.PendingCapture, restoredMove.State.Phase);
        Assert.Equal(ShaPlayerId.PlayerOne, restoredMove.State.PendingCapturePlayer);
        Assert.Equal(2, restoredMove.State.PlayerTwo.CapturedPieceCount);
        Assert.Contains(
            new ShaFormation(
                ShaPosition.Parse("C5"),
                ShaPosition.Parse("D5"),
                ShaPosition.Parse("E5")),
            ShaFormationEvaluator.GetCompletedFormations(
                restoredMove.State.Board,
                ShaPlayerId.PlayerOne));
        Assert.DoesNotContain(
            new ShaFormation(
                ShaPosition.Parse("B6"),
                ShaPosition.Parse("D6"),
                ShaPosition.Parse("F6")),
            ShaFormationEvaluator.GetCompletedFormations(
                restoredMove.State.Board,
                ShaPlayerId.PlayerOne));
        Assert.Equal(
            afterCaptureAndOpponentTurn.InitialCaptureEntitlements.Select(FormatEntitlement),
            restoredMove.State.InitialCaptureEntitlements.Select(FormatEntitlement));
    }

    [Fact]
    public void LegalMovementQueriesReturnExactMovesForCurrentPlayersPieces()
    {
        var state = CreateState(
        [
            ("A1", ShaPlayerId.PlayerOne),
            ("G7", ShaPlayerId.PlayerOne),
            ("D1", ShaPlayerId.PlayerTwo),
            ("G4", ShaPlayerId.PlayerTwo)
        ]);

        var destinations = _engine.GetLegalMovementDestinations(state, ShaPosition.Parse("A1"));
        var actions = _engine.GetLegalMovementActions(state);

        Assert.Equal(new[] { "A4" }, destinations.Select(position => position.ToString()));
        Assert.Equal(
            new[] { "A1-A4", "G7-D7" },
            actions.Select(action => $"{action.From}-{action.To}"));
        Assert.All(actions, action => Assert.Equal(ShaPlayerId.PlayerOne, action.ActingPlayer));
        Assert.Empty(_engine.GetLegalMovementDestinations(state, ShaPosition.Parse("D1")));
        Assert.All(actions, action => Assert.True(_engine.MovePiece(state, action).IsSuccess));
    }

    [Fact]
    public void LegalMovementQueriesReturnReadOnlyCollections()
    {
        var state = CreateState([("A1", ShaPlayerId.PlayerOne)]);

        var actions = Assert.IsAssignableFrom<IList<ShaMovementAction>>(
            _engine.GetLegalMovementActions(state));
        var destinations = Assert.IsAssignableFrom<IList<ShaPosition>>(
            _engine.GetLegalMovementDestinations(state, ShaPosition.Parse("A1")));

        Assert.Throws<NotSupportedException>(
            () => actions[0] = new ShaMovementAction(
                ShaPlayerId.PlayerOne,
                ShaPosition.Parse("A1"),
                ShaPosition.Parse("D1")));
        Assert.Throws<NotSupportedException>(
            () => destinations[0] = ShaPosition.Parse("D1"));
    }

    [Theory]
    [InlineData(ShaGamePhase.Placement)]
    [InlineData(ShaGamePhase.InitialCapture)]
    [InlineData(ShaGamePhase.PendingCapture)]
    [InlineData(ShaGamePhase.Completed)]
    public void LegalMovementQueriesReturnNoMovesOutsideNormalMovement(ShaGamePhase phase)
    {
        var state = CreateState(
            [("A1", ShaPlayerId.PlayerOne)],
            phase: phase);

        Assert.Empty(_engine.GetLegalMovementActions(state));
        Assert.Empty(_engine.GetLegalMovementDestinations(state, ShaPosition.Parse("A1")));
        Assert.Equal(phase, state.Phase);
        Assert.Equal(ShaPlayerId.PlayerOne, state.CurrentPlayer);
    }

    [Fact]
    public void BlockedPlayerHasNoMovesAndNoAutomaticTurnOrOutcomeTransition()
    {
        var state = CreateState(
        [
            ("A1", ShaPlayerId.PlayerOne),
            ("D1", ShaPlayerId.PlayerTwo),
            ("A4", ShaPlayerId.PlayerTwo)
        ]);

        Assert.Empty(_engine.GetLegalMovementActions(state));
        Assert.Empty(_engine.GetLegalMovementDestinations(state, ShaPosition.Parse("A1")));
        Assert.Equal(ShaGamePhase.NormalMovement, state.Phase);
        Assert.Equal(ShaPlayerId.PlayerOne, state.CurrentPlayer);
        Assert.False(state.Outcome.IsCompleted);
    }

    private static ShaGameState CreateState(
        IEnumerable<(string Position, ShaPlayerId Player)> pieces,
        ShaPlayerId currentPlayer = ShaPlayerId.PlayerOne,
        ShaGamePhase phase = ShaGamePhase.NormalMovement,
        int playerOneCaptured = 0,
        int playerTwoCaptured = 0,
        IEnumerable<ShaInitialCaptureEntitlement>? initialCaptureEntitlements = null)
    {
        var entries = pieces.Select(piece => new KeyValuePair<ShaPosition, ShaPlayerId>(
            ShaPosition.Parse(piece.Position),
            piece.Player));
        var board = new ShaBoardState(entries);
        var playerOneOnBoard = board.GetPieceCount(ShaPlayerId.PlayerOne);
        var playerTwoOnBoard = board.GetPieceCount(ShaPlayerId.PlayerTwo);
        var outcome = phase == ShaGamePhase.Completed
            ? ShaGameOutcome.CreateCompleted(
                ShaPlayerId.PlayerTwo,
                ShaGameOutcomeReason.FewerThanThreePieces)
            : ShaGameOutcome.Ongoing;
        ShaPlayerId? pendingCapturePlayer = phase == ShaGamePhase.PendingCapture
            ? currentPlayer
            : null;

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
            initialCaptureEntitlements,
            pendingCapturePlayer,
            outcome);
    }

    private static ShaInitialCaptureEntitlement[] CreateInitialCaptureHistory()
    {
        return
        [
            new ShaInitialCaptureEntitlement(
                ShaPlayerId.PlayerOne,
                formedDuringPlacement: true,
                formedFirstDuringPlacement: true,
                wasGranted: true,
                wasUsed: true),
            new ShaInitialCaptureEntitlement(ShaPlayerId.PlayerTwo)
        ];
    }

    private static string FormatEntitlement(ShaInitialCaptureEntitlement entitlement)
    {
        return $"{entitlement.PlayerId}:{entitlement.FormedDuringPlacement}:"
            + $"{entitlement.FormedFirstDuringPlacement}:{entitlement.WasGranted}:"
            + $"{entitlement.GrantedByFallback}:{entitlement.WasUsed}";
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
        Assert.Equal(originalState.CurrentPlayer, result.State.CurrentPlayer);
        Assert.Equal(originalState.Phase, result.State.Phase);
        Assert.Equal(originalState.PendingCapturePlayer, result.State.PendingCapturePlayer);
        Assert.Equal(originalState.Outcome, result.State.Outcome);
        Assert.Equal(originalState.InitialCaptureEntitlements.Select(FormatEntitlement),
            result.State.InitialCaptureEntitlements.Select(FormatEntitlement));
    }
}
