namespace INetz.Games.Sha.Results;

/// <summary>
/// Stable machine-readable reasons why a Sha action was rejected.
/// </summary>
public enum ShaActionError
{
    IncorrectGamePhase = 1,
    WrongPlayer = 2,
    InvalidOrNonPlayablePosition = 3,
    OccupiedPosition = 4,
    NoPiecesRemainingToPlace = 5,
    GameCompleted = 6,
    CapturePending = 7,
    EmptySourcePosition = 8,
    SourcePieceNotOwnedByActingPlayer = 9,
    SamePosition = 10,
    PositionsNotDirectlyConnected = 11,
    NoCaptureEntitlement = 12,
    EmptyCapturePosition = 13,
    CaptureTargetNotOpponent = 14,
    NoAvailableCaptureTarget = 15
}
