using System.Collections.Generic;
using INetz.Games.Sha.Board;

namespace INetz.Games.Sha.Tests;

public class ShaBoardDefinitionTests
{
    private static readonly string[] ExpectedRows =
    [
        "1001001",
        "0101010",
        "0011100",
        "1110111",
        "0011100",
        "0101010",
        "1001001"
    ];

    [Fact]
    public void DefinesSevenBySevenGridAndExpectedPositionCounts()
    {
        Assert.Equal(7, ShaBoardDefinition.RowCount);
        Assert.Equal(7, ShaBoardDefinition.ColumnCount);
        Assert.Equal(49, ShaBoardDefinition.GridPositionCount);
        Assert.Equal(24, ShaBoardDefinition.PlayablePositionCount);
        Assert.Equal(25, ShaBoardDefinition.NonPlayablePositionCount);
        Assert.Equal(24, ShaBoardDefinition.PlayablePositions.Count);
    }

    [Fact]
    public void EveryGridCoordinateMatchesTheApprovedMask()
    {
        for (var row = 0; row < ExpectedRows.Length; row++)
        {
            for (var column = 0; column < ExpectedRows[row].Length; column++)
            {
                var position = new ShaPosition(row, column);

                Assert.Equal(ExpectedRows[row][column] == '1', ShaBoardDefinition.IsPlayable(position));
            }
        }
    }

    [Fact]
    public void PlayablePositionsAreUniqueAndInRowMajorOrder()
    {
        var positions = ShaBoardDefinition.PlayablePositions;

        Assert.Equal(positions.Count, positions.Distinct().Count());
        Assert.Equal(
            positions.OrderBy(position => position.RowIndex)
                .ThenBy(position => position.ColumnIndex),
            positions);
    }

    [Fact]
    public void BoardMaskIsSymmetricAcrossHorizontalVerticalAndDiagonalAxes()
    {
        for (var row = 0; row < ShaBoardDefinition.RowCount; row++)
        {
            for (var column = 0; column < ShaBoardDefinition.ColumnCount; column++)
            {
                var playable = ShaBoardDefinition.IsPlayable(new ShaPosition(row, column));

                Assert.Equal(playable, ShaBoardDefinition.IsPlayable(new ShaPosition(6 - row, column)));
                Assert.Equal(playable, ShaBoardDefinition.IsPlayable(new ShaPosition(row, 6 - column)));
                Assert.Equal(playable, ShaBoardDefinition.IsPlayable(new ShaPosition(column, row)));
            }
        }
    }

    [Fact]
    public void D4IsAValidGridCoordinateButNotPlayable()
    {
        var centre = ShaPosition.Parse("D4");

        Assert.True(centre.IsValid);
        Assert.False(ShaBoardDefinition.IsPlayable(centre));
    }

    [Fact]
    public void InvalidDefaultPositionIsNotPlayable()
    {
        Assert.False(ShaBoardDefinition.IsPlayable(default));
    }

    [Fact]
    public void PlayablePositionCollectionCannotBeModified()
    {
        var positions = Assert.IsAssignableFrom<IList<ShaPosition>>(
            ShaBoardDefinition.PlayablePositions);

        Assert.Throws<NotSupportedException>(() => positions[0] = ShaPosition.Parse("D4"));
    }
}
