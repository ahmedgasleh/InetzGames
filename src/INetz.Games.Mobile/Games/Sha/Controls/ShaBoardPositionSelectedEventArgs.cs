using INetz.Games.Sha.Board;

namespace INetz.Games.Mobile.Games.Sha.Controls;

public sealed class ShaBoardPositionSelectedEventArgs(ShaPosition position) : EventArgs
{
    public ShaPosition Position { get; } = position;
}
