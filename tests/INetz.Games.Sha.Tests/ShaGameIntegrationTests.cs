using INetz.Games.Sha.Actions;
using INetz.Games.Sha.Board;
using INetz.Games.Sha.Engine;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;
using INetz.Games.Sha.Results;
using Xunit.Abstractions;

namespace INetz.Games.Sha.Tests;

public sealed class ShaGameIntegrationTests
{
    private static readonly string[] AllPlayableCoordinates =
    [
        "A1", "D1", "G1",
        "B2", "D2", "F2",
        "C3", "D3", "E3",
        "A4", "B4", "C4", "E4", "F4", "G4",
        "C5", "D5", "E5",
        "B6", "D6", "F6",
        "A7", "D7", "G7"
    ];

    private static readonly string[] NoFormationPlayerOnePositions =
    [
        "G1", "F2", "D3", "C4", "F4", "G4",
        "C5", "E5", "B6", "D6", "A7", "D7"
    ];

    private static readonly string[] NoFormationPlayerTwoPositions =
    [
        "A1", "D1", "B2", "D2", "C3", "E3",
        "A4", "B4", "E4", "D5", "F6", "G7"
    ];

    private static readonly string[] SingleFormationPositions =
    [
        "A1", "D1", "G1", "F2", "E3", "C4",
        "G4", "E5", "B6", "A7", "D7", "G7"
    ];

    private static readonly string[] NoSingleFormationPositions =
    [
        "B2", "D2", "C3", "D3", "A4", "B4",
        "E4", "F4", "C5", "D5", "D6", "F6"
    ];

    private readonly ShaGameEngine _engine = new();
    private readonly ITestOutputHelper _output;

