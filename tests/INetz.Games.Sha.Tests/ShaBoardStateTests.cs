using System.Collections.Generic;
using INetz.Games.Sha.Board;
using INetz.Games.Sha.Enums;

namespace INetz.Games.Sha.Tests;

public class ShaBoardStateTests
{
    [Fact]
    public void EmptyBoardContainsAllPlayablePositionsAsEmpty()
    {
        var board = ShaBoardState.CreateEmpty();

        Assert.Equal(24, board.GetEmptyPositions().Count);
        Assert.Empty(board.GetOccupiedPositions(ShaPlayerId.PlayerOne));
        Assert.Empty(board.GetOccupiedPositions(ShaPlayerId.PlayerTwo));
        Assert.Equal(0, board.GetPieceCount(ShaPlayerId.PlayerOne));
        Assert.Equal(0, board.GetPieceCount(ShaPlayerId.PlayerTwo));
        Assert.All(board.GetEmptyPositions(), position => Assert.True(board.IsEmpty(position)));
    }

    [Fact]
    public void RepresentsAndEnumeratesValidOccupancy()
    {
        var board = new ShaBoardState(
        [
            Entry("A1", ShaPlayerId.PlayerOne),
            Entry("D1", ShaPlayerId.PlayerTwo),
            Entry("G1", ShaPlayerId.PlayerOne)
        ]);

        Assert.Equal(ShaPlayerId.PlayerOne, board.GetOccupant(ShaPosition.Parse("A1")));
        Assert.Equal(ShaPlayerId.PlayerTwo, board.GetOccupant(ShaPosition.Parse("D1")));
        Assert.Null(board.GetOccupant(ShaPosition.Parse("A4")));
        Assert.False(board.IsEmpty(ShaPosition.Parse("G1")));
        Assert.Equal(2, board.GetPieceCount(ShaPlayerId.PlayerOne));
        Assert.Equal(1, board.GetPieceCount(ShaPlayerId.PlayerTwo));
        Assert.Equal(
            new[] { "A1", "G1" },
            board.GetOccupiedPositions(ShaPlayerId.PlayerOne).Select(position => position.ToString()));
        Assert.Equal(21, board.GetEmptyPositions().Count);
    }

    [Theory]
    [InlineData("D4")]
    [InlineData("A1")]
    public void RejectsNonPlayableOrAlreadyOccupiedPositions(string coordinate)
    {
        var position = ShaPosition.Parse(coordinate);
        var occupants = coordinate == "A1"
            ? new[] { Entry(coordinate, ShaPlayerId.PlayerOne), Entry(coordinate, ShaPlayerId.PlayerTwo) }
            : new[] { Entry(coordinate, ShaPlayerId.PlayerOne) };

        Assert.Throws<ArgumentException>(() => new ShaBoardState(occupants));

        if (coordinate == "D4")
        {
            Assert.Throws<ArgumentException>(() => ShaBoardState.Empty.GetOccupant(position));
        }
        else
        {
            Assert.Null(ShaBoardState.Empty.GetOccupant(position));
        }
    }

    [Fact]
    public void RejectsInvalidDefaultPositionAndPlayerIdentifier()
    {
        Assert.Throws<ArgumentException>(
            () => new ShaBoardState([new KeyValuePair<ShaPosition, ShaPlayerId>(
                default,
                ShaPlayerId.PlayerOne)]));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new ShaBoardState([new KeyValuePair<ShaPosition, ShaPlayerId>(
                ShaPosition.Parse("A1"),
                (ShaPlayerId)42)]));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ShaBoardState.Empty.GetPieceCount((ShaPlayerId)42));
    }

    [Fact]
    public void CopiesMutableInputAndReturnsReadOnlyCollections()
    {
        var entries = new List<KeyValuePair<ShaPosition, ShaPlayerId>>
        {
            Entry("A1", ShaPlayerId.PlayerOne)
        };
        var board = new ShaBoardState(entries);
        entries.Clear();

        Assert.Equal(ShaPlayerId.PlayerOne, board.GetOccupant(ShaPosition.Parse("A1")));

        var occupied = Assert.IsAssignableFrom<IList<ShaPosition>>(
            board.GetOccupiedPositions(ShaPlayerId.PlayerOne));
        var empty = Assert.IsAssignableFrom<IList<ShaPosition>>(board.GetEmptyPositions());

        Assert.Throws<NotSupportedException>(
            () => occupied[0] = ShaPosition.Parse("D1"));
        Assert.Throws<NotSupportedException>(
            () => empty[0] = ShaPosition.Parse("D4"));
    }

    [Fact]
    public void IndependentSnapshotsDoNotAffectOneAnother()
    {
        var first = new ShaBoardState([Entry("A1", ShaPlayerId.PlayerOne)]);
        var second = ShaBoardState.CreateEmpty();

        Assert.Equal(ShaPlayerId.PlayerOne, first.GetOccupant(ShaPosition.Parse("A1")));
        Assert.Null(second.GetOccupant(ShaPosition.Parse("A1")));
    }

    private static KeyValuePair<ShaPosition, ShaPlayerId> Entry(
        string position,
        ShaPlayerId playerId)
    {
        return new KeyValuePair<ShaPosition, ShaPlayerId>(
            ShaPosition.Parse(position),
            playerId);
    }
}
