namespace INetz.Games.Mobile.Services.Localization;

public interface ILocalizationService
{
    event EventHandler? LanguageChanged;

    string CurrentLanguageCode { get; }

    string GetString(string key);

    void SetLanguage(string languageCode);
}
