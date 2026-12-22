using INetz.Games.Mobile.Games.Sha.Controls;
using INetz.Games.Mobile.Games.Sha.ViewModels;
using INetz.Games.Mobile.Features.Settings.Views;
using INetz.Games.Mobile.Services.Localization;
using INetz.Games.Sha.Enums;

namespace INetz.Games.Mobile.Games.Sha.Views;

public partial class ShaGamePage : ContentPage
{
    private readonly ShaGameViewModel _viewModel;
    private readonly ILocalizationService _localizationService;

    public ShaGamePage(
        ShaGameViewModel viewModel,
        ILocalizationService localizationService)
    {
        _viewModel = viewModel;
        _localizationService = localizationService;
        InitializeComponent();
        BindingContext = _viewModel;
        BoardView.PositionSelected += OnBoardPositionSelected;
        UpdateLocalizedText();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _localizationService.LanguageChanged -= OnLanguageChanged;
        _localizationService.LanguageChanged += OnLanguageChanged;
        UpdateLocalizedText();
        _viewModel.RefreshLocalizedText();
    }

    protected override void OnDisappearing()
    {
        _localizationService.LanguageChanged -= OnLanguageChanged;
        base.OnDisappearing();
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
        if (_viewModel.HasActiveGame)
        {
            var discardConfirmed = await DisplayAlertAsync(
                ShaGameLabels.Get("RestartConfirmationTitle"),
                ShaGameLabels.Get("RestartConfirmationMessage"),
                ShaGameLabels.Get("RestartConfirmationAccept"),
                ShaGameLabels.Get("RestartConfirmationCancel"));
            if (!discardConfirmed)
            {
                return;
            }

            _viewModel.AbandonActiveGame();
            return;
        }

        if (_viewModel.IsGameCompleted)
        {
            _viewModel.StartRematch();
            return;
        }

        _viewModel.StartSelectedGame();
    }

    private void OnBoardPositionSelected(
        object? sender,
        ShaBoardPositionSelectedEventArgs e)
    {
        _viewModel.HandlePositionSelected(e.Position);
    }

    private async void OnSettingsClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(SettingsPage));
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        UpdateLocalizedText();
        _viewModel.RefreshLocalizedText();
    }

    private void UpdateLocalizedText()
    {
        Title = ShaGameLabels.GameTitle;
        SettingsButton.Text = _localizationService.GetString("SettingsNavigation");
        SemanticProperties.SetHint(
            SettingsButton,
            _localizationService.GetString("OpenSettingsHint"));
    }
}
