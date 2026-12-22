using INetz.Games.Mobile.Games.Sha.Controls;
using INetz.Games.Mobile.Games.Sha.ViewModels;
using INetz.Games.Sha.Enums;

namespace INetz.Games.Mobile.Games.Sha.Views;

public partial class ShaGamePage : ContentPage
{
    private readonly ShaGameViewModel _viewModel;

    public ShaGamePage(ShaGameViewModel viewModel)
    {
        _viewModel = viewModel;
        InitializeComponent();
        BindingContext = _viewModel;
        BoardView.PositionSelected += OnBoardPositionSelected;
    }

    private void OnPlayerOneSelected(object? sender, EventArgs e)
    {
        _viewModel.SelectStartingPlayer(ShaPlayerId.PlayerOne);
    }

    private void OnPlayerTwoSelected(object? sender, EventArgs e)
    {
        _viewModel.SelectStartingPlayer(ShaPlayerId.PlayerTwo);
    }

    private async void OnStartOrRestartClicked(object? sender, EventArgs e)
    {
        var discardConfirmed = false;
        if (_viewModel.HasActiveGame)
        {
            discardConfirmed = await DisplayAlertAsync(
                ShaGameLabels.Get("RestartConfirmationTitle"),
                ShaGameLabels.Get("RestartConfirmationMessage"),
                ShaGameLabels.Get("RestartConfirmationAccept"),
                ShaGameLabels.Get("RestartConfirmationCancel"));
            if (!discardConfirmed)
            {
                return;
            }
        }

        _viewModel.StartNewGame(discardConfirmed);
    }

    private void OnBoardPositionSelected(
        object? sender,
        ShaBoardPositionSelectedEventArgs e)
    {
        _viewModel.HandlePositionSelected(e.Position);
    }
}
