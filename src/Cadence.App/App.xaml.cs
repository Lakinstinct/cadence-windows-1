using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using Application = System.Windows.Application;
using Cadence.Core;
using Cadence.Core.Store;
using Cadence.Core.Time;
using StoreDb = Cadence.Core.Store.Store;

namespace Cadence.App;

/// <summary>
/// Cadence application entry point.
/// Owns the single-instance mutex, application lifetime, and composes the shell controllers:
/// StatusItemController (tray), CaptureController (global hotkey), PanelController (floating panel).
/// Matches macOS CadenceApp: status item, panel, hotkeys, sounds, login item.
/// </summary>
public partial class App : Application
{
    private readonly Mutex _singleInstanceMutex;
    private const string MutexName = "Cadence-App-SingleInstance";

    private WindowRoot? _mainWindow;
    private StatusItemController? _statusItem;
    private CaptureController? _captureController;
    private PanelController? _panelController;

    public App()
    {
        _singleInstanceMutex = new Mutex(true, MutexName, out var createdNew);
        if (!createdNew)
        {
            var current = Process.GetCurrentProcess();
            foreach (var process in Process.GetProcessesByName(current.ProcessName))
            {
                if (process.Id != current.Id && process.MainWindowHandle != IntPtr.Zero)
                {
                    SetForegroundWindow(process.MainWindowHandle);
                    break;
                }
            }
            Current.Shutdown();
            return;
        }
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Ensure data directory exists
        var dataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Cadence");
        Directory.CreateDirectory(dataDir);

        // Compose shell controllers
        _statusItem = new StatusItemController();
        _statusItem.OpenMainWindowRequested += OnOpenMainWindow;
        _statusItem.OpenSettingsRequested += OnOpenSettings;
        _statusItem.ExitRequested += OnExit;
        _statusItem.Create();

        _captureController = new CaptureController(IntPtr.Zero);
        _captureController.HotkeyPressed += OnCaptureHotkey;

        _panelController = new PanelController();
        _panelController.PanelOpened += () => _statusItem?.ShowBalloonTip("Cadence", "Panel opened");

        // Register for startup
        StartupManager.Register();

        // Start collector agent via Task Scheduler
        TaskSchedulerAgent.EnsureScheduled();

        // Create main window (hidden initially, shown by tray)
        _mainWindow = new WindowRoot();
        _mainWindow.Closed += (s, e) =>
        {
            // Closing the main window hides it rather than exiting — the tray keeps running.
            if (e is System.ComponentModel.CancelEventArgs ce)
                ce.Cancel = true;
            _mainWindow?.Hide();
        };

        // Register the hotkey hook on the main window's HwndSource once it's loaded
        _mainWindow.SourceInitialized += (s, e) =>
        {
            var helper = new System.Windows.Interop.WindowInteropHelper(_mainWindow!);
            _captureController!.Register();
            var source = System.Windows.PresentationSource.FromVisual(_mainWindow!) as System.Windows.Interop.HwndSource;
            source?.AddHook(_captureController.WndProc);
        };

        // Show main window on first run
        ShowMainWindow();
    }

    private void OnOpenMainWindow() => ShowPanel();

    private void OnOpenSettings()
    {
        ShowMainWindow();
        if (_mainWindow != null)
        {
            _mainWindow.NavigateTo("settings");
        }
    }

    private void OnCaptureHotkey()
    {
        _panelController?.Toggle();
    }

    private void OnExit()
    {
        ShutdownApp();
    }

    private void ShowMainWindow()
    {
        if (_mainWindow == null)
        {
            _mainWindow = new WindowRoot();
                _mainWindow.Closed += (s, e) =>
                {
                    if (e is System.ComponentModel.CancelEventArgs ce)
                        ce.Cancel = true;
                    _mainWindow?.Hide();
                };
        }

        _mainWindow.Show();
        _mainWindow.WindowState = WindowState.Normal;
        _mainWindow.Activate();
    }

    private void ToggleMainWindow()
    {
        if (_mainWindow != null && _mainWindow.Visibility == Visibility.Visible && _mainWindow.WindowState != WindowState.Minimized)
        {
            _mainWindow.Hide();
        }
        else
        {
            ShowMainWindow();
        }
    }

    /// <summary>
    /// Public accessor for shell controllers, so WindowRoot and PanelWindow can
    /// request the main window or panel via Application.Current as App.
    /// </summary>
    public static App CurrentApp => (App)Application.Current!;

    public void ShowPanel() => _panelController?.Show();

    public void TogglePanel() => _panelController?.Toggle();

    public void ShowMainWindowPublic() => ShowMainWindow();

    private void ShutdownApp()
    {
        _panelController?.Dispose();
        _captureController?.Dispose();
        _statusItem?.Dispose();
        _mainWindow?.Close();
        Current.Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            if (_mainWindow != null)
            {
                var helper = new System.Windows.Interop.WindowInteropHelper(_mainWindow);
                UnregisterHotKey(helper.Handle, 1);
            }
        }
        catch { /* best effort */ }

        _statusItem?.Dispose();
        _singleInstanceMutex?.ReleaseMutex();
        base.OnExit(e);
    }

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
