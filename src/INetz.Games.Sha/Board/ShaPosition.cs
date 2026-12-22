using System.Globalization;

namespace INetz.Games.Sha.Board;

/// <summary>
/// A coordinate on the 7 by 7 Sha grid. Row and column indexes are zero-based,
/// with row 0 at the top and column 0 at the left.
/// </summary>
public readonly struct ShaPosition : IEquatable<ShaPosition>
{
    private const int BoardSize = 7;
    private readonly byte _encoded;

    /// <summary>
    /// Creates a grid coordinate from zero-based row and column indexes.
    /// </summary>
    public ShaPosition(int rowIndex, int columnIndex)
    {
        if ((uint)rowIndex >= BoardSize)
        {
            throw new ArgumentOutOfRangeException(nameof(rowIndex), rowIndex, "Row index must be between 0 and 6.");
        }

        if ((uint)columnIndex >= BoardSize)
        {
            throw new ArgumentOutOfRangeException(nameof(columnIndex), columnIndex, "Column index must be between 0 and 6.");
        }

        _encoded = (byte)(rowIndex * BoardSize + columnIndex + 1);
    }

    /// <summary>
    /// Gets whether this value represents a grid coordinate. The default value
    /// is invalid.
    /// </summary>
    public bool IsValid => _encoded is > 0 and <= BoardSize * BoardSize;

    /// <summary>
    /// Gets the zero-based row index, where 0 is row 1.
    /// </summary>
    public int RowIndex => GetIndex() / BoardSize;

    /// <summary>
    /// Gets the zero-based column index, where 0 is column A.
    /// </summary>
    public int ColumnIndex => GetIndex() % BoardSize;

    internal int Index => GetIndex();

    /// <summary>
    /// Parses a coordinate in the range A1 through G7. Parsing is
    /// case-insensitive. Grid coordinates such as D4 are valid even when they
    /// are not playable positions.
    /// </summary>
    public static ShaPosition Parse(string coordinate)
    {
        ArgumentNullException.ThrowIfNull(coordinate);

        if (!TryParse(coordinate, out var position))
        {
            throw new FormatException($"'{coordinate}' is not a Sha grid coordinate from A1 through G7.");
        }

        return position;
    }

    /// <summary>
    /// Tries to parse a coordinate in the range A1 through G7.
    /// </summary>
    public static bool TryParse(string? coordinate, out ShaPosition position)
    {
        if (coordinate is { Length: 2 })
        {
            var column = char.ToUpperInvariant(coordinate[0]) - 'A';
            var row = coordinate[1] - '1';

            if ((uint)row < BoardSize && (uint)column < BoardSize)
            {
                position = new ShaPosition(row, column);
                return true;
            }
        }

        position = default;
        return false;
    }

    /// <summary>
    /// Returns the coordinate in column-row notation (for example, A1).
    /// </summary>
    public override string ToString()
    {
        if (!IsValid)
        {
            return "<invalid>";
        }

        return string.Concat(
            (char)('A' + ColumnIndex),
            (RowIndex + 1).ToString(CultureInfo.InvariantCulture));
    }

    public bool Equals(ShaPosition other) => _encoded == other._encoded;

    public override bool Equals(object? obj) => obj is ShaPosition other && Equals(other);

    public override int GetHashCode() => _encoded.GetHashCode();

    public static bool operator ==(ShaPosition left, ShaPosition right) => left.Equals(right);

    public static bool operator !=(ShaPosition left, ShaPosition right) => !left.Equals(right);

    private int GetIndex()
    {
        if (!IsValid)
        {
            throw new InvalidOperationException("The default ShaPosition does not represent a grid coordinate.");
        }

        return _encoded - 1;
    }
}
