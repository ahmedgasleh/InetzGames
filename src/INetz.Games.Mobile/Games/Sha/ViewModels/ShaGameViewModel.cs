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

public sealed partial class ShaGameViewModel : INotifyPropertyChanged
{
    private readonly ShaGameEngine _engine = new();
    private ShaGameState? _gameState;
    private ShaPlayerId? _selectedStartingPlayer;
    private ShaPosition? _selectedPosition;
    private bool _showMovementAssistance;
    private string? _actionFeedbackResourceKey;

    public event PropertyChangedEventHandler? PropertyChanged;

    public ShaGameState? GameState => _gameState;

    public ShaBoardState BoardState => _gameState?.Board ?? ShaBoardState.Empty;

    // The traditional collection of pieces affects only the board sent to the renderer.
    public ShaBoardState DisplayBoard => BoardForDisplay(BoardState, _gameState?.Outcome);

    internal static ShaBoardState BoardForDisplay(ShaBoardState board, ShaGameOutcome? outcome)
    {
        if (outcome is not { Reason: ShaGameOutcomeReason.Concession, Winner: ShaPlayerId winner })
            return board;

        return new ShaBoardState(board.GetOccupiedPositions(winner)
            .Select(position => KeyValuePair.Create(position, winner)));
    }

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

    public bool CanStartGame =>
        HasActiveGame
        || CanStartRematch
        || (_gameState is null && _selectedStartingPlayer.HasValue);

    public bool CanChooseStartingPlayer => _gameState is null;

    public bool HasGame => _gameState is not null;

    public bool HasActiveGame => _gameState is not null && !_gameState.Outcome.IsCompleted;

    public bool IsGameCompleted => _gameState?.Outcome.IsCompleted == true;

    public bool CanStartRematch =>
        IsGameCompleted
        && _gameState?.Outcome.Winner is ShaPlayerId winner
        && winner.IsSupported();

    public bool IsPlacementPhase => _gameState?.Phase == ShaGamePhase.Placement;

    public bool CanInteractWithBoard =>
        _gameState is not null
        && !_gameState.Outcome.IsCompleted
        && !ComputerTurn && !_paused && !_disposed
        && !AwaitingDecision
        && CurrentDiagnostic is null;

    public bool AwaitingDecision => _gameState?.JareOodan == ShaJareOodanStatus.AwaitingDecision;

    public bool CanConcede => HasActiveGame && !IsPlacementPhase;

    public string RequestLabel => ShaGameLabels.Get("RequestOpening");

    public string ConcedeLabel => ShaGameLabels.Get("Concede");

    public void RequestOpening()
    {
        if (CanRequest && _gameState is { JareOodan: ShaJareOodanStatus.AwaitingDecision,
                            BlockedPlayer: ShaPlayerId blocked } state)
        {
            ApplyAction(_engine.RequestOpening(state, new ShaRequestOpeningAction(blocked)));
        }
    }

    private bool _confirming;

    public async Task ConfirmConcessionAsync(Func<Task<ShaPlayerId?>> confirmSeat)
    {
        if (_confirming || !CanConcede || _gameState is not { } state)
        {
            return;
        }

        _confirming = true;
        Pause();
        var generation = _generation;
        try
        {
            if (await confirmSeat() is ShaPlayerId seat && generation == _generation &&
                (!AgainstComputer || seat == HumanSeat) && ReferenceEquals(state, _gameState))
            {
                ApplyAction(_engine.Concede(state, new ShaConcedeAction(seat)));
            }
        }
        finally
        {
            _confirming = false;
            if (generation == _generation) Resume();
        }
    }

    public bool IsBoardInputTransparent => !CanInteractWithBoard;

    public bool HasDiagnostic => CurrentDiagnostic.HasValue;

    public bool HasActionFeedback => _actionFeedbackResourceKey is not null;

    public string ActionFeedback => _actionFeedbackResourceKey is null
        ? string.Empty
        : ShaGameLabels.Get(_actionFeedbackResourceKey);

