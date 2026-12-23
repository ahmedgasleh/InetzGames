using System.Diagnostics.CodeAnalysis;
using INetz.Games.Sha.Actions;
using INetz.Games.Sha.Engine;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;

namespace INetz.Games.Sha.ComputerOpponent;

/// <summary>Use one seeded selection stream per session, in turn order.</summary>
public sealed class BasicShaComputerOpponent(int seed) : IShaComputerOpponent
{
    private readonly ShaGameEngine _engine = new();
    private readonly Random _random = new(seed);

    public bool TrySelectAction(
        ShaGameState state,
        ShaPlayerId computerPlayer,
        [NotNullWhen(true)] out ShaGameAction? action)
    {
        ArgumentNullException.ThrowIfNull(state);
        action = null;
        if (state.CurrentPlayer != computerPlayer || state.Outcome.IsCompleted)
        {
            return false;
        }

        // Empty legal lists also cover both unresolved engine diagnostics.
        switch (state.Phase)
        {
            case ShaGamePhase.Placement:
                var placements = _engine.GetLegalPlacementPositions(state);
                if (placements.Count > 0)
                    action = new ShaPlacementAction(computerPlayer, Pick(placements));
                break;

            case ShaGamePhase.InitialCapture:
            case ShaGamePhase.PendingCapture:
                var targets = _engine.GetLegalCapturePositions(state);
                if (targets.Count > 0)
                    action = new ShaCaptureAction(computerPlayer, Pick(targets));
                break;

            case ShaGamePhase.NormalMovement:
                var moves = _engine.GetLegalMovementActions(state);
                if (moves.Count > 0)
                    action = Pick(moves);
                break;
        }

        return action is not null;
    }

    private T Pick<T>(IReadOnlyList<T> options) => options[_random.Next(options.Count)];
}
