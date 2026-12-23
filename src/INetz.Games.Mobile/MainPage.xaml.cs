using INetz.Games.Mobile.Features.Settings.Views;
using INetz.Games.Mobile.Games.Sha.Views;
using INetz.Games.Mobile.Services.Localization;

namespace INetz.Games.Mobile;

public partial class MainPage : ContentPage
{
	private readonly ILocalizationService _localizationService;

	public MainPage(ILocalizationService localizationService)
	{
		_localizationService = localizationService;
		InitializeComponent();
		UpdateLocalizedText();
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		_localizationService.LanguageChanged -= OnLanguageChanged;
		_localizationService.LanguageChanged += OnLanguageChanged;
		UpdateLocalizedText();
	}

	protected override void OnDisappearing()
	{
		_localizationService.LanguageChanged -= OnLanguageChanged;
		base.OnDisappearing();
	}

	private void OnLanguageChanged(object? sender, EventArgs e)
	{
		UpdateLocalizedText();
	}

	private void UpdateLocalizedText()
	{
		Title = _localizationService.GetString("HomeTitle");
		WelcomeTitle.Text = _localizationService.GetString("WelcomeTitle");
		WelcomeDescription.Text = _localizationService.GetString("WelcomeDescription");
#if DEBUG
		ShaBoardPreviewBtn.IsVisible = true;
		ShaBoardPreviewBtn.Text = ShaBoardPreviewLabels.Navigation;
#endif
		ShaGameBtn.Text = ShaGameLabels.GameNavigation;
		SettingsBtn.Text = _localizationService.GetString("SettingsNavigation");
	}

	private async void OnShaBoardPreviewClicked(object? sender, EventArgs e)
	{
		await Shell.Current.GoToAsync(nameof(ShaBoardPreviewPage));
	}

	private async void OnShaGameClicked(object? sender, EventArgs e)
	{
		await Shell.Current.GoToAsync(nameof(ShaGamePage));
	}

	private async void OnSettingsClicked(object? sender, EventArgs e)
	{
		await Shell.Current.GoToAsync(nameof(SettingsPage));
	}
}
