using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using INetz.Games.Mobile.Games.Sha.ViewModels;
using INetz.Games.Sha.Actions;
using INetz.Games.Sha.Board;
using INetz.Games.Sha.ComputerOpponent;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;
using static INetz.Games.Sha.Enums.ShaPlayerId;

namespace INetz.Games.Sha.Tests;

public class ShaComputerSessionTests
{
    private static ShaPosition P(string cell) => ShaPosition.Parse(cell);

    private sealed class Script(Func<ShaGameState, ShaGameAction?> next) : IShaComputerOpponent
    {
        public int Calls { get; private set; }
        public bool TrySelectAction(ShaGameState state, ShaPlayerId computerPlayer,
            [NotNullWhen(true)] out ShaGameAction? action)
        {
            Calls++;
            action = next(state);
            return action != null;
        }
    }

    [Theory]
    [InlineData(ShaDifficulty.Beginner, typeof(BasicShaComputerOpponent))]
    [InlineData(ShaDifficulty.Intermediate, typeof(StrategicShaComputerOpponent))]
    [InlineData(ShaDifficulty.Advanced, typeof(AdvancedShaComputerOpponent))]
    public async Task RealOpponentPlaysEitherStarter(ShaDifficulty level, Type expected)
    {
        using var vm = new ShaGameViewModel();
        Assert.IsType(expected, vm.CreateOpponent(level));
        vm.Configure(PlayerTwo, level);
        Assert.False(vm.StartSelectedGame());
        vm.SelectStartingPlayer(PlayerTwo);
        vm.StartSelectedGame();
        Assert.Equal(0, vm.GameState!.PlacementProgress);
        vm.HandlePositionSelected(P("A1"));
        await vm.ComputerWork;
        Assert.Equal(2, vm.GameState!.PlacementProgress);
        vm.AbandonActiveGame();
        vm.SelectStartingPlayer(PlayerOne);
        vm.StartSelectedGame();
        await vm.ComputerWork;
        Assert.Equal(1, vm.GameState!.PlacementProgress);
        Assert.Equal(PlayerTwo, vm.GameState.CurrentPlayer);
        Assert.True(vm.CanInteractWithBoard);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task LateProposalCannotCrossNavigationOrReset(bool reset)
    {
        var entered = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var release = new ManualResetEventSlim();
        var script = new Script(state =>
        {
            entered.TrySetResult(true);
            release.Wait();
            return new ShaPlacementAction(state.CurrentPlayer, P("A1"));
        });
        using var vm = new ShaGameViewModel { CreateOpponent = _ => script };
        vm.Configure(PlayerOne, ShaDifficulty.Advanced);
        vm.SelectStartingPlayer(PlayerTwo);
        vm.StartSelectedGame();
        var work = vm.ComputerWork;
        await entered.Task;
        var before = vm.GameState;
        try
        {
            Assert.True(vm.IsThinking);
            vm.Resume();
            vm.HandlePositionSelected(P("G7"));
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("so");
            vm.RefreshLocalizedText();
            Assert.Same(work, vm.ComputerWork);
            Assert.Same(before, vm.GameState);
            Assert.Equal(1, script.Calls);
            if (reset)
            {
                vm.AbandonActiveGame();
                vm.Configure(null, ShaDifficulty.Beginner);
                vm.SelectStartingPlayer(PlayerTwo);
                vm.StartSelectedGame();
            }
            else vm.Pause();
        }
        finally
        {
            release.Set();
        }
        await work;
        Assert.Equal(0, vm.GameState!.PlacementProgress);
        Assert.False(vm.SelectionFailed);
        if (!reset)
        {
            vm.Resume();
            await vm.ComputerWork;
            Assert.Equal(1, vm.GameState!.PlacementProgress);
        }
    }

    [Fact]
    public async Task FailureWaitsForExplicitRetry()
    {
        var attempts = 0;
        var script = new Script(state => ++attempts switch
        {
            1 => throw new InvalidOperationException(),
            2 => null,
            3 => new ShaConcedeAction(state.CurrentPlayer),
            _ => new ShaPlacementAction(state.CurrentPlayer, P("G7"))
        });
        using var vm = new ShaGameViewModel { CreateOpponent = _ => script };
        vm.Configure(PlayerTwo, ShaDifficulty.Beginner);
        vm.SelectStartingPlayer(PlayerOne);
        vm.StartSelectedGame();
        var before = vm.GameState;
        for (var i = 1; i <= 3; i++)
        {
            await vm.ComputerWork;
            Assert.True(vm.SelectionFailed);
            Assert.Same(before, vm.GameState);
            Assert.False(vm.CanInteractWithBoard);
            Assert.Equal(i, script.Calls);
            vm.RetryComputer();
        }
        await vm.ComputerWork;
        Assert.False(vm.SelectionFailed);
        Assert.True(vm.CanInteractWithBoard);
    }

    [Theory]
    [InlineData(PlayerOne)]
    [InlineData(PlayerTwo)]
    public async Task OwnerReplayWithEitherComputerSeat(ShaPlayerId human)
    {
        var cells = "A7 G1 G7 A1 C5 E5 C3 F6 B2 F2 B6 E3 D5 G4 A4 D6 C4 D3 D7 E4 F4 D1 B4 D2".Split();
        var cpu = human.Opponent();
        var script = new Script(s => s.Phase switch
        {
            ShaGamePhase.Placement => new ShaPlacementAction(cpu, P(cells[s.PlacementProgress])),
            ShaGamePhase.InitialCapture => new ShaCaptureAction(cpu, P(cpu == PlayerTwo ? "E4" : "F4")),
            ShaGamePhase.PendingCapture => new ShaCaptureAction(cpu, P("C3")),
            _ when s.JareOodan == ShaJareOodanStatus.AwaitingDecision => new ShaRequestOpeningAction(cpu),
            _ => new ShaMovementAction(cpu, P("G4"), P("F4"))
        });
        using var vm = new ShaGameViewModel { CreateOpponent = _ => script };
        vm.Configure(human, ShaDifficulty.Intermediate);
        vm.SelectStartingPlayer(PlayerTwo);
        vm.StartSelectedGame();
        await vm.ComputerWork;
        for (int i = human == PlayerTwo ? 0 : 1; i < 24; i += 2)
        {
            vm.HandlePositionSelected(P(cells[i]));
            await vm.ComputerWork;
        }
        vm.HandlePositionSelected(P(human == PlayerTwo ? "E4" : "F4"));
        await vm.ComputerWork;
        if (human == PlayerTwo)
        {
            Assert.True(vm.CanRequest);
            vm.RequestOpening();
            await vm.ComputerWork;
            Assert.Equal(10, vm.GameState!.PlayerTwo.PiecesOnBoard);
        }
        else
        {
            Assert.False(vm.CanRequest);
            Assert.Equal(ShaJareOodanStatus.OpeningMovement, vm.GameState!.JareOodan);
            Assert.True(vm.CanInteractWithBoard);
        }
        var before = vm.GameState;
        await vm.ConfirmConcessionAsync(() => Task.FromResult<ShaPlayerId?>(cpu));
        Assert.Same(before, vm.GameState);
        await vm.ConfirmConcessionAsync(() => Task.FromResult<ShaPlayerId?>(human));
        Assert.Equal(cpu, vm.GameState!.Outcome.Winner);
        Assert.Same(before.Board, vm.BoardState);
        Assert.True(vm.StartRematch());
        await vm.ComputerWork;
        Assert.Equal(cpu, vm.GameState!.StartingPlayer);
        Assert.Equal(1, vm.GameState.PlacementProgress);
        Assert.Equal(human, vm.HumanSeat);
        Assert.Equal(ShaDifficulty.Intermediate, vm.Difficulty);
    }
}
