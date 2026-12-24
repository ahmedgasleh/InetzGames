using INetz.Games.Sha.Actions;
using INetz.Games.Sha.Board;
using INetz.Games.Sha.ComputerOpponent;
using INetz.Games.Sha.Engine;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;
using static INetz.Games.Sha.Enums.ShaPlayerId;
using static INetz.Games.Sha.Tests.JareAnalysis;

namespace INetz.Games.Sha.Tests;

public sealed class CornerAwareOpponentTests
{
    private static readonly ShaCornerWeights None = new(0, 0, 12, 0, 0, 0, 0, 0, 0, 0, 0, 0, false);
    private static readonly ShaHeuristicWeights Neutral = new(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);

    private static T Choose<T>(ShaGameState state, CornerAwareShaComputerOpponent? policy = null)
        where T : ShaGameAction
    {
        policy ??= new();
        var before = ShaStateInvariantAssertions.Snapshot(state);
        Assert.False(policy.TrySelectAction(state, state.CurrentPlayer.Opponent(), out var wrong));
        Assert.Null(wrong);
        Assert.True(policy.TrySelectAction(state, state.CurrentPlayer, out var selected));
        Assert.Equal(state.CurrentPlayer, selected.ActingPlayer);
        Apply(state, selected);
        Assert.Equal(before, ShaStateInvariantAssertions.Snapshot(state));
        return Assert.IsType<T>(selected);
    }

    private static ShaPosition P(string name) => ShaPosition.Parse(name);

    private static ShaGameState Place(params string[] cells)
    {
        var state = ShaGameState.CreateNew(PlayerOne);
        foreach (var cell in cells)
        {
            state = Apply(state, new ShaPlacementAction(state.CurrentPlayer, P(cell)));
        }
        return state;
    }

    [Fact]
    public void PrefersAnEarlyCornerAndRecognizesAllTwelve()
    {
        Assert.Contains(Choose<ShaPlacementAction>(Place()).Position, Corners);
        var policy = new CornerAwareShaComputerOpponent(None with { EarlyCorner = 1 }, Neutral);
        foreach (var corner in Corners)
        {
            var state = Place(Corners.Where(p => p != corner).Select(p => p.ToString()).ToArray());
            Assert.Equal(corner, Choose<ShaPlacementAction>(state, policy).Position);
        }
    }

    [Fact]
    public void BalanceSelectsAnOppositeMiddleCornerDeterministically()
    {
        var state = Place("A1", "D1", "C3", "D3");
        var policy = new CornerAwareShaComputerOpponent(None with { RingSpread = 5, SideImbalance = 1 }, Neutral);
        Assert.Equal(P("F6"), Choose<ShaPlacementAction>(state, policy).Position);
        Assert.Equal(P("F6"), Choose<ShaPlacementAction>(state, policy).Position);
    }

    [Fact]
    public void FirstEntitlementOutweighsAnotherCorner()
    {
        var state = Place("A1", "B2", "G1", "F6");
        var placement = Choose<ShaPlacementAction>(state);
        Assert.Equal(P("D1"), placement.Position);
        var next = Apply(state, placement);
        Assert.Equal(PlayerOne, next.FirstFormationPlayer);
        Assert.Single(next.InitialCaptureEntitlements, e => e.WasGranted);
        Assert.Empty(GameEngine.GetLegalCapturePositions(next));
    }

    [Fact]
    public void BlocksOpponentsFirstFormationAtANonCorner()
    {
        var state = Place("B2", "A1", "E5", "G1");
        Assert.Equal(P("D1"), Choose<ShaPlacementAction>(state).Position);
    }

    [Fact]
    public void InitialLookaheadMaximizesWorstReplyMobilityWithoutConsumingEitherGrant()
    {
        var state = Place("D7 A7 A4 B2 F2 C5 B6 G7 E5 F4 D1 E4 F6 B4 C4 C3 D6 G1 E3 D2 D5 D3 A1 G4".Split(' '));
        var player = state.CurrentPlayer;
        var policy = new CornerAwareShaComputerOpponent(None with { InitialCaptureLookahead = true },
            Neutral with { Mobility = 1 });
        var chosen = Choose<ShaCaptureAction>(state, policy);
        var targets = GameEngine.GetLegalCapturePositions(state);
        int Worst(ShaPosition target)
        {
            var reply = Apply(state, new ShaCaptureAction(player, target));
            Assert.Equal(ShaGamePhase.InitialCapture, reply.Phase);
            Assert.Equal(player.Opponent(), reply.CurrentPlayer);
            return CaptureEnds(reply).Min(s => s.JareOodan == ShaJareOodanStatus.AwaitingDecision
                ? int.MinValue : Moves(s, player).Count - Moves(s, player.Opponent()).Count);
        }
        Assert.Equal(targets.Max(Worst), Worst(chosen.Position));
        Assert.True(targets.Min(Worst) < Worst(chosen.Position));
        Assert.All(state.InitialCaptureEntitlements, e => Assert.True(e.WasGranted && !e.WasUsed));
        var response = Apply(state, chosen);
        Assert.True(response.InitialCaptureEntitlements.Single(e => e.PlayerId == player).WasUsed);
        Choose<ShaCaptureAction>(response);
    }

