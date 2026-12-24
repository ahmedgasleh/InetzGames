using INetz.Games.Sha.Board;
using INetz.Games.Sha.Engine;
using INetz.Games.Sha.Enums;

namespace INetz.Games.Sha.Models;

/// <summary>
/// An immutable Sha game snapshot. It validates represented data but does not
/// execute gameplay transitions or determine outcomes.
/// </summary>
public sealed class ShaGameState
{
    private readonly IReadOnlyList<ShaInitialCaptureEntitlement> _initialCaptureEntitlements;

    public ShaGameState(
        ShaBoardState board,
        ShaPlayer playerOne,
        ShaPlayer playerTwo,
        ShaPlayerId startingPlayer,
        ShaPlayerId currentPlayer,
        ShaGamePhase phase,
        IEnumerable<ShaInitialCaptureEntitlement>? initialCaptureEntitlements = null,
        ShaPlayerId? pendingCapturePlayer = null,
        ShaGameOutcome? outcome = null)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(playerOne);
        ArgumentNullException.ThrowIfNull(playerTwo);

        ValidatePlayerId(startingPlayer, nameof(startingPlayer));
        ValidatePlayerId(currentPlayer, nameof(currentPlayer));

        if (!Enum.IsDefined(phase))
        {
            throw new ArgumentOutOfRangeException(nameof(phase), phase, "Unsupported Sha game phase.");
        }

        if (playerOne.PlayerId != ShaPlayerId.PlayerOne
            || playerTwo.PlayerId != ShaPlayerId.PlayerTwo)
        {
            throw new ArgumentException("Player states must include PlayerOne and PlayerTwo exactly once.");
        }

        var gameOutcome = outcome ?? ShaGameOutcome.Ongoing;
        var capturePlayerHasValue = pendingCapturePlayer.HasValue;

        if (capturePlayerHasValue)
        {
            ValidatePlayerId(pendingCapturePlayer!.Value, nameof(pendingCapturePlayer));
        }

        if ((phase == ShaGamePhase.PendingCapture) != capturePlayerHasValue)
        {
            throw new ArgumentException(
                "A pending capture player must be supplied only in the PendingCapture phase.",
                nameof(pendingCapturePlayer));
        }

        if (pendingCapturePlayer.HasValue && pendingCapturePlayer.Value != currentPlayer)
        {
            throw new ArgumentException(
                "The pending capture player must match the current player.",
                nameof(pendingCapturePlayer));
        }

        if ((phase == ShaGamePhase.Completed) != gameOutcome.IsCompleted)
        {
            throw new ArgumentException(
                "The Completed phase must agree with whether the outcome is completed.",
                nameof(outcome));
        }

        if (gameOutcome.Reason == ShaGameOutcomeReason.Concession && currentPlayer != gameOutcome.Loser)
        {
            throw new ArgumentException("The conceding player must be the recorded loser.", nameof(currentPlayer));
        }

        if (board.GetPieceCount(ShaPlayerId.PlayerOne) != playerOne.PiecesOnBoard
            || board.GetPieceCount(ShaPlayerId.PlayerTwo) != playerTwo.PiecesOnBoard)
        {
            throw new ArgumentException(
                "Player piece allocation must agree with board occupancy.",
                nameof(board));
        }

        var entitlements = (initialCaptureEntitlements
            ?? CreateUnqualifiedEntitlements()).ToArray();
        ValidateEntitlements(entitlements);

