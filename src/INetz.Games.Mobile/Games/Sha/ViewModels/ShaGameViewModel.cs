using System.ComponentModel;
using System.Runtime.CompilerServices;
using INetz.Games.Mobile.Games.Sha.Views;
using INetz.Games.Sha.Actions;
using INetz.Games.Sha.Board;
using INetz.Games.Sha.Engine;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;
using INetz.Games.Sha.Results;

namespace INetz.Games.Mobile.Games.Sha.ViewModels;

public sealed class ShaGameViewModel : INotifyPropertyChanged
{
    private readonly ShaGameEngine _engine = new();
    private ShaGameState? _gameState;
    private ShaPlayerId? _selectedStartingPlayer;
    private ShaPosition? _selectedPosition;
    private bool _showMovementAssistance;
    private string _actionFeedback = string.Empty;

    public event PropertyChangedEventHandler? PropertyChanged;

    public ShaGameState? GameState => _gameState;

    public ShaBoardState BoardState => _gameState?.Board ?? ShaBoardState.Empty;

    public ShaPlayerId? SelectedStartingPlayer => _selectedStartingPlayer;

    public ShaPosition? SelectedPosition => _selectedPosition;

    public IReadOnlyList<ShaPosition> LegalMovementDestinations =>
        _showMovementAssistance
        && _gameState?.Phase == ShaGamePhase.NormalMovement
        && _selectedPosition is ShaPosition source
        && CanInteractWithBoard
            ? _engine.GetLegalMovementDestinations(_gameState, source)
            : Array.Empty<ShaPosition>();

