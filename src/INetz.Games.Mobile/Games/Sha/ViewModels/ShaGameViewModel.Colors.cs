using INetz.Games.Mobile.Games.Sha.Models;
using Microsoft.Maui.Graphics;

namespace INetz.Games.Mobile.Games.Sha.ViewModels;

public sealed partial class ShaGameViewModel
{
    public Color PlayerOnePieceColor => ShaBoardTheme.Default.PlayerOnePiece;

    public Color PlayerTwoPieceColor => ShaBoardTheme.Default.PlayerTwoPiece;
}
