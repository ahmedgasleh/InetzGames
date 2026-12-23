namespace INetz.Games.Sha.ComputerOpponent;

/// <summary>Relative preferences only. Confirmed outcomes always take precedence.</summary>
public sealed record ShaHeuristicWeights(
    int InitialEntitlement = 150,
    int FirstFormation = 50,
    int EarnedCapture = 120,
    int CompletedLine = 14,
    int OpenPair = 10,
    int PlacementThreat = 35,
    int Mobility = 3,
    int TrappedPiece = 4,
    int ReadyLine = 32,
    int RecurringLine = 65,
    int DisruptionRisk = 55);
