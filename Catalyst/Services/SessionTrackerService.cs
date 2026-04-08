using System;
using System.Diagnostics;
using System.Windows.Threading;
using Catalyst.Models;

namespace Catalyst.Services;

public class SessionTrackerService
{
    private DispatcherTimer? _timer;
    private Game? _activeGame;
    private DateTime _sessionStart;
    private string _trackedProcessName = string.Empty;
    private Process? _directProcess;
    private int _graceTicks = 0;

    public event Action<Game>? SessionStarted;
    public event Action<Game, TimeSpan>? SessionTick;
    public event Action<Game, TimeSpan>? SessionEnded;

    public Game? ActiveGame => _activeGame;
    public bool IsTracking => _activeGame is not null;
    public DateTime SessionStartTime => _sessionStart;

    public void StartTracking(Game game, Process? directProcess)
    {
        if (IsTracking) return;

        _activeGame = game;
        _trackedProcessName = game.ProcessName;
        _directProcess = directProcess;
        _sessionStart = DateTime.UtcNow;
        _graceTicks = 5; // Allow 10 seconds for process to launch

        SessionStarted?.Invoke(game);

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _timer.Tick += OnTick;
        _timer.Start();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        bool isRunning = false;
        
        // Check direct process first
        if (_directProcess is not null)
        {
            try
            {
                isRunning = !_directProcess.HasExited;
            }
            catch 
            {
                // Process might be inaccessible or closed
                isRunning = false;
            }
        }

        // Fallback to name polling if direct process check didn't confirm running
        if (!isRunning && !string.IsNullOrEmpty(_trackedProcessName))
        {
            isRunning = Process.GetProcessesByName(_trackedProcessName).Length > 0;
            if (isRunning && _graceTicks == 5) Log($"[OnTick] Detected process '{_trackedProcessName}' running.");
        }
        
        if (!isRunning)
        {
            if (_graceTicks > 0)
            {
                _graceTicks--;
                if (_graceTicks == 0) Log($"[OnTick] Grace period expired, process '{_trackedProcessName}' never detected or exited.");
                return;
            }
            Log($"[OnTick] Process no longer running, calling StopTracking.");
            StopTracking();
        }
        else
        {
            _graceTicks = 0;
            SessionTick?.Invoke(_activeGame!, DateTime.UtcNow - _sessionStart);
        }
    }

    private void Log(string msg)
    {
        try
        {
            System.IO.File.AppendAllText("tracker_debug.txt", $"[{DateTime.Now:HH:mm:ss}] {msg}\r\n");
        }
        catch { }
    }

    public void StopProcess()
    {
        Log($"[StopProcess] Attempting to stop process: '{_trackedProcessName}'");
        
        // Try direct kill first
        if (_directProcess is not null)
        {
            try 
            { 
                if (!_directProcess.HasExited)
                {
                    Log($"[StopProcess] Killing direct process tree (ID: {_directProcess.Id})...");
                    _directProcess.Kill(true); // true kills the entire process tree
                    Log($"[StopProcess] Successfully killed direct process tree.");
                }
                else
                {
                    Log($"[StopProcess] Direct process already exited.");
                }
            } 
            catch (Exception ex)
            {
                Log($"[StopProcess] Direct kill failed: {ex.Message}");
            }
        }
        else
        {
            Log($"[StopProcess] Direct process is null.");
        }

        // Fallback to by-name kill
        if (!string.IsNullOrEmpty(_trackedProcessName))
        {
            var processes = Process.GetProcessesByName(_trackedProcessName);
            Log($"[StopProcess] Found {processes.Length} processes matching '{_trackedProcessName}'");
            foreach (var p in processes)
            {
                try 
                { 
                    Log($"[StopProcess] Killing process ID {p.Id} by name...");
                    p.Kill(true); // true kills tree if running .NET Core 3.0+
                    Log($"[StopProcess] Successfully killed process ID {p.Id} by name.");
                } 
                catch (Exception ex)
                { 
                    Log($"[StopProcess] Failed to kill process ID {p.Id}: {ex.Message}");
                }
            }
        }
        StopTracking();
    }

    public void StopTracking()
    {
        if (_timer is not null)
        {
            _timer.Stop();
            _timer.Tick -= OnTick;
            _timer = null;
        }

        if (_activeGame is not null)
        {
            var elapsed = DateTime.UtcNow - _sessionStart;
            var game = _activeGame;
            _activeGame = null;
            _directProcess = null;
            SessionEnded?.Invoke(game, elapsed);
        }
    }
}
