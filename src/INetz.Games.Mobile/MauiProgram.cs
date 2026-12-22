using Microsoft.Extensions.Logging;
using INetz.Games.Mobile.Games.Sha.ViewModels;
using INetz.Games.Mobile.Games.Sha.Views;

namespace INetz.Games.Mobile;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		builder.Services.AddTransient<ShaGameViewModel>();
		builder.Services.AddTransient<ShaGamePage>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
