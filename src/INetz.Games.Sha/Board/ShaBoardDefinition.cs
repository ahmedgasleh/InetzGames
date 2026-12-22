namespace INetz.Games.Sha.Board;

/// <summary>
/// The immutable playable mask for the Sha board.
/// </summary>
public static class ShaBoardDefinition
{
    private static readonly string[] RowMasks =
    [
        "1001001",
        "0101010",
        "0011100",
        "1110111",
        "0011100",
        "0101010",
        "1001001"
    ];

    /// <summary>
    /// Gets the number of grid rows.
    /// </summary>
    public const int RowCount = 7;

    /// <summary>
    /// Gets the number of grid columns.
    /// </summary>
    public const int ColumnCount = 7;

    /// <summary>
    /// Gets the number of coordinates in the complete grid.
    /// </summary>
    public const int GridPositionCount = RowCount * ColumnCount;

    /// <summary>
    /// Gets the number of playable positions.
    /// </summary>
    public const int PlayablePositionCount = 24;

    /// <summary>
    /// Gets the number of non-playable positions.
    /// </summary>
    public const int NonPlayablePositionCount = GridPositionCount - PlayablePositionCount;

    /// <summary>
    /// Gets playable positions in row-major order.
    /// </summary>
    public static IReadOnlyList<ShaPosition> PlayablePositions { get; } =
        Array.AsReadOnly(CreatePlayablePositions());

    /// <summary>
    /// Determines whether a grid coordinate is playable. Invalid/default
    /// positions return false.
    /// </summary>
    public static bool IsPlayable(ShaPosition position)
    {
        return position.IsValid && RowMasks[position.RowIndex][position.ColumnIndex] == '1';
    }

    private static ShaPosition[] CreatePlayablePositions()
    {
        var positions = new List<ShaPosition>(PlayablePositionCount);

        for (var row = 0; row < RowCount; row++)
        {
            for (var column = 0; column < ColumnCount; column++)
            {
                if (RowMasks[row][column] == '1')
                {
                    positions.Add(new ShaPosition(row, column));
                }
            }
        }

        return positions.ToArray();
    }
}
