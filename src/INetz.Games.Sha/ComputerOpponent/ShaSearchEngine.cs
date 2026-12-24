using System.Diagnostics;
using INetz.Games.Sha.Actions;
using INetz.Games.Sha.Board;
using INetz.Games.Sha.Engine;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;

namespace INetz.Games.Sha.ComputerOpponent;

/// <summary>One search call. No persistent cache or shared cancellation state.</summary>
internal sealed class ShaSearchEngine
{
    private readonly ShaGameEngine _engine = new();
    private readonly ShaSearchOptions _options;
    private readonly ShaPlayerId _root;
    private readonly CancellationToken _token;
    private readonly ShaPositionEvaluator _evaluation;
    private readonly int _material;
    private readonly HashSet<MovementKey> _path = [];
    private readonly long _start = Stopwatch.GetTimestamp();
    private int _nodes, _cuts, _repeats;
    private ShaSearchStop _stop = ShaSearchStop.DepthLimit;

    internal ShaSearchEngine(ShaSearchOptions options, ShaPlayerId root, CancellationToken token)
    {
        _options = options;
        _root = root;
        _token = token;
        var tactical = options.TacticalWeights ?? new ShaHeuristicWeights();
        // Combined keeps tactical weights but reduces positional influence.
        var positional = options.Evaluation switch
        {
            ShaSearchEvaluation.Strategic => null,
            ShaSearchEvaluation.CornerAware => options.PositionalWeights ?? new ShaCornerWeights(),
            _ => options.PositionalWeights ?? new ShaCornerWeights(15, 4, 12, 3, 2, 3, 4, 10, 4, 3, 2, 8)
        };
        _evaluation = new ShaPositionEvaluator(_engine, tactical, positional);
        _material = tactical.EarnedCapture;
    }

    internal ShaGameAction? Choose(ShaGameState state, out ShaSearchStatistics statistics)
    {
        var actions = state.Outcome.IsCompleted || state.CurrentPlayer != _root
            ? new List<ShaGameAction>() : Actions(state);
        var completed = 0;
        long? score = null;
        if (actions.Count == 0)
        {
            _stop = ShaSearchStop.NoAction;
        }
        else
        {
            // The first engine-listed action remains the fallback until depth one finishes.
            for (var depth = 1; depth <= _options.MaxDepth; depth++)
            {
                var value = Visit(state, depth, long.MinValue, long.MaxValue, 0, actions, out var best);
                if (value is null || Interrupted()) break;

                completed = depth;
                score = value;
                // Stable ordering: previous principal move first, then the remaining alternatives.
                if (best > 0)
                {
                    var preferred = actions[best];
                    actions.RemoveAt(best);
                    actions.Insert(0, preferred);
                }
                if (value is long.MaxValue or long.MinValue)
                {
                    _stop = ShaSearchStop.ProvenOutcome;
                    break;
                }
            }
        }

        var selected = actions.FirstOrDefault();
        var fallback = completed == 0 && selected is not null;
        if (fallback) Apply(state, selected!);
        statistics = new(_nodes, completed, _cuts, _repeats, score, _stop, fallback,
            Stopwatch.GetElapsedTime(_start));
        return selected;
    }

    private bool Interrupted()
    {
        if (_token.IsCancellationRequested)
        {
            _stop = ShaSearchStop.Cancelled;
            return true;
        }
        if (_options.TimeBudget is { } limit && Stopwatch.GetElapsedTime(_start) >= limit)
        {
            _stop = ShaSearchStop.TimeLimit;
            return true;
        }
        return false;
    }

