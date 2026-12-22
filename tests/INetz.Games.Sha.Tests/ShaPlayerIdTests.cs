using INetz.Games.Sha.Enums;

namespace INetz.Games.Sha.Tests;

public class ShaPlayerIdTests
{
    [Fact]
    public void DefinesExactlyTwoSupportedPlayers()
    {
        Assert.Equal(
            new[] { ShaPlayerId.PlayerOne, ShaPlayerId.PlayerTwo },
            Enum.GetValues<ShaPlayerId>());
        Assert.True(ShaPlayerId.PlayerOne.IsSupported());
        Assert.True(ShaPlayerId.PlayerTwo.IsSupported());
    }

    [Theory]
    [InlineData(ShaPlayerId.PlayerOne, ShaPlayerId.PlayerTwo)]
    [InlineData(ShaPlayerId.PlayerTwo, ShaPlayerId.PlayerOne)]
    public void ResolvesTheOpponent(ShaPlayerId player, ShaPlayerId expectedOpponent)
    {
        Assert.Equal(expectedOpponent, player.Opponent());
    }

    [Fact]
    public void RejectsUnsupportedPlayerIdentifiers()
    {
        var invalidPlayer = (ShaPlayerId)0;

        Assert.False(invalidPlayer.IsSupported());
        Assert.Throws<ArgumentOutOfRangeException>(() => invalidPlayer.Opponent());
    }
}
