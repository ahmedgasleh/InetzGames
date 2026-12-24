using System.Diagnostics;
using INetz.Games.Sha.Actions;
using INetz.Games.Sha.Board;
using INetz.Games.Sha.ComputerOpponent;
using INetz.Games.Sha.Engine;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;
using static INetz.Games.Sha.Enums.ShaPlayerId;
using Xunit.Abstractions;
using static INetz.Games.Sha.Tests.JareAnalysis;

namespace INetz.Games.Sha.Tests;

public sealed class JareBenchmarkTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("Basic")]
    [InlineData("Strategic")]
    [InlineData("BothStrategic")]
    [InlineData("Corners")]
    [InlineData("Lookahead")]
    public void Compare(string policy)
    {
        var counts = new Dictionary<string, int>();
        void Count(string key, int n = 1) => counts[key] = counts.GetValueOrDefault(key) + n;
        var samples = new[] { new List<double>(), new List<double>() };
        var seats = new[] { PlayerOne, PlayerTwo };
        foreach (var starter in seats)
        foreach (var focal in seats)
        foreach (var seed in Enumerable.Range(1, 25))
        {
            IShaComputerOpponent left = policy == "Basic"
                ? new BasicShaComputerOpponent(seed + 1000) : new StrategicShaComputerOpponent();
            IShaComputerOpponent right = policy == "BothStrategic"
                ? new StrategicShaComputerOpponent() : new BasicShaComputerOpponent(seed);
            var state = ShaGameState.CreateNew(starter);
            var initial = state;
            var previous = state;
            var history = new List<string>();
            var last = "";
            var actions = 0;
            var latent = false;
            while (actions < 500 && !state.Outcome.IsCompleted &&
                state.JareOodan != ShaJareOodanStatus.AwaitingDecision &&
                ShaGameOutcomeEvaluator.GetDiagnostic(state) is null)
            {
                var first = state.CurrentPlayer == focal;
                var before = ShaStateInvariantAssertions.Snapshot(state);
                var start = Stopwatch.GetTimestamp();
                var action = Select(state, first ? left : right, first ? policy : "");
                samples[first ? 0 : 1].Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
                Assert.Equal(before, ShaStateInvariantAssertions.Snapshot(state));
                Assert.Equal(state.CurrentPlayer, action.ActingPlayer);
                var next = Apply(state, action);
                if (action is ShaCaptureAction capture)
                {
                    Count("captures");
                    last = $"{state.Phase}:{state.CurrentPlayer}x{capture.Position}";
                    if (state.Phase == ShaGamePhase.InitialCapture)
                    {
                        history.Add($"{state.CurrentPlayer}x{capture.Position}");
                        if (next.Phase == ShaGamePhase.NormalMovement)
                        {
                            latent = Moves(next, next.CurrentPlayer.Opponent()).Count == 0;
                            Count("noExitOffTurn", latent ? 1 : 0);
                        }
                    }
                }
                if (action is ShaMovementAction movement)
                {
                    last = $"move:{movement.ActingPlayer}:{MoveLabel(movement)}";
                }
                if (state.Phase == ShaGamePhase.Placement && next.Phase == ShaGamePhase.InitialCapture)
                {
                    initial = next;
                    Count("imbalance", Imbalance(next.Board.GetOccupiedPositions(focal)));
                }
                previous = state;
                state = next;
                actions++;
                if (actions == 12)
                {
                    Count("earlyCorners", state.Board.GetOccupiedPositions(focal).Count(Corners.Contains));
                }
            }

            Count("actions", actions);
            Count("games");
            if (state.Outcome.IsCompleted)
            {
                Count((state.Outcome.Winner == focal ? "L" : "R") + state.Outcome.Reason);
                continue;
            }
            var diagnostic = ShaGameOutcomeEvaluator.GetDiagnostic(state);
            if (state.JareOodan != ShaJareOodanStatus.AwaitingDecision)
            {
                Count(diagnostic?.ToString() ?? "limit");
                continue;
            }

            Count("blocked");
            Count(last.Split(':')[0]);
            Count(state.CurrentPlayer == focal ? "focalBlocked" : "otherBlocked");
            Count("latentThenBlocked", latent ? 1 : 0);
            if (policy != "Strategic")
            {
                continue;
            }

            var owner = state.CurrentPlayer;
            var helper = owner.Opponent();
            // Could the last mover have left a playable turn, including any earned capture?
            var alternatives = GameEngine.GetLegalMovementActions(previous)
                .Select(move => Apply(previous, move))
                .SelectMany(s => s.Phase == ShaGamePhase.PendingCapture ? CaptureEnds(s) : new[] { s });
            Count("avoidableLast", alternatives.Any(s =>
                !s.Outcome.IsCompleted && s.JareOodan == ShaJareOodanStatus.None) ? 1 : 0);
            Count("initialByFocal", initial.CurrentPlayer == focal ? 1 : 0);
            var paths = Probe(state).ToArray();
            var good = paths.Where(p => p.Restores).ToArray();
            Count("oneTurn", good.Length > 0 ? 1 : 0);
            Count("withCapture", good.Any(p => p.Capture) ? 1 : 0);
            Count("quiet", good.Any(p => !p.Capture) ? 1 : 0);
            Count("firstRestores", paths.First().Restores ? 1 : 0);
            Count("allRestore", good.Length == paths.Length ? 1 : 0);
            Count("modelDLeft", owner == focal ? 0 : 1);
            Count(owner.ToString());
            Count($"moves{Moves(state, helper).Count}");
            Count($"pieces{state.GetPlayer(owner).PiecesOnBoard}/{state.GetPlayer(helper).PiecesOnBoard}");
            Count($"history{history.Count}");
            var ends = CaptureEnds(initial).SelectMany(Responses).ToArray();
            var playable = ends.Count(s => s.JareOodan == ShaJareOodanStatus.None);
            var both = ends.Count(s => Moves(s, owner).Count > 0 && Moves(s, helper).Count > 0);
            Count("noPlayableAlternative", playable == 0 ? 1 : 0);
            Count("noBothMobile", both == 0 ? 1 : 0);
            Assert.Empty(Moves(state, owner));
            var placement = initial.Board.GetOccupiedPositions(owner);
            var moves = Moves(state, helper).Select(MoveLabel);
            output.WriteLine($"CASE {seed}/{starter}/{focal} n={actions} {owner} {state.Phase} " +
                $"{state.GetPlayer(owner).PiecesOnBoard}/{state.GetPlayer(helper).PiecesOnBoard} last={last} " +
                $"ownerPlaced={string.Join(',', placement)} corners={placement.Count(Corners.Contains)} " +
                $"imbalance={Imbalance(placement)} initial={string.Join(',', history)} " +
                $"mobileEnds={playable}/{ends.Length} both={both} moves=0/{string.Join(',', moves)} " +
                $"open={string.Join(',', good.Select(p => p.Path))}");
        }

        output.WriteLine($"SUMMARY {policy} {string.Join(" ", counts.Select(k => $"{k.Key}={k.Value}"))}");
        foreach (var times in samples)
        {
            times.Sort();
            output.WriteLine($"COST {policy} n={times.Count} mean={times.Average():F4} p95={times[(int)Math.Ceiling(times.Count * .95) - 1]:F4} max={times[^1]:F4}");
        }
        Assert.Equal(100, counts["games"]);
        if (policy == "Strategic")
        {
            Assert.Equal(90, counts["blocked"]);
            Assert.Equal(3162, counts["actions"]);
            Assert.Equal(198, counts["captures"]);
            Assert.Equal(8, counts["LFewerThanThreePieces"]);
            Assert.Equal(2, counts["LThreePiecesAndNoLegalMove"]);
        }
    }
}
