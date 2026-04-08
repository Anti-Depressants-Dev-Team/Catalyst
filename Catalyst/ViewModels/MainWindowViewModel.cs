using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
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
    public partial string CurrentPageTag { get; set; } = "Home";

    /// <summary>
    /// The user's display name for the greeting.
    /// </summary>
    [ObservableProperty]
    public partial string UserDisplayName { get; set; } = Environment.UserName;

    /// <summary>
    /// Total playtime across all games in hours (formatted string).
    /// </summary>
    [ObservableProperty]
    public partial string TotalPlaytimeFormatted { get; set; } = "0,0h";

    /// <summary>
    /// Total playtime in raw hours for display.
    /// </summary>
    [ObservableProperty]
    public partial double TotalPlaytimeHours { get; set; }

    /// <summary>
    /// Whether a scan is currently in progress.
    /// </summary>
    [ObservableProperty]
    public partial bool IsScanning { get; set; }

    /// <summary>
    /// Status message shown during scanning.
    /// </summary>
    [ObservableProperty]
    public partial string ScanStatusMessage { get; set; } = string.Empty;

    /// <summary>
    /// Whether the search bar is visible.
    /// </summary>
    [ObservableProperty]
    public partial bool IsSearchVisible { get; set; }

    /// <summary>
    /// The current search query text.
    /// </summary>
    [ObservableProperty]
    public partial string SearchQuery { get; set; } = string.Empty;

    /// <summary>
    /// Whether the selected game is currently running.
    /// </summary>
    [ObservableProperty]
    public partial bool IsSelectedGameRunning { get; set; }

    /// <summary>
    /// The currently selected game for the detail view.
    /// </summary>
    [ObservableProperty]
    public partial Game? SelectedGame { get; set; }

    /// <summary>
    /// Formatted "last played" for the selected game.
    /// </summary>
    [ObservableProperty]
    public partial string SelectedGameLastPlayed { get; set; } = "Never";

    /// <summary>
    /// Formatted "time played" for the selected game.
    /// </summary>
    [ObservableProperty]
    public partial string SelectedGameTimePlayed { get; set; } = "0 hours";

    public ObservableCollection<Game> RecentGames { get; } = [];
    public ObservableCollection<Game> FavoriteGames { get; } = [];

    /// <summary>
    /// Filtered games based on search query. Used by library page.
    /// </summary>
    public ObservableCollection<Game> FilteredGames { get; } = [];

    public MainWindowViewModel()
    {
        _sessionTracker.SessionStarted += OnSessionStarted;
        _sessionTracker.SessionTick += OnSessionTick;
        _sessionTracker.SessionEnded += OnSessionEnded;
        _ = InitializeAsync();
    }

    private void OnSessionStarted(Game game)
    {
        if (SelectedGame?.Id == game.Id)
        {
            IsSelectedGameRunning = true;
        }
    }

    private void OnSessionTick(Game game, TimeSpan elapsed)
    {
        if (SelectedGame?.Id == game.Id)
        {
            UpdateTimePlayedDisplay(game, (long)elapsed.TotalSeconds);
        }
    }

    partial void OnSearchQueryChanged(string value)
    {
        UpdateFilteredGames();
    }

    partial void OnSelectedGameChanged(Game? value)
    {
        if (value is not null)
        {
            IsSelectedGameRunning = _sessionTracker.ActiveGame?.Id == value.Id;

            // Format last played
            if (value.LastTimePlayed > 0)
            {
                var lastPlayed = DateTimeOffset.FromUnixTimeSeconds(value.LastTimePlayed).LocalDateTime;
                SelectedGameLastPlayed = lastPlayed.ToString("d MMMM yyyy");
            }
            else
            {
                SelectedGameLastPlayed = "Never";
            }

            long currentSessionSeconds = IsSelectedGameRunning 
                ? (long)(DateTime.UtcNow - _sessionTracker.SessionStartTime).TotalSeconds 
                : 0;

            UpdateTimePlayedDisplay(value, currentSessionSeconds);
        }
    }

    private void UpdateTimePlayedDisplay(Game game, long currentSessionSeconds)
    {
        double totalSeconds = game.TotalTimePlayed + currentSessionSeconds;
        double hours = totalSeconds / 3600.0;
        if (hours < 0.1)
        {
            var minutes = totalSeconds / 60.0;
            SelectedGameTimePlayed = $"{minutes:N0} minutes";
        }
        else
        {
            SelectedGameTimePlayed = $"{hours:N1} hours";
        }
    }

    private async Task InitializeAsync()
    {
        var loaded = await _dataService.LoadGamesAsync();
        foreach (var game in loaded)
        {
            Games.Add(game);
        }

        // Re-extract missing covers for existing games
        await Task.Run(() =>
        {
            foreach (var game in loaded)
            {
                if (string.IsNullOrEmpty(game.CoverFilePath) || !System.IO.File.Exists(game.CoverFilePath))
                {
                    if (!string.IsNullOrEmpty(game.Command) && System.IO.File.Exists(game.Command))
                    {
                        var coverPath = CoverImageHelper.ExtractAndSaveCover(game.Command, game.Id);
                        if (!string.IsNullOrEmpty(coverPath))
                        {
                            game.CoverFilePath = coverPath;
                        }
                    }
                }
            }
        });

        UpdateRecentGames();
        UpdateFavoriteGames();
        UpdateFilteredGames();
        UpdateTotalPlaytime();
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

    private void UpdateFavoriteGames()
    {
        FavoriteGames.Clear();
        foreach (var game in Games.Where(g => g.IsFavorite))
        {
            FavoriteGames.Add(game);
        }
    }

    private void UpdateFilteredGames()
    {
        FilteredGames.Clear();

        var query = SearchQuery?.Trim() ?? string.Empty;
        var source = string.IsNullOrEmpty(query)
            ? Games
            : Games.Where(g => g.Name.Contains(query, StringComparison.OrdinalIgnoreCase));

        foreach (var game in source.OrderBy(g => g.Name))
        {
            FilteredGames.Add(game);
        }
    }

    private void UpdateTotalPlaytime()
    {
        long totalSeconds = Games.Sum(g => g.TotalTimePlayed);
        TotalPlaytimeHours = totalSeconds / 3600.0;
        TotalPlaytimeFormatted = $"{TotalPlaytimeHours:N1}h";
    }

    private void OnSessionEnded(Game game, TimeSpan elapsed)
    {
        if (SelectedGame?.Id == game.Id)
        {
            IsSelectedGameRunning = false;
        }

        game.TotalTimePlayed += (long)elapsed.TotalSeconds;
        game.LastTimePlayed = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        UpdateRecentGames();
        UpdateFavoriteGames();
        UpdateFilteredGames();
        UpdateTotalPlaytime();
        _ = _dataService.SaveGamesAsync(Games);

        if (SelectedGame?.Id == game.Id)
        {
            UpdateTimePlayedDisplay(game, 0);
        }
    }

    private void AddGamesWithoutDuplicates(System.Collections.Generic.List<Game> newGames)
    {
        var existingCommands = Games.Select(g => g.Command.ToLowerInvariant()).ToHashSet();
        var existingNames = Games.Select(g => g.Name.ToLowerInvariant()).ToHashSet();

        int added = 0;
        foreach (var game in newGames)
        {
            // Skip duplicates by command path or name
            if (existingCommands.Contains(game.Command.ToLowerInvariant()))
                continue;
            if (existingNames.Contains(game.Name.ToLowerInvariant()))
                continue;

            Games.Add(game);
            existingCommands.Add(game.Command.ToLowerInvariant());
            existingNames.Add(game.Name.ToLowerInvariant());
            added++;
        }

        if (added > 0)
        {
            ScanStatusMessage = $"Added {added} new game{(added == 1 ? "" : "s")}!";
        }
    }

    [RelayCommand]
    private void LaunchGame(Game game)
    {
        Debug.WriteLine($"[LaunchGame] Triggered for: {game?.Name}");
        if (game is null) return;
        
        if (_sessionTracker.IsTracking && _sessionTracker.ActiveGame?.Id == game.Id)
        {
            Debug.WriteLine($"[LaunchGame] Game is tracking. Calling StopProcess().");
            _sessionTracker.StopProcess();
            return;
        }
        else if (_sessionTracker.IsTracking)
        {
            Debug.WriteLine($"[LaunchGame] Another game is tracking. Ignoring.");
            return;
        }

        Debug.WriteLine($"[LaunchGame] Launching game {game.Name}...");
        var process = GameLauncherHelper.Launch(game);
        _sessionTracker.StartTracking(game, process);
    }

    [RelayCommand]
    private void SelectGame(Game game)
    {
        if (game is null) return;
        SelectedGame = game;
        CurrentPageTag = "GameDetail";
    }

    [RelayCommand]
    private void GoBackFromDetail()
    {
        SelectedGame = null;
        CurrentPageTag = "Library";
    }

    [RelayCommand]
    private void ToggleFavorite()
    {
        if (SelectedGame is null) return;
        SelectedGame.IsFavorite = !SelectedGame.IsFavorite;
        UpdateFavoriteGames();
        _ = _dataService.SaveGamesAsync(Games);
    }

    [RelayCommand]
    private void ToggleSearch()
    {
        IsSearchVisible = !IsSearchVisible;
        if (!IsSearchVisible)
        {
            SearchQuery = string.Empty;
        }
        // Navigate to Library when searching
        if (IsSearchVisible)
        {
            CurrentPageTag = "Library";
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
            IsScanning = true;
            ScanStatusMessage = "Scanning folder...";

            var scannedGames = await _scannerService.ScanDirectoryAsync(dialog.FolderName);
            AddGamesWithoutDuplicates(scannedGames);

            await _dataService.SaveGamesAsync(Games);
            UpdateRecentGames();
            UpdateFavoriteGames();
            UpdateFilteredGames();
            UpdateTotalPlaytime();

            IsScanning = false;
        }
    }

    [RelayCommand]
    private async Task ScanSystemAsync()
    {
        if (IsScanning) return;

        IsScanning = true;
        ScanStatusMessage = "Starting system scan...";

        var progress = new Progress<string>(msg =>
        {
            ScanStatusMessage = msg;
        });

        var scannedGames = await _scannerService.ScanSystemAsync(progress);
        AddGamesWithoutDuplicates(scannedGames);

        await _dataService.SaveGamesAsync(Games);
        UpdateRecentGames();
        UpdateFavoriteGames();
        UpdateFilteredGames();
        UpdateTotalPlaytime();

        IsScanning = false;
    }

    [RelayCommand]
    private void EditGame(Game game)
    {
        if (game is null) return;

        var editWindow = new Catalyst.Views.GameEditWindow(game)
        {
            Owner = App.Current.MainWindow
        };

        if (editWindow.ShowDialog() == true)
        {
            UpdateFilteredGames();
            UpdateFavoriteGames();
            UpdateRecentGames();
            _ = _dataService.SaveGamesAsync(Games);
        }
    }
}
