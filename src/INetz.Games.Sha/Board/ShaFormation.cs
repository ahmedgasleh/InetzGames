namespace INetz.Games.Sha.Board;

/// <summary>
/// An immutable, canonical group of three playable positions forming one of
/// the specified horizontal or vertical Sha lines.
/// </summary>
public sealed class ShaFormation : IEquatable<ShaFormation>
{
    private readonly IReadOnlyList<ShaPosition> _positions;
    private static readonly IReadOnlyList<ShaFormation>[] FormationsByPosition;

    static ShaFormation()
    {
        All = Array.AsReadOnly(CreateCatalogue());
        FormationsByPosition = CreatePositionIndex(All);
    }

    /// <summary>
    /// Creates a formation from three distinct, playable, aligned positions
    /// whose consecutive positions have direct board connections.
    /// </summary>
    public ShaFormation(ShaPosition first, ShaPosition second, ShaPosition third)
    {
        var positions = new[] { first, second, third };

        if (positions.Any(position => !ShaBoardDefinition.IsPlayable(position)))
        {
            throw new ArgumentException("A formation can contain only playable Sha positions.");
        }

        if (positions.Distinct().Count() != 3)
        {
            throw new ArgumentException("A formation must contain three distinct positions.");
        }

        Array.Sort(positions, static (left, right) => left.Index.CompareTo(right.Index));

        var sameRow = positions.All(position => position.RowIndex == positions[0].RowIndex);
        var sameColumn = positions.All(position => position.ColumnIndex == positions[0].ColumnIndex);

        if (!sameRow && !sameColumn)
        {
            throw new ArgumentException("A formation must be horizontally or vertically aligned.");
        }

        if (!ShaBoardConnectivity.AreConnected(positions[0], positions[1])
            || !ShaBoardConnectivity.AreConnected(positions[1], positions[2]))
        {
            throw new ArgumentException("Consecutive formation positions must be directly connected.");
        }

        _positions = Array.AsReadOnly(positions);
    }

    /// <summary>
    /// Gets the 16 approved formations in specification order.
    /// </summary>
    public static IReadOnlyList<ShaFormation> All { get; }

    /// <summary>
    /// Gets the three positions in canonical row-major order.
    /// </summary>
    public IReadOnlyList<ShaPosition> Positions => _positions;

    /// <summary>
    /// Gets the formations containing a playable position. Invalid and
    /// non-playable positions return an empty collection.
    /// </summary>
    public static IReadOnlyList<ShaFormation> GetContaining(ShaPosition position)
    {
        if (!ShaBoardDefinition.IsPlayable(position))
        {
            return Array.Empty<ShaFormation>();
        }

        return FormationsByPosition[position.Index];
    }

    public bool Contains(ShaPosition position) => _positions.Contains(position);

    public bool Equals(ShaFormation? other)
    {
        return other is not null && _positions.SequenceEqual(other._positions);
    }

    public override bool Equals(object? obj) => obj is ShaFormation other && Equals(other);

    public override int GetHashCode()
    {
        return HashCode.Combine(_positions[0], _positions[1], _positions[2]);
    }

    public override string ToString() => string.Join(", ", _positions);

    private static ShaFormation[] CreateCatalogue()
    {
        return
        [
            Create("A1", "D1", "G1"),
            Create("A7", "D7", "G7"),
            Create("A1", "A4", "A7"),
            Create("G1", "G4", "G7"),
            Create("B2", "D2", "F2"),
            Create("B6", "D6", "F6"),
            Create("B2", "B4", "B6"),
            Create("F2", "F4", "F6"),
            Create("C3", "D3", "E3"),
            Create("C5", "D5", "E5"),
            Create("C3", "C4", "C5"),
            Create("E3", "E4", "E5"),
            Create("D1", "D2", "D3"),
            Create("D5", "D6", "D7"),
            Create("A4", "B4", "C4"),
            Create("E4", "F4", "G4")
        ];
    }

    private static IReadOnlyList<ShaFormation>[] CreatePositionIndex(
        IReadOnlyList<ShaFormation> formations)
    {
        var mutableIndex = new List<ShaFormation>[ShaBoardDefinition.GridPositionCount];

        for (var index = 0; index < mutableIndex.Length; index++)
        {
            mutableIndex[index] = [];
        }

        for (var index = 0; index < formations.Count; index++)
        {
            for (var otherIndex = index + 1; otherIndex < formations.Count; otherIndex++)
            {
                if (formations[index].Equals(formations[otherIndex]))
                {
                    throw new InvalidOperationException("The Sha formation catalogue contains a duplicate.");
                }
            }

            foreach (var position in formations[index].Positions)
            {
                mutableIndex[position.Index].Add(formations[index]);
            }
        }

        var result = new IReadOnlyList<ShaFormation>[mutableIndex.Length];

        for (var index = 0; index < mutableIndex.Length; index++)
        {
            result[index] = Array.AsReadOnly(mutableIndex[index].ToArray());
        }

        return result;
    }

    private static ShaFormation Create(string first, string second, string third)
    {
        return new ShaFormation(
            ShaPosition.Parse(first),
            ShaPosition.Parse(second),
            ShaPosition.Parse(third));
    }
}
