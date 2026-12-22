using System.Globalization;
using System.Resources;
using INetz.Games.Sha.Enums;
using INetz.Games.Sha.Results;

namespace INetz.Games.Mobile.Games.Sha.Views;

public static class ShaGameLabels
{
    private static readonly ResourceManager Resources = new(
        "INetz.Games.Mobile.Resources.Strings.ShaBoardPreviewResources",
        typeof(ShaGameLabels).Assembly);

    public static string GameNavigation => Get(nameof(GameNavigation));

    public static string GameTitle => Get(nameof(GameTitle));

    public static string Get(string name)
    {
        return Resources.GetString(name, CultureInfo.CurrentUICulture)
            ?? throw new InvalidOperationException($"Missing localized Sha game resource '{name}'.");
    }

    public static string Format(string name, params object?[] arguments)
    {
        return string.Format(CultureInfo.CurrentUICulture, Get(name), arguments);
    }

    public static string PlayerName(ShaPlayerId playerId)
    {
        return playerId switch
        {
            ShaPlayerId.PlayerOne => Get("PlayerOne"),
            ShaPlayerId.PlayerTwo => Get("PlayerTwo"),
            _ => throw new ArgumentOutOfRangeException(nameof(playerId), playerId, "Unsupported Sha player.")
        };
    }

    public static string ActionError(ShaActionError error)
    {
        return Get(ActionErrorResourceKey(error));
    }

    public static string ActionErrorResourceKey(ShaActionError error)
    {
        return error switch
        {
            ShaActionError.IncorrectGamePhase => "ActionErrorIncorrectGamePhase",
            ShaActionError.WrongPlayer => "ActionErrorWrongPlayer",
            ShaActionError.InvalidOrNonPlayablePosition => "ActionErrorInvalidPosition",
            ShaActionError.OccupiedPosition => "ActionErrorOccupiedPosition",
            ShaActionError.NoPiecesRemainingToPlace => "ActionErrorNoPiecesRemaining",
            ShaActionError.GameCompleted => "ActionErrorGameCompleted",
            ShaActionError.CapturePending => "ActionErrorCapturePending",
            ShaActionError.EmptySourcePosition => "ActionErrorEmptySource",
            ShaActionError.SourcePieceNotOwnedByActingPlayer => "ActionErrorSourceNotOwned",
            ShaActionError.SamePosition => "ActionErrorSamePosition",
            ShaActionError.PositionsNotDirectlyConnected => "ActionErrorNotDirectlyConnected",
            ShaActionError.NoCaptureEntitlement => "ActionErrorNoCaptureEntitlement",
            ShaActionError.EmptyCapturePosition => "ActionErrorEmptyCapturePosition",
            ShaActionError.CaptureTargetNotOpponent => "ActionErrorCaptureTargetNotOpponent",
            ShaActionError.NoAvailableCaptureTarget => "ActionErrorNoAvailableCaptureTarget",
            _ => throw new ArgumentOutOfRangeException(nameof(error), error, "Unsupported Sha action error.")
        };
    }

    public static string Diagnostic(ShaGameDiagnostic diagnostic, ShaPlayerId currentPlayer)
    {
        return diagnostic switch
        {
            ShaGameDiagnostic.BlockedMovementRuleUnresolved =>
                Format("DiagnosticBlockedMovement", PlayerName(currentPlayer)),
            ShaGameDiagnostic.PendingCaptureTargetsUnavailable =>
                Get("DiagnosticPendingCaptureTargets"),
            _ => throw new ArgumentOutOfRangeException(
                nameof(diagnostic),
                diagnostic,
                "Unsupported Sha diagnostic.")
        };
    }
}
