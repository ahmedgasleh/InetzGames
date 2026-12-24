using INetz.Games.Mobile.Games.Sha.Controls;
using INetz.Games.Mobile.Games.Sha.ViewModels;
using INetz.Games.Mobile.Features.Settings.Views;
using INetz.Games.Mobile.Services.Localization;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.ComputerOpponent;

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

    private bool _updatingSetup;
    private bool _settings;
    private bool _restartPrompt;

    private void OnSetupChanged(object? sender, EventArgs e)
    {
        if (_updatingSetup || LevelPicker.SelectedIndex < 0) return;
        _viewModel.Configure(ModePicker.SelectedIndex == 1
            ? SeatPicker.SelectedIndex == 0 ? ShaPlayerId.PlayerOne : ShaPlayerId.PlayerTwo
            : null, (ShaDifficulty)LevelPicker.SelectedIndex);
    }

    private void OnRetry(object? sender, EventArgs e) => _viewModel.RetryComputer();

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _settings = false;
        _viewModel.Resume();
        _localizationService.LanguageChanged -= OnLanguageChanged;
        _localizationService.LanguageChanged += OnLanguageChanged;
        UpdateLocalizedText();
        _viewModel.RefreshLocalizedText();
    }

    protected override void OnDisappearing()
    {
        _localizationService.LanguageChanged -= OnLanguageChanged;
        if (!_settings) _viewModel.Pause();
        base.OnDisappearing();
    }

    private void OnViewportChanged(object? sender, EventArgs e)
    {
        if (sender is ScrollView { Height: > 0 } viewport)
        {
            GameLayout.MinimumHeightRequest = viewport.Height;
        }
    }

    private void OnRequestOpeningClicked(object? sender, EventArgs e)
    {
        _viewModel.RequestOpening();
    }

    private async void OnConcedeClicked(object? sender, EventArgs e)
    {
        await _viewModel.ConfirmConcessionAsync(ConfirmSeatAsync);
    }

    private async Task<ShaPlayerId?> ConfirmSeatAsync()
    {
        var cancel = ShaGameLabels.Get("ConcedeCancel");
        var one = _viewModel.PlayerOneLabel;
        var two = _viewModel.PlayerTwoLabel;
        var choice = _viewModel.HumanSeat is ShaPlayerId human
            ? human == ShaPlayerId.PlayerOne ? one : two
            : await DisplayActionSheetAsync(ShaGameLabels.Get("ConcedeSeat"), cancel, null, one, two);
        if (choice != one && choice != two)
        {
            return null;
        }

        var seat = choice == one ? ShaPlayerId.PlayerOne : ShaPlayerId.PlayerTwo;
        var confirmed = await DisplayAlertAsync(
            _viewModel.AgainstComputer ? ShaGameLabels.Get("HumanConfirm") : ShaGameLabels.Format("ConcedeTitle", choice),
            _viewModel.AgainstComputer ? ShaGameLabels.Get("HumanConfirmMessage") :
                ShaGameLabels.Format("ConcedeMessage", choice, seat == ShaPlayerId.PlayerOne ? two : one),
            _viewModel.ConcedeLabel, cancel);
        return confirmed ? seat : null;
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
            if (_restartPrompt) return;
            _restartPrompt = true;
            _viewModel.Pause();
            var discardConfirmed = await DisplayAlertAsync(
                ShaGameLabels.Get("RestartConfirmationTitle"),
                ShaGameLabels.Get("RestartConfirmationMessage"),
                ShaGameLabels.Get("RestartConfirmationAccept"),
                ShaGameLabels.Get("RestartConfirmationCancel"));
            _restartPrompt = false;
            if (discardConfirmed) _viewModel.AbandonActiveGame();
            _viewModel.Resume();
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
        _settings = true;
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
        _updatingSetup = true;
        ModeLabel.Text = ShaGameLabels.Get("Mode");
        ModePicker.ItemsSource = new[] { ShaGameLabels.Get("LocalMode"), ShaGameLabels.Get("ComputerMode") };
        ModePicker.SelectedIndex = _viewModel.AgainstComputer ? 1 : 0;
        LevelLabel.Text = ShaGameLabels.Get("Level");
        LevelPicker.ItemsSource = Enum.GetNames<ShaDifficulty>().Select(ShaGameLabels.Get).ToArray();
        LevelPicker.SelectedIndex = (int)_viewModel.Difficulty;
        SeatLabel.Text = ShaGameLabels.Get("YourPieces");
        SeatPicker.ItemsSource = new[] { ShaGameLabels.Get("IvorySeat"), ShaGameLabels.Get("RedSeat") };
        SeatPicker.SelectedIndex = _viewModel.HumanSeat == ShaPlayerId.PlayerTwo ? 1 : 0;
        _updatingSetup = false;
        SettingsButton.Text = _localizationService.GetString("SettingsNavigation");
        SemanticProperties.SetHint(
            SettingsButton,
            _localizationService.GetString("OpenSettingsHint"));
    }
}