    // Synthetic tactics have no reserves. All absent pieces count as captured.
    private static ShaGameState Board(string own, string other, bool pending = false)
    {
        var pieces = new[] { (own, PlayerOne), (other, PlayerTwo) }
            .SelectMany(side => side.Item1.Split(' ').Select(cell => KeyValuePair.Create(P(cell), side.Item2)));
        var board = new ShaBoardState(pieces);
        ShaPlayer Player(ShaPlayerId seat) => new(seat, 0, ShaPlayer.InitialPieceAllocation - board.GetPieceCount(seat));
        return new ShaGameState(board, Player(PlayerOne), Player(PlayerTwo), PlayerOne, PlayerOne,
            pending ? ShaGamePhase.PendingCapture : ShaGamePhase.NormalMovement,
            pendingCapturePlayer: pending ? PlayerOne : null);
    }

    [Theory]
    [InlineData("C5 D5 E5 B6 F6", "A1 G1 B2 F2 G7", "D5", "D6")]
    [InlineData("A1 D1 G1 E4 F4", "A7 B2 F2 B6 G7", "G1", "G4")]
    public void PrefersRecurringLines(string own, string other, string from, string to)
    {
        var state = Board(own, other);
        var move = Choose<ShaMovementAction>(state);
        Assert.Equal((P(from), P(to)), (move.From, move.To));
        var pending = Apply(state, move);
        Assert.Equal(ShaGamePhase.PendingCapture, pending.Phase);
        Choose<ShaCaptureAction>(pending);
    }

    [Fact]
    public void PrefersCreatingASecondMovableSourceToRemovingAnUnrelatedCorner()
    {
        var state = Board("B2 D2 F2 G7", "A1 B4 F4 D1 D3", true);
        var tied = Choose<ShaCaptureAction>(state, new(None, Neutral));
        Assert.Equal(P("A1"), tied.Position);
        var protectedChoice = Choose<ShaCaptureAction>(state, new(None with { SingleSource = 15 }, Neutral));
        int SourceCount(ShaCaptureAction choice) =>
            Moves(Apply(state, choice), PlayerOne).Select(m => m.From).Distinct().Count();
        Assert.Equal(1, SourceCount(tied));
        Assert.Equal(2, SourceCount(protectedChoice));
    }

    [Fact]
    public void RemovesAThreatToTheRecurringLine()
    {
        var state = Board("C5 D5 E5 B6 F6", "A1 C3 E3 D2", true);
        var capture = Choose<ShaCaptureAction>(state);
        Assert.NotEqual(P("A1"), capture.Position);
        var reply = Apply(state, capture);
        Assert.DoesNotContain(GameEngine.GetLegalMovementActions(reply),
            m => Apply(reply, m).Phase == ShaGamePhase.PendingCapture);
    }

    [Fact]
    public void WinsImmediatelyAndDoesNotActAfterCompletion()
    {
        var state = Board("D1 G4 A4 D2 F2 B4 C5 E5 D6", "A1 G1 B2 G7");
        var pending = Apply(state, Choose<ShaMovementAction>(state));
        var end = Apply(pending, Choose<ShaCaptureAction>(pending));
        Assert.Equal(PlayerOne, end.Outcome.Winner);
        Assert.False(new CornerAwareShaComputerOpponent().TrySelectAction(end, end.CurrentPlayer, out var action));
        Assert.Null(action);
    }

    [Fact]
    public void RequestsHelpAndCompletesAnOpeningCapture()
    {
        var state = ShaGameState.CreateNew(PlayerOne);
        var basic = new BasicShaComputerOpponent(1);
        var strategic = new StrategicShaComputerOpponent();
        for (var i = 0; i < 27; i++)
        {
            state = Apply(state, Select(state, state.CurrentPlayer == PlayerOne ? strategic : basic, ""));
        }
        var opening = Apply(state, Choose<ShaRequestOpeningAction>(state));
        var pending = Apply(opening, Choose<ShaMovementAction>(opening));
        Assert.Equal(ShaJareOodanStatus.OpeningCapture, pending.JareOodan);
        var restored = Apply(pending, Choose<ShaCaptureAction>(pending));
        Assert.Equal(state.CurrentPlayer, restored.CurrentPlayer);
        Assert.NotEmpty(GameEngine.GetLegalMovementActions(restored));
    }
}
