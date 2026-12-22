using INetz.Games.Sha.Actions;
using INetz.Games.Sha.Board;
using INetz.Games.Sha.Engine;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;
using INetz.Games.Sha.Results;

namespace INetz.Games.Sha.Tests;

public class ShaGameEngineTests
{
    private static readonly string[] AllPlayableCoordinates =
    [
        "A1", "D1", "G1",
        "B2", "D2", "F2",
        "C3", "D3", "E3",
        "A4", "B4", "C4", "E4", "F4", "G4",
        "C5", "D5", "E5",
        "B6", "D6", "F6",
        "A7", "D7", "G7"
    ];

    private static readonly string[] PlayerOneNoFormationPositions =
    [
        "G1", "F2", "D3", "C4", "F4", "G4",
        "C5", "E5", "B6", "D6", "A7", "D7"
    ];

    private static readonly string[] PlayerTwoNoFormationPositions =
    [
        "A1", "D1", "B2", "D2", "C3", "E3",
        "A4", "B4", "E4", "D5", "F6", "G7"
    ];

    private static readonly string[] PlayerOneSingleFormationPositions =
    [
        "A1", "D1", "G1", "F2", "E3", "C4",
        "G4", "E5", "B6", "A7", "D7", "G7"
    ];

    private static readonly string[] PlayerTwoNoSingleFormationPositions =
    [
        "B2", "D2", "C3", "D3", "A4", "B4",
        "E4", "F4", "C5", "D5", "D6", "F6"
    ];

    private readonly ShaGameEngine _engine = new();

    [Theory]
    [InlineData(ShaPlayerId.PlayerOne)]
    [InlineData(ShaPlayerId.PlayerTwo)]
    public void PlacesForEitherStartingPlayerAndAlternatesTurns(ShaPlayerId startingPlayer)
    {
        var initialState = ShaGameState.CreateNew(startingPlayer);
        var result = _engine.PlacePiece(
            initialState,
            new ShaPlacementAction(startingPlayer, ShaPosition.Parse("A1")));

        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
        Assert.Equal(startingPlayer, result.State.Board.GetOccupant(ShaPosition.Parse("A1")));
        Assert.Equal(11, result.State.GetPlayer(startingPlayer).PiecesNotYetPlaced);
        Assert.Equal(1, result.State.GetPlayer(startingPlayer).PiecesOnBoard);
        Assert.Equal(12, result.State.GetPlayer(startingPlayer.Opponent()).PiecesNotYetPlaced);
        Assert.Equal(startingPlayer.Opponent(), result.State.CurrentPlayer);
        Assert.Equal(ShaGamePhase.Placement, result.State.Phase);
        Assert.Equal(1, result.State.PlacementProgress);
        Assert.DoesNotContain(
            result.State.InitialCaptureEntitlements,
            entitlement => entitlement.WasGranted);

        Assert.Same(ShaBoardState.Empty, initialState.Board);
        Assert.Equal(12, initialState.GetPlayer(startingPlayer).PiecesNotYetPlaced);
        Assert.Equal(startingPlayer, initialState.CurrentPlayer);
    }

    [Fact]
    public void RejectsActionsByTheWrongPlayerWithoutChangingState()
    {
        var state = ShaGameState.CreateNew(ShaPlayerId.PlayerOne);

        var result = _engine.PlacePiece(
            state,
            new ShaPlacementAction(ShaPlayerId.PlayerTwo, ShaPosition.Parse("A1")));

        AssertRejectedWithoutChangingState(state, result, ShaActionError.WrongPlayer);
    }

    [Fact]
    public void RejectsNonPlayablePositionsWithoutChangingState()
    {
        var state = ShaGameState.CreateNew(ShaPlayerId.PlayerOne);

        var result = _engine.PlacePiece(
            state,
            new ShaPlacementAction(ShaPlayerId.PlayerOne, ShaPosition.Parse("D4")));

        AssertRejectedWithoutChangingState(
            state,
            result,
            ShaActionError.InvalidOrNonPlayablePosition);
    }

