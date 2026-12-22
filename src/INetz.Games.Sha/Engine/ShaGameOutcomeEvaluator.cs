using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;

namespace INetz.Games.Sha.Engine;

/// <summary>
/// Evaluates confirmed Sha losing conditions without modifying a game state.
/// </summary>
public static class ShaGameOutcomeEvaluator
{
    private static readonly ShaGameEngine GameEngine = new();

    /// <summary>
    /// Evaluates a normal movement turn, returning an existing completed
    /// outcome unchanged or a confirmed loss for the current player.
    /// </summary>
    public static ShaGameOutcome Evaluate(ShaGameState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (state.Outcome.IsCompleted || state.Phase != ShaGamePhase.NormalMovement)
        {
            return state.Outcome;
        }

        var currentPlayer = state.GetPlayer(state.CurrentPlayer);
        if (currentPlayer.PiecesOnBoard < 3)
        {
            return ShaGameOutcome.CreateCompleted(
                state.CurrentPlayer.Opponent(),
                ShaGameOutcomeReason.FewerThanThreePieces);
        }

        if (currentPlayer.PiecesOnBoard == 3
            && GameEngine.GetLegalMovementActions(state).Count == 0)
        {
            return ShaGameOutcome.CreateCompleted(
                state.CurrentPlayer.Opponent(),
                ShaGameOutcomeReason.ThreePiecesAndNoLegalMove);
        }

        return state.Outcome;
    }

    /// <summary>
    /// Identifies unresolved blocked movement or pending-capture situations.
    /// </summary>
    public static ShaGameDiagnostic? GetDiagnostic(ShaGameState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (state.Outcome.IsCompleted)
        {
            return null;
        }

        if (state.Phase == ShaGamePhase.NormalMovement
            && state.GetPlayer(state.CurrentPlayer).PiecesOnBoard > 3
            && GameEngine.GetLegalMovementActions(state).Count == 0)
        {
            return ShaGameDiagnostic.BlockedMovementRuleUnresolved;
        }

        if (state.Phase == ShaGamePhase.PendingCapture
            && GameEngine.GetLegalCapturePositions(state).Count == 0)
        {
            return ShaGameDiagnostic.PendingCaptureTargetsUnavailable;
        }

        return null;
    }
}
