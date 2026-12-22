using INetz.Games.Sha.Actions;
using INetz.Games.Sha.Board;
using INetz.Games.Sha.Engine;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;
using INetz.Games.Sha.Results;

namespace INetz.Games.Sha.Tests;

internal enum ShaSimulationStopReason
{
    InsufficientPieces,
    ThreePieceBlockade,
    UnresolvedBlockedMovement,
    UnresolvedCaptureTargets,
    ActionLimitReached,
    UnexpectedExecutionFailure,
    StateInvariantViolation
}

internal sealed record ShaGameplaySimulationResult(
    int Seed,
    ShaPlayerId StartingPlayer,
    ShaSimulationStopReason StopReason,
    int ActionCount,
    ShaGameOutcomeReason? OutcomeReason,
    ShaGameDiagnostic? Diagnostic,
    string? Failure,
    int RepeatedPositionVisits,
    int MaximumMovementActionsWithoutCapture,
    string FinalSnapshot,
    IReadOnlyList<string> Actions);

internal static class ShaGameplaySimulation
{
    public static ShaGameplaySimulationResult Run(
        int seed,
        ShaPlayerId startingPlayer,
        int actionLimit)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(actionLimit);

        var engine = new ShaGameEngine();
        var random = new Random(seed);
        var state = ShaGameState.CreateNew(startingPlayer);
        var actions = new List<string>();
        var positionVisits = new Dictionary<string, int>(StringComparer.Ordinal);
        var repeatedPositionVisits = 0;
        var movementActionsWithoutCapture = 0;
        var maximumMovementActionsWithoutCapture = 0;

        ShaGameplaySimulationResult Finish(
            ShaSimulationStopReason reason,
            ShaGameOutcomeReason? outcomeReason = null,
            ShaGameDiagnostic? diagnostic = null,
            string? failure = null)
        {
            return new ShaGameplaySimulationResult(
                seed,
                startingPlayer,
                reason,
                actions.Count,
                outcomeReason,
                diagnostic,
                failure,
                repeatedPositionVisits,
                maximumMovementActionsWithoutCapture,
                ShaStateInvariantAssertions.Snapshot(state),
                actions.ToArray());
        }

        string? CheckForStopCondition()
        {
            var violation = ShaStateInvariantAssertions.FindViolation(state, engine);
            if (violation is not null)
            {
                return violation;
            }

            if (state.Outcome.IsCompleted)
            {
                return state.Outcome.Reason == ShaGameOutcomeReason.FewerThanThreePieces
                    ? nameof(ShaSimulationStopReason.InsufficientPieces)
                    : nameof(ShaSimulationStopReason.ThreePieceBlockade);
            }

            var diagnostic = ShaGameOutcomeEvaluator.GetDiagnostic(state);
            if (diagnostic == ShaGameDiagnostic.BlockedMovementRuleUnresolved)
            {
                return nameof(ShaSimulationStopReason.UnresolvedBlockedMovement);
            }

            if (diagnostic == ShaGameDiagnostic.PendingCaptureTargetsUnavailable)
            {
                return nameof(ShaSimulationStopReason.UnresolvedCaptureTargets);
            }

            return null;
        }

