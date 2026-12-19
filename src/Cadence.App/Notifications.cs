using System;
using System.Drawing;
using System.Windows.Forms;

namespace Cadence.App;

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
            using var icon = new NotifyIcon
            {
                Visible = true,
                Icon = SystemIcons.Application,
            };
            icon.ShowBalloonTip(5000, title, body, ToolTipIcon.Info);
        }
        catch { /* best effort */ }
    }
}
