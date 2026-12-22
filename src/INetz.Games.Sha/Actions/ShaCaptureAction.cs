using INetz.Games.Sha.Board;
using INetz.Games.Sha.Enums;

namespace INetz.Games.Sha.Actions;

/// <summary>
/// A request to capture a piece at a grid coordinate. Occupancy and capture
/// eligibility are not validated here.
/// </summary>
public sealed class ShaCaptureAction : ShaGameAction
{
    public ShaCaptureAction(ShaPlayerId actingPlayer, ShaPosition position)
        : base(actingPlayer)
    {
        ShaGameAction.ValidatePosition(position, nameof(position));
        Position = position;
    }

    public ShaPosition Position { get; }
}
