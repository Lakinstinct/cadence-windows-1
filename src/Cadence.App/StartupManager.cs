using System;
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace Cadence.App;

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
            using var key = Registry.CurrentUser.OpenSubKey(RegistryKeyPath, writable: true);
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
            using var key = Registry.CurrentUser.OpenSubKey(RegistryKeyPath, writable: true);
            key?.DeleteValue(ValueName, false);
        }
        catch { /* best effort */ }
    }

    public static bool IsRegistered()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RegistryKeyPath, writable: false);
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
