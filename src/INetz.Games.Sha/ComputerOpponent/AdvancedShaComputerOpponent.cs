using System.Diagnostics.CodeAnalysis;
using INetz.Games.Sha.Actions;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;

namespace INetz.Games.Sha.ComputerOpponent;

/// <summary>Each synchronous call owns its search state. Schedule it off the UI thread.</summary>
public sealed class AdvancedShaComputerOpponent : IShaComputerOpponent
{
    private readonly ShaSearchOptions _options;

    public AdvancedShaComputerOpponent(ShaSearchOptions? options = null)
    {
        _options = options ?? ShaSearchOptions.Standard;
        _options.Validate();
    }

    public bool TrySelectAction(ShaGameState state, ShaPlayerId computerPlayer,
        [NotNullWhen(true)] out ShaGameAction? action) =>
        TrySelectAction(state, computerPlayer, out action, out _);

    public bool TrySelectAction(ShaGameState state, ShaPlayerId computerPlayer,
        [NotNullWhen(true)] out ShaGameAction? action, out ShaSearchStatistics statistics,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(state);
        action = new ShaSearchEngine(_options, computerPlayer, cancellationToken).Choose(state, out statistics);
        return action is not null;
    }
}

public enum ShaDifficulty { Beginner, Intermediate, Advanced }

public static class ShaOpponentFactory
{
    public static IShaComputerOpponent Create(ShaDifficulty difficulty, int seed = 0,
        ShaSearchOptions? search = null) => difficulty switch
    {
        ShaDifficulty.Beginner => new BasicShaComputerOpponent(seed),
        ShaDifficulty.Intermediate => new StrategicShaComputerOpponent(),
        ShaDifficulty.Advanced => new AdvancedShaComputerOpponent(search),
        _ => throw new ArgumentOutOfRangeException(nameof(difficulty))
    };
}
