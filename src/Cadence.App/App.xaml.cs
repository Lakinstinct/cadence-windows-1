using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Forms;
using Cadence.Core;
using Cadence.Core.Store;
using Cadence.Core.Time;
using StoreDb = Cadence.Core.Store.Store;
using Cadence.Core.Support;
using Cadence.MCP;

namespace Cadence.App;

/// <summary>
/// Cadence application entry point.
/// System tray icon + global hotkey + hidden main window.
/// Matches macOS CadenceApp: status item, panel, hotkeys, sounds, login item.
/// </summary>
public partial class App : Application
{
    private NotifyIcon _trayIcon = null!;
    private ContextMenuStrip _trayMenu = null!;
    private PanelWindow? _panelWindow;
    private SettingsWindow? _settingsWindow;
    private readonly Mutex _singleInstanceMutex;
    private const string MutexName = "Cadence-App-SingleInstance";

    // Win32 global hotkey
    private const int WM_HOTKEY = 0x0312;
    private const int HotkeyId = 1;
    private const int ModNone = 0x0000;
    private const int ModAlt = 0x0001;
    private const int ModControl = 0x0002;
    private const int ModShift = 0x0004;
    private const int ModWin = 0x0008;
    private const int VK_C = 0x43;

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    public App()
    {
        _singleInstanceMutex = new Mutex(true, MutexName, out var createdNew);
        if (!createdNew)
        {
            // Another instance is already running — bring it to foreground instead of starting new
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

        // Register global hotkey: Ctrl+Shift+C to toggle panel
        var helper = new WindowInteropHelper(MainWindow);
        RegisterHotKey(helper.Handle, HotkeyId, ModControl | ModShift, (uint)VK_C);

        // Hook window message pump for hotkey
        MainWindow.Loaded += (s, args) =>
        {
            var source = System.Windows.PresentationSource.FromVisual(MainWindow) as System.Windows.Interop.HwndSource;
            source?.AddHook(WndProc);
        };

        // Create system tray icon
        CreateTrayIcon();

        // Register for startup
        StartupManager.Register();

        // Start collector agent via Task Scheduler
        TaskSchedulerAgent.EnsureScheduled();

        // Show panel on first run
        ShowPanel();
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && wParam.ToInt32() == HotkeyId)
        {
            TogglePanel();
            handled = true;
        }
        return IntPtr.Zero;
    }

    private void CreateTrayIcon()
    {
        _trayMenu = new ContextMenuStrip();
        _trayMenu.Items.Add("Open Cadence", null, (s, e) => ShowPanel());
        _trayMenu.Items.Add("Settings", null, (s, e) => ShowSettings());
        _trayMenu.Items.Add("-");
        _trayMenu.Items.Add("Exit", null, (s, e) => ShutdownApp());

        _trayIcon = new NotifyIcon
        {
            Text = "Cadence",
            Icon = System.Drawing.SystemIcons.Application,
            Visible = true,
            ContextMenuStrip = _trayMenu,
        };

        _trayIcon.DoubleClick += (s, e) => ShowPanel();
    }

    private void ShowPanel()
    {
        if (_panelWindow == null || !_panelWindow.IsLoaded)
        {
            _panelWindow = new PanelWindow();
            _panelWindow.Closed += (s, e) => _panelWindow = null;
        }

        // Position near tray (bottom-right of screen)
        var screen = System.Windows.Forms.Screen.PrimaryScreen;
        if (screen != null)
        {
            var workingArea = screen.WorkingArea;
            _panelWindow.Left = workingArea.Right - _panelWindow.Width - 20;
            _panelWindow.Top = workingArea.Bottom - _panelWindow.Height - 20;
        }

        _panelWindow.Show();
        _panelWindow.Activate();
    }

    private void TogglePanel()
    {
        if (_panelWindow != null && _panelWindow.IsLoaded && _panelWindow.Visibility == Visibility.Visible)
        {
            _panelWindow.Hide();
        }
        else
        {
            ShowPanel();
        }
    }

    private void ShowSettings()
    {
        if (_settingsWindow == null || !_settingsWindow.IsLoaded)
        {
            _settingsWindow = new SettingsWindow();
            _settingsWindow.Closed += (s, e) => _settingsWindow = null;
        }
        _settingsWindow.Show();
        _settingsWindow.Activate();
    }

