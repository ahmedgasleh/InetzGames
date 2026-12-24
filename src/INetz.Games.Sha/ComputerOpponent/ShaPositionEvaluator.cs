using INetz.Games.Sha.Board;
using INetz.Games.Sha.Engine;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Models;
using INetz.Games.Sha.Rules;

namespace INetz.Games.Sha.ComputerOpponent;

internal sealed class ShaPositionEvaluator(ShaGameEngine engine, ShaHeuristicWeights weights)
{
    internal const long Unresolved = long.MinValue / 2;

    public long Score(ShaGameState state, ShaPlayerId player)
    {
        if (state.Outcome.IsCompleted)
        {
            return state.Outcome.Winner == player ? long.MaxValue : long.MinValue;
        }

        // Prefer uninterrupted movement to a request or unavailable capture.
        // Neither is a terminal result.
        if (state.JareOodan == ShaJareOodanStatus.AwaitingDecision ||
            ShaGameOutcomeEvaluator.GetDiagnostic(state) is not null)
        {
            return Unresolved;
        }

        return Strength(state, player) - Strength(state, player.Opponent());
    }

    private long Strength(ShaGameState state, ShaPlayerId player)
    {
        var board = state.Board;
        var completed = ShaFormationEvaluator.GetCompletedFormations(board, player);
        long score = (long)completed.Count * weights.CompletedLine;
        var entitlement = state.InitialCaptureEntitlements.Single(e => e.PlayerId == player);
        if (entitlement.WasGranted && !entitlement.WasUsed)
        {
            score += weights.InitialEntitlement;
            if (entitlement.FormedFirstDuringPlacement)
            {
                score += weights.FirstFormation;
            }
        }

        // Estimate space for either side without fabricating a different current player.
        foreach (var piece in board.GetOccupiedPositions(player))
        {
            var exits = 0;
            foreach (var neighbor in ShaBoardConnectivity.GetNeighbors(piece))
            {
                if (board.IsEmpty(neighbor))
                {
                    exits++;
                }
            }
            score += exits == 0 ? -(long)weights.TrappedPiece : (long)exits * weights.Mobility;
        }

        foreach (var line in ShaFormation.All)
        {
            if (!TryFindGap(board, line, player, out var gap))
            {
                continue;
            }

            score += weights.OpenPair;
            if (state.Phase == ShaGamePhase.Placement && state.CurrentPlayer == player && !entitlement.WasGranted)
            {
                score += weights.PlacementThreat;
            }

            // A supporting piece in the pair cannot fill its own gap.
            var ready = false;
            foreach (var source in ShaBoardConnectivity.GetNeighbors(gap))
            {
                if (line.Contains(source) || board.GetOccupant(source) != player)
                {
                    continue;
                }

                ready = true;
                var origin = completed.FirstOrDefault(formation => formation.Contains(source));
                if (origin is not null)
                {
                    score += weights.RecurringLine;
                    if (CanDisrupt(state, player, origin, line, gap))
                    {
                        score -= weights.DisruptionRisk;
                    }
                    break;
                }
            }

            if (ready && state.Phase != ShaGamePhase.Placement)
            {
                score += weights.ReadyLine;
            }
        }

        return score;
    }

    private static bool TryFindGap(ShaBoardState board, ShaFormation line, ShaPlayerId player,
        out ShaPosition gap)
    {
        gap = default;
        foreach (var position in line.Positions)
        {
            var occupant = board.GetOccupant(position);
            if (occupant == player)
            {
                continue;
            }

            if (occupant is not null || gap.IsValid)
            {
                return false;
            }
            gap = position;
        }
        return gap.IsValid;
    }

    private bool CanDisrupt(ShaGameState state, ShaPlayerId owner, ShaFormation origin,
        ShaFormation destination, ShaPosition gap)
    {
        if (state.CurrentPlayer == owner)
        {
            return false;
        }

        bool CanCaptureSupport(ShaGameState snapshot) =>
            engine.GetLegalCapturePositions(snapshot).Any(p => origin.Contains(p) || destination.Contains(p));

        if (state.Phase == ShaGamePhase.Placement)
        {
            return engine.GetLegalPlacementPositions(state).Contains(gap);
        }

        if (state.Phase != ShaGamePhase.NormalMovement)
        {
            return CanCaptureSupport(state);
        }

        foreach (var reply in engine.GetLegalMovementActions(state))
        {
            if (reply.To == gap)
            {
                return true;
            }

            var result = engine.MovePiece(state, reply);
            if (result.IsSuccess && result.State.Phase == ShaGamePhase.PendingCapture &&
                CanCaptureSupport(result.State))
            {
                return true;
            }
        }

        return false;
    }
}
