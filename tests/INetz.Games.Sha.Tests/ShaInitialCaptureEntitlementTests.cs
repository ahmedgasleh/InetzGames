using INetz.Games.Sha.Board;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;

namespace INetz.Games.Sha.Tests;

public class ShaInitialCaptureEntitlementTests
{
    [Fact]
    public void NewGameEntitlementsStartUnqualifiedAndUnused()
    {
        var game = ShaGameState.CreateNew(ShaPlayerId.PlayerOne);

        Assert.Equal(2, game.InitialCaptureEntitlements.Count);
        Assert.All(
            game.InitialCaptureEntitlements,
            entitlement =>
            {
                Assert.False(entitlement.FormedDuringPlacement);
                Assert.False(entitlement.FormedFirstDuringPlacement);
                Assert.False(entitlement.WasGranted);
                Assert.False(entitlement.GrantedByFallback);
                Assert.False(entitlement.WasUsed);
            });
        Assert.Null(game.FirstFormationPlayer);
    }

    [Fact]
    public void BothPlayersCanHaveIndependentPlacementEntitlements()
    {
        var game = CreateGame(
        [
            new ShaInitialCaptureEntitlement(
                ShaPlayerId.PlayerOne,
                formedDuringPlacement: true,
                formedFirstDuringPlacement: true,
                wasGranted: true),
            new ShaInitialCaptureEntitlement(
                ShaPlayerId.PlayerTwo,
                formedDuringPlacement: true,
                wasGranted: true)
        ]);

        Assert.All(game.InitialCaptureEntitlements, entitlement => Assert.True(entitlement.WasGranted));
        Assert.Equal(ShaPlayerId.PlayerOne, game.FirstFormationPlayer);
    }

    [Fact]
    public void UsedEntitlementRemainsRecordedEvenWithoutFormationOnCurrentBoard()
    {
        var game = CreateGame(
        [
            new ShaInitialCaptureEntitlement(
                ShaPlayerId.PlayerOne,
                formedDuringPlacement: true,
                formedFirstDuringPlacement: true,
                wasGranted: true,
                wasUsed: true),
            new ShaInitialCaptureEntitlement(
                ShaPlayerId.PlayerTwo,
                formedDuringPlacement: true,
                wasGranted: true)
        ]);

        Assert.Empty(game.Board.GetOccupiedPositions(ShaPlayerId.PlayerOne));
        Assert.True(game.InitialCaptureEntitlements.Single(
            entitlement => entitlement.PlayerId == ShaPlayerId.PlayerOne).WasUsed);
        Assert.True(game.InitialCaptureEntitlements.Single(
            entitlement => entitlement.PlayerId == ShaPlayerId.PlayerOne).FormedDuringPlacement);
    }

    [Fact]
    public void FallbackCanBeRecordedWithoutAFormation()
    {
        var game = CreateGame(
        [
            new ShaInitialCaptureEntitlement(
                ShaPlayerId.PlayerOne,
                wasGranted: true,
                grantedByFallback: true),
            new ShaInitialCaptureEntitlement(ShaPlayerId.PlayerTwo)
        ]);

        Assert.Null(game.FirstFormationPlayer);
        Assert.True(game.InitialCaptureEntitlements[0].GrantedByFallback);
        Assert.True(game.InitialCaptureEntitlements[0].WasGranted);
    }

    [Fact]
    public void RejectsInconsistentPerPlayerEntitlementFacts()
    {
        Assert.Throws<ArgumentException>(
            () => new ShaInitialCaptureEntitlement(
                ShaPlayerId.PlayerOne,
                formedFirstDuringPlacement: true));
        Assert.Throws<ArgumentException>(
            () => new ShaInitialCaptureEntitlement(
                ShaPlayerId.PlayerOne,
                formedDuringPlacement: true,
                wasGranted: true,
                grantedByFallback: true));
        Assert.Throws<ArgumentException>(
            () => new ShaInitialCaptureEntitlement(
                ShaPlayerId.PlayerOne,
                wasUsed: true));
        Assert.Throws<ArgumentException>(
            () => new ShaInitialCaptureEntitlement(
                ShaPlayerId.PlayerOne,
                grantedByFallback: true));
        Assert.Throws<ArgumentException>(
            () => new ShaInitialCaptureEntitlement(
                ShaPlayerId.PlayerOne,
                wasGranted: true));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new ShaInitialCaptureEntitlement((ShaPlayerId)7));
    }

    [Fact]
    public void RejectsMissingDuplicateOrConflictingGameEntitlementRecords()
    {
        Assert.Throws<ArgumentException>(() => CreateGame(
            [new ShaInitialCaptureEntitlement(ShaPlayerId.PlayerOne)]));
        Assert.Throws<ArgumentException>(() => CreateGame(
        [
            new ShaInitialCaptureEntitlement(ShaPlayerId.PlayerOne),
            null!
        ]));
        Assert.Throws<ArgumentException>(() => CreateGame(
        [
            new ShaInitialCaptureEntitlement(ShaPlayerId.PlayerOne),
            new ShaInitialCaptureEntitlement(ShaPlayerId.PlayerOne)
        ]));
        Assert.Throws<ArgumentException>(() => CreateGame(
        [
            new ShaInitialCaptureEntitlement(
                ShaPlayerId.PlayerOne,
                formedDuringPlacement: true),
            new ShaInitialCaptureEntitlement(ShaPlayerId.PlayerTwo)
        ]));
        Assert.Throws<ArgumentException>(() => CreateGame(
        [
            new ShaInitialCaptureEntitlement(
                ShaPlayerId.PlayerOne,
                wasGranted: true,
                grantedByFallback: true),
            new ShaInitialCaptureEntitlement(
                ShaPlayerId.PlayerTwo,
                wasGranted: true,
                grantedByFallback: true)
        ]));
    }

    [Fact]
    public void CopiesEntitlementInputAndExposesItReadOnly()
    {
        var entitlements = new List<ShaInitialCaptureEntitlement>
        {
            new(ShaPlayerId.PlayerOne),
            new(ShaPlayerId.PlayerTwo)
        };
        var game = CreateGame(entitlements);
        entitlements.Clear();

        Assert.Equal(2, game.InitialCaptureEntitlements.Count);

        var exposed = Assert.IsAssignableFrom<IList<ShaInitialCaptureEntitlement>>(
            game.InitialCaptureEntitlements);
        Assert.Throws<NotSupportedException>(
            () => exposed[0] = new ShaInitialCaptureEntitlement(ShaPlayerId.PlayerTwo));
    }

    private static ShaGameState CreateGame(
        IEnumerable<ShaInitialCaptureEntitlement> entitlements)
    {
        return new ShaGameState(
            ShaBoardState.Empty,
            new ShaPlayer(ShaPlayerId.PlayerOne),
            new ShaPlayer(ShaPlayerId.PlayerTwo),
            ShaPlayerId.PlayerOne,
            ShaPlayerId.PlayerOne,
            ShaGamePhase.InitialCapture,
            entitlements);
    }
}
