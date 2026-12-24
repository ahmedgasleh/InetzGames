using System.Globalization;
using INetz.Games.Mobile.Games.Sha.ViewModels;
using INetz.Games.Mobile.Games.Sha.Views;
using INetz.Games.Sha.Board;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;
using INetz.Games.Sha.Results;
using static INetz.Games.Sha.Enums.ShaPlayerId;

namespace INetz.Games.Sha.Tests;

public class ShaMobilePresentationTests
{
    private static void Tap(ShaGameViewModel vm, string cells)
    {
        foreach (var cell in cells.Split(' '))
            vm.HandlePositionSelected(ShaPosition.Parse(cell));
    }

    private static ShaGameViewModel Blocked()
    {
        var vm = new ShaGameViewModel();
        vm.SelectStartingPlayer(PlayerTwo);
        Assert.True(vm.StartSelectedGame());
        Assert.False(vm.CanConcede);
        Tap(vm, "A7 G1 G7 A1 C5 E5 C3 F6 B2 F2 B6 E3 D5 G4 A4 D6 C4 D3 D7 E4 F4 D1 B4 D2");
        Assert.True(vm.CanConcede);
        Tap(vm, "E4 F4");
        Assert.True(vm.AwaitingDecision);
        Assert.Contains("Jare Oodan", vm.PhaseInstruction);
        Assert.Contains(vm.PlayerTwoLabel, vm.PhaseInstruction);
        Assert.True(vm.IsBoardInputTransparent);
        return vm;
    }

    [Fact]
    public void OwnerReplayGuardsTapsAndDuplicateRequests()
    {
        var vm = Blocked();
        var before = vm.GameState!;
        Tap(vm, "D5 E5");
        Assert.Same(before, vm.GameState);
        Assert.Null(vm.SelectedPosition);
        vm.RequestOpening();
        var opening = vm.GameState!;
        vm.RequestOpening();
        Assert.Same(opening, vm.GameState);
        Assert.Same(before.Board, opening.Board);
        Assert.True(vm.PlayerOneIsActive);
        Assert.Equal(ShaGameLabels.Format("OpeningMovement", vm.PlayerOneLabel), vm.PhaseInstruction);
        Tap(vm, "E5");
        Assert.Empty(vm.LegalMovementDestinations);
        vm.ShowMovementAssistance = true;
        Assert.Contains(ShaPosition.Parse("E4"), vm.LegalMovementDestinations);
        Tap(vm, "E4");
        Assert.Null(vm.SelectedPosition);
        Assert.True(vm.PlayerTwoIsActive);
        Tap(vm, "D5 E5 G4 F4 C3");
        Assert.Equal(10, vm.GameState!.PlayerTwo.PiecesOnBoard);
        Assert.True(vm.PlayerTwoIsActive);
        Assert.True(vm.CanInteractWithBoard);
    }

