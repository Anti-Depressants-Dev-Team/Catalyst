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

    public event Action<Game, TimeSpan>? SessionEnded;

    public bool IsTracking => _activeGame is not null;

    public void StartTracking(Game game, Process? directProcess)
    {
        if (IsTracking) return;

        _activeGame = game;
        _trackedProcessName = game.ProcessName;
        _sessionStart = DateTime.UtcNow;

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _timer.Tick += OnTick;
        _timer.Start();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        bool stillRunning = Process.GetProcessesByName(_trackedProcessName).Length > 0;
        if (!stillRunning)
        {
            StopTracking();
        }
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
            SessionEnded?.Invoke(game, elapsed);
        }
    }
}
