namespace INetz.Games.Sha.ComputerOpponent;

public enum ShaSearchEvaluation { Strategic, CornerAware, Combined }

/// <summary>Limits apply to one selection across all completed and partial iterations.</summary>
public sealed record ShaSearchOptions(
    int MaxDepth = 3,
    int MaxNodes = 192,
    TimeSpan? TimeBudget = null,
    ShaSearchEvaluation Evaluation = ShaSearchEvaluation.Strategic,
    ShaHeuristicWeights? TacticalWeights = null,
    ShaCornerWeights? PositionalWeights = null,
    int RepeatOpeningCost = 240)
{
    public static ShaSearchOptions Small { get; } = new(MaxDepth: 2, MaxNodes: 64);
    public static ShaSearchOptions Standard { get; } = new();
    public static ShaSearchOptions Large { get; } = new(MaxDepth: 4, MaxNodes: 768);

    internal void Validate()
    {
        if (MaxDepth is < 1 or > 12) throw new ArgumentOutOfRangeException(nameof(MaxDepth));
        ArgumentOutOfRangeException.ThrowIfNegative(MaxNodes);
        ArgumentOutOfRangeException.ThrowIfNegative(RepeatOpeningCost);
        if (TimeBudget < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(TimeBudget));
        if (!Enum.IsDefined(Evaluation)) throw new ArgumentOutOfRangeException(nameof(Evaluation));
    }
}

public enum ShaSearchStop { NoAction, DepthLimit, NodeLimit, TimeLimit, Cancelled, ProvenOutcome }

public sealed record ShaSearchStatistics(
    int Nodes, int CompletedDepth, int Prunings, int Repetitions, long? Score,
    ShaSearchStop Stop, bool UsedFallback, TimeSpan Elapsed);
