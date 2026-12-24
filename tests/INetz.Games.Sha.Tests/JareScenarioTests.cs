using INetz.Games.Sha.Actions;
using INetz.Games.Sha.Board;
using INetz.Games.Sha.ComputerOpponent;
using INetz.Games.Sha.Engine;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;
using static INetz.Games.Sha.Enums.ShaPlayerId;
using INetz.Games.Sha.Results;
using INetz.Games.Sha.Rules;
using static INetz.Games.Sha.Tests.JareAnalysis;

namespace INetz.Games.Sha.Tests;

public sealed class JareScenarioTests
{
    private static ShaPosition P(string cell) => ShaPosition.Parse(cell);

    private static ShaGameState Apply(ShaGameState before, ShaGameAction action)
    {
        var original = ShaStateInvariantAssertions.Snapshot(before);
        var after = JareAnalysis.Apply(before, action);
        Assert.Equal(original, ShaStateInvariantAssertions.Snapshot(before));
        Assert.Null(ShaStateInvariantAssertions.FindViolation(after, GameEngine));
        Assert.Equal(before.CurrentPlayer, action.ActingPlayer);
        foreach (var cell in ShaBoardDefinition.PlayablePositions)
        {
            var expected = action switch
            {
                ShaPlacementAction p when cell == p.Position => p.ActingPlayer,
                ShaMovementAction m when cell == m.From => null,
                ShaMovementAction m when cell == m.To => m.ActingPlayer,
                ShaCaptureAction c when cell == c.Position => null,
                _ => before.Board.GetOccupant(cell)
            };
            Assert.Equal(expected, after.Board.GetOccupant(cell));
        }
        foreach (var player in before.Players)
        {
            var removed = action is ShaCaptureAction && player.PlayerId != action.ActingPlayer;
            Assert.Equal(player.CapturedPieceCount + (removed ? 1 : 0),
                after.GetPlayer(player.PlayerId).CapturedPieceCount);
        }
        return after;
    }

    private static ShaGameState Place(string sequence)
    {
        var state = ShaGameState.CreateNew(PlayerTwo); // red
        foreach (var cell in sequence.Split(' '))
        {
            state = Apply(state, new ShaPlacementAction(state.CurrentPlayer, P(cell)));
        }
        Assert.Equal(ShaGamePhase.InitialCapture, state.Phase);
        Assert.Equal(PlayerTwo, state.FirstFormationPlayer);
        Assert.All(state.InitialCaptureEntitlements, e => Assert.True(e.WasGranted));
        return state;
    }

    private static ShaGameState Move(ShaGameState state, string from, string to) =>
        Apply(state, new ShaMovementAction(state.CurrentPlayer, P(from), P(to)));

