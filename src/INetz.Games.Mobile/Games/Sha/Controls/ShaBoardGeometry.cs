using INetz.Games.Sha.Board;
using Microsoft.Maui.Graphics;

namespace INetz.Games.Mobile.Games.Sha.Controls;

public readonly struct ShaBoardGeometry
{
    private const float BoardScale = 0.82f;

    private ShaBoardGeometry(RectF bounds, float cellSize)
    {
        Bounds = bounds;
        CellSize = cellSize;
    }

    public RectF Bounds { get; }

    public float CellSize { get; }

    public bool IsValid =>
        float.IsFinite(Bounds.X)
        && float.IsFinite(Bounds.Y)
        && float.IsFinite(Bounds.Width)
        && float.IsFinite(Bounds.Height)
        && float.IsFinite(CellSize)
        && Bounds.Width > 0
        && Bounds.Height > 0
        && CellSize > 0;

    public static bool TryCreate(RectF viewport, out ShaBoardGeometry geometry)
    {
        geometry = default;
        if (!float.IsFinite(viewport.X)
            || !float.IsFinite(viewport.Y)
            || !float.IsFinite(viewport.Width)
            || !float.IsFinite(viewport.Height)
            || viewport.Width <= 0
            || viewport.Height <= 0)
        {
            return false;
        }

        var side = MathF.Min(viewport.Width, viewport.Height);
        var cellSize = side / ShaBoardDefinition.ColumnCount;
        if (!float.IsFinite(cellSize) || cellSize <= 0)
        {
            return false;
        }

        var bounds = new RectF(
            viewport.X + (viewport.Width - side) / 2,
            viewport.Y + (viewport.Height - side) / 2,
            side,
            side);
        geometry = new ShaBoardGeometry(bounds, cellSize);
        return true;
    }

    public static bool TryCreateBoard(RectF viewport, out ShaBoardGeometry geometry)
    {
        geometry = default;
        if (!float.IsFinite(viewport.X)
            || !float.IsFinite(viewport.Y)
            || !float.IsFinite(viewport.Width)
            || !float.IsFinite(viewport.Height)
            || viewport.Width <= 0
            || viewport.Height <= 0)
        {
            return false;
        }

        var boardSide = MathF.Min(viewport.Width, viewport.Height) * BoardScale;
        if (!float.IsFinite(boardSide) || boardSide <= 0)
        {
            return false;
        }

        var boardViewport = new RectF(
            viewport.X + (viewport.Width - boardSide) / 2,
            viewport.Y + (viewport.Height - boardSide) / 2,
            boardSide,
            boardSide);
        return TryCreate(boardViewport, out geometry);
    }

    public RectF GetCellBounds(ShaPosition position)
    {
        if (!IsValid)
        {
            throw new InvalidOperationException("Board geometry has not been initialized.");
        }

        if (!position.IsValid)
        {
            throw new ArgumentException("The position must be a valid grid coordinate.", nameof(position));
        }

        return new RectF(
            Bounds.X + position.ColumnIndex * CellSize,
            Bounds.Y + position.RowIndex * CellSize,
            CellSize,
            CellSize);
    }

    public bool TryGetPosition(PointF point, out ShaPosition position)
    {
        position = default;
        if (!IsValid
            || !float.IsFinite(point.X)
            || !float.IsFinite(point.Y)
            || point.X < Bounds.X
            || point.Y < Bounds.Y
            || point.X >= Bounds.X + Bounds.Width
            || point.Y >= Bounds.Y + Bounds.Height)
        {
            return false;
        }

        var column = (int)((point.X - Bounds.X) / CellSize);
        var row = (int)((point.Y - Bounds.Y) / CellSize);
        if ((uint)row >= ShaBoardDefinition.RowCount
            || (uint)column >= ShaBoardDefinition.ColumnCount)
        {
            return false;
        }

        position = new ShaPosition(row, column);
        return true;
    }
}
