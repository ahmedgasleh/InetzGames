using INetz.Games.Mobile.Features.Settings.Views;
using INetz.Games.Mobile.Games.Sha.Views;
using INetz.Games.Mobile.Services.Localization;
using Microsoft.Extensions.DependencyInjection;

namespace INetz.Games.Mobile;

public partial class AppShell : Shell
{
	private readonly ILocalizationService _localizationService;

	public AppShell(
		ILocalizationService localizationService,
		IServiceProvider serviceProvider)
	{
		_localizationService = localizationService;
		InitializeComponent();
		HomeContent.ContentTemplate =
			new DataTemplate(() => serviceProvider.GetRequiredService<MainPage>());
		Routing.RegisterRoute(nameof(ShaBoardPreviewPage), typeof(ShaBoardPreviewPage));
		Routing.RegisterRoute(nameof(ShaGamePage), typeof(ShaGamePage));
		Routing.RegisterRoute(nameof(SettingsPage), typeof(SettingsPage));
		_localizationService.LanguageChanged += OnLanguageChanged;
		UpdateLocalizedText();
	}

	private void OnLanguageChanged(object? sender, EventArgs e)
	{
		UpdateLocalizedText();
	}

	private void UpdateLocalizedText()
	{
		HomeContent.Title = _localizationService.GetString("HomeTitle");
	}
}
