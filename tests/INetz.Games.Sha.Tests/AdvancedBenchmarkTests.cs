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

public sealed class AdvancedBenchmarkTests(ITestOutputHelper output)
{
    public sealed class CompetitionAttribute : FactAttribute
    {
        public CompetitionAttribute()
        {
            if (Environment.GetEnvironmentVariable("SHA_COMPETITION") != "1")
                Skip = "Opt in with SHA_COMPETITION=1 to run the advanced competition.";
        }
    }

    [Competition]
    public void EvaluationPilot()
    {
        foreach (var mode in Enum.GetValues<ShaSearchEvaluation>())
            Run(mode.ToString(), ShaSearchOptions.Standard with { Evaluation = mode },
                _ => new StrategicShaComputerOpponent(), 201, 3);
    }

    [Competition]
    public void HeldOutCompetition()
    {
        Run("Strategic", ShaSearchOptions.Standard, _ => new StrategicShaComputerOpponent(), 401, 25);
        Run("Basic", ShaSearchOptions.Standard, seed => new BasicShaComputerOpponent(seed), 401, 3);
        Run("Corner", ShaSearchOptions.Standard, _ => new CornerAwareShaComputerOpponent(), 401, 3);
        Run("Small", ShaSearchOptions.Standard, _ => new AdvancedShaComputerOpponent(ShaSearchOptions.Small), 401, 3);
        Run("Large", ShaSearchOptions.Standard, _ => new AdvancedShaComputerOpponent(ShaSearchOptions.Large), 401, 2);
    }

    [Competition]
    public void OpeningCostStudy()
    {
        foreach (var cost in new[] { 0, 240 })
            Run($"RepeatCost{cost}", ShaSearchOptions.Standard with
                { Evaluation = ShaSearchEvaluation.Strategic, RepeatOpeningCost = cost },
                _ => new StrategicShaComputerOpponent(), 301, 25);
    }

    private sealed class Samples
    {
        private readonly List<double> _times = [];
        private readonly Dictionary<string, int> _counts = [];
        private void Add(string key, int n = 1) => _counts[key] = _counts.GetValueOrDefault(key) + n;

        public ShaGameAction Select(IShaComputerOpponent policy, ShaGameState state)
        {
            var start = Stopwatch.GetTimestamp();
            ShaSearchStatistics? stats = null;
            ShaGameAction? action;
            var success = policy is AdvancedShaComputerOpponent search
                ? search.TrySelectAction(state, state.CurrentPlayer, out action, out stats)
                : policy.TrySelectAction(state, state.CurrentPlayer, out action);
            _times.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            Assert.True(success);
            Assert.NotNull(action);
            Assert.Equal(state.CurrentPlayer, action.ActingPlayer);
            if (stats is not null)
            {
                Add("nodes", stats.Nodes);
                Add($"d{stats.CompletedDepth}");
                Add(stats.Stop.ToString());
                Add("fallback", stats.UsedFallback ? 1 : 0);
                Add("cycles", stats.Repetitions);
                Add("cuts", stats.Prunings);
            }
            return action;
        }

        public string Summary()
        {
            _times.Sort();
            return $"n={_times.Count} mean={_times.Average():F4} p95={_times[(int)Math.Ceiling(_times.Count * .95)-1]:F4} max={_times[^1]:F4} " +
                string.Join(" ", _counts.Select(p => $"{p.Key}={p.Value}"));
        }
    }

    private void Run(string name, ShaSearchOptions options, Func<int, IShaComputerOpponent> rival, int firstSeed, int seeds)
    {
        var totals = new Dictionary<string, int>();
        void Count(string key, int n = 1) => totals[key] = totals.GetValueOrDefault(key) + n;
        var leftTimes = new Samples();
        var rightTimes = new Samples();
        var seats = new[] { PlayerOne, PlayerTwo };
        var prefixes = new HashSet<string>();
        var max = 0;
        foreach (var seed in Enumerable.Range(firstSeed, seeds))
        foreach (var starter in seats)
        foreach (var leftSeat in seats)
        {
            var state = ShaGameState.CreateNew(starter);
            var random = new Random(seed);
            var prefix = "";
            for (var i = 0; i < 4; i++)
            {
                var cells = GameEngine.GetLegalPlacementPositions(state);
                var cell = cells[random.Next(cells.Count)];
                prefix += cell;
                state = Apply(state, new ShaPlacementAction(state.CurrentPlayer, cell));
            }
            prefixes.Add(prefix);
            var left = new AdvancedShaComputerOpponent(options);
            var right = rival(seed);
            var length = 4;
            var encountered = false;
            while (length < 300 && !state.Outcome.IsCompleted &&
                ShaGameOutcomeEvaluator.GetDiagnostic(state) is null)
            {
                var action = state.CurrentPlayer == leftSeat
                    ? leftTimes.Select(left, state) : rightTimes.Select(right, state);
                var next = Apply(state, action);
                if (action is ShaCaptureAction) Count("captures");
                if (action is ShaRequestOpeningAction) Count("requests");
                if (next.JareOodan == ShaJareOodanStatus.AwaitingDecision)
                {
                    Count("blocks");
                    if (!encountered) Count("affected");
                    encountered = true;
                }
                if (state.JareOodan is ShaJareOodanStatus.OpeningMovement or ShaJareOodanStatus.OpeningCapture
                    && next.JareOodan != ShaJareOodanStatus.OpeningCapture)
                    Count(next.Outcome.IsCompleted ? "openingWin" :
                        next.JareOodan == ShaJareOodanStatus.None ? "restored" : "repeat");
                state = next;
                length++;
            }
            max = Math.Max(max, length);
            Count("actions", length);
            Count("games");
            if (state.Outcome.IsCompleted)
                Count((state.Outcome.Winner == leftSeat ? "L" : "R") + state.Outcome.Reason);
            else
            {
                Count(ShaGameOutcomeEvaluator.GetDiagnostic(state)?.ToString() ?? "cap");
                output.WriteLine($"STOP {name} seed={seed} starter={starter} left={leftSeat}");
            }
        }
        Assert.Equal(seeds, prefixes.Count);
        Assert.Equal(4 * seeds, totals["games"]);
        output.WriteLine($"MATCH {name} max={max} " + string.Join(" ", totals.Select(p => $"{p.Key}={p.Value}")));
        output.WriteLine($"LEFT {leftTimes.Summary()}");
        output.WriteLine($"RIGHT {rightTimes.Summary()}");
    }
}
