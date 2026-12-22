using System.Collections.Generic;
using INetz.Games.Sha.Board;

namespace INetz.Games.Sha.Tests;

public class ShaFormationTests
{
    private static readonly string[] ExpectedFormations =
    [
        "A1,D1,G1",
        "A7,D7,G7",
        "A1,A4,A7",
        "G1,G4,G7",
        "B2,D2,F2",
        "B6,D6,F6",
        "B2,B4,B6",
        "F2,F4,F6",
        "C3,D3,E3",
        "C5,D5,E5",
        "C3,C4,C5",
        "E3,E4,E5",
        "D1,D2,D3",
        "D5,D6,D7",
        "A4,B4,C4",
        "E4,F4,G4"
    ];

    [Fact]
    public void CatalogueContainsExactlyTheApprovedFormations()
    {
        var actual = ShaFormation.All.Select(Format).ToArray();

        Assert.Equal(ExpectedFormations.Length, ShaFormation.All.Count);
        Assert.Equal(ExpectedFormations.OrderBy(value => value), actual.OrderBy(value => value));
        Assert.Equal(actual.Length, actual.Distinct().Count());
    }

    [Fact]
    public void EveryFormationHasThreeDistinctPlayableAlignedConnectedPositions()
    {
        foreach (var formation in ShaFormation.All)
        {
            var positions = formation.Positions;

            Assert.Equal(3, positions.Count);
            Assert.Equal(3, positions.Distinct().Count());
            Assert.All(positions, position => Assert.True(ShaBoardDefinition.IsPlayable(position)));

            var sameRow = positions.All(position => position.RowIndex == positions[0].RowIndex);
            var sameColumn = positions.All(position => position.ColumnIndex == positions[0].ColumnIndex);
            Assert.True(sameRow || sameColumn);
            Assert.True(ShaBoardConnectivity.AreConnected(positions[0], positions[1]));
            Assert.True(ShaBoardConnectivity.AreConnected(positions[1], positions[2]));
        }
    }

    [Fact]
    public void EveryPlayablePositionBelongsToExactlyTwoFormations()
    {
        foreach (var position in ShaBoardDefinition.PlayablePositions)
        {
            Assert.Equal(2, ShaFormation.GetContaining(position).Count);
            Assert.All(
                ShaFormation.GetContaining(position),
                formation => Assert.True(formation.Contains(position)));
        }

        Assert.Empty(ShaFormation.GetContaining(ShaPosition.Parse("D4")));
    }

    [Fact]
    public void InvalidOrNonPlayablePositionHasNoContainingFormations()
    {
        Assert.Empty(ShaFormation.GetContaining(default));
        Assert.Empty(ShaFormation.GetContaining(ShaPosition.Parse("D4")));
    }

    [Fact]
    public void FormationEqualityIsIndependentOfConstructorOrder()
    {
        var first = new ShaFormation(
            ShaPosition.Parse("A1"),
            ShaPosition.Parse("D1"),
            ShaPosition.Parse("G1"));
        var same = new ShaFormation(
            ShaPosition.Parse("G1"),
            ShaPosition.Parse("A1"),
            ShaPosition.Parse("D1"));

        Assert.Equal(first, same);
        Assert.Equal(first.GetHashCode(), same.GetHashCode());
    }

    [Theory]
    [InlineData("A1", "D1", "A1")]
    [InlineData("A1", "D4", "G1")]
    [InlineData("A1", "B2", "C3")]
    [InlineData("A1", "G1", "G4")]
    public void ConstructorRejectsInvalidFormationPositions(
        string first,
        string second,
        string third)
    {
        Assert.Throws<ArgumentException>(() => new ShaFormation(
            ShaPosition.Parse(first),
            ShaPosition.Parse(second),
            ShaPosition.Parse(third)));
    }

    [Fact]
    public void CatalogueAndFormationPositionsCannotBeModified()
    {
        var formations = Assert.IsAssignableFrom<IList<ShaFormation>>(ShaFormation.All);
        var positions = Assert.IsAssignableFrom<IList<ShaPosition>>(ShaFormation.All[0].Positions);

        Assert.Throws<NotSupportedException>(() => formations[0] = ShaFormation.All[1]);
        Assert.Throws<NotSupportedException>(() => positions[0] = ShaPosition.Parse("D4"));
    }

    private static string Format(ShaFormation formation)
    {
        return string.Join(",", formation.Positions.Select(position => position.ToString()));
    }
}