    public ShaGameIntegrationTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void PlaysAllInitialCaptureScenariosFromAnEmptyGameThroughMovement()
    {
        var observedPendingCapture = false;
        foreach (var scenario in CreateInitialCaptureScenarios())
        {
            var state = ShaGameState.CreateNew(scenario.StartingPlayer);
            AssertStateIsValid(state, scenario.Name);
            var snapshots = new List<(ShaGameState State, string Snapshot)>
            {
                (state, ShaStateInvariantAssertions.Snapshot(state))
            };

            for (var index = 0; index < scenario.PlacementSequence.Count; index++)
            {
                var coordinate = ShaPosition.Parse(scenario.PlacementSequence[index]);
                Assert.Equal(
                    index % 2 == 0
                        ? scenario.StartingPlayer
                        : scenario.StartingPlayer.Opponent(),
                    state.CurrentPlayer);
                AssertAdvertisedPlacementsAreAccepted(state, scenario.Name);
                Assert.Contains(coordinate, _engine.GetLegalPlacementPositions(state));

                var actor = state.CurrentPlayer;
                var before = state;
                var beforeSnapshot = ShaStateInvariantAssertions.Snapshot(before);
                var result = _engine.PlacePiece(
                    before,
                    new ShaPlacementAction(actor, coordinate));
                state = ApplyAndVerify(
                    before,
                    beforeSnapshot,
                    result,
                    ShaTransitionKind.Placement,
                    actor,
                    coordinate,
                    null,
                    snapshots,
                    $"{scenario.Name}, placement {index + 1}");
            }

            Assert.Equal(ShaGamePhase.InitialCapture, state.Phase);
            Assert.Equal(scenario.ExpectedCaptureOrder[0], state.CurrentPlayer);
            Assert.Equal(scenario.ExpectedFirstFormationPlayer, state.FirstFormationPlayer);
            Assert.Equal(24, state.PlacementProgress);
            Assert.Empty(state.Board.GetEmptyPositions());
            foreach (var (playerId, formed) in scenario.FormationStatus)
            {
                var entitlement = GetEntitlement(state, playerId);
                Assert.True(
                    formed == entitlement.FormedDuringPlacement,
                    $"{scenario.Name}: expected formed={formed} for {playerId}, "
                    + $"actual={entitlement.FormedDuringPlacement}.");
                var shouldBeGranted = formed
                    || (scenario.ExpectedFirstFormationPlayer is null
                        && scenario.ExpectedCaptureOrder[0] == playerId);
                Assert.True(
                    shouldBeGranted == entitlement.WasGranted,
                    $"{scenario.Name}: expected granted={shouldBeGranted} for {playerId}, "
                    + $"actual={entitlement.WasGranted}.");
                Assert.False(entitlement.WasUsed);
                Assert.True(
                    scenario.ExpectedFirstFormationPlayer == playerId
                        == entitlement.FormedFirstDuringPlacement,
                    $"{scenario.Name}: unexpected first-formation ownership for {playerId}.");
            }

            var capturePath = FindInitialCapturePath(
                state,
                scenario.ExpectedCaptureOrder,
                scenario.ExpectedMovementPlayer,
                0);
            Assert.NotNull(capturePath);

            for (var index = 0; index < capturePath!.Count; index++)
            {
                Assert.Equal(scenario.ExpectedCaptureOrder[index], state.CurrentPlayer);
                AssertAdvertisedCapturesAreAccepted(state, scenario.Name);

                var target = capturePath[index];
                var actor = state.CurrentPlayer;
                var before = state;
                var beforeSnapshot = ShaStateInvariantAssertions.Snapshot(before);
                var result = _engine.CapturePiece(
                    before,
                    new ShaCaptureAction(actor, target));
                state = ApplyAndVerify(
                    before,
                    beforeSnapshot,
                    result,
                    ShaTransitionKind.Capture,
                    actor,
                    target,
                    null,
                    snapshots,
                    $"{scenario.Name}, initial capture {index + 1}");
                Assert.True(GetEntitlement(state, actor).WasUsed);
            }

            Assert.Equal(ShaGamePhase.NormalMovement, state.Phase);
            Assert.Equal(scenario.ExpectedMovementPlayer, state.CurrentPlayer);
            Assert.NotEmpty(_engine.GetLegalMovementActions(state));
            AssertAdvertisedMovementIsAccepted(state, scenario.Name);
            AssertMovementDestinationsMatchActions(state, scenario.Name);

            var legalMoves = _engine.GetLegalMovementActions(state);
            var selectedMove = legalMoves
                .Select(action => (Action: action, Result: _engine.MovePiece(state, action)))
                .FirstOrDefault(candidate =>
                    candidate.Result.IsSuccess
                    && candidate.Result.State.Phase == ShaGamePhase.PendingCapture);
            if (selectedMove.Action is null)
            {
                selectedMove = (
                    legalMoves[0],
                    _engine.MovePiece(state, legalMoves[0]));
            }

            var moveBefore = state;
            var moveBeforeSnapshot = ShaStateInvariantAssertions.Snapshot(moveBefore);
            state = ApplyAndVerify(
                moveBefore,
                moveBeforeSnapshot,
                selectedMove.Result,
                ShaTransitionKind.Movement,
                selectedMove.Action.ActingPlayer,
                selectedMove.Action.From,
                selectedMove.Action.To,
                snapshots,
                $"{scenario.Name}, normal movement");

            if (state.Phase == ShaGamePhase.PendingCapture)
            {
                observedPendingCapture = true;
                Assert.Equal(scenario.ExpectedMovementPlayer, state.CurrentPlayer);
                Assert.Equal(state.CurrentPlayer, state.PendingCapturePlayer);
                AssertAdvertisedCapturesAreAccepted(state, scenario.Name);
                var target = _engine.GetLegalCapturePositions(state)[0];
                var captureBefore = state;
                var captureBeforeSnapshot = ShaStateInvariantAssertions.Snapshot(captureBefore);
                var result = _engine.CapturePiece(
                    captureBefore,
                    new ShaCaptureAction(captureBefore.CurrentPlayer, target));
                var actor = captureBefore.CurrentPlayer;
                state = ApplyAndVerify(
                    captureBefore,
                    captureBeforeSnapshot,
                    result,
                    ShaTransitionKind.Capture,
                    actor,
                    target,
                    null,
                    snapshots,
                    $"{scenario.Name}, movement capture");
                Assert.Equal(actor.Opponent(), state.CurrentPlayer);
            }
            else
            {
                Assert.Equal(scenario.ExpectedMovementPlayer.Opponent(), state.CurrentPlayer);
            }

            AssertHistoryIsUnchanged(snapshots, scenario.Name);
        }

        Assert.True(observedPendingCapture, "No workflow exercised a movement-earned capture.");
    }

