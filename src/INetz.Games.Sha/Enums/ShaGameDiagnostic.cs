namespace INetz.Games.Sha.Enums;

/// <summary>
/// Identifies unresolved game situations that are not completed outcomes.
/// </summary>
public enum ShaGameDiagnostic
{
    // Retained for source compatibility with older presentation code. No longer emitted.
    BlockedMovementRuleUnresolved = 1,
    PendingCaptureTargetsUnavailable = 2
}
