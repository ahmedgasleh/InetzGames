using INetz.Games.Sha.Board;

namespace INetz.Games.Sha.Tests;

public class ShaMovementTopologyTests
{
    [Fact]
    public void NoLegalMovementCanCompleteTwoFormationsAtOnce()
    {
        var directedMoveCount = 0;

        foreach (var (first, second) in ShaBoardConnectivity.Connections)
        {
            VerifyDirection(first, second);
            VerifyDirection(second, first);
        }

        Assert.Equal(64, directedMoveCount);

        void VerifyDirection(ShaPosition source, ShaPosition destination)
        {
            directedMoveCount++;
            Assert.True(ShaBoardConnectivity.AreConnected(source, destination));
            var destinationFormations = ShaFormation.GetContaining(destination);

            Assert.Equal(2, destinationFormations.Count);
            Assert.Contains(destinationFormations, formation => formation.Contains(source));
        }
    }
}
