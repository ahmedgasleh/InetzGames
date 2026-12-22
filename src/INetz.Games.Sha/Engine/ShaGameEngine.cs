using INetz.Games.Sha.Actions;
using INetz.Games.Sha.Board;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;
using INetz.Games.Sha.Results;
using INetz.Games.Sha.Rules;

namespace INetz.Games.Sha.Engine;

/// <summary>
/// Executes the confirmed Sha placement phase only.
/// </summary>
public sealed class ShaGameEngine
{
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

    private static ShaPlayer CreatePlayerAfterPlacement(ShaPlayer player)
    {
        return new ShaPlayer(
            player.PlayerId,
            player.PiecesNotYetPlaced - 1,
            player.CapturedPieceCount);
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