    private void ShutdownApp()
    {
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        _panelWindow?.Close();
        _settingsWindow?.Close();
        Current.Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            UnregisterHotKey(new WindowInteropHelper(MainWindow).Handle, HotkeyId);
        }
        catch { /* best effort */ }

        _trayIcon?.Dispose();
        _singleInstanceMutex?.ReleaseMutex();
        base.OnExit(e);
    }
}

/// <summary>
/// Startup registration — adds Cadence to Windows startup.
/// Matches macOS CadenceApp.LoginItems (open at login).
/// </summary>
public static class StartupManager
{
    private const string RegistryKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "Cadence";

    public static void Register()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RegistryKeyPath, writable: true);
            if (key == null)
                return;

            var exePath = Process.GetCurrentProcess().MainModule?.FileName;
            if (string.IsNullOrEmpty(exePath))
                return;

            key.SetValue(ValueName, $"\"{exePath}\"");
        }
        catch { /* best effort — startup is optional */ }
    }

    public static void Unregister()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RegistryKeyPath, writable: true);
            key?.DeleteValue(ValueName, false);
        }
        catch { /* best effort */ }
    }

    public static bool IsRegistered()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RegistryKeyPath, writable: false);
            if (key == null)
                return false;
            return key.GetValue(ValueName) != null;
        }
        catch
        {
            return false;
        }
    }
}

/// <summary>
/// Task Scheduler agent — runs collectors every 15 minutes, at login, and on job drop.
/// Matches macOS CadenceApp: launchd user agent running `cadence collect run --due`.
/// </summary>
public static class TaskSchedulerAgent
{
    private const string TaskName = "CadenceCollectorAgent";

    public static void EnsureScheduled()
    {
        try
        {
            var exePath = Process.GetCurrentProcess().MainModule?.FileName;
            if (string.IsNullOrEmpty(exePath))
                return;

            // Create/delete the scheduled task using schtasks.exe
            // Run every 15 minutes, at user login
            var createArgs = $@"/CREATE /TN ""{TaskName}"" /TR ""{exePath} collect run --due"" /SC MINUTE /MO 15 /RL LIMITED /F";

            var (exitCode, _, stderr) = ProcessRunner.Run("schtasks", createArgs);
            if (exitCode != 0)
            {
                Console.WriteLine($"Task Scheduler: failed to create task ({stderr})");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Task Scheduler: {ex.Message}");
        }
    }

    public static void Remove()
    {
        try
        {
            var args = $@"/DELETE /TN ""{TaskName}"" /F";
            ProcessRunner.Run("schtasks", args);
        }
        catch { /* best effort */ }
    }
}

/// <summary>
/// Windows toast notifications.
/// Matches macOS CadenceApp.Notifications (native macOS notifications).
/// </summary>
public static class Notifications
{
    public static void Show(string title, string body)
    {
        try
        {
            // Use Windows Forms NotifyIcon for simple balloon toast
            using var icon = new NotifyIcon
            {
                Visible = true,
                Icon = System.Drawing.SystemIcons.Application,
            };
            icon.ShowBalloonTip(5000, title, body, ToolTipIcon.Info);
        }
        catch { /* best effort */ }
    }
}

/// <summary>
/// Sound cues — plays .wav files for key moments.
/// Matches macOS CadenceApp.SoundCues (.caf sounds converted to .wav).
/// </summary>
public static class SoundCues
{
    private static readonly string SoundsDir =
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Cadence", "sounds");

    public static void Play(string name)
    {
        try
        {
            var path = Path.Combine(SoundsDir, $"{name}.wav");
            if (!File.Exists(path))
                return;

            using var player = new System.Media.SoundPlayer(path);
            player.Play();
        }
        catch { /* best effort — sound is optional */ }
    }

    public static void DayStart() => Play("day.start");
    public static void PlanSet() => Play("plan.committed");
    public static void DaySeal() => Play("ring.closed");
    public static void StreakMilestone() => Play("streak.milestone");
    public static void AgentLogged() => Play("agent.logged");
    public static void CaptureSaved() => Play("capture.saved");
}
