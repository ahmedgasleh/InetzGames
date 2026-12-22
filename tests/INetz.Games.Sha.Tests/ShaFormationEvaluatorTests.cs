using INetz.Games.Sha.Board;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Rules;

namespace INetz.Games.Sha.Tests;

public class ShaFormationEvaluatorTests
{
    [Theory]
    [InlineData("A1", "D1", "G1")]
    [InlineData("A7", "D7", "G7")]
    [InlineData("A1", "A4", "A7")]
    [InlineData("G1", "G4", "G7")]
    [InlineData("B2", "D2", "F2")]
    [InlineData("B6", "D6", "F6")]
    [InlineData("B2", "B4", "B6")]
    [InlineData("F2", "F4", "F6")]
    [InlineData("C3", "D3", "E3")]
    [InlineData("C5", "D5", "E5")]
    [InlineData("C3", "C4", "C5")]
    [InlineData("E3", "E4", "E5")]
    [InlineData("D1", "D2", "D3")]
    [InlineData("D5", "D6", "D7")]
    [InlineData("A4", "B4", "C4")]
    [InlineData("E4", "F4", "G4")]
    public void DetectsEachApprovedFormation(
        string first,
        string second,
        string third)
    {
        var board = CreateBoard(
            (first, ShaPlayerId.PlayerOne),
            (second, ShaPlayerId.PlayerOne),
            (third, ShaPlayerId.PlayerOne));

        var formations = ShaFormationEvaluator.GetCompletedFormations(
            board,
            ShaPosition.Parse(first),
            ShaPlayerId.PlayerOne);

        Assert.Contains(new ShaFormation(
            ShaPosition.Parse(first),
            ShaPosition.Parse(second),
            ShaPosition.Parse(third)), formations);
    }

    [Fact]
    public void DetectsMultipleFormationsCompletedAtOnePosition()
    {
        var board = CreateBoard(
            ("D1", ShaPlayerId.PlayerOne),
            ("G1", ShaPlayerId.PlayerOne),
            ("A4", ShaPlayerId.PlayerOne),
            ("A7", ShaPlayerId.PlayerOne),
            ("A1", ShaPlayerId.PlayerOne));

        var formations = ShaFormationEvaluator.GetCompletedFormations(
            board,
            ShaPosition.Parse("A1"),
            ShaPlayerId.PlayerOne);

        Assert.Equal(2, formations.Count);
        Assert.Contains(new ShaFormation(
            ShaPosition.Parse("A1"),
            ShaPosition.Parse("D1"),
            ShaPosition.Parse("G1")), formations);
        Assert.Contains(new ShaFormation(
            ShaPosition.Parse("A1"),
            ShaPosition.Parse("A4"),
            ShaPosition.Parse("A7")), formations);
    }

    [Fact]
    public void EnumeratesAllCompletedFormationsForOnlyTheSpecifiedPlayer()
    {
        var board = CreateBoard(
            ("A1", ShaPlayerId.PlayerOne),
            ("D1", ShaPlayerId.PlayerOne),
            ("G1", ShaPlayerId.PlayerOne),
            ("A7", ShaPlayerId.PlayerTwo),
            ("D7", ShaPlayerId.PlayerTwo),
            ("G7", ShaPlayerId.PlayerTwo));

        var playerOneFormations = ShaFormationEvaluator.GetCompletedFormations(
            board,
            ShaPlayerId.PlayerOne);
        var playerTwoFormations = ShaFormationEvaluator.GetCompletedFormations(
            board,
            ShaPlayerId.PlayerTwo);

        Assert.Single(playerOneFormations);
        Assert.Single(playerTwoFormations);
        Assert.Equal(ShaPlayerId.PlayerOne, board.GetOccupant(ShaPosition.Parse("A1")));
        Assert.Equal(ShaPlayerId.PlayerTwo, board.GetOccupant(ShaPosition.Parse("A7")));
    }

    [Fact]
    public void RejectsMixedPlayerAndIncompleteFormations()
    {
        var mixedBoard = CreateBoard(
            ("A1", ShaPlayerId.PlayerOne),
            ("D1", ShaPlayerId.PlayerOne),
            ("G1", ShaPlayerId.PlayerTwo));
        var incompleteBoard = CreateBoard(
            ("A1", ShaPlayerId.PlayerOne),
            ("D1", ShaPlayerId.PlayerOne));

        Assert.Empty(ShaFormationEvaluator.GetCompletedFormations(
            mixedBoard,
            ShaPosition.Parse("A1"),
            ShaPlayerId.PlayerOne));
        Assert.Empty(ShaFormationEvaluator.GetCompletedFormations(
            incompleteBoard,
            ShaPosition.Parse("A1"),
            ShaPlayerId.PlayerOne));
    }

    [Fact]
    public void IgnoresUnrelatedExistingFormations()
    {
        var board = CreateBoard(
            ("A1", ShaPlayerId.PlayerOne),
            ("D1", ShaPlayerId.PlayerOne),
            ("G1", ShaPlayerId.PlayerOne),
            ("B2", ShaPlayerId.PlayerOne));

        Assert.Empty(ShaFormationEvaluator.GetCompletedFormations(
            board,
            ShaPosition.Parse("B2"),
            ShaPlayerId.PlayerOne));
        Assert.Equal(4, board.GetPieceCount(ShaPlayerId.PlayerOne));
    }

    [Fact]
    public void ReturnsNoFormationsForInvalidOrNonPlayablePositions()
    {
        Assert.Empty(ShaFormationEvaluator.GetCompletedFormations(
            ShaBoardState.Empty,
            ShaPosition.Parse("D4"),
            ShaPlayerId.PlayerOne));
        Assert.Empty(ShaFormationEvaluator.GetCompletedFormations(
            ShaBoardState.Empty,
            default,
            ShaPlayerId.PlayerOne));
    }

    private static ShaBoardState CreateBoard(params (string Position, ShaPlayerId Player)[] pieces)
    {
        return new ShaBoardState(pieces.Select(piece =>
            new KeyValuePair<ShaPosition, ShaPlayerId>(
                ShaPosition.Parse(piece.Position),
                piece.Player)));
    }
}
