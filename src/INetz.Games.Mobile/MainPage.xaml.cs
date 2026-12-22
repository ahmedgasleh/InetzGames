using INetz.Games.Mobile.Games.Sha.Views;

namespace INetz.Games.Mobile;

public partial class MainPage : ContentPage
{
	int count = 0;

	public MainPage()
	{
		InitializeComponent();
	}

	private void OnCounterClicked(object? sender, EventArgs e)
	{
		count++;

		if (count == 1)
			CounterBtn.Text = $"Clicked {count} time";
		else
			CounterBtn.Text = $"Clicked {count} times";

		SemanticScreenReader.Announce(CounterBtn.Text);
	}

	private async void OnShaBoardPreviewClicked(object? sender, EventArgs e)
	{
		await Shell.Current.GoToAsync(nameof(ShaBoardPreviewPage));
	}

	private async void OnShaGameClicked(object? sender, EventArgs e)
	{
		await Shell.Current.GoToAsync(nameof(ShaGamePage));
	}
}
