using INetz.Games.Sha.Actions;
using INetz.Games.Sha.Board;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;

namespace INetz.Games.Sha.Tests;

public class ShaActionsAndOutcomeTests
{
    [Fact]
    public void RepresentsAllRequestedActionTypesAndTheirInput()
    {
        var placement = new ShaPlacementAction(
            ShaPlayerId.PlayerOne,
            ShaPosition.Parse("D4"));
        var movement = new ShaMovementAction(
            ShaPlayerId.PlayerTwo,
            ShaPosition.Parse("A1"),
            ShaPosition.Parse("G1"));
        var capture = new ShaCaptureAction(
            ShaPlayerId.PlayerOne,
            ShaPosition.Parse("D1"));

        Assert.Equal(ShaPlayerId.PlayerOne, placement.ActingPlayer);
        Assert.Equal("D4", placement.Position.ToString());
        Assert.Equal(ShaPlayerId.PlayerTwo, movement.ActingPlayer);
        Assert.Equal("A1", movement.From.ToString());
        Assert.Equal("G1", movement.To.ToString());
        Assert.Equal(ShaPlayerId.PlayerOne, capture.ActingPlayer);
        Assert.Equal("D1", capture.Position.ToString());
    }

    [Fact]
    public void ActionsValidateStructureButDoNotEnforceGameplayLegality()
    {
        var placementOnLightSquare = new ShaPlacementAction(
            ShaPlayerId.PlayerOne,
            ShaPosition.Parse("D4"));
        var disconnectedMovement = new ShaMovementAction(
            ShaPlayerId.PlayerOne,
            ShaPosition.Parse("A1"),
            ShaPosition.Parse("G1"));
        var captureAtEmptyPosition = new ShaCaptureAction(
            ShaPlayerId.PlayerTwo,
            ShaPosition.Parse("A1"));

        Assert.False(ShaBoardDefinition.IsPlayable(placementOnLightSquare.Position));
        Assert.False(ShaBoardConnectivity.AreConnected(disconnectedMovement.From, disconnectedMovement.To));
        Assert.Equal("A1", captureAtEmptyPosition.Position.ToString());
    }

    [Fact]
    public void ActionsRejectInvalidIdentifiersAndDefaultCoordinates()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new ShaPlacementAction((ShaPlayerId)0, ShaPosition.Parse("A1")));
        Assert.Throws<ArgumentException>(
            () => new ShaPlacementAction(ShaPlayerId.PlayerOne, default));
        Assert.Throws<ArgumentException>(
            () => new ShaMovementAction(ShaPlayerId.PlayerOne, default, ShaPosition.Parse("A1")));
        Assert.Throws<ArgumentException>(
            () => new ShaCaptureAction(ShaPlayerId.PlayerTwo, default));
    }

    [Fact]
    public void ActionPropertiesAreReadOnly()
    {
        Assert.False(typeof(ShaPlacementAction).GetProperty(nameof(ShaPlacementAction.Position))!.CanWrite);
        Assert.False(typeof(ShaMovementAction).GetProperty(nameof(ShaMovementAction.From))!.CanWrite);
        Assert.False(typeof(ShaMovementAction).GetProperty(nameof(ShaMovementAction.To))!.CanWrite);
        Assert.False(typeof(ShaCaptureAction).GetProperty(nameof(ShaCaptureAction.Position))!.CanWrite);
    }

    [Theory]
    [InlineData(ShaPlayerId.PlayerOne, ShaPlayerId.PlayerTwo, ShaGameOutcomeReason.FewerThanThreePieces)]
    [InlineData(ShaPlayerId.PlayerTwo, ShaPlayerId.PlayerOne, ShaGameOutcomeReason.ThreePiecesAndNoLegalMove)]
    public void RepresentsCompletedOutcomeWithWinnerLoserAndReason(
        ShaPlayerId winner,
        ShaPlayerId loser,
        ShaGameOutcomeReason reason)
    {
        var outcome = ShaGameOutcome.CreateCompleted(winner, reason);

        Assert.True(outcome.IsCompleted);
        Assert.Equal(winner, outcome.Winner);
        Assert.Equal(loser, outcome.Loser);
        Assert.Equal(reason, outcome.Reason);
        Assert.False(ShaGameOutcome.Ongoing.IsCompleted);
        Assert.Null(ShaGameOutcome.Ongoing.Winner);
        Assert.Null(ShaGameOutcome.Ongoing.Loser);
        Assert.Null(ShaGameOutcome.Ongoing.Reason);
    }

    [Fact]
    public void RejectsUnsupportedOutcomeWinnerAndReason()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ShaGameOutcome.CreateCompleted(
                (ShaPlayerId)0,
                ShaGameOutcomeReason.FewerThanThreePieces));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ShaGameOutcome.CreateCompleted(
                ShaPlayerId.PlayerOne,
                (ShaGameOutcomeReason)0));
    }
}
