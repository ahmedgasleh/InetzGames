using INetz.Games.Sha.Board;

namespace INetz.Games.Sha.Tests;

public class ShaBoardConnectivityTests
{
    private static readonly IReadOnlyDictionary<string, string[]> ExpectedNeighbors =
        new Dictionary<string, string[]>
        {
            ["A1"] = ["D1", "A4"],
            ["D1"] = ["A1", "G1", "D2"],
            ["G1"] = ["D1", "G4"],
            ["B2"] = ["D2", "B4"],
            ["D2"] = ["D1", "B2", "F2", "D3"],
            ["F2"] = ["D2", "F4"],
            ["C3"] = ["D3", "C4"],
            ["D3"] = ["D2", "C3", "E3"],
            ["E3"] = ["D3", "E4"],
            ["A4"] = ["A1", "B4", "A7"],
            ["B4"] = ["B2", "A4", "C4", "B6"],
            ["C4"] = ["C3", "B4", "C5"],
            ["E4"] = ["E3", "F4", "E5"],
            ["F4"] = ["F2", "E4", "G4", "F6"],
            ["G4"] = ["G1", "F4", "G7"],
            ["C5"] = ["C4", "D5"],
            ["D5"] = ["C5", "E5", "D6"],
            ["E5"] = ["E4", "D5"],
            ["B6"] = ["B4", "D6"],
            ["D6"] = ["D5", "B6", "F6", "D7"],
            ["F6"] = ["F4", "D6"],
            ["A7"] = ["A4", "D7"],
            ["D7"] = ["D6", "A7", "G7"],
            ["G7"] = ["G4", "D7"]
        };

    [Fact]
    public void EnumeratesExactly32UniqueUndirectedConnections()
    {
        var connections = ShaBoardConnectivity.Connections;
        var unique = connections
            .Select(connection => Normalize(connection.First, connection.Second))
            .ToHashSet();

        Assert.Equal(32, connections.Count);
        Assert.Equal(32, unique.Count);
    }

    [Fact]
    public void EveryConnectionIsBidirectionalAndHasLegalEndpoints()
    {
        foreach (var (first, second) in ShaBoardConnectivity.Connections)
        {
            Assert.NotEqual(first, second);
            Assert.True(ShaBoardDefinition.IsPlayable(first));
            Assert.True(ShaBoardDefinition.IsPlayable(second));
            Assert.True(ShaBoardConnectivity.AreConnected(first, second));
            Assert.True(ShaBoardConnectivity.AreConnected(second, first));
            Assert.True(
                first.RowIndex == second.RowIndex
                || first.ColumnIndex == second.ColumnIndex);
        }
    }

    [Fact]
    public void ReturnsExactSortedNeighborListForEveryPlayablePosition()
    {
        Assert.Equal(24, ExpectedNeighbors.Count);

        foreach (var (coordinate, expected) in ExpectedNeighbors)
        {
            var actual = ShaBoardConnectivity.GetNeighbors(ShaPosition.Parse(coordinate))
                .Select(position => position.ToString());

            Assert.Equal(expected, actual);
        }
    }

    [Fact]
    public void HasExpectedDegreeDistribution()
    {
        var degreeCounts = ShaBoardDefinition.PlayablePositions
            .Select(position => ShaBoardConnectivity.GetNeighbors(position).Count)
            .GroupBy(degree => degree)
            .ToDictionary(group => group.Key, group => group.Count());

        Assert.Equal(12, degreeCounts[2]);
        Assert.Equal(8, degreeCounts[3]);
        Assert.Equal(4, degreeCounts[4]);
    }

    [Fact]
    public void AllPlayablePositionsBelongToOneConnectedGraph()
    {
        var start = ShaPosition.Parse("A1");
        var visited = new HashSet<ShaPosition> { start };
        var pending = new Queue<ShaPosition>();
        pending.Enqueue(start);

        while (pending.TryDequeue(out var position))
        {
            foreach (var neighbor in ShaBoardConnectivity.GetNeighbors(position))
            {
                if (visited.Add(neighbor))
                {
                    pending.Enqueue(neighbor);
                }
            }
        }

        Assert.Equal(24, visited.Count);
        Assert.True(ShaBoardDefinition.PlayablePositions.All(visited.Contains));
    }

    [Theory]
    [InlineData("A1", "D1", true)]
    [InlineData("A1", "A4", true)]
    [InlineData("D5", "C5", true)]
    [InlineData("D5", "E5", true)]
    [InlineData("D5", "D6", true)]
    [InlineData("D2", "D1", true)]
    [InlineData("D2", "D3", true)]
    [InlineData("D2", "B2", true)]
    [InlineData("D2", "F2", true)]
    [InlineData("A1", "G1", false)]
    [InlineData("A1", "A7", false)]
    [InlineData("A1", "B2", false)]
    [InlineData("D3", "D5", false)]
    public void ConnectionExamplesMatchTheApprovedTopology(
        string first,
        string second,
        bool expected)
    {
        var firstPosition = ShaPosition.Parse(first);
        var secondPosition = ShaPosition.Parse(second);

        Assert.Equal(expected, ShaBoardConnectivity.AreConnected(firstPosition, secondPosition));
        Assert.Equal(expected, ShaBoardConnectivity.AreConnected(secondPosition, firstPosition));
    }

    [Fact]
    public void InvalidAndNonPlayablePositionsAreNotConnected()
    {
        var a1 = ShaPosition.Parse("A1");
        var centre = ShaPosition.Parse("D4");

        Assert.False(ShaBoardConnectivity.AreConnected(default, a1));
        Assert.False(ShaBoardConnectivity.AreConnected(a1, centre));
        Assert.Throws<ArgumentException>(() => ShaBoardConnectivity.GetNeighbors(centre));
        Assert.Throws<ArgumentException>(() => ShaBoardConnectivity.GetNeighbors(default));
    }

    [Fact]
    public void ConnectionAndNeighborCollectionsCannotBeModified()
    {
        var connections = Assert.IsAssignableFrom<IList<(ShaPosition First, ShaPosition Second)>>(
            ShaBoardConnectivity.Connections);
        var neighbors = Assert.IsAssignableFrom<IList<ShaPosition>>(
            ShaBoardConnectivity.GetNeighbors(ShaPosition.Parse("A1")));

        Assert.Throws<NotSupportedException>(
            () => connections[0] = (ShaPosition.Parse("A1"), ShaPosition.Parse("G7")));
        Assert.Throws<NotSupportedException>(() => neighbors[0] = ShaPosition.Parse("D4"));
    }

    private static (ShaPosition First, ShaPosition Second) Normalize(
        ShaPosition first,
        ShaPosition second)
    {
        var firstIndex = first.RowIndex * ShaBoardDefinition.ColumnCount + first.ColumnIndex;
        var secondIndex = second.RowIndex * ShaBoardDefinition.ColumnCount + second.ColumnIndex;
        return firstIndex < secondIndex ? (first, second) : (second, first);
    }
}
