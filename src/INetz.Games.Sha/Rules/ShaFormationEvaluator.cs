using INetz.Games.Sha.Board;
using INetz.Games.Sha.Enums;

namespace INetz.Games.Sha.Rules;

/// <summary>
/// Evaluates completed formations in an immutable board snapshot.
/// </summary>
public static class ShaFormationEvaluator
{
    public static IReadOnlyList<ShaFormation> GetCompletedFormations(
        ShaBoardState board,
        ShaPosition position,
        ShaPlayerId playerId)
    {
        ArgumentNullException.ThrowIfNull(board);

        if (!playerId.IsSupported())
        {
            throw new ArgumentOutOfRangeException(nameof(playerId), playerId, "Unsupported Sha player.");
        }

        if (!ShaBoardDefinition.IsPlayable(position)
            || board.GetOccupant(position) != playerId)
        {
            return Array.Empty<ShaFormation>();
        }

        return Array.AsReadOnly(
            GetCompletedFormations(board, playerId)
                .Where(formation => formation.Contains(position))
                .ToArray());
    }

    public static IReadOnlyList<ShaFormation> GetCompletedFormations(
        ShaBoardState board,
        ShaPlayerId playerId)
    {
        ArgumentNullException.ThrowIfNull(board);

        if (!playerId.IsSupported())
        {
            throw new ArgumentOutOfRangeException(nameof(playerId), playerId, "Unsupported Sha player.");
        }

        var formations = ShaFormation.All
            .Where(formation => formation.Positions.All(
                position => board.GetOccupant(position) == playerId))
            .ToArray();

        return Array.AsReadOnly(formations);
    }
}