    [Fact]
    public void RejectsOccupiedPositionsWithoutChangingState()
    {
        var state = CreateState(
            [("A1", ShaPlayerId.PlayerOne)],
            currentPlayer: ShaPlayerId.PlayerTwo);

        var result = _engine.PlacePiece(
            state,
            new ShaPlacementAction(ShaPlayerId.PlayerTwo, ShaPosition.Parse("A1")));

        AssertRejectedWithoutChangingState(state, result, ShaActionError.OccupiedPosition);
    }

    [Fact]
    public void RejectsPlacementOutsidePlacementPhase()
    {
        var state = CreateState(phase: ShaGamePhase.InitialCapture);

        var result = _engine.PlacePiece(
            state,
            new ShaPlacementAction(ShaPlayerId.PlayerOne, ShaPosition.Parse("A1")));

        AssertRejectedWithoutChangingState(state, result, ShaActionError.IncorrectGamePhase);
    }

    [Fact]
    public void RejectsPlacementWhenTheGameIsCompleted()
    {
        var state = CreateState(
            phase: ShaGamePhase.Completed,
            outcome: ShaGameOutcome.CreateCompleted(
                ShaPlayerId.PlayerOne,
                ShaGameOutcomeReason.FewerThanThreePieces));

        var result = _engine.PlacePiece(
            state,
            new ShaPlacementAction(ShaPlayerId.PlayerOne, ShaPosition.Parse("A1")));

        AssertRejectedWithoutChangingState(state, result, ShaActionError.GameCompleted);
    }

    [Fact]
    public void RejectsPlacementWhenCurrentPlayerHasNoPiecesRemaining()
    {
        var state = CreateState(AllPlayableCoordinates.Take(12)
            .Select(position => (position, ShaPlayerId.PlayerOne)));

        var result = _engine.PlacePiece(
            state,
            new ShaPlacementAction(ShaPlayerId.PlayerOne, ShaPosition.Parse("G4")));

        AssertRejectedWithoutChangingState(
            state,
            result,
            ShaActionError.NoPiecesRemainingToPlace);
    }

    [Fact]
    public void ValidationReturnsTheFirstApplicableStableError()
    {
        var state = ShaGameState.CreateNew(ShaPlayerId.PlayerOne);

        var result = _engine.PlacePiece(
            state,
            new ShaPlacementAction(ShaPlayerId.PlayerTwo, ShaPosition.Parse("D4")));

        Assert.Equal(ShaActionError.WrongPlayer, result.Error);
    }

    [Fact]
    public void DetectsNewHorizontalAndVerticalFormationsDuringPlacement()
    {
        var horizontalState = CreateState(
            [
                ("D1", ShaPlayerId.PlayerOne),
                ("G1", ShaPlayerId.PlayerOne)
            ]);
        var verticalState = CreateState(
            [
                ("A1", ShaPlayerId.PlayerOne),
                ("A7", ShaPlayerId.PlayerOne)
            ]);

        var horizontalResult = _engine.PlacePiece(
            horizontalState,
            new ShaPlacementAction(ShaPlayerId.PlayerOne, ShaPosition.Parse("A1")));
        var verticalResult = _engine.PlacePiece(
            verticalState,
            new ShaPlacementAction(ShaPlayerId.PlayerOne, ShaPosition.Parse("A4")));

        Assert.True(horizontalResult.State.InitialCaptureEntitlements
            .Single(entitlement => entitlement.PlayerId == ShaPlayerId.PlayerOne).WasGranted);
        Assert.True(verticalResult.State.InitialCaptureEntitlements
            .Single(entitlement => entitlement.PlayerId == ShaPlayerId.PlayerOne).WasGranted);
        Assert.Equal(ShaPlayerId.PlayerOne, horizontalResult.State.FirstFormationPlayer);
        Assert.Equal(ShaPlayerId.PlayerOne, verticalResult.State.FirstFormationPlayer);
    }

