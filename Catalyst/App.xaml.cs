using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using Velopack;
using Velopack.Sources;

namespace Catalyst;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    private const string GithubRepoUrl = "https://github.com/Anti-Depressants-Dev-Team/Catalyst";

    private void Application_Startup(object sender, StartupEventArgs e)
    {
        var mainWindow = new MainWindow();
        mainWindow.Show();

        // Check for updates in background (don't block startup)
        _ = CheckForUpdatesAsync();
    }

    private static async Task CheckForUpdatesAsync()
    {
        try
        {
            var mgr = new UpdateManager(new GithubSource(GithubRepoUrl, null, prerelease: false));

            // Check for new version
            var updateInfo = await mgr.CheckForUpdatesAsync();
            if (updateInfo is null)
            {
                Debug.WriteLine("No updates available.");
                return;
            }

            Debug.WriteLine($"Update available: {updateInfo.TargetFullRelease.Version}");

            // Download the update
            await mgr.DownloadUpdatesAsync(updateInfo);

            // Apply on next restart (don't force restart)
            mgr.WaitExitThenApplyUpdates(updateInfo.TargetFullRelease);
            Debug.WriteLine("Update downloaded. Will be applied on next restart.");
        }
        catch (Exception ex)
        {
            // Don't crash the app if update check fails
            Debug.WriteLine($"Update check failed: {ex.Message}");
        }
    }
}
