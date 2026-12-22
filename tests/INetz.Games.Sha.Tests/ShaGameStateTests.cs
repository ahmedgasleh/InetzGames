using System.Collections.Generic;
using INetz.Games.Sha.Board;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;

namespace INetz.Games.Sha.Tests;

public class ShaGameStateTests
{
    [Theory]
    [InlineData(ShaPlayerId.PlayerOne)]
    [InlineData(ShaPlayerId.PlayerTwo)]
    public void NewGameUsesSuppliedStartingAndCurrentPlayer(ShaPlayerId startingPlayer)
    {
        var game = ShaGameState.CreateNew(startingPlayer);

        Assert.Same(ShaBoardState.Empty, game.Board);
        Assert.Equal(24, game.Board.GetEmptyPositions().Count);
        Assert.Empty(game.Board.GetOccupiedPositions(ShaPlayerId.PlayerOne));
        Assert.Empty(game.Board.GetOccupiedPositions(ShaPlayerId.PlayerTwo));
        Assert.Equal(startingPlayer, game.StartingPlayer);
        Assert.Equal(startingPlayer, game.CurrentPlayer);
        Assert.Equal(ShaGamePhase.Placement, game.Phase);
        Assert.Equal(0, game.PlacementProgress);
        Assert.Null(game.PendingCapturePlayer);
        Assert.False(game.Outcome.IsCompleted);
        Assert.Null(game.Outcome.Winner);
        Assert.Null(game.Outcome.Loser);
        Assert.Null(game.Outcome.Reason);
        Assert.Equal(2, game.Players.Count);
        Assert.Equal(ShaPlayerId.PlayerOne, game.GetPlayer(ShaPlayerId.PlayerOne).PlayerId);
        Assert.Equal(ShaPlayerId.PlayerTwo, game.GetPlayer(ShaPlayerId.PlayerTwo).PlayerId);
        Assert.All(game.Players, player =>
        {
            Assert.Equal(12, player.PiecesNotYetPlaced);
            Assert.Equal(0, player.PiecesOnBoard);
            Assert.Equal(0, player.CapturedPieceCount);
        });
    }

