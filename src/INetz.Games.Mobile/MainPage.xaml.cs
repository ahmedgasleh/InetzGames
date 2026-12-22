using System.Globalization;
using INetz.Games.Mobile.Features.Settings.Views;
using INetz.Games.Mobile.Games.Sha.Views;
using INetz.Games.Mobile.Services.Localization;

namespace INetz.Games.Mobile;

public partial class MainPage : ContentPage
{
	private readonly ILocalizationService _localizationService;
	private int _count;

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

	private void OnCounterClicked(object? sender, EventArgs e)
	{
		_count++;
		UpdateCounterText();
		SemanticScreenReader.Announce(CounterBtn.Text);
	}

	private void OnLanguageChanged(object? sender, EventArgs e)
	{
		UpdateLocalizedText();
	}

	private void UpdateLocalizedText()
	{
		Title = _localizationService.GetString("HomeTitle");
		SemanticProperties.SetDescription(
			HomeImage,
			_localizationService.GetString("HomeImageDescription"));
		WelcomeTitle.Text = _localizationService.GetString("WelcomeTitle");
		WelcomeDescription.Text = _localizationService.GetString("WelcomeDescription");
		SemanticProperties.SetHint(
			CounterBtn,
			_localizationService.GetString("CounterSemanticHint"));
		ShaBoardPreviewBtn.Text = ShaBoardPreviewLabels.Navigation;
		ShaGameBtn.Text = ShaGameLabels.GameNavigation;
		SettingsBtn.Text = _localizationService.GetString("SettingsNavigation");
		UpdateCounterText();
	}

	private void UpdateCounterText()
	{
		if (_count == 0)
		{
			CounterBtn.Text = _localizationService.GetString("CounterInitial");
			return;
		}

		var resourceKey = _count == 1
			? "CounterClickedSingular"
			: "CounterClickedPlural";
		CounterBtn.Text = string.Format(
			CultureInfo.CurrentCulture,
			_localizationService.GetString(resourceKey),
			_count);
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
