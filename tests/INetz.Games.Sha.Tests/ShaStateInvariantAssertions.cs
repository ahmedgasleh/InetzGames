using INetz.Games.Sha.Board;
using INetz.Games.Sha.Engine;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;

namespace INetz.Games.Sha.Tests;

internal enum ShaTransitionKind
{
    Placement,
    Movement,
    Capture
}

internal static class ShaStateInvariantAssertions
{
    public static string? FindViolation(ShaGameState state, ShaGameEngine engine)
    {
        if (ShaBoardDefinition.PlayablePositions.Count != 24)
        {
            return "The board definition does not expose exactly 24 playable positions.";
        }

        if (state.Players.Count != 2
            || state.PlayerOne.PlayerId != ShaPlayerId.PlayerOne
            || state.PlayerTwo.PlayerId != ShaPlayerId.PlayerTwo)
        {
            return "The game state does not contain exactly the two supported players.";
        }

        var playerOnePositions = state.Board.GetOccupiedPositions(ShaPlayerId.PlayerOne);
        var playerTwoPositions = state.Board.GetOccupiedPositions(ShaPlayerId.PlayerTwo);
        var occupiedPositions = playerOnePositions.Concat(playerTwoPositions).ToArray();
        if (occupiedPositions.Distinct().Count() != occupiedPositions.Length)
        {
            return "An occupied position is assigned to more than one player.";
        }

        if (occupiedPositions.Any(position => !ShaBoardDefinition.IsPlayable(position)))
        {
            return "The board contains an occupied non-playable position.";
        }

        if (state.Board.GetPieceCount(ShaPlayerId.PlayerOne) != state.PlayerOne.PiecesOnBoard
            || state.Board.GetPieceCount(ShaPlayerId.PlayerTwo) != state.PlayerTwo.PiecesOnBoard)
        {
            return "Player on-board counts do not match board occupancy.";
        }

        foreach (var player in state.Players)
        {
            if (player.PiecesNotYetPlaced
                + player.PiecesOnBoard
                + player.CapturedPieceCount != ShaPlayer.InitialPieceAllocation)
            {
                return $"{player.PlayerId} does not conserve its 12-piece allocation.";
            }
        }

        if (occupiedPositions.Length > ShaBoardDefinition.PlayablePositionCount)
        {
            return "The board contains more pieces than playable positions.";
        }

        if (state.PlacementProgress is < 0 or > 24
            || occupiedPositions.Length
                + state.PlayerOne.CapturedPieceCount
                + state.PlayerTwo.CapturedPieceCount != state.PlacementProgress)
        {
            return "Placement progress does not match placed, captured, and on-board pieces.";
        }

        var entitlements = state.InitialCaptureEntitlements;
        if (entitlements.Count != 2
            || entitlements.Select(entitlement => entitlement.PlayerId).Distinct().Count() != 2
            || entitlements.Any(entitlement => !entitlement.PlayerId.IsSupported())
            || entitlements.Any(entitlement => entitlement.WasUsed && !entitlement.WasGranted))
        {
            return "Initial capture entitlement records are inconsistent.";
        }

        if ((state.Phase == ShaGamePhase.PendingCapture)
            != state.PendingCapturePlayer.HasValue
            || (state.PendingCapturePlayer.HasValue
                && state.PendingCapturePlayer.Value != state.CurrentPlayer))
        {
            return "Pending capture ownership and current-player state disagree.";
        }

        if (state.Phase == ShaGamePhase.Placement)
        {
            if (state.PlacementProgress >= 24
                || state.PlayerOne.CapturedPieceCount != 0
                || state.PlayerTwo.CapturedPieceCount != 0)
            {
                return "Placement phase has invalid progress or captured pieces.";
            }
        }
        else if (state.PlacementProgress != 24)
        {
            return "A post-placement phase does not represent all 24 initial placements.";
        }

        if (state.Phase == ShaGamePhase.InitialCapture)
        {
            var currentEntitlement = entitlements.Single(
                entitlement => entitlement.PlayerId == state.CurrentPlayer);
            if (!currentEntitlement.WasGranted || currentEntitlement.WasUsed)
            {
                return "Initial capture is assigned to a player without an unused entitlement.";
            }
        }

        if (state.Outcome.IsCompleted)
        {
            if (state.Phase != ShaGamePhase.Completed
                || !state.Outcome.Winner.HasValue
                || !state.Outcome.Loser.HasValue
                || !state.Outcome.Reason.HasValue
                || state.Outcome.Winner.Value != state.Outcome.Loser.Value.Opponent()
                || state.CurrentPlayer != state.Outcome.Loser.Value)
            {
                return "Completed-game phase, current player, and outcome details disagree.";
            }

            var loser = state.GetPlayer(state.Outcome.Loser.Value);
            if (state.Outcome.Reason == ShaGameOutcomeReason.FewerThanThreePieces)
            {
                if (loser.PiecesOnBoard >= 3)
                {
                    return "Fewer-than-three outcome does not match the loser's piece count.";
                }
            }
            else if (state.Outcome.Reason == ShaGameOutcomeReason.ThreePiecesAndNoLegalMove)
            {
                if (loser.PiecesOnBoard != 3)
                {
                    return "Three-piece blockade outcome does not match the loser's piece count.";
                }

                var preOutcomeState = new ShaGameState(
                    state.Board,
                    state.PlayerOne,
                    state.PlayerTwo,
                    state.StartingPlayer,
                    state.Outcome.Loser.Value,
                    ShaGamePhase.NormalMovement,
                    state.InitialCaptureEntitlements);
                if (engine.GetLegalMovementActions(preOutcomeState).Count != 0)
                {
                    return "A completed three-piece blockade has a legal movement.";
                }
            }

            if (engine.GetLegalPlacementPositions(state).Count != 0
                || engine.GetLegalMovementActions(state).Count != 0
                || engine.GetLegalCapturePositions(state).Count != 0
                || ShaGameOutcomeEvaluator.GetDiagnostic(state).HasValue)
            {
                return "A completed game exposes legal actions or an unresolved diagnostic.";
            }
        }
        else
        {
            if (state.Phase == ShaGamePhase.Completed
                || state.Outcome.Winner.HasValue
                || state.Outcome.Loser.HasValue
                || state.Outcome.Reason.HasValue)
            {
                return "An ongoing game contains completed-outcome data.";
            }

            if (state.Phase == ShaGamePhase.NormalMovement)
            {
                var currentPieces = state.GetPlayer(state.CurrentPlayer).PiecesOnBoard;
                var legalMoves = engine.GetLegalMovementActions(state);
                if (currentPieces < 3
                    || (currentPieces == 3 && legalMoves.Count == 0))
                {
                    return "A confirmed losing condition was not evaluated at the movement turn boundary.";
                }
            }
        }

        return null;
    }

