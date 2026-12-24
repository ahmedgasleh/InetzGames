using INetz.Games.Mobile.Games.Sha.Views;
using INetz.Games.Sha.Actions;
using INetz.Games.Sha.ComputerOpponent;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;

namespace INetz.Games.Mobile.Games.Sha.ViewModels;

// The page owns all mutations on its UI context. Only selection runs on a worker.
public sealed partial class ShaGameViewModel : IDisposable
{
    private IShaComputerOpponent? _opponent;
    private CancellationTokenSource? _selection;
    private long _generation;
    private bool _paused;
    private bool _disposed;

    internal Func<ShaDifficulty, IShaComputerOpponent> CreateOpponent { get; init; } =
        difficulty => ShaOpponentFactory.Create(difficulty, Random.Shared.Next());

    internal Task ComputerWork { get; private set; } = Task.CompletedTask;
    public ShaPlayerId? HumanSeat { get; private set; }
    public ShaPlayerId? ComputerSeat => HumanSeat?.Opponent();
    public ShaDifficulty Difficulty { get; private set; }
    public bool AgainstComputer => HumanSeat.HasValue;
    public bool ShowDifficulty => AgainstComputer && HasGame;
    public string DifficultyText => ShaGameLabels.Format("PlayingLevel", ShaGameLabels.Get(Difficulty.ToString()));
    public bool ComputerTurn => HasActiveGame && _gameState!.CurrentPlayer == ComputerSeat;
    public bool CanRequest => AwaitingDecision && !ComputerTurn;
    public bool SelectionFailed { get; private set; }
    public bool IsThinking => _selection != null && ComputerTurn && !SelectionFailed;
    public string ThinkingText => ShaGameLabels.Get("Thinking");
    public string RetryText => ShaGameLabels.Get("RetryComputer");

    private string PlayerName(ShaPlayerId seat) => AgainstComputer
        ? ShaGameLabels.Get(seat == HumanSeat ? "You" : "Computer")
        : ShaGameLabels.PlayerName(seat);

    public void Configure(ShaPlayerId? human, ShaDifficulty difficulty)
    {
        if (!CanChooseStartingPlayer || _disposed || (HumanSeat == human && Difficulty == difficulty))
            return;

        InvalidateWork();
        HumanSeat = human;
        Difficulty = difficulty;
        _selectedStartingPlayer = null;
        OnPropertyChanged(nameof(SelectedStartingPlayer));
        OnPropertyChanged(nameof(AgainstComputer));
        RefreshLocalizedText();
        NotifyGameStateChanged();
    }

    private void InvalidateWork()
    {
        _generation++;
        _selection?.Cancel();
        _selection = null;
    }

    public void Pause()
    {
        _paused = true;
        OnPropertyChanged(nameof(IsBoardInputTransparent));
        InvalidateWork();
        NotifyComputer();
    }

    public void Resume()
    {
        _paused = false;
        OnPropertyChanged(nameof(IsBoardInputTransparent));
        ScheduleComputer();
    }

    public void Dispose()
    {
        _disposed = true;
        InvalidateWork();
    }

    public void RetryComputer()
    {
        if (!SelectionFailed) return;
        SelectionFailed = false;
        SetActionFeedback(null);
        ScheduleComputer();
    }

    private void NotifyComputer()
    {
        OnPropertyChanged(nameof(CanRequest));
        OnPropertyChanged(nameof(ShowDifficulty));
        OnPropertyChanged(nameof(IsThinking));
        OnPropertyChanged(nameof(SelectionFailed));
    }

    private bool NeedsComputer => !_disposed && !_paused && ComputerTurn && !HasDiagnostic && !SelectionFailed;

    private void ScheduleComputer()
    {
        if (!NeedsComputer || _selection != null || _opponent is null) return;
        var source = new CancellationTokenSource();
        _selection = source;
        NotifyComputer();
        ComputerWork = RunComputerAsync(source, _generation, _opponent);
    }

    // A cancelled Basic or Strategic selector can still be finishing on return
    // from navigation. Serialize access to its per-game random stream.
    private readonly SemaphoreSlim _worker = new(1);

    private async Task RunComputerAsync(CancellationTokenSource source, long generation,
        IShaComputerOpponent opponent)
    {
        var token = source.Token;
        try
        {
            while (generation == _generation && NeedsComputer)
            {
                var state = _gameState!;
                var seat = state.CurrentPlayer;
                ShaGameAction? proposal;
                try
                {
                    await _worker.WaitAsync(token);
                    try
                    {
                        proposal = await Task.Run(() => Select(opponent, state, seat, token), token);
                    }
                    finally
                    {
                        _worker.Release();
                    }
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception error)
                {
                    System.Diagnostics.Debug.WriteLine(error);
                    proposal = null;
                }

                if (generation != _generation || token.IsCancellationRequested ||
                    !ReferenceEquals(_gameState, state) || seat != ComputerSeat || !NeedsComputer)
                    return;

                var result = proposal?.ActingPlayer != seat ? null : proposal switch
                {
                    ShaPlacementAction place => _engine.PlacePiece(state, place),
                    ShaMovementAction move => _engine.MovePiece(state, move),
                    ShaCaptureAction capture => _engine.CapturePiece(state, capture),
                    ShaRequestOpeningAction request => _engine.RequestOpening(state, request),
                    _ => null
                };
                if (result is not { IsSuccess: true })
                {
                    SelectionFailed = true;
                    SetActionFeedback("ComputerFailed");
                    return;
                }
                ApplyAction(result);
            }
        }
        finally
        {
            source.Dispose();
            if (ReferenceEquals(source, _selection))
            {
                _selection = null;
                NotifyComputer();
            }
        }
    }

    private static ShaGameAction? Select(IShaComputerOpponent opponent, ShaGameState state,
        ShaPlayerId seat, CancellationToken token)
    {
        ShaGameAction? action;
        var selected = opponent is AdvancedShaComputerOpponent advanced
            ? advanced.TrySelectAction(state, seat, out action, out _, token)
            : opponent.TrySelectAction(state, seat, out action);
        return selected ? action : null;
    }
}