    [Fact]
    public void OwnerContinuationRequiresRedRequestBeforeWhiteMoves()
    {
        var placed = Place("A7 G1 G7 A1 C5 E5 C3 F6 B2 F2 B6 E3 D5 G4 A4 D6 C4 D3 D7 E4 F4 D1 B4 D2");
        var red = Apply(placed, new ShaCaptureAction(PlayerTwo, P("E4")));
        var blocked = Apply(red, new ShaCaptureAction(PlayerOne, P("F4")));
        var snapshot = ShaStateInvariantAssertions.Snapshot(blocked);
        Assert.Equal(11, blocked.PlayerOne.PiecesOnBoard);
        Assert.Equal(11, blocked.PlayerTwo.PiecesOnBoard);
        Assert.Equal(PlayerTwo, blocked.CurrentPlayer);
        Assert.Empty(GameEngine.GetLegalMovementActions(blocked));
        Assert.Equal(ShaJareOodanStatus.AwaitingDecision, blocked.JareOodan);
        Assert.Null(ShaGameOutcomeEvaluator.GetDiagnostic(blocked));
        var rejected = GameEngine.MovePiece(blocked, new ShaMovementAction(PlayerOne, P("E5"), P("E4")));
        Assert.Equal(ShaActionError.WrongPlayer, rejected.Error);
        Assert.Same(blocked, rejected.State);

        var granted = Apply(blocked, new ShaRequestOpeningAction(PlayerTwo));
        Assert.Equal(ShaJareOodanStatus.OpeningMovement, granted.JareOodan);
        Assert.Equal(PlayerOne, granted.CurrentPlayer);
        Assert.Equal(PlayerTwo, granted.BlockedPlayer);
        Assert.Equal(5, GameEngine.GetLegalMovementActions(granted).Count);
        var opening = Move(granted, "E5", "E4");
        Assert.Equal(ShaJareOodanStatus.None, opening.JareOodan);
        Assert.Equal(PlayerTwo, opening.CurrentPlayer);
        var reply = Move(opening, "D5", "E5");
        Assert.Equal(PlayerOne, reply.CurrentPlayer);
        var line = Move(reply, "G4", "F4");
        Assert.Equal(ShaGamePhase.PendingCapture, line.Phase);
        Assert.Contains(ShaFormationEvaluator.GetCompletedFormations(line.Board, PlayerOne),
            f => f.Contains(P("F2")) && f.Contains(P("F4")) && f.Contains(P("F6")));
        var end = Apply(line, new ShaCaptureAction(PlayerOne, P("C3")));
        Assert.Equal(10, end.PlayerTwo.PiecesOnBoard);
        Assert.Equal(PlayerTwo, end.CurrentPlayer);
        Assert.False(end.Outcome.IsCompleted);
        Assert.NotEmpty(GameEngine.GetLegalMovementActions(end));
        Assert.Equal(1, Recurring(end.Board, PlayerOne));
        var allow = Move(end, "C5", "D5");
        var outward = Move(allow, "G1", "G4");
        Assert.Equal(ShaGamePhase.PendingCapture, outward.Phase);
        Assert.Contains(ShaFormationEvaluator.GetCompletedFormations(outward.Board, PlayerOne),
            f => f.Contains(P("E4")) && f.Contains(P("F4")) && f.Contains(P("G4")));
        var taken = Apply(outward, new ShaCaptureAction(PlayerOne, P("B6")));
        var back = Move(Move(taken, "D5", "C5"), "G4", "G1");
        Assert.Equal(ShaGamePhase.PendingCapture, back.Phase);
        Assert.Contains(ShaFormationEvaluator.GetCompletedFormations(back.Board, PlayerOne),
            f => f.Contains(P("A1")) && f.Contains(P("D1")) && f.Contains(P("G1")));
        var deny = Move(end, "G7", "G4");
        Assert.DoesNotContain(GameEngine.GetLegalMovementActions(deny), m => m.To == P("G4"));
        Assert.Equal(snapshot, ShaStateInvariantAssertions.Snapshot(blocked));
    }

    [Fact]
    public void TwoHelperMovesAreNecessaryOnSyntheticFourEmptyCornerBoard()
    {
        var empty = "A1 G1 A7 G7".Split(' ').Select(P).ToHashSet();
        var white = "D1 A4 G4 D7 D2 B4 F4 D6".Split(' ').Select(P).ToHashSet();
        var board = new ShaBoardState(ShaBoardDefinition.PlayablePositions.Where(p => !empty.Contains(p))
            .Select(p => KeyValuePair.Create(p, white.Contains(p) ? PlayerOne : PlayerTwo)));
        var blocked = new ShaGameState(board, new ShaPlayer(PlayerOne, 0, 4),
            new ShaPlayer(PlayerTwo, 0, 0), PlayerTwo, PlayerTwo, ShaGamePhase.NormalMovement);
        Assert.Equal(ShaJareOodanStatus.AwaitingDecision, blocked.JareOodan);
        Assert.Null(ShaGameOutcomeEvaluator.GetDiagnostic(blocked));
        var options = Probe(blocked).ToArray();
        Assert.NotEmpty(options);
        Assert.DoesNotContain(options, p => p.Restores);
        var again = Move(Apply(blocked, new ShaRequestOpeningAction(PlayerTwo)), "D1", "A1");
        Assert.Equal(ShaJareOodanStatus.AwaitingDecision, again.JareOodan);
        Assert.Null(ShaGameOutcomeEvaluator.GetDiagnostic(again));
        var open = Move(Apply(again, new ShaRequestOpeningAction(PlayerTwo)), "D2", "D1");
        Assert.Contains(GameEngine.GetLegalMovementActions(open), m => m.From == P("B2") && m.To == P("D2"));
    }

    [Fact]
    public void ConnectedPlayableGraphHasNoIsolatedOccupiedRegion()
    {
        var reached = new HashSet<ShaPosition> { P("A1") };
        var queue = new Queue<ShaPosition>(reached);
        while (queue.TryDequeue(out var cell))
        {
            foreach (var neighbor in ShaBoardConnectivity.GetNeighbors(cell))
            {
                if (reached.Add(neighbor))
                {
                    queue.Enqueue(neighbor);
                }
            }
        }
        Assert.True(reached.SetEquals(ShaBoardDefinition.PlayablePositions));
    }
}
