using INetz.Games.Sha.Board;

namespace INetz.Games.Sha.Tests;

public class ShaPositionTests
{
    [Theory]
    [InlineData(0, 0, "A1")]
    [InlineData(3, 3, "D4")]
    [InlineData(6, 6, "G7")]
    public void ConstructorAndFormattingUseZeroBasedIndexes(
        int rowIndex,
        int columnIndex,
        string coordinate)
    {
        var position = new ShaPosition(rowIndex, columnIndex);

        Assert.True(position.IsValid);
        Assert.Equal(rowIndex, position.RowIndex);
        Assert.Equal(columnIndex, position.ColumnIndex);
        Assert.Equal(coordinate, position.ToString());
    }

    [Theory]
    [InlineData("A1")]
    [InlineData("D4")]
    [InlineData("G7")]
    [InlineData("g7")]
    public void ParseAndFormatRoundTrip(string coordinate)
    {
        var position = ShaPosition.Parse(coordinate);

        Assert.Equal(coordinate.ToUpperInvariant(), position.ToString());
        Assert.True(ShaPosition.TryParse(position.ToString(), out var parsed));
        Assert.Equal(position, parsed);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("A")]
    [InlineData("A0")]
    [InlineData("H1")]
    [InlineData("A8")]
    [InlineData("A10")]
    [InlineData(" A1")]
    public void TryParseRejectsInvalidCoordinates(string? coordinate)
    {
        Assert.False(ShaPosition.TryParse(coordinate, out var position));
        Assert.False(position.IsValid);
    }

    [Fact]
    public void ParseThrowsForNullOrInvalidCoordinate()
    {
        Assert.Throws<ArgumentNullException>(() => ShaPosition.Parse(null!));
        Assert.Throws<FormatException>(() => ShaPosition.Parse("H1"));
    }

    [Theory]
    [InlineData(-1, 0, "rowIndex")]
    [InlineData(7, 0, "rowIndex")]
    [InlineData(0, -1, "columnIndex")]
    [InlineData(0, 7, "columnIndex")]
    public void ConstructorRejectsOutOfRangeIndexes(
        int rowIndex,
        int columnIndex,
        string parameterName)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => new ShaPosition(rowIndex, columnIndex));

        Assert.Equal(parameterName, exception.ParamName);
    }

    [Fact]
    public void EqualityAndHashingAreValueBased()
    {
        var first = ShaPosition.Parse("C5");
        var same = new ShaPosition(4, 2);

        Assert.Equal(first, same);
        Assert.Equal(first.GetHashCode(), same.GetHashCode());
        Assert.NotEqual(first, ShaPosition.Parse("D5"));
        Assert.Single(new HashSet<ShaPosition> { first, same });
    }

    [Fact]
    public void DefaultValueIsInvalidAndSafeToInspect()
    {
        var position = default(ShaPosition);

        Assert.False(position.IsValid);
        Assert.Equal("<invalid>", position.ToString());
        Assert.Throws<InvalidOperationException>(() => position.RowIndex);
        Assert.Throws<InvalidOperationException>(() => position.ColumnIndex);
    }
}
