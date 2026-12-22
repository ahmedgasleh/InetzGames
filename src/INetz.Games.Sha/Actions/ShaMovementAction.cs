using INetz.Games.Sha.Board;
using INetz.Games.Sha.Enums;

namespace INetz.Games.Sha.Actions;

/// <summary>
/// A request to move between two grid coordinates. Connectivity, occupancy,
/// and turn rules are not validated here.
/// </summary>
public sealed class ShaMovementAction : ShaGameAction
{
    public ShaMovementAction(
        ShaPlayerId actingPlayer,
        ShaPosition from,
        ShaPosition to)
        : base(actingPlayer)
    {
        ShaGameAction.ValidatePosition(from, nameof(from));
        ShaGameAction.ValidatePosition(to, nameof(to));
        From = from;
        To = to;
    }

    public ShaPosition From { get; }

    public ShaPosition To { get; }
}
