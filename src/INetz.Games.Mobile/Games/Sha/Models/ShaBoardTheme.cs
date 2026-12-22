using Microsoft.Maui.Graphics;

namespace INetz.Games.Mobile.Games.Sha.Models;

public sealed class ShaBoardTheme
{
    public static ShaBoardTheme Default { get; } = new();

    public Color CanvasBackground { get; } = Color.FromArgb("#F4EEE4");

    public Color PlayableSquare { get; } = Color.FromArgb("#40584A");

    public Color NonPlayableSquare { get; } = Color.FromArgb("#DDC8A2");

    public Color GridLine { get; } = Color.FromArgb("#8A7458");

    public Color BoardBorder { get; } = Color.FromArgb("#5B4635");

    public Color SelectionOutline { get; } = Color.FromArgb("#F5C45E");

    public Color LegalDestination { get; } = Color.FromArgb("#E8B94F");

    public Color CoordinateText { get; } = Color.FromArgb("#44392E");

    public Color PlayerOnePiece { get; } = Color.FromArgb("#FFF3D9");

    public Color PlayerOneOutline { get; } = Color.FromArgb("#625747");

    public Color PlayerOneAccent { get; } = Color.FromArgb("#B9914B");

    public Color PlayerTwoPiece { get; } = Color.FromArgb("#C9654A");

    public Color PlayerTwoOutline { get; } = Color.FromArgb("#512B25");

    public Color PlayerTwoAccent { get; } = Color.FromArgb("#FFE4CE");
}
