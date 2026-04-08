using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Catalyst.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum GameType
{
    Win32,
    Steam,
    UWP
}

public class Monitor
{
    public string DeviceName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public partial class Game : ObservableObject
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    [ObservableProperty]
    public partial string Name { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Description { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CoverFilePath { get; set; } = string.Empty;

    [ObservableProperty]
    public partial long TotalTimePlayed { get; set; }

    [ObservableProperty]
    public partial long LastTimePlayed { get; set; }

    public string Command { get; set; } = string.Empty;
    public string ProcessName { get; set; } = string.Empty;

    public GameType Type { get; set; } = GameType.Win32;
    public Monitor? DefaultMonitor { get; set; }

    [ObservableProperty]
    public partial bool IsFavorite { get; set; }

    [ObservableProperty]
    public partial bool IsHidden { get; set; }

    public List<Tag> Tags { get; set; } = [];
}
