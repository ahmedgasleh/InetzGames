using Microsoft.Extensions.Logging;
using INetz.Games.Mobile.Features.Settings.ViewModels;
using INetz.Games.Mobile.Features.Settings.Views;
using INetz.Games.Mobile.Games.Sha.ViewModels;
using INetz.Games.Mobile.Games.Sha.Views;
using INetz.Games.Mobile.Services.Localization;
using Microsoft.Maui.Storage;

namespace INetz.Games.Mobile;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		var localizationService = new LocalizationService(Preferences.Default);
		localizationService.Initialize();
		builder.Services.AddSingleton<ILocalizationService>(localizationService);
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		builder.Services.AddSingleton<AppShell>();
		builder.Services.AddTransient<MainPage>();
		builder.Services.AddTransient<SettingsViewModel>();
		builder.Services.AddTransient<SettingsPage>();
		builder.Services.AddTransient<ShaBoardPreviewPage>();
		builder.Services.AddTransient<ShaGameViewModel>();
		builder.Services.AddTransient<ShaGamePage>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