    [Fact]
    public void SimultaneousFormationsGrantOnlyOneInitialEntitlement()
    {
        var state = CreateState(
            [
                ("D1", ShaPlayerId.PlayerOne),
                ("G1", ShaPlayerId.PlayerOne),
                ("A4", ShaPlayerId.PlayerOne),
                ("A7", ShaPlayerId.PlayerOne)
            ]);

        var result = _engine.PlacePiece(
            state,
            new ShaPlacementAction(ShaPlayerId.PlayerOne, ShaPosition.Parse("A1")));

        var entitlement = result.State.InitialCaptureEntitlements
            .Single(item => item.PlayerId == ShaPlayerId.PlayerOne);
        Assert.True(result.IsSuccess);
        Assert.True(entitlement.FormedDuringPlacement);
        Assert.True(entitlement.FormedFirstDuringPlacement);
        Assert.True(entitlement.WasGranted);
        Assert.False(entitlement.GrantedByFallback);
        Assert.Equal(0, result.State.PlayerOne.CapturedPieceCount);
    }

    [Fact]
    public void ExistingFormationUnrelatedToTheNewPieceDoesNotGrantEntitlement()
    {
        var state = CreateState(
            [
                ("A1", ShaPlayerId.PlayerOne),
                ("D1", ShaPlayerId.PlayerOne),
                ("G1", ShaPlayerId.PlayerOne)
            ]);

        var result = _engine.PlacePiece(
            state,
            new ShaPlacementAction(ShaPlayerId.PlayerOne, ShaPosition.Parse("F2")));

        Assert.False(result.State.InitialCaptureEntitlements
            .Single(entitlement => entitlement.PlayerId == ShaPlayerId.PlayerOne).WasGranted);
        Assert.Null(result.State.FirstFormationPlayer);
    }

    [Fact]
    public void PreviouslyGrantedEntitlementIsNotRecomputedFromCurrentBoard()
    {
        var state = CreateState(
            [
                ("A1", ShaPlayerId.PlayerOne),
                ("D1", ShaPlayerId.PlayerOne)
            ],
            entitlements:
            [
                new ShaInitialCaptureEntitlement(
                    ShaPlayerId.PlayerOne,
                    formedDuringPlacement: true,
                    formedFirstDuringPlacement: true,
                    wasGranted: true),
                new ShaInitialCaptureEntitlement(ShaPlayerId.PlayerTwo)
            ]);

        var result = _engine.PlacePiece(
            state,
            new ShaPlacementAction(ShaPlayerId.PlayerOne, ShaPosition.Parse("F2")));

        var entitlement = result.State.InitialCaptureEntitlements
            .Single(item => item.PlayerId == ShaPlayerId.PlayerOne);
        Assert.True(entitlement.FormedDuringPlacement);
        Assert.True(entitlement.FormedFirstDuringPlacement);
        Assert.True(entitlement.WasGranted);
        Assert.Null(result.State.Board.GetOccupant(ShaPosition.Parse("G1")));
    }

