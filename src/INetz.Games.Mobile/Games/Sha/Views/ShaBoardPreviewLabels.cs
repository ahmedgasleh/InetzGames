using System.Globalization;
using System.Resources;

namespace INetz.Games.Mobile.Games.Sha.Views;

public static class ShaBoardPreviewLabels
{
    private static readonly ResourceManager Resources = new(
        "INetz.Games.Mobile.Resources.Strings.ShaBoardPreviewResources",
        typeof(ShaBoardPreviewLabels).Assembly);

    public static string Navigation => GetString(nameof(Navigation));

    public static string Title => GetString(nameof(Title));

    public static string EmptyBoard => GetString(nameof(EmptyBoard));

    public static string SampleBoard => GetString(nameof(SampleBoard));

    public static string FullBoard => GetString(nameof(FullBoard));

    public static string Coordinates => GetString(nameof(Coordinates));

    private static string GetString(string name)
    {
        return Resources.GetString(name, CultureInfo.CurrentUICulture)
            ?? throw new InvalidOperationException($"Missing localized Sha board preview resource '{name}'.");
    }
}
