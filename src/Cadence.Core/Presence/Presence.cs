using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Cadence.Core.Store;
using StoreDb = Cadence.Core.Store.Store;

namespace Cadence.Core.Presence;

/// <summary>
/// A stretch of awake time that belongs to a single workday.
/// Matches macOS Cadence Presence.PowerLogSpan.
/// </summary>
public sealed class PowerLogSpan
{
    public string Day { get; set; } = string.Empty;
    public DateTimeOffset Start { get; set; }
    public DateTimeOffset End { get; set; }
}

/// <summary>
/// Presence event types delivered by the Windows presence adapter.
/// Matches macOS Cadence PresenceEvent.
/// </summary>
public enum PresenceEventType
{
    Sample,   // idle sample
    Sleep,    // system sleep
    Wake,     // system wake
    Lock,     // workstation locked
    Unlock,   // workstation unlocked
    PowerOff, // system power off
}

/// <summary>
/// A presence event from the Windows adapter.
/// </summary>
public sealed class PresenceEvent
{
    public PresenceEventType Type { get; set; }
    public DateTimeOffset Timestamp { get; set; }
    public int IdleSeconds { get; set; }
    public bool Unlocked { get; set; }
}

/// <summary>
/// Result of processing presence events.
/// Matches macOS Cadence PresenceWrite.
/// </summary>
public sealed class PresenceWrite
{
    public int Spans { get; set; }
    public int DayStarts { get; set; }
    public static PresenceWrite None { get; } = new();
}

/// <summary>
/// Windows presence source: reads idle time via GetLastInputInfo (user32.dll).
/// No keys, apps or window titles are ever read — only idle seconds.
/// Matches macOS Cadence PresenceEventSource + PowerLog.
/// </summary>
public sealed class WindowsPresenceSource : IDisposable
{
    private readonly TimeSpan _sampleInterval;
    private System.Threading.Timer? _timer;
    private bool _disposed;

    public WindowsPresenceSource(TimeSpan sampleInterval)
    {
        _sampleInterval = sampleInterval;
    }

    public void Start(Action<PresenceEvent> deliver)
    {
        _timer = new System.Threading.Timer(_ =>
        {
            try
            {
                var lastInput = new LASTINPUTINFO { cbSize = (uint)Marshal.SizeOf<LASTINPUTINFO>() };
                if (GetLastInputInfo(ref lastInput))
                {
                    var idleMs = Environment.TickCount - lastInput.dwTime;
                    var idleSeconds = (int)(idleMs / 1000);
                    deliver(new PresenceEvent
                    {
                        Type = PresenceEventType.Sample,
                        Timestamp = DateTimeOffset.UtcNow,
                        IdleSeconds = idleSeconds,
                        Unlocked = true, // Windows: no easy console check; assume unlocked
                    });
                }
            }
            catch { /* best effort — presence is optional */ }
        }, null, _sampleInterval, _sampleInterval);
    }

    public void Stop()
    {
        _timer?.Change(System.Threading.Timeout.Infinite, System.Threading.Timeout.Infinite);
        _timer?.Dispose();
        _timer = null;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            Stop();
            _disposed = true;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LASTINPUTINFO
    {
        public uint cbSize;
        public uint dwTime;
    }

    [DllImport("user32.dll")]
    private static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);
}

/// <summary>
/// Presence engine: the pure presence machine with the store behind it.
/// Matches macOS Cadence PresenceEngine.
/// </summary>
public sealed class PresenceEngine
{
    private readonly StoreDb _store;
    private DateTimeOffset? _lastSpanStart;
    private bool _inSpan;

    public PresenceEngine(StoreDb store)
    {
        _store = store;
    }

    /// <summary>
    /// Handle a presence event. Returns spans written and day starts written.
    /// Matches macOS Cadence PresenceEngine.handle.
    /// </summary>
    public PresenceWrite Handle(PresenceEvent evt)
    {
        var write = new PresenceWrite();

        switch (evt.Type)
        {
            case PresenceEventType.Wake:
            case PresenceEventType.Unlock:
                // Start a new span if not already in one
                if (!_inSpan)
                {
                    _inSpan = true;
                    _lastSpanStart = evt.Timestamp;
                }
                break;

            case PresenceEventType.Sleep:
            case PresenceEventType.Lock:
            case PresenceEventType.PowerOff:
                // Close the current span
                if (_inSpan && _lastSpanStart.HasValue)
                {
                    var end = evt.Timestamp;
                    if (end > _lastSpanStart.Value)
                    {
                        WriteSpan(_store, evt.Timestamp.Date.ToString("yyyy-MM-dd"), _lastSpanStart.Value, end, "input");
                        write.Spans++;
                    }
                    _inSpan = false;
                    _lastSpanStart = null;
                }
                break;

            case PresenceEventType.Sample:
                // If we're in a span and idle too long, close it
                if (_inSpan && _lastSpanStart.HasValue && evt.IdleSeconds > 300) // 5 min idle = gap
                {
                    var end = evt.Timestamp.AddSeconds(-evt.IdleSeconds);
                    if (end > _lastSpanStart.Value)
                    {
                        WriteSpan(_store, evt.Timestamp.Date.ToString("yyyy-MM-dd"), _lastSpanStart.Value, end, "input");
                        write.Spans++;
                    }
                    _inSpan = false;
                    _lastSpanStart = null;
                }
                break;
        }

        return write;
    }

    private static void WriteSpan(StoreDb store, string day, DateTimeOffset start, DateTimeOffset end, string source)
    {
        var payload = new
        {
            day,
            tz = "UTC",
            start = start.ToString("o"),
            end = end.ToString("o"),
            source,
        };
        store.AppendEvent(
            day, start,
            new Cadence.Core.Store.Actor { Id = "system", Type = "system" },
            "presence.span",
            System.Text.Json.JsonSerializer.Serialize(payload),
            kind: Cadence.Core.EntryKind.Activity);
    }
}

/// <summary>
/// Presence rules: gap threshold, minimum span length.
/// Matches macOS Cadence PresenceRules.
/// </summary>
public static class PresenceRules
{
    /// <summary>
    /// Idle seconds above which a span is split.
    /// </summary>
    public static int GapSeconds { get; } = 300; // 5 minutes

    /// <summary>
    /// Minimum span length in seconds.
    /// </summary>
    public static int MinimumSeconds { get; } = 60; // 1 minute
}

/// <summary>
/// StoreDb alias.
/// </summary>
internal static class StoreDbAlias
{
    public const string Placeholder = "Cadence.Core.Store.Store";
}
