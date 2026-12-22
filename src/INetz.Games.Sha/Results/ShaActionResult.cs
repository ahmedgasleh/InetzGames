using INetz.Games.Sha.Models;

namespace INetz.Games.Sha.Results;

/// <summary>
/// The immutable result of a Sha action. Rejected results retain the original
/// game-state snapshot.
/// </summary>
public sealed class ShaActionResult
{
    private ShaActionResult(ShaGameState state, ShaActionError? error)
    {
        State = state;
        Error = error;
    }

    public ShaGameState State { get; }

    public ShaActionError? Error { get; }

    public bool IsSuccess => Error is null;

    public static ShaActionResult Success(ShaGameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return new ShaActionResult(state, null);
    }

    public static ShaActionResult Rejected(ShaGameState state, ShaActionError error)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (!Enum.IsDefined(error))
        {
            throw new ArgumentOutOfRangeException(nameof(error), error, "Unsupported Sha action error.");
        }

        return new ShaActionResult(state, error);
    }
}