    [Fact]
    public void InitialCaptureEntitlementSurvivesDestructionOfItsFormationInAFullWorkflow()
    {
        var sequence = CompleteBoardAfter(
            "A1", "A7", "D1", "D7", "G1", "G7");
        var state = PlayPlacements(
            ShaPlayerId.PlayerOne,
            sequence,
            "formation-destruction");

        Assert.Equal(ShaPlayerId.PlayerOne, state.FirstFormationPlayer);
        Assert.True(GetEntitlement(state, ShaPlayerId.PlayerTwo).WasGranted);
        Assert.Contains(
            new ShaFormation(
                ShaPosition.Parse("A7"),
                ShaPosition.Parse("D7"),
                ShaPosition.Parse("G7")),
            INetz.Games.Sha.Rules.ShaFormationEvaluator.GetCompletedFormations(
                state.Board,
                ShaPlayerId.PlayerTwo));

        var playerOneCapture = _engine.CapturePiece(
            state,
            new ShaCaptureAction(ShaPlayerId.PlayerOne, ShaPosition.Parse("D7")));
        Assert.True(playerOneCapture.IsSuccess);
        Assert.DoesNotContain(
            new ShaFormation(
                ShaPosition.Parse("A7"),
                ShaPosition.Parse("D7"),
                ShaPosition.Parse("G7")),
            INetz.Games.Sha.Rules.ShaFormationEvaluator.GetCompletedFormations(
                playerOneCapture.State.Board,
                ShaPlayerId.PlayerTwo));
        Assert.True(GetEntitlement(playerOneCapture.State, ShaPlayerId.PlayerTwo).WasGranted);
        Assert.False(GetEntitlement(playerOneCapture.State, ShaPlayerId.PlayerTwo).WasUsed);
        Assert.Equal(ShaPlayerId.PlayerTwo, playerOneCapture.State.CurrentPlayer);

        var playerTwoTargets = _engine.GetLegalCapturePositions(playerOneCapture.State);
        Assert.NotEmpty(playerTwoTargets);
        Assert.All(playerTwoTargets, target => Assert.True(_engine.CapturePiece(
            playerOneCapture.State,
            new ShaCaptureAction(ShaPlayerId.PlayerTwo, target)).IsSuccess));

        var playerTwoCapture = _engine.CapturePiece(
            playerOneCapture.State,
            new ShaCaptureAction(ShaPlayerId.PlayerTwo, playerTwoTargets[0]));
        Assert.True(playerTwoCapture.IsSuccess);
        Assert.Equal(ShaGamePhase.NormalMovement, playerTwoCapture.State.Phase);
        Assert.Equal(ShaPlayerId.PlayerOne, playerTwoCapture.State.CurrentPlayer);
        Assert.True(GetEntitlement(playerTwoCapture.State, ShaPlayerId.PlayerTwo).WasUsed);
        AssertStateIsValid(playerTwoCapture.State, "formation-destruction final capture");
        AssertStateIsValid(state, "formation-destruction original snapshot");
    }

