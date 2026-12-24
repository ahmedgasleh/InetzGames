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
    public void PlayThroughOpeningRequests(string left, string right)
    {
        const int limit = 500;
        var counts = new Dictionary<string, int>();
        void Count(string key) => counts[key] = counts.GetValueOrDefault(key) + 1;
        var timings = new[] { new List<double>(), new List<double>() };
        var seats = new[] { PlayerOne, PlayerTwo };
        foreach (var starter in seats)
        foreach (var focal in seats)
        foreach (var seed in Enumerable.Range(1, 25))
        {
            IShaComputerOpponent first = left == "Basic"
                ? new BasicShaComputerOpponent(seed + 1000) : new StrategicShaComputerOpponent();
            IShaComputerOpponent second = right == "Basic"
                ? new BasicShaComputerOpponent(seed) : new StrategicShaComputerOpponent();
            var state = ShaGameState.CreateNew(starter);
            var encountered = false;
            var repeated = false;
            for (var n = 0; n < limit && !state.Outcome.IsCompleted &&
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
        output.WriteLine($"TOTAL {left}/{right} {string.Join(" ", counts.Select(c => $"{c.Key}={c.Value}"))}");
        foreach (var times in timings)
        {
            times.Sort();
            output.WriteLine($"TIMING n={times.Count} mean={times.Average():F4} p95={times[(int)Math.Ceiling(times.Count * .95) - 1]:F4} max={times[^1]:F4} ms");
        }
    }
}