    [Fact]
    public void RejectsUnsupportedStartingAndCurrentPlayers()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ShaGameState.CreateNew((ShaPlayerId)0));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateGame(currentPlayer: (ShaPlayerId)0));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateGame().GetPlayer((ShaPlayerId)0));
    }

    [Fact]
    public void RejectsPlayerStatesThatDoNotMatchTheirIdentitySlots()
    {
        Assert.Throws<ArgumentException>(
            () => new ShaGameState(
                ShaBoardState.Empty,
                new ShaPlayer(ShaPlayerId.PlayerTwo),
                new ShaPlayer(ShaPlayerId.PlayerOne),
                ShaPlayerId.PlayerOne,
                ShaPlayerId.PlayerOne,
                ShaGamePhase.Placement));
    }

    [Fact]
    public void ValidatesBoardOccupancyAgainstDerivedPlayerCounts()
    {
        var board = new ShaBoardState(
        [
            Entry("A1", ShaPlayerId.PlayerOne),
            Entry("D1", ShaPlayerId.PlayerTwo)
        ]);

        Assert.Throws<ArgumentException>(
            () => new ShaGameState(
                board,
                new ShaPlayer(ShaPlayerId.PlayerOne),
                new ShaPlayer(ShaPlayerId.PlayerTwo),
                ShaPlayerId.PlayerOne,
                ShaPlayerId.PlayerOne,
                ShaGamePhase.Placement));

        var consistent = new ShaGameState(
            board,
            new ShaPlayer(ShaPlayerId.PlayerOne, piecesNotYetPlaced: 11),
            new ShaPlayer(ShaPlayerId.PlayerTwo, piecesNotYetPlaced: 11),
            ShaPlayerId.PlayerOne,
            ShaPlayerId.PlayerOne,
            ShaGamePhase.Placement);

        Assert.Equal(1, consistent.GetPlayer(ShaPlayerId.PlayerOne).PiecesOnBoard);
        Assert.Equal(2, consistent.PlacementProgress);
    }

    [Fact]
    public void RepresentsPendingCaptureWithoutExecutingIt()
    {
        var game = CreateGame(
            phase: ShaGamePhase.PendingCapture,
            currentPlayer: ShaPlayerId.PlayerTwo,
            pendingCapturePlayer: ShaPlayerId.PlayerTwo);

        Assert.Equal(ShaGamePhase.PendingCapture, game.Phase);
        Assert.Equal(ShaPlayerId.PlayerTwo, game.PendingCapturePlayer);
        Assert.Equal(0, game.Board.GetPieceCount(ShaPlayerId.PlayerTwo));
    }

    [Fact]
    public void RejectsConflictingPendingCaptureAndPhaseRepresentations()
    {
        Assert.Throws<ArgumentException>(
            () => CreateGame(phase: ShaGamePhase.PendingCapture));
        Assert.Throws<ArgumentException>(
            () => CreateGame(
                phase: ShaGamePhase.NormalMovement,
                pendingCapturePlayer: ShaPlayerId.PlayerOne));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateGame(
                phase: ShaGamePhase.PendingCapture,
                pendingCapturePlayer: (ShaPlayerId)42));
        Assert.Throws<ArgumentException>(
            () => CreateGame(
                phase: ShaGamePhase.PendingCapture,
                currentPlayer: ShaPlayerId.PlayerOne,
                pendingCapturePlayer: ShaPlayerId.PlayerTwo));
    }

    [Fact]
    public void RepresentsEachSupportedGamePhase()
    {
        Assert.Equal(5, Enum.GetValues<ShaGamePhase>().Length);
        Assert.Equal(ShaGamePhase.Placement, CreateGame().Phase);
        Assert.Equal(ShaGamePhase.InitialCapture, CreateGame(phase: ShaGamePhase.InitialCapture).Phase);
        Assert.Equal(ShaGamePhase.NormalMovement, CreateGame(phase: ShaGamePhase.NormalMovement).Phase);
        Assert.Equal(
            ShaGamePhase.PendingCapture,
            CreateGame(
                phase: ShaGamePhase.PendingCapture,
                currentPlayer: ShaPlayerId.PlayerOne,
                pendingCapturePlayer: ShaPlayerId.PlayerOne).Phase);
        Assert.Equal(
            ShaGamePhase.Completed,
            CreateGame(
                phase: ShaGamePhase.Completed,
                outcome: ShaGameOutcome.CreateCompleted(
                    ShaPlayerId.PlayerOne,
                    ShaGameOutcomeReason.FewerThanThreePieces)).Phase);
    }

    [Fact]
    public void RequiresCompletedPhaseAndOutcomeToAgree()
    {
        Assert.Throws<ArgumentException>(
            () => CreateGame(phase: ShaGamePhase.Completed));
        Assert.Throws<ArgumentException>(
            () => CreateGame(
                phase: ShaGamePhase.Placement,
                outcome: ShaGameOutcome.CreateCompleted(
                    ShaPlayerId.PlayerOne,
                    ShaGameOutcomeReason.FewerThanThreePieces)));
    }

    [Fact]
    public void IndependentGameInstancesHaveIndependentPlayerAndCollectionSnapshots()
    {
        var first = ShaGameState.CreateNew(ShaPlayerId.PlayerOne);
        var second = ShaGameState.CreateNew(ShaPlayerId.PlayerTwo);

        Assert.NotSame(first, second);
        Assert.NotSame(first.Players, second.Players);
        Assert.NotSame(first.PlayerOne, second.PlayerOne);
        Assert.Equal(ShaPlayerId.PlayerOne, first.CurrentPlayer);
        Assert.Equal(ShaPlayerId.PlayerTwo, second.CurrentPlayer);

        var players = Assert.IsAssignableFrom<IList<ShaPlayer>>(first.Players);
        Assert.Throws<NotSupportedException>(() => players[0] = second.PlayerTwo);
    }

    [Fact]
    public void RejectsUnsupportedPhaseValue()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateGame(phase: (ShaGamePhase)0));
    }

    private static ShaGameState CreateGame(
        ShaGamePhase phase = ShaGamePhase.Placement,
        ShaPlayerId currentPlayer = ShaPlayerId.PlayerOne,
        ShaPlayerId? pendingCapturePlayer = null,
        ShaGameOutcome? outcome = null)
    {
        return new ShaGameState(
            ShaBoardState.Empty,
            new ShaPlayer(ShaPlayerId.PlayerOne),
            new ShaPlayer(ShaPlayerId.PlayerTwo),
            ShaPlayerId.PlayerOne,
            currentPlayer,
            phase,
            pendingCapturePlayer: pendingCapturePlayer,
            outcome: outcome);
    }

    private static KeyValuePair<ShaPosition, ShaPlayerId> Entry(
        string position,
        ShaPlayerId playerId)
    {
        return new KeyValuePair<ShaPosition, ShaPlayerId>(
            ShaPosition.Parse(position),
            playerId);
    }
}