        for (var index = 0; index < actionLimit; index++)
        {
            var stop = CheckForStopCondition();
            if (stop is not null)
            {
                return FinishStop(stop);
            }

            if (state.Phase == ShaGamePhase.NormalMovement)
            {
                var key = GetPositionKey(state);
                var visits = positionVisits.TryGetValue(key, out var previousVisits)
                    ? previousVisits + 1
                    : 1;
                positionVisits[key] = visits;
                if (visits > 1)
                {
                    repeatedPositionVisits++;
                }
            }

            var before = state;
            var beforeSnapshot = ShaStateInvariantAssertions.Snapshot(before);
            ShaActionResult actionResult;
            ShaTransitionKind transitionKind;
            ShaPlayerId actingPlayer;
            ShaPosition position;
            ShaPosition? destination = null;
            string description;

            switch (state.Phase)
            {
                case ShaGamePhase.Placement:
                {
                    var positions = engine.GetLegalPlacementPositions(state);
                    if (positions.Count == 0)
                    {
                        return Finish(
                            ShaSimulationStopReason.UnexpectedExecutionFailure,
                            failure: "Placement phase exposed no legal positions.");
                    }

                    actingPlayer = state.CurrentPlayer;
                    position = positions[random.Next(positions.Count)];
                    var action = new ShaPlacementAction(actingPlayer, position);
                    actionResult = engine.PlacePiece(state, action);
                    transitionKind = ShaTransitionKind.Placement;
                    description = $"{actingPlayer} place {position}";
                    break;
                }

                case ShaGamePhase.InitialCapture:
                case ShaGamePhase.PendingCapture:
                {
                    var positions = engine.GetLegalCapturePositions(state);
                    if (positions.Count == 0)
                    {
                        return Finish(
                            ShaSimulationStopReason.UnexpectedExecutionFailure,
                            failure: $"No legal capture target in {state.Phase} without a diagnostic.");
                    }

                    actingPlayer = state.CurrentPlayer;
                    position = positions[random.Next(positions.Count)];
                    var action = new ShaCaptureAction(actingPlayer, position);
                    actionResult = engine.CapturePiece(state, action);
                    transitionKind = ShaTransitionKind.Capture;
                    description = $"{actingPlayer} capture {position}";
                    break;
                }

                case ShaGamePhase.NormalMovement:
                {
                    var movementActions = engine.GetLegalMovementActions(state);
                    if (movementActions.Count == 0)
                    {
                        return Finish(
                            ShaSimulationStopReason.UnexpectedExecutionFailure,
                            failure: "Normal movement exposed no legal action and no diagnostic.");
                    }

                    var action = movementActions[random.Next(movementActions.Count)];
                    actingPlayer = action.ActingPlayer;
                    position = action.From;
                    destination = action.To;
                    actionResult = engine.MovePiece(state, action);
                    transitionKind = ShaTransitionKind.Movement;
                    description = $"{actingPlayer} move {action.From}-{action.To}";
                    break;
                }

                default:
                    return Finish(
                        ShaSimulationStopReason.UnexpectedExecutionFailure,
                        failure: $"Unexpected phase {state.Phase} in an ongoing simulation.");
            }

            actions.Add(description);

            if (!actionResult.IsSuccess)
            {
                return Finish(
                    ShaSimulationStopReason.UnexpectedExecutionFailure,
                    failure: $"Advertised action '{description}' was rejected: {actionResult.Error}.");
            }

            if (!string.Equals(
                    beforeSnapshot,
                    ShaStateInvariantAssertions.Snapshot(before),
                    StringComparison.Ordinal))
            {
                return Finish(
                    ShaSimulationStopReason.StateInvariantViolation,
                    failure: $"Action '{description}' mutated its original snapshot.");
            }

            var transitionViolation = ShaStateInvariantAssertions.FindTransitionViolation(
                before,
                actionResult.State,
                transitionKind,
                actingPlayer,
                position,
                destination);
            if (transitionViolation is not null)
            {
                state = actionResult.State;
                return Finish(
                    ShaSimulationStopReason.StateInvariantViolation,
                    failure: $"{description}: {transitionViolation}");
            }

            state = actionResult.State;
            var stateViolation = ShaStateInvariantAssertions.FindViolation(state, engine);
            if (stateViolation is not null)
            {
                return Finish(
                    ShaSimulationStopReason.StateInvariantViolation,
                    failure: $"{description}: {stateViolation}");
            }

            if (transitionKind == ShaTransitionKind.Movement)
            {
                movementActionsWithoutCapture++;
                maximumMovementActionsWithoutCapture = Math.Max(
                    maximumMovementActionsWithoutCapture,
                    movementActionsWithoutCapture);
            }
            else if (transitionKind == ShaTransitionKind.Capture)
            {
                movementActionsWithoutCapture = 0;
            }
        }

        var finalStop = CheckForStopCondition();
        return finalStop is not null
            ? FinishStop(finalStop)
            : Finish(ShaSimulationStopReason.ActionLimitReached);

        ShaGameplaySimulationResult FinishStop(string stop)
        {
            return stop switch
            {
                nameof(ShaSimulationStopReason.InsufficientPieces) =>
                    Finish(ShaSimulationStopReason.InsufficientPieces, state.Outcome.Reason),
                nameof(ShaSimulationStopReason.ThreePieceBlockade) =>
                    Finish(ShaSimulationStopReason.ThreePieceBlockade, state.Outcome.Reason),
                nameof(ShaSimulationStopReason.UnresolvedBlockedMovement) =>
                    Finish(
                        ShaSimulationStopReason.UnresolvedBlockedMovement,
                        diagnostic: ShaGameDiagnostic.BlockedMovementRuleUnresolved),
                nameof(ShaSimulationStopReason.UnresolvedCaptureTargets) =>
                    Finish(
                        ShaSimulationStopReason.UnresolvedCaptureTargets,
                        diagnostic: ShaGameDiagnostic.PendingCaptureTargetsUnavailable),
                _ => Finish(ShaSimulationStopReason.StateInvariantViolation, failure: stop)
            };
        }
    }

    private static string GetPositionKey(ShaGameState state)
    {
        var pieces = ShaBoardDefinition.PlayablePositions
            .Select(position =>
                $"{position}={state.Board.GetOccupant(position)?.ToString() ?? "-"}");
        return $"{state.CurrentPlayer}|{string.Join(",", pieces)}";
    }
}
