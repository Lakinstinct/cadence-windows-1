using System.Windows.Controls;
using UserControl = System.Windows.Controls.UserControl;

namespace Cadence.App;

/// <summary>
/// Settings view — profile, reminders, tickets, collectors, sounds, hotkey, backups, about.
/// Matches macOS CadenceUI/Settings/SettingsView.swift.
/// </summary>
public partial class SettingsView : UserControl
{
    public SettingsView()
    {
        InitializeComponent();
    }
}
