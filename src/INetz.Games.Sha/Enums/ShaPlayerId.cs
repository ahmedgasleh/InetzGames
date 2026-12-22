namespace INetz.Games.Sha.Enums;

/// <summary>
/// The two participants in a Sha game. These identifiers are not application
/// user accounts or presentation choices.
/// </summary>
public enum ShaPlayerId
{
    PlayerOne = 1,
    PlayerTwo = 2
}

public static class ShaPlayerIdExtensions
{
    public static bool IsSupported(this ShaPlayerId playerId)
    {
        return playerId is ShaPlayerId.PlayerOne or ShaPlayerId.PlayerTwo;
    }

    public static ShaPlayerId Opponent(this ShaPlayerId playerId)
    {
        return playerId switch
        {
            ShaPlayerId.PlayerOne => ShaPlayerId.PlayerTwo,
            ShaPlayerId.PlayerTwo => ShaPlayerId.PlayerOne,
            _ => throw new ArgumentOutOfRangeException(nameof(playerId), playerId, "Unsupported Sha player.")
        };
    }
}