    public string PlayerOneLabel => PlayerName(ShaPlayerId.PlayerOne);

    public string PlayerTwoLabel => PlayerName(ShaPlayerId.PlayerTwo);

    public string PlayerOnePieceSymbol => "◎";

    public string PlayerTwoPieceSymbol => "⊙";

    public string PlayerOneSymbolDescription => ShaGameLabels.Get("PlayerOneSymbolDescription");

    public string PlayerTwoSymbolDescription => ShaGameLabels.Get("PlayerTwoSymbolDescription");

    public bool PlayerOneIsActive =>
        _gameState is not null
        && !_gameState.Outcome.IsCompleted
        && _gameState.CurrentPlayer == ShaPlayerId.PlayerOne;

    public bool PlayerTwoIsActive =>
        _gameState is not null
        && !_gameState.Outcome.IsCompleted
        && _gameState.CurrentPlayer == ShaPlayerId.PlayerTwo;

    public string PlayerOneTurnStatus => GetPlayerTurnStatus(ShaPlayerId.PlayerOne);

    public string PlayerTwoTurnStatus => GetPlayerTurnStatus(ShaPlayerId.PlayerTwo);

    public string PlayerOnePiecesOnBoardText => GetPiecesOnBoardText(ShaPlayerId.PlayerOne);

    public string PlayerTwoPiecesOnBoardText => GetPiecesOnBoardText(ShaPlayerId.PlayerTwo);

    public string PlayerOnePiecesNotYetPlacedText =>
        GetPiecesNotYetPlacedText(ShaPlayerId.PlayerOne);

    public string PlayerTwoPiecesNotYetPlacedText =>
        GetPiecesNotYetPlacedText(ShaPlayerId.PlayerTwo);

    public string PlayerOneCapturedPiecesText => GetCapturedPiecesText(ShaPlayerId.PlayerOne);

    public string PlayerTwoCapturedPiecesText => GetCapturedPiecesText(ShaPlayerId.PlayerTwo);

    public bool PlayerOneHasCapturedPieces =>
        _gameState is not null
        && !IsPlacementPhase
        && _gameState.PlayerOne.CapturedPieceCount > 0;

    public bool PlayerTwoHasCapturedPieces =>
        _gameState is not null
        && !IsPlacementPhase
        && _gameState.PlayerTwo.CapturedPieceCount > 0;

    public string PlacementProgressText =>
        _gameState is null
            ? string.Empty
            : ShaGameLabels.Format(
                "PlacementProgress",
                _gameState.PlacementProgress,
                ShaBoardDefinition.PlayablePositionCount);

    public string MovementAssistanceLabel => ShaGameLabels.Get("MovementAssistance");

    public string StartingPlayerText =>
        _selectedStartingPlayer is ShaPlayerId startingPlayer
            ? ShaGameLabels.Format("StartingPlayerText", PlayerName(startingPlayer))
            : ShaGameLabels.Get("ChooseStarterPrompt");

    public string StartGameButtonText =>
        ShaGameLabels.Get(
            HasActiveGame
                ? "NewGame"
                : CanStartRematch
                    ? "PlayAgain"
                    : "StartGame");

    public string CurrentPlayerText =>
        _gameState is null
            ? string.Empty
            : ShaGameLabels.Format(
                "CurrentPlayerText",
                PlayerName(_gameState.CurrentPlayer));

