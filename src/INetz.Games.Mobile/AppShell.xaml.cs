using INetz.Games.Mobile.Games.Sha.Views;

namespace INetz.Games.Mobile;

public partial class AppShell : Shell
{
	public AppShell()
	{
		InitializeComponent();
		Routing.RegisterRoute(nameof(ShaBoardPreviewPage), typeof(ShaBoardPreviewPage));
		Routing.RegisterRoute(nameof(ShaGamePage), typeof(ShaGamePage));
	}
}
