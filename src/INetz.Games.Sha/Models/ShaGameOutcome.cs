using INetz.Games.Sha.Enums;

namespace INetz.Games.Sha.Models;

/// <summary>
/// Immutable ongoing or completed game outcome data. It does not evaluate
/// winning conditions.
/// </summary>
public sealed class ShaGameOutcome
{
    private ShaGameOutcome()
    {
        IsCompleted = false;
    }

    private ShaGameOutcome(ShaPlayerId winner, ShaGameOutcomeReason reason)
    {
        IsCompleted = true;
        Winner = winner;
        Loser = winner.Opponent();
        Reason = reason;
    }

    public static ShaGameOutcome Ongoing { get; } = new();

    public bool IsCompleted { get; }

    public ShaPlayerId? Winner { get; }

    public ShaPlayerId? Loser { get; }

    public ShaGameOutcomeReason? Reason { get; }

    public static ShaGameOutcome CreateCompleted(
        ShaPlayerId winner,
        ShaGameOutcomeReason reason)
    {
        if (!winner.IsSupported())
        {
            throw new ArgumentOutOfRangeException(nameof(winner), winner, "Unsupported Sha player.");
        }

        if (reason is not ShaGameOutcomeReason.FewerThanThreePieces
            and not ShaGameOutcomeReason.ThreePiecesAndNoLegalMove
            and not ShaGameOutcomeReason.Concession)
        {
            throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unsupported Sha outcome reason.");
        }

        return new ShaGameOutcome(winner, reason);
    }
}
