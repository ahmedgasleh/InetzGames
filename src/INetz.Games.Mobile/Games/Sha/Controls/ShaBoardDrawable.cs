using INetz.Games.Mobile.Games.Sha.Models;
using INetz.Games.Sha.Board;
using INetz.Games.Sha.Enums;
using Microsoft.Maui.Graphics;

namespace INetz.Games.Mobile.Games.Sha.Controls;

public sealed class ShaBoardDrawable : IDrawable
{
    public ShaBoardState? BoardState { get; set; }

    public ShaPosition? SelectedPosition { get; set; }

    public IReadOnlyList<ShaPosition> LegalDestinationPositions { get; set; } =
        Array.Empty<ShaPosition>();

    public bool ShowCoordinates { get; set; }

    public ShaBoardTheme Theme { get; set; } = ShaBoardTheme.Default;

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        ArgumentNullException.ThrowIfNull(canvas);

        if (!float.IsFinite(dirtyRect.X)
            || !float.IsFinite(dirtyRect.Y)
            || !float.IsFinite(dirtyRect.Width)
            || !float.IsFinite(dirtyRect.Height)
            || dirtyRect.Width <= 0
            || dirtyRect.Height <= 0)
        {
            return;
        }

        canvas.FillColor = Theme.CanvasBackground;
        canvas.FillRectangle(dirtyRect);

        if (!ShaBoardGeometry.TryCreateBoard(dirtyRect, out var geometry))
        {
            return;
        }

        DrawSquares(canvas, geometry);
        DrawLegalDestinationMarkers(canvas, geometry);
        DrawSelectedPosition(canvas, geometry);
        DrawBoardBorder(canvas, geometry);
        if (ShowCoordinates)
        {
            DrawCoordinates(canvas, geometry);
        }
    }

    private void DrawSquares(ICanvas canvas, ShaBoardGeometry geometry)
    {
        var lineWidth = MathF.Max(0.75f, geometry.CellSize * 0.012f);
        for (var row = 0; row < ShaBoardDefinition.RowCount; row++)
        {
            for (var column = 0; column < ShaBoardDefinition.ColumnCount; column++)
            {
                var position = new ShaPosition(row, column);
                var bounds = geometry.GetCellBounds(position);
                var isPlayable = ShaBoardDefinition.IsPlayable(position);

                canvas.FillColor = isPlayable
                    ? Theme.PlayableSquare
                    : Theme.NonPlayableSquare;
                canvas.FillRectangle(bounds);
                canvas.StrokeColor = Theme.GridLine;
                canvas.StrokeSize = lineWidth;
                canvas.DrawRectangle(bounds);

                if (isPlayable && BoardState?.GetOccupant(position) is ShaPlayerId playerId)
                {
                    DrawPiece(canvas, bounds, playerId, geometry.CellSize);
                }
            }
        }
    }

    private void DrawBoardBorder(ICanvas canvas, ShaBoardGeometry geometry)
    {
        canvas.StrokeColor = Theme.BoardBorder;
        canvas.StrokeSize = MathF.Max(1.25f, geometry.CellSize * 0.035f);
        canvas.DrawRectangle(geometry.Bounds);
    }

    private void DrawLegalDestinationMarkers(ICanvas canvas, ShaBoardGeometry geometry)
    {
        foreach (var position in LegalDestinationPositions)
        {
            if (!ShaBoardDefinition.IsPlayable(position)
                || BoardState?.GetOccupant(position) is not null)
            {
                continue;
            }

            var bounds = geometry.GetCellBounds(position);
            var centerX = bounds.X + bounds.Width / 2;
            var centerY = bounds.Y + bounds.Height / 2;
            var radius = geometry.CellSize * 0.12f;

            canvas.FillColor = Theme.LegalDestination;
            canvas.FillCircle(centerX, centerY, radius);
            canvas.StrokeColor = Theme.BoardBorder;
            canvas.StrokeSize = MathF.Max(0.75f, geometry.CellSize * 0.012f);
            canvas.DrawCircle(centerX, centerY, radius);
        }
    }

    private void DrawSelectedPosition(ICanvas canvas, ShaBoardGeometry geometry)
    {
        if (SelectedPosition is not ShaPosition position
            || !ShaBoardDefinition.IsPlayable(position))
        {
            return;
        }

        var bounds = geometry.GetCellBounds(position);
        var inset = geometry.CellSize * 0.075f;
        canvas.StrokeColor = Theme.SelectionOutline;
        canvas.StrokeSize = MathF.Max(2f, geometry.CellSize * 0.055f);
        canvas.DrawRectangle(new RectF(
            bounds.X + inset,
            bounds.Y + inset,
            bounds.Width - inset * 2,
            bounds.Height - inset * 2));
    }

    private void DrawCoordinates(ICanvas canvas, ShaBoardGeometry geometry)
    {
        var labelFontSize = Math.Clamp(geometry.CellSize * 0.27f, 7f, 18f);
        var labelSize = geometry.CellSize * 0.62f;
        canvas.FontColor = Theme.CoordinateText;
        canvas.FontSize = labelFontSize;

        for (var column = 0; column < ShaBoardDefinition.ColumnCount; column++)
        {
            var cell = geometry.GetCellBounds(new ShaPosition(0, column));
            canvas.DrawString(
                ((char)('A' + column)).ToString(),
                cell.X,
                geometry.Bounds.Y - labelSize,
                cell.Width,
                labelSize,
                HorizontalAlignment.Center,
                VerticalAlignment.Center);
        }

        for (var row = 0; row < ShaBoardDefinition.RowCount; row++)
        {
            var cell = geometry.GetCellBounds(new ShaPosition(row, 0));
            canvas.DrawString(
                (row + 1).ToString(),
                geometry.Bounds.X - labelSize,
                cell.Y,
                labelSize,
                cell.Height,
                HorizontalAlignment.Center,
                VerticalAlignment.Center);
        }
    }

    private void DrawPiece(ICanvas canvas, RectF cellBounds, ShaPlayerId playerId, float cellSize)
    {
        var centerX = cellBounds.X + cellBounds.Width / 2;
        var centerY = cellBounds.Y + cellBounds.Height / 2;
        var radius = cellSize * 0.34f;
        var pieceColor = playerId == ShaPlayerId.PlayerOne
            ? Theme.PlayerOnePiece
            : Theme.PlayerTwoPiece;
        var outlineColor = playerId == ShaPlayerId.PlayerOne
            ? Theme.PlayerOneOutline
            : Theme.PlayerTwoOutline;
        var accentColor = playerId == ShaPlayerId.PlayerOne
            ? Theme.PlayerOneAccent
            : Theme.PlayerTwoAccent;

        canvas.FillColor = pieceColor;
        canvas.FillCircle(centerX, centerY, radius);
        canvas.StrokeColor = outlineColor;
        canvas.StrokeSize = MathF.Max(1f, cellSize * 0.025f);
        canvas.DrawCircle(centerX, centerY, radius);

        if (playerId == ShaPlayerId.PlayerOne)
        {
            canvas.StrokeColor = accentColor;
            canvas.StrokeSize = MathF.Max(0.75f, cellSize * 0.014f);
            canvas.DrawCircle(centerX, centerY, radius * 0.68f);
        }
        else
        {
            canvas.FillColor = accentColor;
            canvas.FillCircle(centerX, centerY, radius * 0.17f);
        }
    }
}