    [Fact]
    public void OpeningCaptureSurvivesLanguageChange()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
        var vm = Blocked();
        vm.RequestOpening();
        Tap(vm, "G4 F4");
        var pending = vm.GameState!;
        Assert.Equal(ShaJareOodanStatus.OpeningCapture, pending.JareOodan);
        var prompt = vm.PhaseInstruction;
        Assert.Equal(ShaGameLabels.Format("OpeningCapture", vm.PlayerOneLabel), prompt);
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("so");
        vm.RefreshLocalizedText();
        Assert.NotEqual(prompt, vm.PhaseInstruction);
        Assert.Same(pending, vm.GameState);
        Tap(vm, "F4");
        Assert.Same(pending, vm.GameState);
        Assert.True(vm.HasActionFeedback);
        Tap(vm, "C3");
        Assert.Equal(10, vm.GameState!.PlayerTwo.PiecesOnBoard);
        Assert.True(vm.PlayerTwoIsActive);
    }

    [Theory]
    [InlineData(PlayerOne)]
    [InlineData(PlayerTwo)]
    public async Task ConcessionIsConfirmedOnceForEitherSeat(ShaPlayerId seat)
    {
        var vm = Blocked();
        vm.RequestOpening();
        Tap(vm, "E5");
        var before = vm.GameState!;
        await vm.ConfirmConcessionAsync(() => Task.FromResult<ShaPlayerId?>(null));
        Assert.Same(before, vm.GameState);
        Assert.Equal(ShaPosition.Parse("E5"), vm.SelectedPosition);
        var dialog = new TaskCompletionSource<ShaPlayerId?>();
        var first = vm.ConfirmConcessionAsync(() => dialog.Task);
        await vm.ConfirmConcessionAsync(() => throw new InvalidOperationException());
        dialog.SetResult(seat);
        await first;
        Assert.Null(vm.SelectedPosition);
        Assert.Same(before.Board, vm.BoardState);
        Assert.False(vm.CanInteractWithBoard);
        Assert.False(vm.CanConcede);
        Assert.Equal(seat.Opponent(), vm.GameState!.Outcome.Winner);
        Assert.Equal(ShaGameLabels.Format("OutcomeConcession", ShaGameLabels.PlayerName(seat)), vm.OutcomeReasonMessage);
        Assert.True(vm.StartRematch());
        Assert.Equal(seat.Opponent(), vm.GameState!.CurrentPlayer);
        Assert.Equal(ShaJareOodanStatus.None, vm.GameState.JareOodan);
        Assert.All(vm.GameState.Players, p => Assert.Equal(12, p.PiecesNotYetPlaced));
    }

    [Fact]
    public async Task TraditionalSurrenderCollectsOnlyTheLosersRemainingPieces()
    {
        foreach (var seat in new[] { PlayerOne, PlayerTwo })
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
            using var vm = Blocked();
            var before = vm.GameState!;
            await vm.ConfirmConcessionAsync(() => Task.FromResult<ShaPlayerId?>(null));
            Assert.Same(before.Board, vm.DisplayBoard);
            await vm.ConfirmConcessionAsync(() => Task.FromResult<ShaPlayerId?>(seat));
            var final = vm.GameState!;
            Assert.Same(before.Board, final.Board);
            Assert.Equal(ShaGameOutcomeReason.Concession, final.Outcome.Reason);
            Assert.Equal(seat.Opponent(), final.Outcome.Winner);
            Assert.All(before.Players, player => Assert.Equal(player.CapturedPieceCount,
                final.GetPlayer(player.PlayerId).CapturedPieceCount));
            var display = vm.DisplayBoard;
            foreach (var cell in ShaBoardDefinition.PlayablePositions)
            {
                var occupant = before.Board.GetOccupant(cell);
                Assert.Equal(occupant == seat ? null : occupant, display.GetOccupant(cell));
            }
            string CountLabel() => seat == PlayerOne ? vm.PlayerOnePiecesOnBoardText : vm.PlayerTwoPiecesOnBoardText;
            var english = CountLabel();
            Assert.Equal(ShaGameLabels.Format("PiecesSurrendered", 11), english);
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("so");
            vm.RefreshLocalizedText();
            Assert.NotEqual(english, CountLabel());
            Assert.Equal(ShaGameLabels.Format("PiecesSurrendered", 11), CountLabel());
            Tap(vm, "E5 E4");
            Assert.Same(final, vm.GameState);
            Assert.Empty(vm.DisplayBoard.GetOccupiedPositions(seat));
            Assert.True(vm.StartRematch());
            Assert.Equal(seat.Opponent(), vm.GameState!.CurrentPlayer);
            Assert.Same(vm.BoardState, vm.DisplayBoard);
            Assert.All(vm.GameState.Players, p => Assert.Equal(12, p.PiecesNotYetPlaced));
            Assert.Equal(ShaGameLabels.Format("PiecesOnBoard", 0), CountLabel());
            Assert.Equal("so", CultureInfo.CurrentUICulture.Name);
        }
    }

    [Theory]
    [InlineData(ShaGameOutcomeReason.FewerThanThreePieces)]
    [InlineData(ShaGameOutcomeReason.ThreePiecesAndNoLegalMove)]
    public void OrdinaryOutcomesKeepBothColors(ShaGameOutcomeReason reason)
    {
        using var vm = Blocked();
        var outcome = ShaGameOutcome.CreateCompleted(PlayerOne, reason);
        Assert.Same(vm.BoardState, ShaGameViewModel.BoardForDisplay(vm.BoardState, outcome));
    }

    [Fact]
    public void AllRejectionsHaveLocalizedFeedback()
    {
        foreach (var language in new[] { "so", "en" })
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
            Assert.All(Enum.GetValues<ShaActionError>(), error => Assert.NotEmpty(ShaGameLabels.ActionError(error)));
        }
    }
}
