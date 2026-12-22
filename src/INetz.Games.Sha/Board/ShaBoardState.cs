using INetz.Games.Sha.Enums;

namespace INetz.Games.Sha.Board;

/// <summary>
/// An immutable snapshot of piece occupancy on the playable Sha positions.
/// </summary>
public sealed class ShaBoardState
{
    private readonly ShaPlayerId?[] _occupants;

    public ShaBoardState(IEnumerable<KeyValuePair<ShaPosition, ShaPlayerId>> occupants)
    {
        ArgumentNullException.ThrowIfNull(occupants);
        _occupants = new ShaPlayerId?[ShaBoardDefinition.GridPositionCount];

        foreach (var (position, playerId) in occupants)
        {
            if (!ShaBoardDefinition.IsPlayable(position))
            {
                throw new ArgumentException(
                    $"Position '{position}' is not playable.",
                    nameof(occupants));
            }

            if (!playerId.IsSupported())
            {
                throw new ArgumentOutOfRangeException(
                    nameof(occupants),
                    playerId,
                    "Occupancy must use a supported Sha player.");
            }

            if (_occupants[position.Index].HasValue)
            {
                throw new ArgumentException(
                    $"Position '{position}' is already occupied.",
                    nameof(occupants));
            }

            _occupants[position.Index] = playerId;
        }
    }

    private ShaBoardState()
    {
        _occupants = new ShaPlayerId?[ShaBoardDefinition.GridPositionCount];
    }

    /// <summary>
    /// Gets a shared empty snapshot. The snapshot and all its data are immutable.
    /// </summary>
    public static ShaBoardState Empty { get; } = new();

    /// <summary>
    /// Creates an empty board snapshot.
    /// </summary>
    public static ShaBoardState CreateEmpty() => new();

    /// <summary>
    /// Gets the occupant of a playable position, or null if it is empty.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// The position is invalid or is not playable.
    /// </exception>
    public ShaPlayerId? GetOccupant(ShaPosition position)
    {
        ValidatePlayablePosition(position);
        return _occupants[position.Index];
    }

    /// <summary>
    /// Gets whether a playable position has no occupant.
    /// </summary>
    public bool IsEmpty(ShaPosition position) => GetOccupant(position) is null;

    /// <summary>
    /// Gets the occupied positions belonging to a player in row-major order.
    /// </summary>
    public IReadOnlyList<ShaPosition> GetOccupiedPositions(ShaPlayerId playerId)
    {
        ValidatePlayerId(playerId);

        var positions = ShaBoardDefinition.PlayablePositions
            .Where(position => _occupants[position.Index] == playerId)
            .ToArray();

        return Array.AsReadOnly(positions);
    }

    /// <summary>
    /// Gets all empty playable positions in row-major order.
    /// </summary>
    public IReadOnlyList<ShaPosition> GetEmptyPositions()
    {
        var positions = ShaBoardDefinition.PlayablePositions
            .Where(position => _occupants[position.Index] is null)
            .ToArray();

        return Array.AsReadOnly(positions);
    }

    /// <summary>
    /// Gets the number of pieces belonging to a player on this board.
    /// </summary>
    public int GetPieceCount(ShaPlayerId playerId) => GetOccupiedPositions(playerId).Count;

    private static void ValidatePlayablePosition(ShaPosition position)
    {
        if (!ShaBoardDefinition.IsPlayable(position))
        {
            throw new ArgumentException("The position must be playable.", nameof(position));
        }
    }

    private static void ValidatePlayerId(ShaPlayerId playerId)
    {
        if (!playerId.IsSupported())
        {
            throw new ArgumentOutOfRangeException(nameof(playerId), playerId, "Unsupported Sha player.");
        }
    }
}
