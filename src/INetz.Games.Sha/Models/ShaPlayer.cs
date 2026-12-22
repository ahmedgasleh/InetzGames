using INetz.Games.Sha.Enums;

namespace INetz.Games.Sha.Models;

/// <summary>
/// Immutable piece-allocation data for one Sha participant.
/// </summary>
public sealed class ShaPlayer
{
    public const int InitialPieceAllocation = 12;

    public ShaPlayer(
        ShaPlayerId playerId,
        int piecesNotYetPlaced = InitialPieceAllocation,
        int capturedPieceCount = 0)
    {
        if (!playerId.IsSupported())
        {
            throw new ArgumentOutOfRangeException(nameof(playerId), playerId, "Unsupported Sha player.");
        }

        if ((uint)piecesNotYetPlaced > InitialPieceAllocation)
        {
            throw new ArgumentOutOfRangeException(
                nameof(piecesNotYetPlaced),
                piecesNotYetPlaced,
                "Unplaced pieces must be between 0 and 12.");
        }

        if ((uint)capturedPieceCount > InitialPieceAllocation)
        {
            throw new ArgumentOutOfRangeException(
                nameof(capturedPieceCount),
                capturedPieceCount,
                "Captured pieces must be between 0 and 12.");
        }

        if (piecesNotYetPlaced + capturedPieceCount > InitialPieceAllocation)
        {
            throw new ArgumentException(
                "Unplaced and captured piece counts cannot exceed the initial allocation.");
        }

        PlayerId = playerId;
        PiecesNotYetPlaced = piecesNotYetPlaced;
        CapturedPieceCount = capturedPieceCount;
    }

    public ShaPlayerId PlayerId { get; }

    public int PiecesNotYetPlaced { get; }

    public int CapturedPieceCount { get; }

    /// <summary>
    /// Derives the on-board count from piece conservation instead of storing a
    /// second copy of the occupancy count.
    /// </summary>
    public int PiecesOnBoard =>
        InitialPieceAllocation - PiecesNotYetPlaced - CapturedPieceCount;
}
