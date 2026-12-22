using INetz.Games.Sha.Enums;

namespace INetz.Games.Sha.Models;

/// <summary>
/// Immutable recorded facts about one player's initial capture entitlement.
/// This type does not evaluate formations, grant, or consume entitlements.
/// </summary>
public sealed class ShaInitialCaptureEntitlement
{
    public ShaInitialCaptureEntitlement(
        ShaPlayerId playerId,
        bool formedDuringPlacement = false,
        bool formedFirstDuringPlacement = false,
        bool wasGranted = false,
        bool grantedByFallback = false,
        bool wasUsed = false)
    {
        if (!playerId.IsSupported())
        {
            throw new ArgumentOutOfRangeException(nameof(playerId), playerId, "Unsupported Sha player.");
        }

        if (formedFirstDuringPlacement && !formedDuringPlacement)
        {
            throw new ArgumentException(
                "A player recorded as forming first must have formed during placement.",
                nameof(formedFirstDuringPlacement));
        }

        if (grantedByFallback && (formedDuringPlacement || formedFirstDuringPlacement))
        {
            throw new ArgumentException(
                "The fallback entitlement applies only when the player did not form during placement.",
                nameof(grantedByFallback));
        }

        if (grantedByFallback && !wasGranted)
        {
            throw new ArgumentException(
                "A fallback grant must be recorded as granted.",
                nameof(grantedByFallback));
        }

        if (wasGranted && !formedDuringPlacement && !grantedByFallback)
        {
            throw new ArgumentException(
                "An initial capture grant must have a recorded placement formation or fallback.",
                nameof(wasGranted));
        }

        if (wasUsed && !wasGranted)
        {
            throw new ArgumentException(
                "An initial capture cannot be marked used unless its entitlement was granted.",
                nameof(wasUsed));
        }

        PlayerId = playerId;
        FormedDuringPlacement = formedDuringPlacement;
        FormedFirstDuringPlacement = formedFirstDuringPlacement;
        WasGranted = wasGranted;
        GrantedByFallback = grantedByFallback;
        WasUsed = wasUsed;
    }

    public ShaPlayerId PlayerId { get; }

    public bool FormedDuringPlacement { get; }

    public bool FormedFirstDuringPlacement { get; }

    public bool WasGranted { get; }

    public bool GrantedByFallback { get; }

    public bool WasUsed { get; }
}
