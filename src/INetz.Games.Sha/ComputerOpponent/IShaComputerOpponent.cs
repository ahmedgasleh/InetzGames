using System.Diagnostics.CodeAnalysis;
using INetz.Games.Sha.Actions;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;

namespace INetz.Games.Sha.ComputerOpponent;

public interface IShaComputerOpponent
{
    /// <summary>Proposes one action without executing it. False means no action for this player.</summary>
    bool TrySelectAction(
        ShaGameState state,
        ShaPlayerId computerPlayer,
        [NotNullWhen(true)] out ShaGameAction? action);
}