    // Null propagates an incomplete iteration. It must never become a position value.
    private long? Visit(ShaGameState state, int depth, long alpha, long beta, long adjustment,
        List<ShaGameAction>? rootActions, out int best)
    {
        best = -1;
        if (Interrupted()) return null;
        if (state.Outcome.IsCompleted)
            return state.Outcome.Winner == _root ? long.MaxValue : long.MinValue;

        if (depth <= 0 && state.Phase is not (ShaGamePhase.PendingCapture or ShaGamePhase.InitialCapture))
            return Estimate(state) + adjustment;

        var movement = state.Phase == ShaGamePhase.NormalMovement;
        var key = movement ? MovementKey.From(state) : default;
        if (movement && !_path.Add(key))
        {
            _repeats++;
            return Estimate(state) + adjustment;
        }

        try
        {
            var actions = rootActions ?? Actions(state);
            if (actions.Count == 0) return Estimate(state) + adjustment;
            var maximize = state.CurrentPlayer == _root;
            var value = maximize ? long.MinValue : long.MaxValue;
            for (var i = 0; i < actions.Count; i++)
            {
                if (Interrupted()) return null;
                if (_nodes >= _options.MaxNodes)
                {
                    _stop = ShaSearchStop.NodeLimit;
                    return null;
                }
                _nodes++;
                var next = Apply(state, actions[i]);
                // A request is bookkeeping. A formation move pays its depth at capture.
                // Resolve both initial grants together even across a seat change.
                var continues = actions[i] is ShaRequestOpeningAction ||
                    next.Phase == ShaGamePhase.PendingCapture ||
                    (state.Phase == ShaGamePhase.InitialCapture && next.Phase == ShaGamePhase.InitialCapture);
                // Discourage an unsuccessful opening by the helper, from the root's
                // perspective. Only heuristic leaves see this cost, never a win or loss.
                var cost = next.JareOodan == ShaJareOodanStatus.AwaitingDecision &&
                    state.JareOodan is ShaJareOodanStatus.OpeningMovement or ShaJareOodanStatus.OpeningCapture
                    ? _options.RepeatOpeningCost : 0;
                var child = Visit(next, continues ? depth : depth - 1, alpha, beta,
                    adjustment + (maximize ? -cost : cost), null, out _);
                if (child is null) return null;
                if (best < 0 || (maximize ? child.Value > value : child.Value < value))
                {
                    value = child.Value;
                    best = i;
                }
                if (maximize) alpha = Math.Max(alpha, value);
                else beta = Math.Min(beta, value);
                if (alpha >= beta)
                {
                    if (i + 1 < actions.Count) _cuts++;
                    break;
                }
            }
            return value;
        }
        finally
        {
            if (movement) _path.Remove(key);
        }
    }

    private long Estimate(ShaGameState state)
    {
        var balance = state.GetPlayer(_root.Opponent()).CapturedPieceCount -
            state.GetPlayer(_root).CapturedPieceCount;
        return _evaluation.PositionalScore(state, _root) + (long)_material * balance;
    }

    private List<ShaGameAction> Actions(ShaGameState state)
    {
        var actor = state.CurrentPlayer;
        if (state.JareOodan == ShaJareOodanStatus.AwaitingDecision)
            return [new ShaRequestOpeningAction(actor)];

        var actions = new List<ShaGameAction>();
        switch (state.Phase)
        {
            case ShaGamePhase.Placement:
                foreach (var cell in _engine.GetLegalPlacementPositions(state))
                    actions.Add(new ShaPlacementAction(actor, cell));
                break;
            case ShaGamePhase.NormalMovement:
                actions.AddRange(_engine.GetLegalMovementActions(state));
                break;
            case ShaGamePhase.InitialCapture:
            case ShaGamePhase.PendingCapture:
                foreach (var cell in _engine.GetLegalCapturePositions(state))
                    actions.Add(new ShaCaptureAction(actor, cell));
                break;
        }
        return actions;
    }

    private ShaGameState Apply(ShaGameState state, ShaGameAction action)
    {
        var result = action switch
        {
            ShaRequestOpeningAction request => _engine.RequestOpening(state, request),
            ShaPlacementAction place => _engine.PlacePiece(state, place),
            ShaMovementAction move => _engine.MovePiece(state, move),
            ShaCaptureAction capture => _engine.CapturePiece(state, capture),
            _ => throw new InvalidOperationException()
        };
        if (!result.IsSuccess)
            throw new InvalidOperationException($"Engine rejected a listed action: {result.Error}");
        return result.State;
    }

    // Path-local movement snapshots only. Starter, placement history and reserves
    // are fixed after initial captures. Occupancy determines remaining counts.
    private readonly record struct MovementKey(ulong One, ulong Two, ShaPlayerId Current, ShaJareOodanStatus Status)
    {
        internal static MovementKey From(ShaGameState state)
        {
            ulong one = 0, two = 0;
            foreach (var cell in ShaBoardDefinition.PlayablePositions)
            {
                var seat = state.Board.GetOccupant(cell);
                if (seat == ShaPlayerId.PlayerOne) one |= 1UL << cell.Index;
                if (seat == ShaPlayerId.PlayerTwo) two |= 1UL << cell.Index;
            }
            return new(one, two, state.CurrentPlayer, state.JareOodan);
        }
    }
}
