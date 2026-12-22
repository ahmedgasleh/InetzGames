using INetz.Games.Sha.Actions;
using INetz.Games.Sha.Board;
using INetz.Games.Sha.Engine;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;

namespace INetz.Games.Mobile.Games.Sha.Views;

public partial class ShaBoardPreviewPage : ContentPage
{
    private readonly ShaGameEngine _engine = new();

    public ShaBoardPreviewPage()
    {
        InitializeComponent();
        BoardView.BoardState = ShaBoardState.Empty;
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
