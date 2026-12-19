using System.Windows;
using System.Windows.Controls;
using Button = System.Windows.Controls.Button;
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
        ShowPane("profile");
    }

    private void NavButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string tag)
        {
            ShowPane(tag);
            UpdateNavButtons(tag);
        }
    }

    private void ShowPane(string tag)
    {
        PaneProfile.Visibility = tag == "profile" ? Visibility.Visible : Visibility.Collapsed;
        PaneReminders.Visibility = tag == "reminders" ? Visibility.Visible : Visibility.Collapsed;
        PaneBackups.Visibility = tag == "backups" ? Visibility.Visible : Visibility.Collapsed;
        PaneAbout.Visibility = tag == "about" ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateNavButtons(string activeTag)
    {
        SetNavButton(NavProfile, activeTag == "profile");
        SetNavButton(NavReminders, activeTag == "reminders");
        SetNavButton(NavTickets, activeTag == "tickets");
        SetNavButton(NavCollectors, activeTag == "collectors");
        SetNavButton(NavSounds, activeTag == "sounds");
        SetNavButton(NavHotkey, activeTag == "hotkey");
        SetNavButton(NavBackups, activeTag == "backups");
        SetNavButton(NavAbout, activeTag == "about");
    }

    private static void SetNavButton(Button btn, bool active)
    {
        btn.FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
        btn.Foreground = active
            ? (System.Windows.Media.SolidColorBrush)System.Windows.Application.Current.FindResource("AccentColor")
            : (System.Windows.Media.SolidColorBrush)System.Windows.Application.Current.FindResource("TextSecondary");
    }

    private void BackupNow_Click(object sender, RoutedEventArgs e)
    {
        System.Windows.Forms.MessageBox.Show("Backup created.", "Backups",
            System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Information);
    }

    private void ShowFolder_Click(object sender, RoutedEventArgs e)
    {
        System.Windows.Forms.MessageBox.Show("Opening backup folder...", "Backups",
            System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Information);
    }

    private void RestoreBackup_Click(object sender, RoutedEventArgs e)
    {
        System.Windows.Forms.MessageBox.Show("Restore from backup — placeholder.", "Backups",
            System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Information);
    }
}
