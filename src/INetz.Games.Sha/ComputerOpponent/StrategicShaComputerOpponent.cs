using System.Diagnostics.CodeAnalysis;
using INetz.Games.Sha.Actions;
using INetz.Games.Sha.Engine;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;
using INetz.Games.Sha.Results;

namespace INetz.Games.Sha.ComputerOpponent;

/// <summary>Ranks one turn, including an earned capture. Equal scores retain engine order.</summary>
public sealed class StrategicShaComputerOpponent : IShaComputerOpponent
{
    private readonly ShaGameEngine _engine = new();
    private readonly ShaPositionEvaluator _evaluator;
    private readonly ShaHeuristicWeights _weights;

    public StrategicShaComputerOpponent(ShaHeuristicWeights? weights = null)
    {
        _weights = weights ?? new ShaHeuristicWeights();
        _evaluator = new ShaPositionEvaluator(_engine, _weights);
    }

    public bool TrySelectAction(ShaGameState state, ShaPlayerId computerPlayer,
        [NotNullWhen(true)] out ShaGameAction? action)
    {
        ArgumentNullException.ThrowIfNull(state);
        action = null;
        if (state.CurrentPlayer != computerPlayer || state.Outcome.IsCompleted)
        {
            return false;
        }

        if (state.JareOodan == ShaJareOodanStatus.AwaitingDecision)
        {
            action = new ShaRequestOpeningAction(computerPlayer);
            return true;
        }

        ShaGameAction? best = null;
        var highest = long.MinValue;
        void Consider(ShaGameAction candidate, ShaActionResult result)
        {
            if (!result.IsSuccess)
            {
                return;
            }

            var score = candidate is ShaMovementAction && result.State.Phase == ShaGamePhase.PendingCapture
                ? ScoreContinuation(result.State)
                : _evaluator.Score(result.State, computerPlayer);

            if (best is null || score > highest)
            {
                best = candidate;
                highest = score;
            }
        }

        switch (state.Phase)
        {
            case ShaGamePhase.Placement:
                foreach (var position in _engine.GetLegalPlacementPositions(state))
                {
                    var placement = new ShaPlacementAction(computerPlayer, position);
                    Consider(placement, _engine.PlacePiece(state, placement));
                }
                break;

            case ShaGamePhase.NormalMovement:
                foreach (var move in _engine.GetLegalMovementActions(state))
                {
                    Consider(move, _engine.MovePiece(state, move));
                }
                break;

            case ShaGamePhase.InitialCapture:
            case ShaGamePhase.PendingCapture:
                foreach (var position in _engine.GetLegalCapturePositions(state))
                {
                    var capture = new ShaCaptureAction(computerPlayer, position);
                    Consider(capture, _engine.CapturePiece(state, capture));
                }
                break;
        }

        action = best;
        return action is not null;
    }

    private long ScoreContinuation(ShaGameState pending)
    {
        var player = pending.CurrentPlayer;
        long? highest = null;
        foreach (var target in _engine.GetLegalCapturePositions(pending))
        {
            var result = _engine.CapturePiece(pending, new ShaCaptureAction(player, target));
            if (!result.IsSuccess)
            {
                continue;
            }

            var score = _evaluator.Score(result.State, player);
            if (!result.State.Outcome.IsCompleted && score != ShaPositionEvaluator.Unresolved)
            {
                score += _weights.EarnedCapture;
            }

            if (highest is null || score > highest)
            {
                highest = score;
            }
        }

        // An unavailable target earns no speculative capture bonus.
        return highest ?? _evaluator.Score(pending, player);
    }
}
