using System.Diagnostics;
using INetz.Games.Sha.Actions;
using INetz.Games.Sha.Board;
using INetz.Games.Sha.ComputerOpponent;
using INetz.Games.Sha.Engine;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;
using static INetz.Games.Sha.Enums.ShaPlayerId;
using Xunit.Abstractions;

namespace INetz.Games.Sha.Tests;

public sealed class ShaOpponentBenchmarkTests(ITestOutputHelper output)
{
    private readonly ShaGameEngine _engine = new();

    [Fact]
    public void BalancedSeededGamesReportOutcomesAndSelectionCosts()
    {
        const int limit = 500;
        var results = new Dictionary<string, int>();
        var timings = new Dictionary<(string Policy, ShaGamePhase Phase), List<double>>();
        var captures = 0;
        var actions = 0;
        var seats = new[] { PlayerOne, PlayerTwo };
        foreach (var starter in seats)
        foreach (var strategicSeat in seats)
        foreach (var seed in Enumerable.Range(1, 25))
        {
            var state = ShaGameState.CreateNew(starter);
            var strategic = new StrategicShaComputerOpponent();
            var basic = new BasicShaComputerOpponent(seed);
            var count = 0;
            while (count < limit && !state.Outcome.IsCompleted &&
                   state.JareOodan != ShaJareOodanStatus.AwaitingDecision &&
                   ShaGameOutcomeEvaluator.GetDiagnostic(state) is null)
            {
                var isStrategic = state.CurrentPlayer == strategicSeat;
                IShaComputerOpponent selector = isStrategic ? strategic : basic;
                var key = (isStrategic ? "Strategic" : "Basic", state.Phase);
                if (!timings.TryGetValue(key, out var samples))
                {
                    timings[key] = samples = [];
                }

                var start = Stopwatch.GetTimestamp();
                var selected = selector.TrySelectAction(state, state.CurrentPlayer, out var action);
                samples.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
                Assert.True(selected);
                Assert.NotNull(action);
                Assert.Equal(state.CurrentPlayer, action.ActingPlayer);
                var result = action switch
                {
                    ShaPlacementAction place => _engine.PlacePiece(state, place),
                    ShaMovementAction move => _engine.MovePiece(state, move),
                    ShaCaptureAction capture => _engine.CapturePiece(state, capture),
                    _ => throw new InvalidOperationException()
                };
                Assert.True(result.IsSuccess, result.Error.ToString());
                if (action is ShaCaptureAction)
                {
                    captures++;
                }
                state = result.State;
                count++;
            }

            actions += count;
            var diagnostic = ShaGameOutcomeEvaluator.GetDiagnostic(state);
            var winner = state.Outcome.Winner == strategicSeat ? "Strategic" : "Basic";
            var stop = state.Outcome.IsCompleted
                ? $"{winner} {state.Outcome.Reason}"
                : state.JareOodan == ShaJareOodanStatus.AwaitingDecision
                    ? "First Jare Oodan" : diagnostic?.ToString() ?? "Limit";
            results[stop] = results.GetValueOrDefault(stop) + 1;
            if (!state.Outcome.IsCompleted)
            {
                output.WriteLine($"{stop}: seed={seed}, starter={starter}, strategic={strategicSeat}, actions={count}");
            }
        }

        var games = results.Values.Sum();
        Assert.Equal(100, games);
        output.WriteLine($"Games={games}, actions={actions}, mean={(double)actions / games:F2}, captures={captures}");
        foreach (var (stop, count) in results)
        {
            output.WriteLine($"{stop}: {count}");
        }

        foreach (var (group, samples) in timings)
        {
            samples.Sort();
            var p95 = samples[(int)Math.Ceiling(samples.Count * 0.95) - 1];
            output.WriteLine($"{group}: n={samples.Count}, mean={samples.Average():F4}, p95={p95:F4}, max={samples[^1]:F4} ms");
        }
    }
}
