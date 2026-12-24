namespace INetz.Games.Sha.Enums;

/// <summary>
/// Confirmed categories for a completed Sha game. This enum does not evaluate
/// whether an outcome condition has occurred.
/// </summary>
public enum ShaGameOutcomeReason
{
    FewerThanThreePieces = 1,
    ThreePiecesAndNoLegalMove = 2,
    Concession = 3
}
