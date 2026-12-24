using INetz.Games.Sha.Actions;
using INetz.Games.Sha.Board;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;
using INetz.Games.Sha.Results;
using INetz.Games.Sha.Rules;

namespace INetz.Games.Sha.Engine;

/// <summary>
/// Executes confirmed Sha actions and exposes phase-aware legal actions.
/// </summary>
public sealed class ShaGameEngine
{
    internal static bool IsJareOodan(ShaGameState state) =>
        state.Phase == ShaGamePhase.NormalMovement &&
        state.GetPlayer(state.CurrentPlayer).PiecesOnBoard > 3 &&
        !state.Board.GetOccupiedPositions(state.CurrentPlayer)
            .Any(source => LegalDestinations(state, source).Any());

    public ShaActionResult RequestOpening(ShaGameState state, ShaRequestOpeningAction action)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(action);
        if (state.Outcome.IsCompleted)
        {
            return ShaActionResult.Rejected(state, ShaActionError.GameCompleted);
        }
        if (state.JareOodan != ShaJareOodanStatus.AwaitingDecision)
        {
            return ShaActionResult.Rejected(state, ShaActionError.IncorrectGamePhase);
        }
        if (action.ActingPlayer != state.CurrentPlayer)
        {
            return ShaActionResult.Rejected(state, ShaActionError.WrongPlayer);
        }