    public string PhaseInstruction
    {
        get
        {
            if (_gameState is null)
            {
                return ShaGameLabels.Get("ChooseStarterPrompt");
            }

            var playerName = PlayerName(_gameState.CurrentPlayer);
            if (CurrentDiagnostic.HasValue)
            {
                return DiagnosticMessage;
            }

            if (ComputerTurn)
                return ShaGameLabels.Get(_gameState.JareOodan switch
                {
                    ShaJareOodanStatus.AwaitingDecision => "ComputerBlocked",
                    ShaJareOodanStatus.OpeningMovement => "ComputerOpening",
                    ShaJareOodanStatus.OpeningCapture => "ComputerOpeningCapture",
                    _ => _gameState.Phase switch
                    {
                        ShaGamePhase.Placement => "ComputerPlacement",
                        ShaGamePhase.InitialCapture => "ComputerInitial",
                        ShaGamePhase.PendingCapture => "ComputerCapture",
                        _ => "ComputerMovement"
                    }
                });

            switch (_gameState.JareOodan)
            {
                case ShaJareOodanStatus.AwaitingDecision:
                    return ShaGameLabels.Format("BlockedInstruction", playerName);
                case ShaJareOodanStatus.OpeningMovement:
                    if (AgainstComputer && !ComputerTurn && !_selectedPosition.HasValue)
                        return ShaGameLabels.Get("ComputerRequested");
                    return ShaGameLabels.Format(_selectedPosition.HasValue
                        ? "OpeningDestination" : "OpeningMovement", playerName);
                case ShaJareOodanStatus.OpeningCapture:
                    return ShaGameLabels.Format("OpeningCapture", playerName);
            }

            return _gameState.Phase switch
            {
                ShaGamePhase.Placement =>
                    ShaGameLabels.Format("PlacementInstruction", playerName),
                ShaGamePhase.InitialCapture =>
                    ShaGameLabels.Format("InitialCaptureInstruction", playerName),
                ShaGamePhase.NormalMovement =>
                    ShaGameLabels.Format(
                        _selectedPosition.HasValue
                            ? "MovementDestinationInstruction"
                            : "MovementInstruction",
                        playerName),
                ShaGamePhase.PendingCapture =>
                    ShaGameLabels.Format("FormationCaptureInstruction", playerName),
                ShaGamePhase.Completed =>
                    ShaGameLabels.Get("CompletedInstruction"),
                _ => throw new ArgumentOutOfRangeException(
                    nameof(_gameState.Phase),
                    _gameState.Phase,
                    "Unsupported Sha game phase.")
            };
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
            if (AgainstComputer)
                return ShaGameLabels.Get(winner == HumanSeat ? "HumanWins" : "ComputerWins");

            return ShaGameLabels.Format(
                "WinnerAnnouncement",
                PlayerName(winner));
        }
    }

