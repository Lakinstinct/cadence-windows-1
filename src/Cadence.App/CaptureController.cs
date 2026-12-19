using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Cadence.App;

/// <summary>
/// Capture controller — the global hotkey that toggles the capture bar / floating panel.
/// Matches macOS CadenceApp hotkey handling (⌃⌥L / ⌃⇧C to open the panel).
/// </summary>
public sealed class CaptureController : IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private const int HotkeyId = 1;
    private const int ModControl = 0x0002;
    private const int ModShift = 0x0004;
    private const int VK_C = 0x43;

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private readonly IntPtr _hwnd;
    private readonly HwndSourceHook _hook;
    private bool _registered;

    public event Action? HotkeyPressed;

    public CaptureController(IntPtr hwnd)
    {
        _hwnd = hwnd;
        _hook = WndProc;
    }

    public void Register()
    {
        if (_registered) return;
        _registered = RegisterHotKey(_hwnd, HotkeyId, ModControl | ModShift, (uint)VK_C);
        if (_registered)
        {
            var source = PresentationSource.FromVisual(null) as HwndSource;
            // The hook is added on the window's HwndSource by the caller (App.xaml.cs)
        }
    }

    public void Unregister()
    {
        if (!_registered) return;
        UnregisterHotKey(_hwnd, HotkeyId);
        _registered = false;
    }

    /// <summary>
    /// Call this from the window's HwndSource.AddHook to receive hotkey messages.
    /// </summary>
    internal IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && wParam.ToInt32() == HotkeyId)
        {
            HotkeyPressed?.Invoke();
            handled = true;
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        Unregister();
    }
}
