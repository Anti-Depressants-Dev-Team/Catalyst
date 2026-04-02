using System;

namespace Catalyst.Models;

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
    // Additional monitor properties can be added here
}

public class Game
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string CoverFilePath { get; set; } = string.Empty;
    
    // Telemetry (Unix time)
    public long TotalTimePlayed { get; set; }
    public long LastTimePlayed { get; set; }
    
    // Execution paths
    public string Command { get; set; } = string.Empty;
    public string ProcessName { get; set; } = string.Empty;
    
    public GameType Type { get; set; } = GameType.Win32;
    public Monitor? DefaultMonitor { get; set; }
    
    public bool IsFavorite { get; set; }
    public bool IsHidden { get; set; }
}