    [Theory]
    [InlineData(ShaPlayerId.PlayerOne, ShaPlayerId.PlayerOne)]
    [InlineData(ShaPlayerId.PlayerTwo, ShaPlayerId.PlayerTwo)]
    public void OnlyQualifyingPlayerReceivesInitialCapture(
        ShaPlayerId qualifyingPlayer,
        ShaPlayerId startingPlayer)
    {
        var playerOnePositions = qualifyingPlayer == ShaPlayerId.PlayerOne
            ? PlayerOneSingleFormationPositions
            : PlayerTwoNoSingleFormationPositions;
        var playerTwoPositions = qualifyingPlayer == ShaPlayerId.PlayerTwo
            ? PlayerOneSingleFormationPositions
            : PlayerTwoNoSingleFormationPositions;
        var sequence = Interleave(
            playerOnePositions,
            playerTwoPositions,
            startingPlayer);

        var state = PlayPlacementSequence(startingPlayer, sequence);
        var qualifyingEntitlement = state.InitialCaptureEntitlements
            .Single(entitlement => entitlement.PlayerId == qualifyingPlayer);
        var otherEntitlement = state.InitialCaptureEntitlements
            .Single(entitlement => entitlement.PlayerId == qualifyingPlayer.Opponent());

        AssertInitialCapturePhase(state, qualifyingPlayer);
        Assert.True(qualifyingEntitlement.FormedDuringPlacement);
        Assert.True(qualifyingEntitlement.WasGranted);
        Assert.False(otherEntitlement.FormedDuringPlacement);
        Assert.False(otherEntitlement.WasGranted);
        Assert.False(otherEntitlement.GrantedByFallback);
        Assert.Equal(qualifyingPlayer, state.FirstFormationPlayer);
    }

    [Theory]
    [InlineData(true, ShaPlayerId.PlayerOne)]
    [InlineData(false, ShaPlayerId.PlayerTwo)]
    public void BothPlayersReceiveEntitlementInFirstFormationOrder(
        bool playerOneFormsFirst,
        ShaPlayerId expectedFirstCapturePlayer)
    {
        var sequence = playerOneFormsFirst
            ? CompleteBoardAfter(
                "A1", "A7", "D1", "D7", "G1", "G7")
            : CompleteBoardAfter(
                "A1", "A7", "D2", "D7", "B2", "G7", "D1", "B6", "G1");

        var state = PlayPlacementSequence(ShaPlayerId.PlayerOne, sequence);

        AssertInitialCapturePhase(state, expectedFirstCapturePlayer);
        Assert.All(state.InitialCaptureEntitlements, entitlement =>
        {
            Assert.True(entitlement.FormedDuringPlacement);
            Assert.True(entitlement.WasGranted);
            Assert.False(entitlement.GrantedByFallback);
        });
        Assert.Equal(expectedFirstCapturePlayer, state.FirstFormationPlayer);
        Assert.True(state.InitialCaptureEntitlements
            .Single(entitlement => entitlement.PlayerId == expectedFirstCapturePlayer)
            .FormedFirstDuringPlacement);
    }

    [Fact]
    public void NeitherPlayerFormsAndFallbackGoesToTheNonStartingPlayer()
    {
        var sequence = Interleave(
            PlayerOneNoFormationPositions,
            PlayerTwoNoFormationPositions,
            ShaPlayerId.PlayerOne);

        var state = PlayPlacementSequence(ShaPlayerId.PlayerOne, sequence);
        var fallbackEntitlement = state.InitialCaptureEntitlements
            .Single(entitlement => entitlement.PlayerId == ShaPlayerId.PlayerTwo);
        var otherEntitlement = state.InitialCaptureEntitlements
            .Single(entitlement => entitlement.PlayerId == ShaPlayerId.PlayerOne);

        AssertInitialCapturePhase(state, ShaPlayerId.PlayerTwo);
        Assert.Null(state.FirstFormationPlayer);
        Assert.True(fallbackEntitlement.WasGranted);
        Assert.True(fallbackEntitlement.GrantedByFallback);
        Assert.False(fallbackEntitlement.FormedDuringPlacement);
        Assert.False(otherEntitlement.WasGranted);
        Assert.False(otherEntitlement.FormedDuringPlacement);
    }