    [Fact]
    public void NormalCaptureCanEndAValidMidgameThroughThreePieceBlockade()
    {
        var board = new ShaBoardState(
        [
            Entry("A1", ShaPlayerId.PlayerOne),
            Entry("G1", ShaPlayerId.PlayerOne),
            Entry("D2", ShaPlayerId.PlayerOne),
            Entry("C4", ShaPlayerId.PlayerOne),
            Entry("E4", ShaPlayerId.PlayerOne),
            Entry("D5", ShaPlayerId.PlayerOne),
            Entry("D3", ShaPlayerId.PlayerOne),
            Entry("C3", ShaPlayerId.PlayerTwo),
            Entry("E3", ShaPlayerId.PlayerTwo),
            Entry("C5", ShaPlayerId.PlayerTwo),
            Entry("G7", ShaPlayerId.PlayerTwo)
        ]);
        var state = new ShaGameState(
            board,
            new ShaPlayer(ShaPlayerId.PlayerOne, piecesNotYetPlaced: 0, capturedPieceCount: 5),
            new ShaPlayer(ShaPlayerId.PlayerTwo, piecesNotYetPlaced: 0, capturedPieceCount: 8),
            ShaPlayerId.PlayerOne,
            ShaPlayerId.PlayerOne,
            ShaGamePhase.NormalMovement);
        AssertStateIsValid(state, "valid pre-blockade midgame");
        Assert.NotEmpty(_engine.GetLegalMovementActions(state));

        var movement = new ShaMovementAction(
            ShaPlayerId.PlayerOne,
            ShaPosition.Parse("D2"),
            ShaPosition.Parse("D1"));
        var pendingCapture = _engine.MovePiece(state, movement);
        Assert.True(pendingCapture.IsSuccess);
        Assert.Equal(ShaGamePhase.PendingCapture, pendingCapture.State.Phase);
        AssertStateIsValid(pendingCapture.State, "pending blockade capture");

        var target = ShaPosition.Parse("G7");
        Assert.Contains(target, _engine.GetLegalCapturePositions(pendingCapture.State));
        var completed = _engine.CapturePiece(
            pendingCapture.State,
            new ShaCaptureAction(ShaPlayerId.PlayerOne, target));

        Assert.True(completed.IsSuccess);
        Assert.Equal(ShaGamePhase.Completed, completed.State.Phase);
        Assert.Equal(ShaGameOutcomeReason.ThreePiecesAndNoLegalMove, completed.State.Outcome.Reason);
        Assert.Equal(ShaPlayerId.PlayerOne, completed.State.Outcome.Winner);
        Assert.Equal(ShaPlayerId.PlayerTwo, completed.State.Outcome.Loser);
        Assert.Equal(3, completed.State.PlayerTwo.PiecesOnBoard);
        Assert.Empty(_engine.GetLegalPlacementPositions(completed.State));
        Assert.Empty(_engine.GetLegalMovementActions(completed.State));
        Assert.Empty(_engine.GetLegalCapturePositions(completed.State));
        AssertStateIsValid(completed.State, "completed three-piece blockade");
        AssertStateIsValid(state, "pre-blockade immutable snapshot");
    }

