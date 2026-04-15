using System.Windows;

namespace McAddonPacker.App;

public partial class App : System.Windows.Application
{
	protected override async void OnStartup(StartupEventArgs e)
	{
		base.OnStartup(e);

		var startupPaths = e.Args;

		if (startupPaths.Length > 0)
		{
			var launchResult = await LaunchAggregator.AggregateAsync(startupPaths, CancellationToken.None);

			if (!launchResult.ContinueCurrentProcess)
			{
				Shutdown();
				return;
			}

			startupPaths = launchResult.Paths.ToArray();
		}

		var window = new MainWindow(startupPaths);
		MainWindow = window;
		window.Show();
	}
}

