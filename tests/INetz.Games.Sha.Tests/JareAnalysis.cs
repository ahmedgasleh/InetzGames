using INetz.Games.Sha.Actions;
using INetz.Games.Sha.Board;
using INetz.Games.Sha.ComputerOpponent;
using INetz.Games.Sha.Engine;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;
using static INetz.Games.Sha.Enums.ShaPlayerId;
using INetz.Games.Sha.Results;
using INetz.Games.Sha.Rules;

namespace INetz.Games.Sha.Tests;

internal static class JareAnalysis
{
    internal static readonly ShaGameEngine GameEngine = new();
    internal static readonly HashSet<ShaPosition> Corners =
        "A1 G1 A7 G7 B2 F2 B6 F6 C3 E3 C5 E5".Split(' ').Select(ShaPosition.Parse).ToHashSet();

    // A counterfactual seat for mobility queries only. The real state retains its turn.
    internal static ShaGameState View(ShaGameState state, ShaPlayerId seat)
    {
        Assert.Equal(ShaGamePhase.NormalMovement, state.Phase);
        return new ShaGameState(state.Board, state.PlayerOne, state.PlayerTwo, state.StartingPlayer,
            seat, state.Phase, state.InitialCaptureEntitlements);
    }

    internal static ShaGameState Apply(ShaGameState state, ShaGameAction action)
    {
        var result = action switch
        {
            ShaRequestOpeningAction request => GameEngine.RequestOpening(state, request),
            ShaPlacementAction p => GameEngine.PlacePiece(state, p),
            ShaCaptureAction c => GameEngine.CapturePiece(state, c),
            ShaMovementAction m => GameEngine.MovePiece(state, m),
            _ => throw new ArgumentException(nameof(action))
        };
        Assert.True(result.IsSuccess, result.Error.ToString());
        return result.State;
    }

    internal static IEnumerable<ShaGameState> CaptureEnds(ShaGameState state)
    {
        foreach (var target in GameEngine.GetLegalCapturePositions(state))
        {
            yield return Apply(state, new ShaCaptureAction(state.CurrentPlayer, target));
        }
    }

    // The engine alone determines whether the second initial capture is available.
    internal static IEnumerable<ShaGameState> Responses(ShaGameState afterFirst) =>
        afterFirst.Phase == ShaGamePhase.InitialCapture ? CaptureEnds(afterFirst) : [afterFirst];

    internal static IReadOnlyList<ShaMovementAction> Moves(ShaGameState state, ShaPlayerId seat) =>
        GameEngine.GetLegalMovementActions(View(state, seat));

    internal static string MoveLabel(ShaMovementAction m) => $"{m.From}-{m.To}";

    internal sealed record Opening(string Path, bool Capture, bool Restores);

    internal static IEnumerable<Opening> Probe(ShaGameState blocked)
    {
        var helper = Apply(blocked, new ShaRequestOpeningAction(blocked.CurrentPlayer));
        foreach (var move in GameEngine.GetLegalMovementActions(helper))
        {
            var next = Apply(helper, move);
            if (next.Phase == ShaGamePhase.PendingCapture)
            {
                foreach (var target in GameEngine.GetLegalCapturePositions(next))
                {
                    var end = Apply(next, new ShaCaptureAction(next.CurrentPlayer, target));
                    yield return new Opening($"{MoveLabel(move)}x{target}", true,
                        GameEngine.GetLegalMovementActions(end).Count > 0);
                }
            }
            else
            {
                yield return new Opening(MoveLabel(move), false, GameEngine.GetLegalMovementActions(next).Count > 0);
            }
        }
    }

    internal static int Imbalance(IEnumerable<ShaPosition> pieces) =>
        Math.Abs(pieces.Sum(p => Math.Sign(p.RowIndex - 3))) +
        Math.Abs(pieces.Sum(p => Math.Sign(p.ColumnIndex - 3)));

    internal static int Recurring(ShaBoardState board, ShaPlayerId seat)
    {
        var complete = ShaFormationEvaluator.GetCompletedFormations(board, seat);
        return ShaFormation.All.Count(line =>
            line.Positions.Count(p => board.GetOccupant(p) == seat) == 2 &&
            line.Positions.Any(gap => board.IsEmpty(gap) &&
                ShaBoardConnectivity.GetNeighbors(gap).Any(source =>
                    !line.Contains(source) && complete.Any(origin => origin.Contains(source)))));
    }

    private static int PlacementValue(ShaGameState state, ShaPlayerId seat)
    {
        var board = state.Board;
        var pieces = board.GetOccupiedPositions(seat);
        var open = ShaFormation.All.Where(line => line.Positions.All(p => board.GetOccupant(p) != seat.Opponent()))
            .ToArray();
        var pairs = open.Where(line => line.Positions.Count(p => board.GetOccupant(p) == seat) == 2).ToArray();
        // Disjoint pairs retain at least one threat after any single removal.
        var redundant = pairs.Any(a => pairs.Any(b => !a.Positions.Intersect(b.Positions).Any()));
        var entitlement = state.InitialCaptureEntitlements.Single(e => e.PlayerId == seat);
        return (entitlement.WasGranted ? 150 : 0) + (entitlement.FormedFirstDuringPlacement ? 50 : 0)
            + (state.PlacementProgress <= 12 ? 30 : 8) * pieces.Count(Corners.Contains)
            - 5 * Imbalance(pieces) + 18 * pairs.Length + (redundant ? 20 : 0)
            + 3 * pieces.Sum(p => ShaBoardConnectivity.GetNeighbors(p).Count(board.IsEmpty))
            + 25 * Recurring(board, seat);
    }

    private static int CaptureValue(ShaGameState state, ShaPlayerId seat)
    {
        var own = Moves(state, seat);
        var other = Moves(state, seat.Opponent());
        var sources = own.Select(m => m.From).Distinct().Count();
        return (state.JareOodan == ShaJareOodanStatus.None ? 0 : -1000)
            + 5 * own.Count - 2 * other.Count + 10 * sources
            - (sources == 1 ? 30 : 0) - (sources == 0 ? 100 : 0)
            + 25 * (Recurring(state.Board, seat) - Recurring(state.Board, seat.Opponent()));
    }

    internal static ShaGameAction Select(ShaGameState state, IShaComputerOpponent policy, string experiment)
    {
        var seat = state.CurrentPlayer;
        if (experiment == "Corners" && state.Phase == ShaGamePhase.Placement)
        {
            return GameEngine.GetLegalPlacementPositions(state).Select(p => new ShaPlacementAction(seat, p))
                .MaxBy(action =>
                {
                    var after = Apply(state, action);
                    return PlacementValue(after, seat) - PlacementValue(after, seat.Opponent());
                })!;
        }

        if (experiment == "Lookahead" && state.Phase == ShaGamePhase.InitialCapture)
        {
            return GameEngine.GetLegalCapturePositions(state).Select(p => new ShaCaptureAction(seat, p))
                .MaxBy(action => Responses(Apply(state, action)).Min(end => CaptureValue(end, seat)))!;
        }

        if (!policy.TrySelectAction(state, seat, out var selected))
        {
            throw new InvalidOperationException($"Missing action in {state.Phase}");
        }
        return selected;
    }
}