    [Fact]
    public void SeededSimulationsStartEmptyVerifyEveryTransitionAndReportTermination()
    {
        var seeds = new[] { 17, 31, 43, 59, 71, 97, 131, 197 };
        const int actionLimit = 2000;
        var results = seeds.Select((seed, index) => ShaGameplaySimulation.Run(
            seed,
            index % 2 == 0 ? ShaPlayerId.PlayerOne : ShaPlayerId.PlayerTwo,
            actionLimit)).ToArray();

        foreach (var result in results)
        {
            _output.WriteLine(
                $"seed={result.Seed}; start={result.StartingPlayer}; "
                + $"stop={result.StopReason}; actions={result.ActionCount}; "
                + $"outcome={result.OutcomeReason}; diagnostic={result.Diagnostic}; "
                + $"repeats={result.RepeatedPositionVisits}; "
                + $"max-moves-without-capture={result.MaximumMovementActionsWithoutCapture}");
            Assert.DoesNotContain(
                result.StopReason,
                new[]
                {
                    ShaSimulationStopReason.UnexpectedExecutionFailure,
                    ShaSimulationStopReason.StateInvariantViolation
                });
            Assert.NotNull(result.FinalSnapshot);
            Assert.Equal(result.ActionCount, result.Actions.Count);

            if (result.StopReason is ShaSimulationStopReason.UnresolvedBlockedMovement
                or ShaSimulationStopReason.UnresolvedCaptureTargets)
            {
                _output.WriteLine($"Reproduction sequence for seed {result.Seed}:");
                _output.WriteLine(string.Join(Environment.NewLine, result.Actions));
                _output.WriteLine($"Final state: {result.FinalSnapshot}");
            }
        }

        var replay = ShaGameplaySimulation.Run(
            seeds[0],
            ShaPlayerId.PlayerOne,
            actionLimit);
        Assert.Equal(results[0].StopReason, replay.StopReason);
        Assert.Equal(results[0].Actions, replay.Actions);
        Assert.Equal(results[0].FinalSnapshot, replay.FinalSnapshot);
        Assert.Contains(
            results,
            result => result.StopReason == ShaSimulationStopReason.InsufficientPieces);
        Assert.Contains(
            results,
            result => result.StopReason == ShaSimulationStopReason.ThreePieceBlockade);
        Assert.Equal(
            6,
            results.Count(result => result.StopReason == ShaSimulationStopReason.InsufficientPieces));
        Assert.Equal(
            1,
            results.Count(result => result.StopReason == ShaSimulationStopReason.ThreePieceBlockade));
        var unresolvedBlockade = Assert.Single(results, result => result.Seed == 31);
        Assert.Equal(
            ShaSimulationStopReason.UnresolvedBlockedMovement,
            unresolvedBlockade.StopReason);
        Assert.Equal(ShaGameDiagnostic.BlockedMovementRuleUnresolved, unresolvedBlockade.Diagnostic);
        Assert.Equal(26, unresolvedBlockade.ActionCount);
        Assert.Equal(
            1,
            results.Count(result =>
                result.StopReason == ShaSimulationStopReason.UnresolvedBlockedMovement));
        Assert.All(
            results,
            result => Assert.NotEqual(
                ShaSimulationStopReason.ActionLimitReached,
                result.StopReason));
        Assert.Equal(43, results.Sum(result => result.RepeatedPositionVisits));
        Assert.Equal(
            487,
            results.Max(result => result.MaximumMovementActionsWithoutCapture));
        Assert.Equal(
            new[]
            {
                "PlayerTwo place D7",
                "PlayerOne place A7",
                "PlayerTwo place A4",
                "PlayerOne place B2",
                "PlayerTwo place F2",
                "PlayerOne place C5",
                "PlayerTwo place B6",
                "PlayerOne place G7",
                "PlayerTwo place E5",
                "PlayerOne place F4",
                "PlayerTwo place D1",
                "PlayerOne place E4",
                "PlayerTwo place F6",
                "PlayerOne place B4",
                "PlayerTwo place C4",
                "PlayerOne place C3",
                "PlayerTwo place D6",
                "PlayerOne place G1",
                "PlayerTwo place E3",
                "PlayerOne place D2",
                "PlayerTwo place D5",
                "PlayerOne place D3",
                "PlayerTwo place A1",
                "PlayerOne place G4",
                "PlayerTwo capture G4",
                "PlayerOne capture C4"
            },
            unresolvedBlockade.Actions);
        Assert.DoesNotContain(
            results,
            result => result.StopReason == ShaSimulationStopReason.UnresolvedCaptureTargets);
    }

    [Fact]
    public void SimulationActionLimitIsTestOnlyAndProducesAnExplicitResult()
    {
        var result = ShaGameplaySimulation.Run(
            seed: 777,
            ShaPlayerId.PlayerOne,
            actionLimit: 0);

        Assert.Equal(ShaSimulationStopReason.ActionLimitReached, result.StopReason);
        Assert.Empty(result.Actions);
        Assert.Null(result.OutcomeReason);
        Assert.Null(result.Diagnostic);
    }

    private ShaGameState PlayPlacements(
        ShaPlayerId startingPlayer,
        IReadOnlyList<string> sequence,
        string context)
    {
        var state = ShaGameState.CreateNew(startingPlayer);
        var snapshots = new List<(ShaGameState State, string Snapshot)>
        {
            (state, ShaStateInvariantAssertions.Snapshot(state))
        };
        for (var index = 0; index < sequence.Count; index++)
        {
            var position = ShaPosition.Parse(sequence[index]);
            var actor = state.CurrentPlayer;
            var before = state;
            var beforeSnapshot = ShaStateInvariantAssertions.Snapshot(before);
            state = ApplyAndVerify(
                before,
                beforeSnapshot,
                _engine.PlacePiece(before, new ShaPlacementAction(actor, position)),
                ShaTransitionKind.Placement,
                actor,
                position,
                null,
                snapshots,
                $"{context}, placement {index + 1}");
        }

        AssertHistoryIsUnchanged(snapshots, context);
        return state;
    }

