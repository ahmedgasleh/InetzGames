using System.Globalization;
using System.Resources;
using Microsoft.Maui.Storage;

namespace INetz.Games.Mobile.Services.Localization;

public sealed class LocalizationService : ILocalizationService
{
    private const string LanguagePreferenceKey = "application-language";

    private static readonly ResourceManager Resources = new(
        "INetz.Games.Mobile.Resources.Localization.AppResources",
        typeof(LocalizationService).Assembly);

    private readonly IPreferences _preferences;

    public LocalizationService(IPreferences preferences)
    {
        ArgumentNullException.ThrowIfNull(preferences);
        _preferences = preferences;
    }

    public event EventHandler? LanguageChanged;

    public string CurrentLanguageCode { get; private set; } = string.Empty;

    public void Initialize()
    {
        var savedPreference = _preferences.Get(LanguagePreferenceKey, string.Empty);
        var languageCode = TryResolveLanguageCode(savedPreference);

        if (languageCode is null && !string.IsNullOrWhiteSpace(savedPreference))
        {
            _preferences.Remove(LanguagePreferenceKey);
        }

        languageCode ??= TryResolveLanguageCode(CultureInfo.CurrentUICulture.Name) ?? "en";
        ApplyCulture(languageCode);
    }

    public string GetString(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        return Resources.GetString(key, CultureInfo.CurrentUICulture)
            ?? throw new InvalidOperationException($"Missing application resource '{key}'.");
    }

    public void SetLanguage(string languageCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(languageCode);
        var resolvedLanguageCode = TryResolveLanguageCode(languageCode);
        if (resolvedLanguageCode is null)
        {
            throw new ArgumentOutOfRangeException(
                nameof(languageCode),
                languageCode,
                "Only English (en) and Somali (so) are supported.");
        }

        _preferences.Set(LanguagePreferenceKey, resolvedLanguageCode);
        if (CurrentLanguageCode == resolvedLanguageCode)
        {
            return;
        }

        ApplyCulture(resolvedLanguageCode);
        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }

    private static string? TryResolveLanguageCode(string cultureName)
    {
        if (string.IsNullOrWhiteSpace(cultureName))
        {
            return null;
        }

        try
        {
            return CultureInfo.GetCultureInfo(cultureName).TwoLetterISOLanguageName
                .ToLowerInvariant() switch
                {
                    "en" => "en",
                    "so" => "so",
                    _ => null
                };
        }
        catch (CultureNotFoundException)
        {
            return null;
        }
    }

    private void ApplyCulture(string languageCode)
    {
        var culture = CultureInfo.GetCultureInfo(languageCode);
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
        CurrentLanguageCode = languageCode;
    }
}