    [Theory]
    [InlineData(ShaPlayerId.PlayerOne)]
    [InlineData(ShaPlayerId.PlayerTwo)]
    public void LegalPlacementQueriesReturnOnlyAvailablePlacements(ShaPlayerId startingPlayer)
    {
        var state = ShaGameState.CreateNew(startingPlayer);

        var initialPositions = _engine.GetLegalPlacementPositions(state);
        Assert.Equal(24, initialPositions.Count);
        Assert.Equal(AllPlayableCoordinates, initialPositions.Select(position => position.ToString()));

        var result = _engine.PlacePiece(
            state,
            new ShaPlacementAction(startingPlayer, ShaPosition.Parse("A1")));
        var remainingPositions = _engine.GetLegalPlacementPositions(result.State);

        Assert.Equal(23, remainingPositions.Count);
        Assert.DoesNotContain(ShaPosition.Parse("A1"), remainingPositions);
        Assert.DoesNotContain(ShaPosition.Parse("D4"), remainingPositions);
        Assert.DoesNotContain(default, remainingPositions);
    }

    [Fact]
    public void LegalPlacementQueriesReturnNoneOutsidePlacementOrWithoutPieces()
    {
        var initialCaptureState = CreateState(phase: ShaGamePhase.InitialCapture);
        var noPiecesState = CreateState(AllPlayableCoordinates.Take(12)
            .Select(position => (position, ShaPlayerId.PlayerOne)));

        Assert.Empty(_engine.GetLegalPlacementPositions(initialCaptureState));
        Assert.Empty(_engine.GetLegalPlacementPositions(noPiecesState));
    }

    [Fact]
    public void FinalPlacementCannotBeFollowedByAnotherPlacement()
    {
        var state = PlayPlacementSequence(
            ShaPlayerId.PlayerOne,
            CompleteBoardAfter("A1", "A7", "D1", "D7", "G1", "G7"));
        var result = _engine.PlacePiece(
            state,
            new ShaPlacementAction(state.CurrentPlayer, ShaPosition.Parse("A1")));

        AssertRejectedWithoutChangingState(state, result, ShaActionError.IncorrectGamePhase);
    }

    private ShaGameState PlayPlacementSequence(
        ShaPlayerId startingPlayer,
        IReadOnlyList<string> sequence)
    {
        Assert.Equal(24, sequence.Count);
        Assert.True(sequence.Distinct(StringComparer.Ordinal).Count() == 24);

        var state = ShaGameState.CreateNew(startingPlayer);

        for (var index = 0; index < sequence.Count; index++)
        {
            var result = _engine.PlacePiece(
                state,
                new ShaPlacementAction(state.CurrentPlayer, ShaPosition.Parse(sequence[index])));

            Assert.True(result.IsSuccess, $"Placement {index + 1} was rejected: {result.Error}.");
            state = result.State;
            Assert.Equal(index + 1, state.PlacementProgress);
            Assert.Equal(index + 1, state.Board.GetPieceCount(ShaPlayerId.PlayerOne)
                + state.Board.GetPieceCount(ShaPlayerId.PlayerTwo));
            Assert.Equal(12, state.PlayerOne.PiecesNotYetPlaced
                + state.PlayerOne.PiecesOnBoard
                + state.PlayerOne.CapturedPieceCount);
            Assert.Equal(12, state.PlayerTwo.PiecesNotYetPlaced
                + state.PlayerTwo.PiecesOnBoard
                + state.PlayerTwo.CapturedPieceCount);
            Assert.Equal(0, state.PlayerOne.CapturedPieceCount);
            Assert.Equal(0, state.PlayerTwo.CapturedPieceCount);
            Assert.Equal(
                index == sequence.Count - 1 ? ShaGamePhase.InitialCapture : ShaGamePhase.Placement,
                state.Phase);
        }

        AssertInitialCapturePhase(state, state.CurrentPlayer);
        return state;
    }

