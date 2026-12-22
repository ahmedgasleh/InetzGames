using INetz.Games.Sha.Board;
using INetz.Games.Sha.Enums;

namespace INetz.Games.Sha.Actions;

/// <summary>
/// A request to place a piece at a grid coordinate. Playability and game rules
/// are not validated here.
/// </summary>
public sealed class ShaPlacementAction : ShaGameAction
{
    public ShaPlacementAction(ShaPlayerId actingPlayer, ShaPosition position)
        : base(actingPlayer)
    {
        ValidatePosition(position, nameof(position));
        Position = position;
    }

    public ShaPosition Position { get; }
}
