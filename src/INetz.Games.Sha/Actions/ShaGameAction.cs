using INetz.Games.Sha.Board;
using INetz.Games.Sha.Enums;

namespace INetz.Games.Sha.Actions;

/// <summary>
/// An immutable requested action. It describes input only and is not evidence
/// that the action is legal or has been executed.
/// </summary>
public abstract class ShaGameAction
{
    protected ShaGameAction(ShaPlayerId actingPlayer)
    {
        if (!actingPlayer.IsSupported())
        {
            throw new ArgumentOutOfRangeException(
                nameof(actingPlayer),
                actingPlayer,
                "Unsupported Sha player.");
        }

        ActingPlayer = actingPlayer;
    }

    public ShaPlayerId ActingPlayer { get; }

    internal static void ValidatePosition(ShaPosition position, string parameterName)
    {
        if (!position.IsValid)
        {
            throw new ArgumentException("An action requires a valid grid coordinate.", parameterName);
        }
    }
}
