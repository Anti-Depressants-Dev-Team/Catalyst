using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Win32;
using Catalyst.Helpers;
using Catalyst.Models;
using Catalyst.Services;

namespace Catalyst.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly GameScannerService _scannerService = new();
    private readonly DataService _dataService = new();
    private readonly SessionTrackerService _sessionTracker = new();

    [ObservableProperty]
    public partial string Title { get; set; } = "Catalyst";

    [ObservableProperty]
    public partial ObservableCollection<Game> Games { get; set; } = [];

    [ObservableProperty]
    public partial string CurrentPageTag { get; set; } = "Library";

    public ObservableCollection<Game> RecentGames { get; } = [];

    public MainWindowViewModel()
    {
        _sessionTracker.SessionEnded += OnSessionEnded;
        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        var loaded = await _dataService.LoadGamesAsync();
        foreach (var game in loaded)
        {
            Games.Add(game);
        }
        UpdateRecentGames();
    }

    public async Task SaveAsync()
    {
        _sessionTracker.StopTracking();
        await _dataService.SaveGamesAsync(Games);
    }

    private void UpdateRecentGames()
    {
        RecentGames.Clear();
        foreach (var game in Games.Where(g => g.LastTimePlayed > 0).OrderByDescending(g => g.LastTimePlayed))
        {
            RecentGames.Add(game);
        }
    }

    private void OnSessionEnded(Game game, System.TimeSpan elapsed)
    {
        game.TotalTimePlayed += (long)elapsed.TotalSeconds;
        game.LastTimePlayed = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        UpdateRecentGames();
        _ = _dataService.SaveGamesAsync(Games);
    }

    [RelayCommand]
    private void LaunchGame(Game game)
    {
        if (game is null || _sessionTracker.IsTracking) return;
        var process = GameLauncherHelper.Launch(game);
        _sessionTracker.StartTracking(game, process);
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
            await _dataService.SaveGamesAsync(Games);
        }
    }
}