    public static string Snapshot(ShaGameState state)
    {
        var occupancy = string.Join(
            ",",
            ShaBoardDefinition.PlayablePositions.Select(position =>
                $"{position}={state.Board.GetOccupant(position)?.ToString() ?? "-"}"));
        var players = string.Join(
            ",",
            state.Players.Select(player =>
                $"{player.PlayerId}:{player.PiecesNotYetPlaced}:"
                + $"{player.PiecesOnBoard}:{player.CapturedPieceCount}"));
        var entitlements = string.Join(
            ",",
            state.InitialCaptureEntitlements.Select(entitlement =>
                $"{entitlement.PlayerId}:{entitlement.FormedDuringPlacement}:"
                + $"{entitlement.FormedFirstDuringPlacement}:{entitlement.WasGranted}:"
                + $"{entitlement.GrantedByFallback}:{entitlement.WasUsed}"));

        return $"{state.StartingPlayer}|{state.CurrentPlayer}|{state.Phase}|{state.JareOodan}|"
            + $"{state.PendingCapturePlayer}|{state.Outcome.Winner}|{state.Outcome.Loser}|"
            + $"{state.Outcome.Reason}|{state.PlacementProgress}|{players}|"
            + $"{entitlements}|{occupancy}";
    }

    public static string? FindTransitionViolation(
        ShaGameState before,
        ShaGameState after,
        ShaTransitionKind kind,
        ShaPlayerId actingPlayer,
        ShaPosition position,
        ShaPosition? destination = null)
    {
        switch (kind)
        {
            case ShaTransitionKind.Placement:
                if (before.Board.GetOccupant(position).HasValue
                    || after.Board.GetOccupant(position) != actingPlayer
                    || after.PlacementProgress != before.PlacementProgress + 1
                    || after.GetPlayer(actingPlayer).PiecesOnBoard
                        != before.GetPlayer(actingPlayer).PiecesOnBoard + 1
                    || after.GetPlayer(actingPlayer).PiecesNotYetPlaced
                        != before.GetPlayer(actingPlayer).PiecesNotYetPlaced - 1)
                {
                    return "Placement did not introduce exactly one piece.";
                }

                break;

            case ShaTransitionKind.Movement:
                if (!destination.HasValue
                    || before.Board.GetOccupant(position) != actingPlayer
                    || before.Board.GetOccupant(destination.Value).HasValue
                    || after.Board.GetOccupant(position).HasValue
                    || after.Board.GetOccupant(destination.Value) != actingPlayer
                    || before.PlacementProgress != after.PlacementProgress
                    || before.Players.Zip(after.Players).Any(pair =>
                        pair.First.PiecesOnBoard != pair.Second.PiecesOnBoard
                        || pair.First.PiecesNotYetPlaced != pair.Second.PiecesNotYetPlaced
                        || pair.First.CapturedPieceCount != pair.Second.CapturedPieceCount))
                {
                    return "Movement did not preserve piece allocations and move exactly one piece.";
                }

                break;

            case ShaTransitionKind.Capture:
                var capturedPlayer = before.Board.GetOccupant(position);
                if (!capturedPlayer.HasValue
                    || capturedPlayer.Value == actingPlayer
                    || after.Board.GetOccupant(position).HasValue
                    || after.GetPlayer(capturedPlayer.Value).PiecesOnBoard
                        != before.GetPlayer(capturedPlayer.Value).PiecesOnBoard - 1
                    || after.GetPlayer(capturedPlayer.Value).CapturedPieceCount
                        != before.GetPlayer(capturedPlayer.Value).CapturedPieceCount + 1)
                {
                    return "Capture did not remove exactly one opposing piece.";
                }

                break;

            default:
                return $"Unsupported test transition kind: {kind}.";
        }

        return null;
    }
}
