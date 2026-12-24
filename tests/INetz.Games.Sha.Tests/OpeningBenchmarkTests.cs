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

public sealed class OpeningBenchmarkTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("Basic", "Basic")]
    [InlineData("Strategic", "Basic")]
    [InlineData("Strategic", "Strategic")]
    public void PlayThroughOpeningRequests(string left, string right) => Run(left, right, 0);

    [Theory]
    [InlineData("Strategic", "Strategic")]
    [InlineData("B", "Strategic")]
    [InlineData("C", "Strategic")]
    [InlineData("D", "Strategic")]
    [InlineData("E", "Strategic")]
    [InlineData("E0", "Strategic")]
    [InlineData("E", "Basic")]
    [InlineData("E", "E")]
    [InlineData("E", "E0")]
    public void CornerCompetition(string left, string right) => Run(left, right, 4);

    private static IShaComputerOpponent Policy(string name, int seed)
    {
        var placement = new ShaCornerWeights(RetainedCorner: 0, PairBonus: 0, IndependentPairs: 0,
            SharedSupport: 0, MultipleExits: 0, Isolated: 0, SingleSource: 0, InitialCaptureLookahead: false);
        return name switch
        {
            "Basic" => new BasicShaComputerOpponent(seed),
            "Strategic" => new StrategicShaComputerOpponent(),
            "B" => new CornerAwareShaComputerOpponent(placement with { SideImbalance = 0, RingSpread = 0 }),
            "C" => new CornerAwareShaComputerOpponent(placement),
            "D" => new CornerAwareShaComputerOpponent(placement with { InitialCaptureLookahead = true }),
            "E" => new CornerAwareShaComputerOpponent(),
            "E0" => new CornerAwareShaComputerOpponent(new ShaCornerWeights(InitialCaptureLookahead: false)),
            _ => throw new ArgumentException(nameof(name))
        };
    }

    private void Run(string left, string right, int prefix)
    {
        const int limit = 500;
        var counts = new Dictionary<string, int>();
        void Count(string key) => counts[key] = counts.GetValueOrDefault(key) + 1;
        var timings = new[] { new List<double>(), new List<double>() };
        var traces = new HashSet<string>();
        var openings = new HashSet<string>();
        var longest = 0;
        void Add(string key, int value) => counts[key] = counts.GetValueOrDefault(key) + value;
        var seats = new[] { PlayerOne, PlayerTwo };
        foreach (var starter in seats)
        foreach (var focal in seats)
        foreach (var seed in Enumerable.Range(1, 25))
        {
            var first = Policy(left, seed + 1000);
            var second = Policy(right, seed);
            var state = ShaGameState.CreateNew(starter);
            var trace = new System.Text.StringBuilder();
            var random = new Random(seed);
            for (var i = 0; i < prefix; i++)
            {
                var legal = GameEngine.GetLegalPlacementPositions(state);
                var cell = legal[random.Next(legal.Count)];
                state = Apply(state, new ShaPlacementAction(state.CurrentPlayer, cell));
                trace.Append(cell);
            }
            openings.Add(trace.ToString());
            var length = prefix;
            Add("actions", prefix);
            var encountered = false;
            var repeated = false;
            for (var n = prefix; n < limit && !state.Outcome.IsCompleted &&
                ShaGameOutcomeEvaluator.GetDiagnostic(state) is null; n++)
            {
                var before = ShaStateInvariantAssertions.Snapshot(state);
                var onLeft = state.CurrentPlayer == focal;
                var selector = onLeft ? first : second;
                var start = Stopwatch.GetTimestamp();
                var ok = selector.TrySelectAction(state, state.CurrentPlayer, out var action);
                timings[onLeft ? 0 : 1].Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
                Assert.True(ok);
                Assert.NotNull(action);
                Assert.Equal(state.CurrentPlayer, action.ActingPlayer);
                var next = Apply(state, action);
                length++;
                trace.Append(action switch
                {
                    ShaPlacementAction p => p.Position.ToString(),
                    ShaMovementAction m => MoveLabel(m),
                    ShaCaptureAction c => $"x{c.Position}",
                    ShaRequestOpeningAction => "?",
                    _ => throw new InvalidOperationException()
                });
                if (length == 12 || length == 24)
                {
                    foreach (var seat in seats)
                    {
                        var side = seat == focal ? "L" : "R";
                        var cells = next.Board.GetOccupiedPositions(seat);
                        if (length == 12)
                        {
                            Add(side + "corners", cells.Count(Corners.Contains));
                        }
                        else
                        {
                            Add(side + "axis", Imbalance(cells));
                            var rings = cells.GroupBy(p => Math.Max(Math.Abs(p.RowIndex - 3),
                                Math.Abs(p.ColumnIndex - 3))).Select(g => g.Count()).ToArray();
                            Add(side + "spread", rings.Max() - (rings.Length == 3 ? rings.Min() : 0));
                        }
                    }
                }
                if (state.Phase == ShaGamePhase.InitialCapture && next.Phase == ShaGamePhase.InitialCapture)
                {
                    Count(onLeft ? "Lreply" : "Rreply");
                }
                Assert.Equal(before, ShaStateInvariantAssertions.Snapshot(state));
                Assert.Null(ShaStateInvariantAssertions.FindViolation(next, GameEngine));
                Count("actions");
                if (action is ShaCaptureAction) Count("captures");

                switch (state.JareOodan)
                {
                    case ShaJareOodanStatus.AwaitingDecision:
                        Assert.IsType<ShaRequestOpeningAction>(action);
                        Assert.Equal(ShaJareOodanStatus.OpeningMovement, next.JareOodan);
                        Assert.Same(state.Board, next.Board);
                        Count("requests");
                        if (repeated) Count("repeatRequests");
                        break;
                    case ShaJareOodanStatus.OpeningMovement:
                        Assert.IsType<ShaMovementAction>(action);
                        Count("openingMoves");
                        break;
                    case ShaJareOodanStatus.OpeningCapture:
                        Assert.IsType<ShaCaptureAction>(action);
                        Count("openingCaptures");
                        break;
                }

                if (next.JareOodan == ShaJareOodanStatus.AwaitingDecision)
                {
                    Count("decisions");
                    Count($"after{state.Phase}");
                    if (!encountered) Count("affectedGames");
                    encountered = true;
                }

                if (state.JareOodan is ShaJareOodanStatus.OpeningMovement or ShaJareOodanStatus.OpeningCapture)
                {
                    if (next.JareOodan == ShaJareOodanStatus.OpeningCapture)
                    {
                        Assert.Equal(state.CurrentPlayer, next.CurrentPlayer);
                        Assert.Equal(state.BlockedPlayer, next.BlockedPlayer);
                    }
                    else
                    {
                        Assert.Equal(state.BlockedPlayer, next.CurrentPlayer);
                        repeated = next.JareOodan == ShaJareOodanStatus.AwaitingDecision;
                        if (next.Outcome.IsCompleted) Count("openingWins");
                        else if (!repeated)
                        {
                            Assert.NotEmpty(GameEngine.GetLegalMovementActions(next));
                            Count("restored");
                        }
                    }
                }
                state = next;
            }

            longest = Math.Max(longest, length);
            traces.Add(trace.ToString());
            Count("games");
            if (state.Outcome.IsCompleted)
            {
                Count((state.Outcome.Winner == focal ? "L" : "R") + state.Outcome.Reason);
                Count(state.Outcome.Winner.ToString()!);
            }
            else
            {
                var stop = ShaGameOutcomeEvaluator.GetDiagnostic(state)?.ToString() ?? "limit";
                Count(stop);
                output.WriteLine($"{stop} seed={seed} starter={starter} left={focal} status={state.JareOodan}");
            }
        }

        Assert.Equal(100, counts["games"]);
        if (prefix > 0) Assert.Equal(25, openings.Count);
        output.WriteLine($"VARIETY openings={openings.Count} traces={traces.Count} maxActions={longest}");
        output.WriteLine($"TOTAL {left}/{right} {string.Join(" ", counts.Select(c => $"{c.Key}={c.Value}"))}");
        foreach (var times in timings)
        {
            times.Sort();
            output.WriteLine($"TIMING n={times.Count} mean={times.Average():F4} p95={times[(int)Math.Ceiling(times.Count * .95) - 1]:F4} max={times[^1]:F4} ms");
        }
    }
}