        Board = board;
        PlayerOne = playerOne;
        PlayerTwo = playerTwo;
        Players = Array.AsReadOnly(new[] { playerOne, playerTwo });
        StartingPlayer = startingPlayer;
        CurrentPlayer = currentPlayer;
        Phase = phase;
        PendingCapturePlayer = pendingCapturePlayer;
        Outcome = gameOutcome;
        _initialCaptureEntitlements = Array.AsReadOnly(
            entitlements.OrderBy(entitlement => entitlement.PlayerId).ToArray());
        if (ShaGameEngine.IsJareOodan(this))
        {
            JareOodan = ShaJareOodanStatus.AwaitingDecision;
        }
    }

    public ShaBoardState Board { get; }

    public ShaPlayer PlayerOne { get; }

    public ShaPlayer PlayerTwo { get; }

    public IReadOnlyList<ShaPlayer> Players { get; }

    public ShaPlayerId StartingPlayer { get; }

    public ShaPlayerId CurrentPlayer { get; }

    public ShaGamePhase Phase { get; }

    public IReadOnlyList<ShaInitialCaptureEntitlement> InitialCaptureEntitlements =>
        _initialCaptureEntitlements;

    public ShaPlayerId? FirstFormationPlayer =>
        _initialCaptureEntitlements
            .FirstOrDefault(entitlement => entitlement.FormedFirstDuringPlacement)
            ?.PlayerId;

    public ShaPlayerId? PendingCapturePlayer { get; }

    public ShaGameOutcome Outcome { get; }

    public ShaJareOodanStatus JareOodan { get; private init; }

    public ShaPlayerId? BlockedPlayer => JareOodan switch
    {
        ShaJareOodanStatus.None => null,
        ShaJareOodanStatus.AwaitingDecision => CurrentPlayer,
        _ => CurrentPlayer.Opponent()
    };

    public ShaPlayerId? OpeningPlayer => BlockedPlayer?.Opponent();

    internal ShaGameState GrantOpening() =>
        new(Board, PlayerOne, PlayerTwo, StartingPlayer, CurrentPlayer.Opponent(),
            ShaGamePhase.NormalMovement, InitialCaptureEntitlements)
        {
            JareOodan = ShaJareOodanStatus.OpeningMovement
        };

    internal ShaGameState WithOpeningCapture(ShaBoardState board) =>
        new(board, PlayerOne, PlayerTwo, StartingPlayer, CurrentPlayer,
            ShaGamePhase.PendingCapture, InitialCaptureEntitlements, CurrentPlayer)
        {
            JareOodan = ShaJareOodanStatus.OpeningCapture
        };

    /// <summary>
    /// Gets the number of pieces placed so far, derived from both players'
    /// unplaced counts. Captured pieces remain counted as having been placed.
    /// </summary>
    public int PlacementProgress =>
        ShaPlayer.InitialPieceAllocation * 2
        - PlayerOne.PiecesNotYetPlaced
        - PlayerTwo.PiecesNotYetPlaced;

    public ShaPlayer GetPlayer(ShaPlayerId playerId)
    {
        ValidatePlayerId(playerId, nameof(playerId));
        return playerId == ShaPlayerId.PlayerOne ? PlayerOne : PlayerTwo;
    }

    public static ShaGameState CreateNew(ShaPlayerId startingPlayer)
    {
        ValidatePlayerId(startingPlayer, nameof(startingPlayer));

        return new ShaGameState(
            ShaBoardState.Empty,
            new ShaPlayer(ShaPlayerId.PlayerOne),
            new ShaPlayer(ShaPlayerId.PlayerTwo),
            startingPlayer,
            startingPlayer,
            ShaGamePhase.Placement);
    }

    private static IEnumerable<ShaInitialCaptureEntitlement> CreateUnqualifiedEntitlements()
    {
        yield return new ShaInitialCaptureEntitlement(ShaPlayerId.PlayerOne);
        yield return new ShaInitialCaptureEntitlement(ShaPlayerId.PlayerTwo);
    }

    private static void ValidateEntitlements(
        IReadOnlyCollection<ShaInitialCaptureEntitlement> entitlements)
    {
        if (entitlements.Any(entitlement => entitlement is null)
            || entitlements.Count != 2
            || entitlements.Select(entitlement => entitlement.PlayerId).Distinct().Count() != 2
            || !entitlements.Any(entitlement => entitlement.PlayerId == ShaPlayerId.PlayerOne)
            || !entitlements.Any(entitlement => entitlement.PlayerId == ShaPlayerId.PlayerTwo))
        {
            throw new ArgumentException(
                "Initial capture state must include one entitlement record per player.",
                nameof(entitlements));
        }

        var formedPlayers = entitlements
            .Where(entitlement => entitlement.FormedDuringPlacement)
            .ToArray();
        var firstFormedCount = entitlements.Count(entitlement => entitlement.FormedFirstDuringPlacement);
        var fallbackCount = entitlements.Count(entitlement => entitlement.GrantedByFallback);

        if (firstFormedCount != (formedPlayers.Length == 0 ? 0 : 1))
        {
            throw new ArgumentException(
                "Exactly one qualifying player must be recorded as first to form, when any player formed.",
                nameof(entitlements));
        }

        if (fallbackCount > 1 || (fallbackCount != 0 && formedPlayers.Length != 0))
        {
            throw new ArgumentException(
                "Fallback entitlement is available to at most one player and only when neither formed.",
                nameof(entitlements));
        }
    }

    private static void ValidatePlayerId(ShaPlayerId playerId, string parameterName)
    {
        if (!playerId.IsSupported())
        {
            throw new ArgumentOutOfRangeException(parameterName, playerId, "Unsupported Sha player.");
        }
    }
}