    private static void AssertInitialCapturePhase(ShaGameState state, ShaPlayerId firstCapturePlayer)
    {
        Assert.Equal(ShaGamePhase.InitialCapture, state.Phase);
        Assert.Equal(firstCapturePlayer, state.CurrentPlayer);
        Assert.Equal(24, state.PlacementProgress);
        Assert.Empty(state.Board.GetEmptyPositions());
        Assert.Equal(12, state.Board.GetPieceCount(ShaPlayerId.PlayerOne));
        Assert.Equal(12, state.Board.GetPieceCount(ShaPlayerId.PlayerTwo));
        Assert.Equal(12, state.PlayerOne.PiecesOnBoard);
        Assert.Equal(12, state.PlayerTwo.PiecesOnBoard);
        Assert.Equal(0, state.PlayerOne.PiecesNotYetPlaced);
        Assert.Equal(0, state.PlayerTwo.PiecesNotYetPlaced);
        Assert.Equal(0, state.PlayerOne.CapturedPieceCount);
        Assert.Equal(0, state.PlayerTwo.CapturedPieceCount);
    }

    private static string[] CompleteBoardAfter(params string[] prefix)
    {
        return prefix.Concat(AllPlayableCoordinates.Except(prefix, StringComparer.Ordinal)).ToArray();
    }

    private static string[] Interleave(
        IReadOnlyList<string> playerOnePositions,
        IReadOnlyList<string> playerTwoPositions,
        ShaPlayerId startingPlayer)
    {
        Assert.Equal(12, playerOnePositions.Count);
        Assert.Equal(12, playerTwoPositions.Count);

        var sequence = new List<string>(24);
        for (var index = 0; index < 12; index++)
        {
            if (startingPlayer == ShaPlayerId.PlayerOne)
            {
                sequence.Add(playerOnePositions[index]);
                sequence.Add(playerTwoPositions[index]);
            }
            else
            {
                sequence.Add(playerTwoPositions[index]);
                sequence.Add(playerOnePositions[index]);
            }
        }

        return sequence.ToArray();
    }

    private static ShaGameState CreateState(
        IEnumerable<(string Position, ShaPlayerId Player)>? pieces = null,
        ShaPlayerId startingPlayer = ShaPlayerId.PlayerOne,
        ShaPlayerId currentPlayer = ShaPlayerId.PlayerOne,
        ShaGamePhase phase = ShaGamePhase.Placement,
        IEnumerable<ShaInitialCaptureEntitlement>? entitlements = null,
        ShaGameOutcome? outcome = null)
    {
        var entries = (pieces ?? [])
            .Select(piece => Entry(piece.Position, piece.Player))
            .ToArray();
        var board = new ShaBoardState(entries);
        var playerOneOnBoard = board.GetPieceCount(ShaPlayerId.PlayerOne);
        var playerTwoOnBoard = board.GetPieceCount(ShaPlayerId.PlayerTwo);
        var gameOutcome = outcome
            ?? (phase == ShaGamePhase.Completed
                ? ShaGameOutcome.CreateCompleted(
                    ShaPlayerId.PlayerOne,
                    ShaGameOutcomeReason.FewerThanThreePieces)
                : ShaGameOutcome.Ongoing);
        ShaPlayerId? pendingCapturePlayer = phase == ShaGamePhase.PendingCapture
            ? currentPlayer
            : null;

        return new ShaGameState(
            board,
            new ShaPlayer(ShaPlayerId.PlayerOne, 12 - playerOneOnBoard),
            new ShaPlayer(ShaPlayerId.PlayerTwo, 12 - playerTwoOnBoard),
            startingPlayer,
            currentPlayer,
            phase,
            entitlements,
            pendingCapturePlayer,
            gameOutcome);
    }

    private static KeyValuePair<ShaPosition, ShaPlayerId> Entry(
        string position,
        ShaPlayerId playerId)
    {
        return new KeyValuePair<ShaPosition, ShaPlayerId>(
            ShaPosition.Parse(position),
            playerId);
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
        Assert.Equal(originalState.CurrentPlayer, result.State.CurrentPlayer);
        Assert.Equal(originalState.Phase, result.State.Phase);
        Assert.Equal(originalState.PlacementProgress, result.State.PlacementProgress);
        Assert.Equal(originalState.InitialCaptureEntitlements, result.State.InitialCaptureEntitlements);
    }
}
