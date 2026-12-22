using INetz.Games.Sha.Actions;
using INetz.Games.Sha.Board;
using INetz.Games.Sha.Engine;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;
using INetz.Games.Mobile.Features.Settings.Views;
using INetz.Games.Mobile.Services.Localization;

namespace INetz.Games.Mobile.Games.Sha.Views;

public partial class ShaBoardPreviewPage : ContentPage
{
    private readonly ShaGameEngine _engine = new();
    private readonly ILocalizationService _localizationService;

    public ShaBoardPreviewPage(ILocalizationService localizationService)
    {
        _localizationService = localizationService;
        InitializeComponent();
        BoardView.BoardState = ShaBoardState.Empty;
        UpdateLocalizedText();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _localizationService.LanguageChanged -= OnLanguageChanged;
        _localizationService.LanguageChanged += OnLanguageChanged;
        UpdateLocalizedText();
    }

    protected override void OnDisappearing()
    {
        _localizationService.LanguageChanged -= OnLanguageChanged;
        base.OnDisappearing();
    }

    private void OnEmptyBoardClicked(object? sender, EventArgs e)
    {
        BoardView.BoardState = ShaBoardState.Empty;
    }

    private void OnSampleBoardClicked(object? sender, EventArgs e)
    {
        BoardView.BoardState = CreatePlacementSample(12).Board;
    }

    private void OnFullBoardClicked(object? sender, EventArgs e)
    {
        BoardView.BoardState = CreatePlacementSample(ShaBoardDefinition.PlayablePositionCount).Board;
    }

    private void OnCoordinatesToggled(object? sender, ToggledEventArgs e)
    {
        BoardView.ShowCoordinates = e.Value;
    }

    private async void OnSettingsClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(SettingsPage));
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        UpdateLocalizedText();
    }

    private void UpdateLocalizedText()
    {
        Title = ShaBoardPreviewLabels.Title;
        EmptyBoardButton.Text = ShaBoardPreviewLabels.EmptyBoard;
        SampleBoardButton.Text = ShaBoardPreviewLabels.SampleBoard;
        FullBoardButton.Text = ShaBoardPreviewLabels.FullBoard;
        CoordinatesLabel.Text = ShaBoardPreviewLabels.Coordinates;
        SettingsButton.Text = _localizationService.GetString("SettingsNavigation");
        SemanticProperties.SetHint(
            SettingsButton,
            _localizationService.GetString("OpenSettingsHint"));
    }

    private ShaGameState CreatePlacementSample(int placementCount)
    {
        var state = ShaGameState.CreateNew(ShaPlayerId.PlayerOne);
        for (var index = 0; index < placementCount; index++)
        {
            var position = ShaBoardDefinition.PlayablePositions[index];
            var action = new ShaPlacementAction(state.CurrentPlayer, position);
            var result = _engine.PlacePiece(state, action);
            if (!result.IsSuccess)
            {
                throw new InvalidOperationException(
                    $"The legal preview placement at {position} was rejected: {result.Error}.");
            }

            state = result.State;
        }

        return state;
    }
}