    private List<ShaPosition>? FindInitialCapturePath(
        ShaGameState state,
        IReadOnlyList<ShaPlayerId> expectedActors,
        ShaPlayerId expectedMovementPlayer,
        int captureIndex)
    {
        if (state.Phase == ShaGamePhase.NormalMovement)
        {
            return captureIndex == expectedActors.Count
                && state.CurrentPlayer == expectedMovementPlayer
                && _engine.GetLegalMovementActions(state).Count > 0
                ? []
                : null;
        }

        if (state.Phase != ShaGamePhase.InitialCapture
            || captureIndex >= expectedActors.Count
            || state.CurrentPlayer != expectedActors[captureIndex])
        {
            return null;
        }

        var legalTargets = _engine.GetLegalCapturePositions(state);
        AssertAdvertisedCapturesAreAccepted(state, "initial-capture search");
        foreach (var target in legalTargets)
        {
            var result = _engine.CapturePiece(
                state,
                new ShaCaptureAction(state.CurrentPlayer, target));
            Assert.True(result.IsSuccess, $"Advertised initial capture was rejected: {result.Error}.");
            AssertStateIsValid(result.State, "initial-capture search result");

            var remaining = FindInitialCapturePath(
                result.State,
                expectedActors,
                expectedMovementPlayer,
                captureIndex + 1);
            if (remaining is not null)
            {
                remaining.Insert(0, target);
                return remaining;
            }
        }

        return null;
    }

    private void AssertAdvertisedPlacementsAreAccepted(ShaGameState state, string context)
    {
        var snapshot = ShaStateInvariantAssertions.Snapshot(state);
        foreach (var position in _engine.GetLegalPlacementPositions(state))
        {
            var result = _engine.PlacePiece(
                state,
                new ShaPlacementAction(state.CurrentPlayer, position));
            Assert.True(result.IsSuccess, $"{context}: advertised placement {position} rejected.");
            Assert.Null(ShaStateInvariantAssertions.FindTransitionViolation(
                state,
                result.State,
                ShaTransitionKind.Placement,
                state.CurrentPlayer,
                position));
            AssertStateIsValid(result.State, $"{context}, alternative placement {position}");
            Assert.Equal(snapshot, ShaStateInvariantAssertions.Snapshot(state));
        }
    }

    private void AssertAdvertisedCapturesAreAccepted(ShaGameState state, string context)
    {
        var snapshot = ShaStateInvariantAssertions.Snapshot(state);
        foreach (var position in _engine.GetLegalCapturePositions(state))
        {
            var result = _engine.CapturePiece(
                state,
                new ShaCaptureAction(state.CurrentPlayer, position));
            Assert.True(result.IsSuccess, $"{context}: advertised capture {position} rejected.");
            Assert.Null(ShaStateInvariantAssertions.FindTransitionViolation(
                state,
                result.State,
                ShaTransitionKind.Capture,
                state.CurrentPlayer,
                position));
            AssertStateIsValid(result.State, $"{context}, alternative capture {position}");
            Assert.Equal(snapshot, ShaStateInvariantAssertions.Snapshot(state));
        }
    }

    private void AssertAdvertisedMovementIsAccepted(ShaGameState state, string context)
    {
        var snapshot = ShaStateInvariantAssertions.Snapshot(state);
        foreach (var action in _engine.GetLegalMovementActions(state))
        {
            var result = _engine.MovePiece(state, action);
            Assert.True(result.IsSuccess, $"{context}: advertised movement {action.From}-{action.To} rejected.");
            Assert.Null(ShaStateInvariantAssertions.FindTransitionViolation(
                state,
                result.State,
                ShaTransitionKind.Movement,
                action.ActingPlayer,
                action.From,
                action.To));
            AssertStateIsValid(result.State, $"{context}, alternative movement {action.From}-{action.To}");
            Assert.Equal(snapshot, ShaStateInvariantAssertions.Snapshot(state));
        }
    }

