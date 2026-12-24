using System.Diagnostics.CodeAnalysis;
using INetz.Games.Sha.Actions;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;

namespace INetz.Games.Sha.ComputerOpponent;

/// <summary>Optional positional preferences in addition to ShaHeuristicWeights.</summary>
public sealed record ShaCornerWeights(
    int EarlyCorner = 30,
    int LateCorner = 8,
    int EarlyThroughPlacement = 12,
    int SideImbalance = 5,
    int RingSpread = 4,
    int RetainedCorner = 6,
    int PairBonus = 8,
    int IndependentPairs = 20,
    int SharedSupport = 7,
    int MultipleExits = 5,
    int Isolated = 3,
    int SingleSource = 15,
    bool InitialCaptureLookahead = true);

/// <summary>Deterministic positional policy. Ties retain the engine's legal enumeration order.</summary>
public sealed class CornerAwareShaComputerOpponent(
    ShaCornerWeights? weights = null, ShaHeuristicWeights? tacticalWeights = null) : IShaComputerOpponent
{
    private readonly ShaTurnSelector _selector = new(
        tacticalWeights ?? new ShaHeuristicWeights(), weights ?? new ShaCornerWeights());

    public bool TrySelectAction(ShaGameState state, ShaPlayerId computerPlayer,
        [NotNullWhen(true)] out ShaGameAction? action) =>
        _selector.TrySelectAction(state, computerPlayer, out action);
}