    public bool ShowMovementAssistance
    {
        get => _showMovementAssistance;
        set
        {
            if (_showMovementAssistance == value)
            {
                return;
            }

            _showMovementAssistance = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(LegalMovementDestinations));
        }
    }

    public bool CanStartGame => _selectedStartingPlayer.HasValue;

    public bool HasGame => _gameState is not null;

    public bool HasActiveGame => _gameState is not null && !_gameState.Outcome.IsCompleted;

    public bool IsGameCompleted => _gameState?.Outcome.IsCompleted == true;

    public bool CanInteractWithBoard =>
        _gameState is not null
        && !_gameState.Outcome.IsCompleted
        && CurrentDiagnostic is null;

    public bool IsBoardInputTransparent => !CanInteractWithBoard;

    public bool HasDiagnostic => CurrentDiagnostic.HasValue;

    public bool HasActionFeedback => _actionFeedback.Length > 0;

    public string ActionFeedback => _actionFeedback;

    public string PlayerOneLabel => ShaGameLabels.PlayerName(ShaPlayerId.PlayerOne);

    public string PlayerTwoLabel => ShaGameLabels.PlayerName(ShaPlayerId.PlayerTwo);

    public string MovementAssistanceLabel => ShaGameLabels.Get("MovementAssistance");

    public string StartingPlayerText =>
        _selectedStartingPlayer is ShaPlayerId startingPlayer
            ? ShaGameLabels.Format("StartingPlayerText", ShaGameLabels.PlayerName(startingPlayer))
            : ShaGameLabels.Get("ChooseStarterPrompt");

    public string StartGameButtonText =>
        ShaGameLabels.Get(HasActiveGame ? "NewGame" : "StartGame");

    public string CurrentPlayerText =>
        _gameState is null
            ? string.Empty
            : ShaGameLabels.Format(
                "CurrentPlayerText",
                ShaGameLabels.PlayerName(_gameState.CurrentPlayer));

    public string PhaseInstruction
    {
        get
        {
            if (_gameState is null)
            {
                return ShaGameLabels.Get("ChooseStarterPrompt");
            }

            var playerName = ShaGameLabels.PlayerName(_gameState.CurrentPlayer);
            return _gameState.Phase switch
            {
                ShaGamePhase.Placement =>
                    ShaGameLabels.Format("PlacementInstruction", playerName),
                ShaGamePhase.InitialCapture =>
                    ShaGameLabels.Format("InitialCaptureInstruction", playerName),
                ShaGamePhase.NormalMovement =>
                    ShaGameLabels.Format("MovementInstruction", playerName),
                ShaGamePhase.PendingCapture =>
                    ShaGameLabels.Format("PendingCaptureInstruction", playerName),
                ShaGamePhase.Completed =>
                    ShaGameLabels.Get("CompletedInstruction"),
                _ => throw new ArgumentOutOfRangeException(
                    nameof(_gameState.Phase),
                    _gameState.Phase,
                    "Unsupported Sha game phase.")
            };
        }
    }

    public string PieceCountSummary
    {
        get
        {
            if (_gameState is null)
            {
                return string.Empty;
            }

            return ShaGameLabels.Format(
                "PieceCounts",
                PlayerOneLabel,
                _gameState.PlayerOne.PiecesOnBoard,
                _gameState.PlayerOne.PiecesNotYetPlaced,
                PlayerTwoLabel,
                _gameState.PlayerTwo.PiecesOnBoard,
                _gameState.PlayerTwo.PiecesNotYetPlaced);
        }
    }

    public string OutcomeMessage
    {
        get
        {
            if (_gameState is null || !_gameState.Outcome.IsCompleted)
            {
                return string.Empty;
            }

            var winner = _gameState.Outcome.Winner
                ?? throw new InvalidOperationException("A completed Sha game must have a winner.");
            return ShaGameLabels.Format(
                "WinnerAnnouncement",
                ShaGameLabels.PlayerName(winner));
        }
    }

    public string DiagnosticMessage
    {
        get
        {
            if (_gameState is null || CurrentDiagnostic is not ShaGameDiagnostic diagnostic)
            {
                return string.Empty;
            }

            return ShaGameLabels.Diagnostic(diagnostic, _gameState.CurrentPlayer);
        }
    }

    public void SelectStartingPlayer(ShaPlayerId playerId)
    {
        if (!playerId.IsSupported())
        {
            throw new ArgumentOutOfRangeException(nameof(playerId), playerId, "Unsupported Sha player.");
        }

        if (_selectedStartingPlayer == playerId)
        {
            return;
        }

        _selectedStartingPlayer = playerId;
        OnPropertyChanged(nameof(SelectedStartingPlayer));
        OnPropertyChanged(nameof(StartingPlayerText));
        OnPropertyChanged(nameof(CanStartGame));
        OnPropertyChanged(nameof(StartGameButtonText));
        SetActionFeedback(string.Empty);
    }

    public bool StartNewGame(bool activeGameDiscardConfirmed)
    {
        if (HasActiveGame && !activeGameDiscardConfirmed)
        {
            SetActionFeedback(ShaGameLabels.Get("RestartConfirmationMessage"));
            return false;
        }

        if (_selectedStartingPlayer is not ShaPlayerId startingPlayer)
        {
            SetActionFeedback(ShaGameLabels.Get("ChooseStarterPrompt"));
            return false;
        }

        _gameState = ShaGameState.CreateNew(startingPlayer);
        _selectedPosition = null;
        SetActionFeedback(string.Empty);
        NotifyGameStateChanged();
        return true;
    }

    public void HandlePositionSelected(ShaPosition position)
    {
        if (!CanInteractWithBoard || !ShaBoardDefinition.IsPlayable(position))
        {
            return;
        }

        SetActionFeedback(string.Empty);
        var state = _gameState
            ?? throw new InvalidOperationException("An active board requires a game state.");

        switch (state.Phase)
        {
            case ShaGamePhase.Placement:
                ApplyAction(_engine.PlacePiece(
                    state,
                    new ShaPlacementAction(state.CurrentPlayer, position)));
                return;

            case ShaGamePhase.InitialCapture:
            case ShaGamePhase.PendingCapture:
                ApplyAction(_engine.CapturePiece(
                    state,
                    new ShaCaptureAction(state.CurrentPlayer, position)));
                return;

            case ShaGamePhase.NormalMovement:
                HandleMovementSelection(state, position);
                return;

            case ShaGamePhase.Completed:
                return;

            default:
                throw new ArgumentOutOfRangeException(
                    nameof(state.Phase),
                    state.Phase,
                    "Unsupported Sha game phase.");
        }
    }

    private ShaGameDiagnostic? CurrentDiagnostic =>
        _gameState is null ? null : ShaGameOutcomeEvaluator.GetDiagnostic(_gameState);

    private void HandleMovementSelection(ShaGameState state, ShaPosition position)
    {
        if (_selectedPosition is ShaPosition selected && selected == position)
        {
            SetSelectedPosition(null);
            return;
        }

        if (state.Board.GetOccupant(position) == state.CurrentPlayer)
        {
            SetSelectedPosition(position);
            return;
        }

        if (_selectedPosition is not ShaPosition source)
        {
            SetActionFeedback(ShaGameLabels.Get("SelectYourPiece"));
            return;
        }

        ApplyAction(_engine.MovePiece(
            state,
            new ShaMovementAction(state.CurrentPlayer, source, position)));
    }

    private void ApplyAction(ShaActionResult result)
    {
        if (!result.IsSuccess)
        {
            var error = result.Error
                ?? throw new InvalidOperationException("A rejected Sha action must include an error code.");
            SetActionFeedback(ShaGameLabels.ActionError(error));
            return;
        }

        _gameState = result.State;
        _selectedPosition = null;
        SetActionFeedback(string.Empty);
        NotifyGameStateChanged();
    }

    private void SetSelectedPosition(ShaPosition? position)
    {
        if (_selectedPosition == position)
        {
            return;
        }

        _selectedPosition = position;
        OnPropertyChanged(nameof(SelectedPosition));
        OnPropertyChanged(nameof(LegalMovementDestinations));
    }

    private void SetActionFeedback(string message)
    {
        if (_actionFeedback == message)
        {
            return;
        }

        _actionFeedback = message;
        OnPropertyChanged(nameof(ActionFeedback));
        OnPropertyChanged(nameof(HasActionFeedback));
    }

    private void NotifyGameStateChanged()
    {
        OnPropertyChanged(nameof(GameState));
        OnPropertyChanged(nameof(BoardState));
        OnPropertyChanged(nameof(HasGame));
        OnPropertyChanged(nameof(HasActiveGame));
        OnPropertyChanged(nameof(IsGameCompleted));
        OnPropertyChanged(nameof(CanInteractWithBoard));
        OnPropertyChanged(nameof(IsBoardInputTransparent));
        OnPropertyChanged(nameof(CurrentPlayerText));
        OnPropertyChanged(nameof(PhaseInstruction));
        OnPropertyChanged(nameof(PieceCountSummary));
        OnPropertyChanged(nameof(OutcomeMessage));
        OnPropertyChanged(nameof(HasDiagnostic));
        OnPropertyChanged(nameof(DiagnosticMessage));
        OnPropertyChanged(nameof(StartGameButtonText));
        OnPropertyChanged(nameof(LegalMovementDestinations));
        OnPropertyChanged(nameof(SelectedPosition));
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
