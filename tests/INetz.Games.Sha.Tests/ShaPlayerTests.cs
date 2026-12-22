using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;

namespace INetz.Games.Sha.Tests;

public class ShaPlayerTests
{
    [Theory]
    [InlineData(ShaPlayerId.PlayerOne)]
    [InlineData(ShaPlayerId.PlayerTwo)]
    public void NewPlayerHasTwelveUnplacedPieces(ShaPlayerId playerId)
    {
        var player = new ShaPlayer(playerId);

        Assert.Equal(playerId, player.PlayerId);
        Assert.Equal(12, ShaPlayer.InitialPieceAllocation);
        Assert.Equal(12, player.PiecesNotYetPlaced);
        Assert.Equal(0, player.PiecesOnBoard);
        Assert.Equal(0, player.CapturedPieceCount);
    }

    [Theory]
    [InlineData(12, 0, 0)]
    [InlineData(8, 4, 0)]
    [InlineData(8, 2, 2)]
    [InlineData(0, 0, 12)]
    public void PieceCountsPreserveConservation(
        int unplaced,
        int expectedOnBoard,
        int captured)
    {
        var player = new ShaPlayer(ShaPlayerId.PlayerOne, unplaced, captured);

        Assert.Equal(expectedOnBoard, player.PiecesOnBoard);
        Assert.Equal(
            ShaPlayer.InitialPieceAllocation,
            player.PiecesNotYetPlaced + player.PiecesOnBoard + player.CapturedPieceCount);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(13, 0)]
    [InlineData(0, -1)]
    [InlineData(0, 13)]
    public void RejectsOutOfRangePieceCounts(int unplaced, int captured)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new ShaPlayer(ShaPlayerId.PlayerOne, unplaced, captured));
    }

    [Fact]
    public void RejectsPieceCountsThatExceedTheAllocationTogether()
    {
        Assert.Throws<ArgumentException>(
            () => new ShaPlayer(ShaPlayerId.PlayerOne, piecesNotYetPlaced: 8, capturedPieceCount: 5));
    }

    [Fact]
    public void RejectsUnsupportedPlayerIdentifier()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new ShaPlayer((ShaPlayerId)0));
    }
}
