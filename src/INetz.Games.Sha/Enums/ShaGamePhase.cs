namespace INetz.Games.Sha.Enums;

/// <summary>
/// The represented phase of a Sha game. This enum does not implement
/// transitions between phases.
/// </summary>
public enum ShaGamePhase
{
    Placement = 1,
    InitialCapture = 2,
    NormalMovement = 3,
    PendingCapture = 4,
    Completed = 5
}