    public string OutcomeReasonMessage
    {
        get
        {
            if (_gameState is null || !_gameState.Outcome.IsCompleted)
            {
                return string.Empty;
            }

            var loser = _gameState.Outcome.Loser
                ?? throw new InvalidOperationException("A completed Sha game must have a loser.");
            if (AgainstComputer && _gameState.Outcome.Reason == ShaGameOutcomeReason.Concession)
                return ShaGameLabels.Get("HumanConcedes");

            var resourceName = _gameState.Outcome.Reason switch
            {
                ShaGameOutcomeReason.Concession => "OutcomeConcession",
                ShaGameOutcomeReason.FewerThanThreePieces =>
                    "OutcomeFewerThanThreePieces",
                ShaGameOutcomeReason.ThreePiecesAndNoLegalMove =>
                    "OutcomeThreePiecesBlocked",
                _ => throw new InvalidOperationException(
                    "A completed Sha game must have a supported outcome reason.")
            };

            return ShaGameLabels.Format(resourceName, PlayerName(loser));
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

        if (!CanChooseStartingPlayer)
        {
            return;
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
        SetActionFeedback(null);
    }

    public bool AbandonActiveGame()
    {
        if (!HasActiveGame)
        {
            return false;
        }

        InvalidateWork();
        SelectionFailed = false;
        _opponent = null;
        _gameState = null;
        _selectedStartingPlayer = null;
        _selectedPosition = null;
        SetActionFeedback(null);
        OnPropertyChanged(nameof(SelectedStartingPlayer));
        NotifyGameStateChanged();
        return true;
    }

    public bool StartSelectedGame()
    {
        if (_gameState is not null)
        {
            return false;
        }

        if (_selectedStartingPlayer is not ShaPlayerId startingPlayer)
        {
            SetActionFeedback("ChooseStarterPrompt");
            return false;
        }

        CreateNewGame(startingPlayer, feedbackResourceKey: null);
        return true;
    }

    public bool StartRematch()
    {
        if (!CanStartRematch || _gameState is null)
        {
            return false;
        }

        var winner = _gameState.Outcome.Winner
            ?? throw new InvalidOperationException("A completed Sha game must have a winner.");
        if (!winner.IsSupported())
        {
            throw new InvalidOperationException("A completed Sha game must have a supported winner.");
        }

        _selectedStartingPlayer = winner;
        OnPropertyChanged(nameof(SelectedStartingPlayer));
        CreateNewGame(winner, "PreviousWinnerStarts");
        return true;
    }

    private void CreateNewGame(ShaPlayerId startingPlayer, string? feedbackResourceKey)
    {
        InvalidateWork();
        SelectionFailed = false;
        _opponent = AgainstComputer ? CreateOpponent(Difficulty) : null;
        _gameState = ShaGameState.CreateNew(startingPlayer);
        _selectedPosition = null;
        SetActionFeedback(feedbackResourceKey);
        NotifyGameStateChanged();
    }

    public void HandlePositionSelected(ShaPosition position)
    {
        if (!CanInteractWithBoard || !ShaBoardDefinition.IsPlayable(position))
        {
            return;
        }

        SetActionFeedback(null);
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

    private string GetPlayerTurnStatus(ShaPlayerId playerId)
    {
        if (_gameState is null)
        {
            return ShaGameLabels.Get("GameNotStarted");
        }

        if (_gameState.Outcome.IsCompleted)
        {
            return ShaGameLabels.Get("GameCompleteStatus");
        }

        return _gameState.CurrentPlayer == playerId
            ? ShaGameLabels.Get("CurrentTurn")
            : ShaGameLabels.Get("WaitingTurn");
    }

    private string GetPiecesOnBoardText(ShaPlayerId playerId)
    {
        return _gameState is null
            ? string.Empty
            : ShaGameLabels.Format(
                _gameState.Outcome.Reason == ShaGameOutcomeReason.Concession
                    && _gameState.Outcome.Loser == playerId ? "PiecesSurrendered" : "PiecesOnBoard",
                _gameState.GetPlayer(playerId).PiecesOnBoard);
    }

    private string GetPiecesNotYetPlacedText(ShaPlayerId playerId)
    {
        return _gameState is null
            ? string.Empty
            : ShaGameLabels.Format(
                "PiecesNotYetPlaced",
                _gameState.GetPlayer(playerId).PiecesNotYetPlaced);
    }

    private string GetCapturedPiecesText(ShaPlayerId playerId)
    {
        return _gameState is null
            ? string.Empty
            : ShaGameLabels.Format(
                "PiecesCaptured",
                _gameState.GetPlayer(playerId).CapturedPieceCount);
    }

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
            SetActionFeedback("SelectYourPiece");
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
            SetActionFeedback(ShaGameLabels.ActionErrorResourceKey(error));
            return;
        }

        SelectionFailed = false;
        _gameState = result.State;
        _selectedPosition = null;
        SetActionFeedback(null);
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
        OnPropertyChanged(nameof(PhaseInstruction));
    }

    public void RefreshLocalizedText()
    {
        OnPropertyChanged(nameof(DifficultyText));
        OnPropertyChanged(nameof(ThinkingText));
        OnPropertyChanged(nameof(RetryText));
        OnPropertyChanged(nameof(RequestLabel));
        OnPropertyChanged(nameof(ConcedeLabel));
        OnPropertyChanged(nameof(PlayerOneLabel));
        OnPropertyChanged(nameof(PlayerTwoLabel));
        OnPropertyChanged(nameof(PlayerOneSymbolDescription));
        OnPropertyChanged(nameof(PlayerTwoSymbolDescription));
        OnPropertyChanged(nameof(PlayerOneTurnStatus));
        OnPropertyChanged(nameof(PlayerTwoTurnStatus));
        OnPropertyChanged(nameof(PlayerOnePiecesOnBoardText));
        OnPropertyChanged(nameof(PlayerTwoPiecesOnBoardText));
        OnPropertyChanged(nameof(PlayerOnePiecesNotYetPlacedText));
        OnPropertyChanged(nameof(PlayerTwoPiecesNotYetPlacedText));
        OnPropertyChanged(nameof(PlayerOneCapturedPiecesText));
        OnPropertyChanged(nameof(PlayerTwoCapturedPiecesText));
        OnPropertyChanged(nameof(PlacementProgressText));
        OnPropertyChanged(nameof(MovementAssistanceLabel));
        OnPropertyChanged(nameof(StartingPlayerText));
        OnPropertyChanged(nameof(StartGameButtonText));
        OnPropertyChanged(nameof(CurrentPlayerText));
        OnPropertyChanged(nameof(PhaseInstruction));
        OnPropertyChanged(nameof(OutcomeMessage));
        OnPropertyChanged(nameof(OutcomeReasonMessage));
        OnPropertyChanged(nameof(DiagnosticMessage));
        OnPropertyChanged(nameof(ActionFeedback));
    }

    private void SetActionFeedback(string? resourceKey)
    {
        if (_actionFeedbackResourceKey == resourceKey)
        {
            return;
        }

        _actionFeedbackResourceKey = resourceKey;
        OnPropertyChanged(nameof(ActionFeedback));
        OnPropertyChanged(nameof(HasActionFeedback));
    }

    private void NotifyGameStateChanged()
    {
        OnPropertyChanged(nameof(AwaitingDecision));
        OnPropertyChanged(nameof(CanConcede));
        OnPropertyChanged(nameof(GameState));
        OnPropertyChanged(nameof(BoardState));
        OnPropertyChanged(nameof(DisplayBoard));
        OnPropertyChanged(nameof(HasGame));
        OnPropertyChanged(nameof(HasActiveGame));
        OnPropertyChanged(nameof(IsGameCompleted));
        OnPropertyChanged(nameof(CanStartRematch));
        OnPropertyChanged(nameof(CanStartGame));
        OnPropertyChanged(nameof(CanChooseStartingPlayer));
        OnPropertyChanged(nameof(StartingPlayerText));
        OnPropertyChanged(nameof(IsPlacementPhase));
        OnPropertyChanged(nameof(CanInteractWithBoard));
        OnPropertyChanged(nameof(IsBoardInputTransparent));
        OnPropertyChanged(nameof(PlayerOneIsActive));
        OnPropertyChanged(nameof(PlayerTwoIsActive));
        OnPropertyChanged(nameof(PlayerOneTurnStatus));
        OnPropertyChanged(nameof(PlayerTwoTurnStatus));
        OnPropertyChanged(nameof(CurrentPlayerText));
        OnPropertyChanged(nameof(PhaseInstruction));
        OnPropertyChanged(nameof(PlayerOnePiecesOnBoardText));
        OnPropertyChanged(nameof(PlayerTwoPiecesOnBoardText));
        OnPropertyChanged(nameof(PlayerOnePiecesNotYetPlacedText));
        OnPropertyChanged(nameof(PlayerTwoPiecesNotYetPlacedText));
        OnPropertyChanged(nameof(PlayerOneCapturedPiecesText));
        OnPropertyChanged(nameof(PlayerTwoCapturedPiecesText));
        OnPropertyChanged(nameof(PlayerOneHasCapturedPieces));
        OnPropertyChanged(nameof(PlayerTwoHasCapturedPieces));
        OnPropertyChanged(nameof(PlacementProgressText));
        OnPropertyChanged(nameof(OutcomeMessage));
        OnPropertyChanged(nameof(OutcomeReasonMessage));
        OnPropertyChanged(nameof(HasDiagnostic));
        OnPropertyChanged(nameof(DiagnosticMessage));
        OnPropertyChanged(nameof(StartGameButtonText));
        OnPropertyChanged(nameof(LegalMovementDestinations));
        OnPropertyChanged(nameof(SelectedPosition));
        NotifyComputer();
        ScheduleComputer();
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