    private void AssertMovementDestinationsMatchActions(ShaGameState state, string context)
    {
        var actions = _engine.GetLegalMovementActions(state);
        foreach (var source in state.Board.GetOccupiedPositions(state.CurrentPlayer))
        {
            var destinations = _engine.GetLegalMovementDestinations(state, source);
            var actionDestinations = actions
                .Where(action => action.From == source)
                .Select(action => action.To);
            Assert.Equal(
                actionDestinations.OrderBy(position => position.ToString()),
                destinations.OrderBy(position => position.ToString()));

            foreach (var destination in destinations)
            {
                Assert.True(_engine.MovePiece(
                    state,
                    new ShaMovementAction(state.CurrentPlayer, source, destination)).IsSuccess,
                    $"{context}: advertised destination {source}-{destination} was rejected.");
            }
        }
    }

    private ShaGameState ApplyAndVerify(
        ShaGameState before,
        string beforeSnapshot,
        ShaActionResult result,
        ShaTransitionKind kind,
        ShaPlayerId actor,
        ShaPosition position,
        ShaPosition? destination,
        List<(ShaGameState State, string Snapshot)> snapshots,
        string context)
    {
        Assert.True(result.IsSuccess, $"{context}: action rejected with {result.Error}.");
        Assert.Equal(beforeSnapshot, ShaStateInvariantAssertions.Snapshot(before));
        Assert.Null(ShaStateInvariantAssertions.FindTransitionViolation(
            before,
            result.State,
            kind,
            actor,
            position,
            destination));
        AssertStateIsValid(result.State, context);
        AssertHistoryIsUnchanged(snapshots, context);
        snapshots.Add((result.State, ShaStateInvariantAssertions.Snapshot(result.State)));
        return result.State;
    }

    private void AssertStateIsValid(ShaGameState state, string context)
    {
        Assert.Null(ShaStateInvariantAssertions.FindViolation(state, _engine));
    }

    private static void AssertHistoryIsUnchanged(
        IReadOnlyList<(ShaGameState State, string Snapshot)> snapshots,
        string context)
    {
        foreach (var (state, snapshot) in snapshots)
        {
            Assert.True(
                string.Equals(snapshot, ShaStateInvariantAssertions.Snapshot(state), StringComparison.Ordinal),
                $"{context}: a prior immutable snapshot changed.");
        }
    }

    private static ShaInitialCaptureEntitlement GetEntitlement(
        ShaGameState state,
        ShaPlayerId playerId)
    {
        return state.InitialCaptureEntitlements.Single(
            entitlement => entitlement.PlayerId == playerId);
    }

