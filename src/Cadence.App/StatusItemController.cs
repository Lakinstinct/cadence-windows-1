using System;
using System.Drawing;
using System.Windows.Forms;

namespace Cadence.App;

/// <summary>
/// Status item controller — the Windows system tray equivalent of the macOS menu bar item.
/// Matches macOS CadenceApp.StatusItem: a persistent tray icon that survives window close,
/// with a context menu to open the main window, open settings, or exit.
/// </summary>
public sealed class StatusItemController : IDisposable
{
    private NotifyIcon? _trayIcon;
    private ContextMenuStrip? _trayMenu;

    public event Action? OpenMainWindowRequested;
    public event Action? OpenSettingsRequested;
    public event Action? ExitRequested;

    public void Create()
    {
        _trayMenu = new ContextMenuStrip();
        _trayMenu.Items.Add("Open Cadence", null, (s, e) => OpenMainWindowRequested?.Invoke());
        _trayMenu.Items.Add("Settings", null, (s, e) => OpenSettingsRequested?.Invoke());
        _trayMenu.Items.Add("-");
        _trayMenu.Items.Add("Exit", null, (s, e) => ExitRequested?.Invoke());

        _trayIcon = new NotifyIcon
        {
            Text = "Cadence",
            Icon = SystemIcons.Application,
            Visible = true,
            ContextMenuStrip = _trayMenu,
        };

        _trayIcon.DoubleClick += (s, e) => OpenMainWindowRequested?.Invoke();
    }

    public void ShowBalloonTip(string title, string body, int timeoutMilliseconds = 5000)
    {
        try
        {
            using var icon = new NotifyIcon
            {
                Visible = true,
                Icon = SystemIcons.Application,
            };
            icon.ShowBalloonTip(timeoutMilliseconds, title, body, ToolTipIcon.Info);
        }
        catch { /* best effort — notifications are optional */ }
    }

    public void Dispose()
    {
        if (_trayIcon != null)
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
        }
        _trayMenu?.Dispose();
    }
}
