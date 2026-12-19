using System;
using System.Windows;

namespace Cadence.App;

/// <summary>
/// Panel controller — manages the floating panel window lifecycle.
/// Matches macOS CadenceApp.Panel: a floating window that can be shown/hidden/toggled
/// from the tray or hotkey, without killing the app when closed.
/// </summary>
public sealed class PanelController : IDisposable
{
    private PanelWindow? _panel;
    private readonly Window? _owner;

    public event Action? PanelOpened;
    public event Action? PanelClosed;

    public PanelController(Window? owner = null)
    {
        _owner = owner;
    }

    /// <summary>
    /// Shows the panel, creating it on first use.
    /// </summary>
    public void Show()
    {
        if (_panel == null || !_panel.IsLoaded)
        {
            _panel = new PanelWindow();
            _panel.Closed += (s, e) =>
            {
                _panel = null;
                PanelClosed?.Invoke();
            };
        }

        _panel.Show();
        _panel.WindowState = WindowState.Normal;
        _panel.Activate();
        PanelOpened?.Invoke();
    }

    /// <summary>
    /// Hides the panel without destroying it.
    /// </summary>
    public void Hide()
    {
        _panel?.Hide();
    }

    /// <summary>
    /// Toggles the panel visibility.
    /// </summary>
    public void Toggle()
    {
        if (_panel != null && _panel.IsLoaded && _panel.Visibility == Visibility.Visible && _panel.WindowState != WindowState.Minimized)
        {
            Hide();
        }
        else
        {
            Show();
        }
    }

    /// <summary>
    /// Closes the panel and releases it.
    /// </summary>
    public void Close()
    {
        _panel?.Close();
        _panel = null;
    }

    public bool IsOpen => _panel != null && _panel.IsLoaded && _panel.Visibility == Visibility.Visible;

    public void Dispose()
    {
        Close();
    }
}