    private static IReadOnlyList<InitialCaptureScenario> CreateInitialCaptureScenarios()
    {
        var bothFormationPlayers = new[]
        {
            new KeyValuePair<ShaPlayerId, bool>(ShaPlayerId.PlayerOne, true),
            new KeyValuePair<ShaPlayerId, bool>(ShaPlayerId.PlayerTwo, true)
        };
        var onlyPlayerOne = new[]
        {
            new KeyValuePair<ShaPlayerId, bool>(ShaPlayerId.PlayerOne, true),
            new KeyValuePair<ShaPlayerId, bool>(ShaPlayerId.PlayerTwo, false)
        };
        var onlyPlayerTwo = new[]
        {
            new KeyValuePair<ShaPlayerId, bool>(ShaPlayerId.PlayerOne, false),
            new KeyValuePair<ShaPlayerId, bool>(ShaPlayerId.PlayerTwo, true)
        };
        var neither = new[]
        {
            new KeyValuePair<ShaPlayerId, bool>(ShaPlayerId.PlayerOne, false),
            new KeyValuePair<ShaPlayerId, bool>(ShaPlayerId.PlayerTwo, false)
        };

        return
        [
            new InitialCaptureScenario(
                "both-qualify-player-one-first",
                ShaPlayerId.PlayerOne,
                CompleteBoardAfter("A1", "A7", "D1", "D7", "G1", "G7"),
                bothFormationPlayers,
                ShaPlayerId.PlayerOne,
                [ShaPlayerId.PlayerOne, ShaPlayerId.PlayerTwo],
                ShaPlayerId.PlayerOne),
            new InitialCaptureScenario(
                "both-qualify-player-two-first",
                ShaPlayerId.PlayerOne,
                CompleteBoardAfter("A1", "A7", "D2", "D7", "B2", "G7", "D1", "B6", "G1"),
                bothFormationPlayers,
                ShaPlayerId.PlayerTwo,
                [ShaPlayerId.PlayerTwo, ShaPlayerId.PlayerOne],
                ShaPlayerId.PlayerTwo),
            new InitialCaptureScenario(
                "only-player-one-qualifies",
                ShaPlayerId.PlayerOne,
                Interleave(SingleFormationPositions, NoSingleFormationPositions, ShaPlayerId.PlayerOne),
                onlyPlayerOne,
                ShaPlayerId.PlayerOne,
                [ShaPlayerId.PlayerOne],
                ShaPlayerId.PlayerTwo),
            new InitialCaptureScenario(
                "only-player-two-qualifies",
                ShaPlayerId.PlayerTwo,
                Interleave(NoSingleFormationPositions, SingleFormationPositions, ShaPlayerId.PlayerTwo),
                onlyPlayerTwo,
                ShaPlayerId.PlayerTwo,
                [ShaPlayerId.PlayerTwo],
                ShaPlayerId.PlayerOne),
            new InitialCaptureScenario(
                "neither-qualifies-player-one-starts",
                ShaPlayerId.PlayerOne,
                Interleave(
                    NoFormationPlayerOnePositions,
                    NoFormationPlayerTwoPositions,
                    ShaPlayerId.PlayerOne),
                neither,
                null,
                [ShaPlayerId.PlayerTwo],
                ShaPlayerId.PlayerOne),
            new InitialCaptureScenario(
                "neither-qualifies-player-two-starts",
                ShaPlayerId.PlayerTwo,
                Interleave(
                    NoFormationPlayerOnePositions,
                    NoFormationPlayerTwoPositions,
                    ShaPlayerId.PlayerTwo),
                neither,
                null,
                [ShaPlayerId.PlayerOne],
                ShaPlayerId.PlayerTwo)
        ];
    }

    private static string[] CompleteBoardAfter(params string[] prefix)
    {
        return prefix.Concat(AllPlayableCoordinates.Except(prefix, StringComparer.Ordinal)).ToArray();
    }

    private static string[] Interleave(
        IReadOnlyList<string> playerOnePositions,
        IReadOnlyList<string> playerTwoPositions,
        ShaPlayerId startingPlayer)
    {
        var sequence = new List<string>(24);
        for (var index = 0; index < 12; index++)
        {
            sequence.Add(startingPlayer == ShaPlayerId.PlayerOne
                ? playerOnePositions[index]
                : playerTwoPositions[index]);
            sequence.Add(startingPlayer == ShaPlayerId.PlayerOne
                ? playerTwoPositions[index]
                : playerOnePositions[index]);
        }

        return sequence.ToArray();
    }

    private static KeyValuePair<ShaPosition, ShaPlayerId> Entry(
        string coordinate,
        ShaPlayerId playerId)
    {
        return new KeyValuePair<ShaPosition, ShaPlayerId>(
            ShaPosition.Parse(coordinate),
            playerId);
    }

    private sealed record InitialCaptureScenario(
        string Name,
        ShaPlayerId StartingPlayer,
        IReadOnlyList<string> PlacementSequence,
        IReadOnlyList<KeyValuePair<ShaPlayerId, bool>> FormationStatus,
        ShaPlayerId? ExpectedFirstFormationPlayer,
        IReadOnlyList<ShaPlayerId> ExpectedCaptureOrder,
        ShaPlayerId ExpectedMovementPlayer);
}
