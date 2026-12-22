namespace INetz.Games.Sha.Board;

/// <summary>
/// The immutable movement graph for the Sha board. This describes geometry
/// only; it does not validate occupancy or execute moves.
/// </summary>
public static class ShaBoardConnectivity
{
    private static readonly Topology BoardTopology = CreateTopology();

    /// <summary>
    /// Gets each unique undirected connection once. Endpoints are stored in
    /// row-major order.
    /// </summary>
    public static IReadOnlyList<(ShaPosition First, ShaPosition Second)> Connections =>
        BoardTopology.Connections;

    /// <summary>
    /// Gets directly connected neighbors in row-major order.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// The position is invalid or is not playable.
    /// </exception>
    public static IReadOnlyList<ShaPosition> GetNeighbors(ShaPosition position)
    {
        if (!ShaBoardDefinition.IsPlayable(position))
        {
            throw new ArgumentException("The position must be a playable Sha position.", nameof(position));
        }

        return BoardTopology.NeighborsByIndex[position.Index];
    }

    /// <summary>
    /// Determines whether two playable positions share a direct connection.
    /// Invalid or non-playable positions are not connected.
    /// </summary>
    public static bool AreConnected(ShaPosition first, ShaPosition second)
    {
        if (!ShaBoardDefinition.IsPlayable(first) || !ShaBoardDefinition.IsPlayable(second))
        {
            return false;
        }

        return BoardTopology.NeighborsByIndex[first.Index].Contains(second);
    }

    private static Topology CreateTopology()
    {
        var edges = new List<(ShaPosition First, ShaPosition Second)>(32);
        var edgeKeys = new HashSet<(int First, int Second)>();
        var mutableNeighbors = new List<ShaPosition>[ShaBoardDefinition.GridPositionCount];

        for (var index = 0; index < mutableNeighbors.Length; index++)
        {
            mutableNeighbors[index] = [];
        }

        void AddConnection(ShaPosition first, ShaPosition second)
        {
            if (first == second
                || !ShaBoardDefinition.IsPlayable(first)
                || !ShaBoardDefinition.IsPlayable(second))
            {
                throw new InvalidOperationException("A board connection must join distinct playable positions.");
            }

            var firstIndex = first.Index;
            var secondIndex = second.Index;
            var key = firstIndex < secondIndex
                ? (firstIndex, secondIndex)
                : (secondIndex, firstIndex);

            if (!edgeKeys.Add(key))
            {
                throw new InvalidOperationException("The Sha board contains a duplicate connection.");
            }

            var endpoints = firstIndex < secondIndex ? (first, second) : (second, first);
            edges.Add(endpoints);
            mutableNeighbors[firstIndex].Add(second);
            mutableNeighbors[secondIndex].Add(first);
        }

        void AddRing(params string[] coordinates)
        {
            var ring = coordinates.Select(ShaPosition.Parse).ToArray();

            for (var index = 0; index < ring.Length; index++)
            {
                AddConnection(ring[index], ring[(index + 1) % ring.Length]);
            }
        }

        AddRing("A1", "D1", "G1", "G4", "G7", "D7", "A7", "A4");
        AddRing("B2", "D2", "F2", "F4", "F6", "D6", "B6", "B4");
        AddRing("C3", "D3", "E3", "E4", "E5", "D5", "C5", "C4");

        AddConnection(ShaPosition.Parse("D1"), ShaPosition.Parse("D2"));
        AddConnection(ShaPosition.Parse("D2"), ShaPosition.Parse("D3"));
        AddConnection(ShaPosition.Parse("A4"), ShaPosition.Parse("B4"));
        AddConnection(ShaPosition.Parse("B4"), ShaPosition.Parse("C4"));
        AddConnection(ShaPosition.Parse("E4"), ShaPosition.Parse("F4"));
        AddConnection(ShaPosition.Parse("F4"), ShaPosition.Parse("G4"));
        AddConnection(ShaPosition.Parse("D5"), ShaPosition.Parse("D6"));
        AddConnection(ShaPosition.Parse("D6"), ShaPosition.Parse("D7"));

        if (edges.Count != 32)
        {
            throw new InvalidOperationException("The Sha board must contain exactly 32 connections.");
        }

        var neighbors = new IReadOnlyList<ShaPosition>[mutableNeighbors.Length];

        for (var index = 0; index < mutableNeighbors.Length; index++)
        {
            var positionNeighbors = mutableNeighbors[index];
            positionNeighbors.Sort(static (left, right) => left.Index.CompareTo(right.Index));
            neighbors[index] = Array.AsReadOnly(positionNeighbors.ToArray());
        }

        return new Topology(Array.AsReadOnly(edges.ToArray()), neighbors);
    }

    private sealed record Topology(
        IReadOnlyList<(ShaPosition First, ShaPosition Second)> Connections,
        IReadOnlyList<ShaPosition>[] NeighborsByIndex);
}
