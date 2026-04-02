using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Microsoft.Win32;
using Catalyst.Models;
using Catalyst.Services;

namespace Catalyst.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly GameScannerService _scannerService = new();

    [ObservableProperty]
    public partial string Title { get; set; } = "Catalyst";

    [ObservableProperty]
    public partial ObservableCollection<Game> Games { get; set; } = [];

    public MainWindowViewModel()
    {
        // Mock data
        Games.Add(new Game
        {
            Name = "Counter-Strike 2",
            Description = "A tactical shooter.",
            Type = GameType.Steam,
            Command = "steam://rungameid/730"
        });
    }

    [RelayCommand]
    private void LaunchGame(Game game)
    {
        if (game != null)
        {
            // Placeholder logic
            System.Diagnostics.Debug.WriteLine($"Launching {game.Name}...");
        }
    }

    [RelayCommand]
    private async Task ScanDirectoryAsync()
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Select folder to scan for games",
            Multiselect = false
        };

        if (dialog.ShowDialog() == true)
        {
            var scannedGames = await _scannerService.ScanDirectoryAsync(dialog.FolderName);
            foreach (var game in scannedGames)
            {
                Games.Add(game);
            }
        }
    }
}