        return ShaActionResult.Success(state.GrantOpening());
    }

    /// <summary>Only the submitting seat can concede its own game.</summary>
    public ShaActionResult Concede(ShaGameState state, ShaConcedeAction action)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(action);
        if (state.Outcome.IsCompleted)
        {
            return ShaActionResult.Rejected(state, ShaActionError.GameCompleted);
        }
        if (state.Phase == ShaGamePhase.Placement)
        {
            return ShaActionResult.Rejected(state, ShaActionError.IncorrectGamePhase);
        }

        var outcome = ShaGameOutcome.CreateCompleted(action.ActingPlayer.Opponent(),
            ShaGameOutcomeReason.Concession);
        return ShaActionResult.Success(new ShaGameState(state.Board, state.PlayerOne, state.PlayerTwo,
            state.StartingPlayer, action.ActingPlayer, ShaGamePhase.Completed,
            state.InitialCaptureEntitlements, outcome: outcome));
    }

    /// <summary>
    /// Attempts to place one piece during the placement phase.
    /// </summary>
    public ShaActionResult PlacePiece(ShaGameState state, ShaPlacementAction action)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(action);

        var validationError = ValidatePlacement(state, action);
        if (validationError.HasValue)
        {
            return ShaActionResult.Rejected(state, validationError.Value);
        }

        var board = CreateBoardAfterPlacement(state.Board, action.Position, action.ActingPlayer);
        var playerOne = state.PlayerOne;
        var playerTwo = state.PlayerTwo;
        var actingPlayer = state.GetPlayer(action.ActingPlayer);

        if (action.ActingPlayer == ShaPlayerId.PlayerOne)
        {
            playerOne = CreatePlayerAfterPlacement(actingPlayer);
        }
        else
        {
            playerTwo = CreatePlayerAfterPlacement(actingPlayer);
        }

        var entitlements = UpdateFormationEntitlement(
            state,
            board,
            action.Position,
            action.ActingPlayer);

        var isFinalPlacement = board.GetEmptyPositions().Count == 0
            && playerOne.PiecesNotYetPlaced == 0
            && playerTwo.PiecesNotYetPlaced == 0;
        var phase = ShaGamePhase.Placement;
        var nextPlayer = action.ActingPlayer.Opponent();

        if (isFinalPlacement)
        {
            (entitlements, nextPlayer) = ResolveInitialCaptureOrder(state, entitlements);
            phase = ShaGamePhase.InitialCapture;
        }

        var nextState = new ShaGameState(
            board,
            playerOne,
            playerTwo,
            state.StartingPlayer,
            nextPlayer,
            phase,
            entitlements,
            outcome: state.Outcome);

        return ShaActionResult.Success(nextState);
    }

    /// <summary>
    /// Attempts one directly connected move during normal movement.
    /// </summary>
    public ShaActionResult MovePiece(ShaGameState state, ShaMovementAction action)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(action);

        var validationError = ValidateMovement(state, action);
        if (validationError.HasValue)
        {
            return ShaActionResult.Rejected(state, validationError.Value);
        }

        var formationsBefore = ShaFormationEvaluator.GetCompletedFormations(
            state.Board,
            action.ActingPlayer);
        var board = CreateBoardAfterMovement(state.Board, action);
        var formationsAfter = ShaFormationEvaluator.GetCompletedFormations(
            board,
            action.ActingPlayer);
        var previousFormations = formationsBefore.ToHashSet();
        var hasNewFormation = formationsAfter.Any(formation => !previousFormations.Contains(formation));
        if (hasNewFormation && state.JareOodan == ShaJareOodanStatus.OpeningMovement)
        {
            return ShaActionResult.Success(state.WithOpeningCapture(board));
        }

        var nextPhase = hasNewFormation
            ? ShaGamePhase.PendingCapture
            : ShaGamePhase.NormalMovement;
        var nextPlayer = hasNewFormation
            ? action.ActingPlayer
            : action.ActingPlayer.Opponent();

        var nextState = new ShaGameState(
            board,
            state.PlayerOne,
            state.PlayerTwo,
            state.StartingPlayer,
            nextPlayer,
            nextPhase,
            state.InitialCaptureEntitlements,
            pendingCapturePlayer: hasNewFormation ? action.ActingPlayer : null,
            outcome: state.Outcome);

        return ShaActionResult.Success(ApplyEvaluatedOutcome(nextState));
    }

    /// <summary>
    /// Attempts to capture one opposing piece during an initial or pending
    /// capture phase.
    /// </summary>
    public ShaActionResult CapturePiece(ShaGameState state, ShaCaptureAction action)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(action);

        var validationError = ValidateCapture(state, action);
        if (validationError.HasValue)
        {
            return ShaActionResult.Rejected(state, validationError.Value);
        }

        var capturedPlayer = state.Board.GetOccupant(action.Position)!.Value;
        var board = CreateBoardAfterCapture(state.Board, action.Position);
        var playerOne = capturedPlayer == ShaPlayerId.PlayerOne
            ? CreatePlayerAfterCapture(state.PlayerOne)
            : state.PlayerOne;
        var playerTwo = capturedPlayer == ShaPlayerId.PlayerTwo
            ? CreatePlayerAfterCapture(state.PlayerTwo)
            : state.PlayerTwo;
        var entitlements = state.InitialCaptureEntitlements.ToArray();
        var nextPhase = ShaGamePhase.NormalMovement;
        var nextPlayer = action.ActingPlayer.Opponent();

        if (state.Phase == ShaGamePhase.InitialCapture)
        {
            entitlements = ConsumeInitialCaptureEntitlement(entitlements, action.ActingPlayer);
            var nextPlayerEntitlement = entitlements.Single(
                entitlement => entitlement.PlayerId == nextPlayer);
            if (nextPlayerEntitlement.WasGranted && !nextPlayerEntitlement.WasUsed)
            {
                nextPhase = ShaGamePhase.InitialCapture;
            }
        }

        var nextState = new ShaGameState(
            board,
            playerOne,
            playerTwo,
            state.StartingPlayer,
            nextPlayer,
            nextPhase,
            entitlements,
            outcome: state.Outcome);

        return ShaActionResult.Success(ApplyEvaluatedOutcome(nextState));
    }

    /// <summary>
    /// Gets the empty playable positions available to the current player in
    /// the placement phase, in deterministic row-major order.
    /// </summary>
    public IReadOnlyList<ShaPosition> GetLegalPlacementPositions(ShaGameState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (state.Outcome.IsCompleted
            || state.Phase != ShaGamePhase.Placement
            || state.GetPlayer(state.CurrentPlayer).PiecesNotYetPlaced == 0)
        {
            return Array.Empty<ShaPosition>();
        }

        return state.Board.GetEmptyPositions();
    }

    /// <summary>
    /// Gets all legal movement actions for the current player in deterministic
    /// source and destination order.
    /// </summary>
    public IReadOnlyList<ShaMovementAction> GetLegalMovementActions(ShaGameState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (!IsMovementAvailable(state))
        {
            return Array.Empty<ShaMovementAction>();
        }

        var actions = new List<ShaMovementAction>();
        foreach (var source in state.Board.GetOccupiedPositions(state.CurrentPlayer))
        {
            foreach (var destination in GetLegalMovementDestinations(state, source))
            {
                actions.Add(new ShaMovementAction(state.CurrentPlayer, source, destination));
            }
        }

        return Array.AsReadOnly(actions.ToArray());
    }

    /// <summary>
    /// Gets the legal destinations for a piece owned by the current player.
    /// </summary>
    public IReadOnlyList<ShaPosition> GetLegalMovementDestinations(
        ShaGameState state,
        ShaPosition source)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (!IsMovementAvailable(state)
            || !ShaBoardDefinition.IsPlayable(source)
            || state.Board.GetOccupant(source) != state.CurrentPlayer)
        {
            return Array.Empty<ShaPosition>();
        }

        return Array.AsReadOnly(LegalDestinations(state, source).ToArray());
    }

    private static IEnumerable<ShaPosition> LegalDestinations(ShaGameState state, ShaPosition source) =>
        ShaBoardConnectivity.GetNeighbors(source)
            .Where(destination => ValidateMovement(
                state,
                new ShaMovementAction(state.CurrentPlayer, source, destination)) is null);

    /// <summary>
    /// Gets all legal opposing capture positions for the current player in
    /// deterministic row-major order.
    /// </summary>
    public IReadOnlyList<ShaPosition> GetLegalCapturePositions(ShaGameState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        var positions = state.Board.GetOccupiedPositions(state.CurrentPlayer.Opponent())
            .Where(position => ValidateCapture(
                state,
                new ShaCaptureAction(state.CurrentPlayer, position)) is null)
            .ToArray();

        return Array.AsReadOnly(positions);
    }

    private static ShaActionError? ValidatePlacement(ShaGameState state, ShaPlacementAction action)
    {
        if (state.Outcome.IsCompleted)
        {
            return ShaActionError.GameCompleted;
        }

        if (state.Phase != ShaGamePhase.Placement)
        {
            return ShaActionError.IncorrectGamePhase;
        }

        if (action.ActingPlayer != state.CurrentPlayer)
        {
            return ShaActionError.WrongPlayer;
        }

        if (state.GetPlayer(action.ActingPlayer).PiecesNotYetPlaced == 0)
        {
            return ShaActionError.NoPiecesRemainingToPlace;
        }

        if (!ShaBoardDefinition.IsPlayable(action.Position))
        {
            return ShaActionError.InvalidOrNonPlayablePosition;
        }

        if (!state.Board.IsEmpty(action.Position))
        {
            return ShaActionError.OccupiedPosition;
        }

        return null;
    }

    private static ShaActionError? ValidateMovement(ShaGameState state, ShaMovementAction action)
    {
        if (state.Outcome.IsCompleted)
        {
            return ShaActionError.GameCompleted;
        }

        if (state.PendingCapturePlayer.HasValue)
        {
            return ShaActionError.CapturePending;
        }

        if (state.Phase == ShaGamePhase.PendingCapture)
        {
            return ShaActionError.CapturePending;
        }

        if (state.Phase != ShaGamePhase.NormalMovement)
        {
            return ShaActionError.IncorrectGamePhase;
        }

        if (action.ActingPlayer != state.CurrentPlayer)
        {
            return ShaActionError.WrongPlayer;
        }

        if (!ShaBoardDefinition.IsPlayable(action.From)
            || !ShaBoardDefinition.IsPlayable(action.To))
        {
            return ShaActionError.InvalidOrNonPlayablePosition;
        }

        var sourceOccupant = state.Board.GetOccupant(action.From);
        if (!sourceOccupant.HasValue)
        {
            return ShaActionError.EmptySourcePosition;
        }

        if (sourceOccupant.Value != action.ActingPlayer)
        {
            return ShaActionError.SourcePieceNotOwnedByActingPlayer;
        }

        if (action.From == action.To)
        {
            return ShaActionError.SamePosition;
        }

        if (!state.Board.IsEmpty(action.To))
        {
            return ShaActionError.OccupiedPosition;
        }

        if (!ShaBoardConnectivity.AreConnected(action.From, action.To))
        {
            return ShaActionError.PositionsNotDirectlyConnected;
        }

        return null;
    }

    private static ShaActionError? ValidateCapture(ShaGameState state, ShaCaptureAction action)
    {
        if (state.Outcome.IsCompleted)
        {
            return ShaActionError.GameCompleted;
        }

        if (state.Phase is not ShaGamePhase.InitialCapture
            and not ShaGamePhase.PendingCapture)
        {
            return ShaActionError.IncorrectGamePhase;
        }

        if (action.ActingPlayer != state.CurrentPlayer)
        {
            return ShaActionError.WrongPlayer;
        }

        if (state.Phase == ShaGamePhase.InitialCapture)
        {
            var entitlement = state.InitialCaptureEntitlements.Single(
                item => item.PlayerId == action.ActingPlayer);
            if (!entitlement.WasGranted || entitlement.WasUsed)
            {
                return ShaActionError.NoCaptureEntitlement;
            }
        }
        else if (state.PendingCapturePlayer != action.ActingPlayer)
        {
            return ShaActionError.NoCaptureEntitlement;
        }

        if (!ShaBoardDefinition.IsPlayable(action.Position))
        {
            return ShaActionError.InvalidOrNonPlayablePosition;
        }

        if (state.Board.GetOccupiedPositions(action.ActingPlayer.Opponent()).Count == 0)
        {
            return ShaActionError.NoAvailableCaptureTarget;
        }

        var targetOccupant = state.Board.GetOccupant(action.Position);
        if (!targetOccupant.HasValue)
        {
            return ShaActionError.EmptyCapturePosition;
        }

        if (targetOccupant.Value == action.ActingPlayer)
        {
            return ShaActionError.CaptureTargetNotOpponent;
        }

        return null;
    }

    private static bool IsMovementAvailable(ShaGameState state)
    {
        return !state.Outcome.IsCompleted
            && state.Phase == ShaGamePhase.NormalMovement
            && !state.PendingCapturePlayer.HasValue;
    }

    private static ShaBoardState CreateBoardAfterPlacement(
        ShaBoardState board,
        ShaPosition position,
        ShaPlayerId playerId)
    {
        var occupants = new List<KeyValuePair<ShaPosition, ShaPlayerId>>(ShaBoardDefinition.PlayablePositionCount);

        foreach (var existingPlayerId in new[] { ShaPlayerId.PlayerOne, ShaPlayerId.PlayerTwo })
        {
            occupants.AddRange(board.GetOccupiedPositions(existingPlayerId)
                .Select(existingPosition => new KeyValuePair<ShaPosition, ShaPlayerId>(
                    existingPosition,
                    existingPlayerId)));
        }

        occupants.Add(new KeyValuePair<ShaPosition, ShaPlayerId>(position, playerId));
        return new ShaBoardState(occupants);
    }

    private static ShaBoardState CreateBoardAfterMovement(
        ShaBoardState board,
        ShaMovementAction action)
    {
        var occupants = new List<KeyValuePair<ShaPosition, ShaPlayerId>>(
            ShaBoardDefinition.PlayablePositionCount);

        foreach (var playerId in new[] { ShaPlayerId.PlayerOne, ShaPlayerId.PlayerTwo })
        {
            occupants.AddRange(board.GetOccupiedPositions(playerId)
                .Where(position => position != action.From)
                .Select(position => new KeyValuePair<ShaPosition, ShaPlayerId>(position, playerId)));
        }

        occupants.Add(new KeyValuePair<ShaPosition, ShaPlayerId>(action.To, action.ActingPlayer));
        return new ShaBoardState(occupants);
    }

    private static ShaBoardState CreateBoardAfterCapture(ShaBoardState board, ShaPosition position)
    {
        var occupants = new List<KeyValuePair<ShaPosition, ShaPlayerId>>(
            ShaBoardDefinition.PlayablePositionCount - 1);

        foreach (var playerId in new[] { ShaPlayerId.PlayerOne, ShaPlayerId.PlayerTwo })
        {
            occupants.AddRange(board.GetOccupiedPositions(playerId)
                .Where(occupiedPosition => occupiedPosition != position)
                .Select(occupiedPosition => new KeyValuePair<ShaPosition, ShaPlayerId>(
                    occupiedPosition,
                    playerId)));
        }

        return new ShaBoardState(occupants);
    }

    private static ShaGameState ApplyEvaluatedOutcome(ShaGameState state)
    {
        if (state.Outcome.IsCompleted)
        {
            return state;
        }

        var outcome = ShaGameOutcomeEvaluator.Evaluate(state);
        if (!outcome.IsCompleted)
        {
            return state;
        }

        return new ShaGameState(
            state.Board,
            state.PlayerOne,
            state.PlayerTwo,
            state.StartingPlayer,
            state.CurrentPlayer,
            ShaGamePhase.Completed,
            state.InitialCaptureEntitlements,
            outcome: outcome);
    }

    private static ShaPlayer CreatePlayerAfterPlacement(ShaPlayer player)
    {
        return new ShaPlayer(
            player.PlayerId,
            player.PiecesNotYetPlaced - 1,
            player.CapturedPieceCount);
    }

    private static ShaPlayer CreatePlayerAfterCapture(ShaPlayer player)
    {
        return new ShaPlayer(
            player.PlayerId,
            player.PiecesNotYetPlaced,
            player.CapturedPieceCount + 1);
    }

    private static ShaInitialCaptureEntitlement[] ConsumeInitialCaptureEntitlement(
        IEnumerable<ShaInitialCaptureEntitlement> entitlements,
        ShaPlayerId playerId)
    {
        return entitlements
            .Select(entitlement => entitlement.PlayerId == playerId
                ? new ShaInitialCaptureEntitlement(
                    entitlement.PlayerId,
                    entitlement.FormedDuringPlacement,
                    entitlement.FormedFirstDuringPlacement,
                    entitlement.WasGranted,
                    entitlement.GrantedByFallback,
                    wasUsed: true)
                : entitlement)
            .ToArray();
    }

    private static ShaInitialCaptureEntitlement[] UpdateFormationEntitlement(
        ShaGameState state,
        ShaBoardState board,
        ShaPosition position,
        ShaPlayerId playerId)
    {
        var completedFormations = ShaFormationEvaluator.GetCompletedFormations(board, position, playerId);
        if (completedFormations.Count == 0)
        {
            return state.InitialCaptureEntitlements.ToArray();
        }

        return state.InitialCaptureEntitlements
            .Select(entitlement =>
            {
                if (entitlement.PlayerId != playerId || entitlement.WasGranted)
                {
                    return entitlement;
                }

                var formedFirst = entitlement.FormedFirstDuringPlacement
                    || state.FirstFormationPlayer is null;

                return new ShaInitialCaptureEntitlement(
                    playerId,
                    formedDuringPlacement: true,
                    formedFirstDuringPlacement: formedFirst,
                    wasGranted: true,
                    wasUsed: entitlement.WasUsed);
            })
            .ToArray();
    }

    private static (ShaInitialCaptureEntitlement[] Entitlements, ShaPlayerId FirstCapturePlayer)
        ResolveInitialCaptureOrder(
            ShaGameState state,
            ShaInitialCaptureEntitlement[] entitlements)
    {
        var granted = entitlements.Where(entitlement => entitlement.WasGranted).ToArray();
        if (granted.Length > 0)
        {
            var firstFormation = entitlements.SingleOrDefault(
                entitlement => entitlement.FormedFirstDuringPlacement);
            return (entitlements, firstFormation?.PlayerId ?? granted[0].PlayerId);
        }

        var fallbackPlayer = state.StartingPlayer.Opponent();
        var fallbackEntitlements = entitlements
            .Select(entitlement => entitlement.PlayerId == fallbackPlayer
                ? new ShaInitialCaptureEntitlement(
                    fallbackPlayer,
                    wasGranted: true,
                    grantedByFallback: true)
                : entitlement)
            .ToArray();

        return (fallbackEntitlements, fallbackPlayer);
    }
}
