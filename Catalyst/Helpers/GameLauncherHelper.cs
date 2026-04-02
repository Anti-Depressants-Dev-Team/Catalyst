using System.Diagnostics;
using Catalyst.Models;

namespace Catalyst.Helpers;

public static class GameLauncherHelper
{
    public static Process? Launch(Game game)
    {
        try
        {
            return game.Type switch
            {
                GameType.Win32 => LaunchWin32(game),
                GameType.Steam => LaunchSteam(game),
                GameType.UWP => LaunchUwp(game),
                _ => null
            };
        }
        catch (System.Exception ex)
        {
            Debug.WriteLine($"Failed to launch {game.Name}: {ex.Message}");
            return null;
        }
    }

    private static Process? LaunchWin32(Game game)
    {
        return Process.Start(new ProcessStartInfo
        {
            FileName = game.Command,
            UseShellExecute = true
        });
    }

    private static Process? LaunchSteam(Game game)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = game.Command,
            UseShellExecute = true
        });
        return null; // Steam manages the child process; track by ProcessName
    }

    private static Process? LaunchUwp(Game game)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = $"shell:appsFolder\\{game.Command}",
            UseShellExecute = true
        });
        return null; // UWP apps managed by Windows; track by ProcessName
    }
}
