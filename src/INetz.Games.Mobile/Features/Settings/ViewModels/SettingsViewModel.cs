using System.ComponentModel;
using System.Runtime.CompilerServices;
using INetz.Games.Mobile.Services.Localization;

namespace INetz.Games.Mobile.Features.Settings.ViewModels;

public sealed record LanguageChoice(string Code, string DisplayName);

public sealed class SettingsViewModel : INotifyPropertyChanged
{
    private readonly ILocalizationService _localizationService;
    private LanguageChoice _selectedLanguage;

    public SettingsViewModel(ILocalizationService localizationService)
    {
        _localizationService = localizationService;
        Languages = Array.AsReadOnly(
        [
            new LanguageChoice("en", _localizationService.GetString("LanguageEnglish")),
            new LanguageChoice("so", _localizationService.GetString("LanguageSomali"))
        ]);
        _selectedLanguage = Languages.Single(
            language => language.Code == _localizationService.CurrentLanguageCode);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public IReadOnlyList<LanguageChoice> Languages { get; }

    public string Title => _localizationService.GetString("SettingsNavigation");

    public string LanguageLabel => _localizationService.GetString("LanguageSelectorLabel");

    public string LanguagePrompt => _localizationService.GetString("LanguageSelectorPrompt");

    public string LanguageDescription =>
        _localizationService.GetString("LanguageSelectorDescription");

    public LanguageChoice SelectedLanguage
    {
        get => _selectedLanguage;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (_selectedLanguage.Code == value.Code)
            {
                return;
            }

            _selectedLanguage = value;
            OnPropertyChanged();
            _localizationService.SetLanguage(value.Code);
        }
    }

    public void StartListening()
    {
        _localizationService.LanguageChanged -= OnLanguageChanged;
        _localizationService.LanguageChanged += OnLanguageChanged;
        RefreshLocalizedText();
    }

    public void StopListening()
    {
        _localizationService.LanguageChanged -= OnLanguageChanged;
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        _selectedLanguage = Languages.Single(
            language => language.Code == _localizationService.CurrentLanguageCode);
        OnPropertyChanged(nameof(SelectedLanguage));
        RefreshLocalizedText();
    }

    private void RefreshLocalizedText()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(LanguageLabel));
        OnPropertyChanged(nameof(LanguagePrompt));
        OnPropertyChanged(nameof(LanguageDescription));
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
