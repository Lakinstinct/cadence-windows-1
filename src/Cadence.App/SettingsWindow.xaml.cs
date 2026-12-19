using System;
using System.Windows;
using MessageBox = System.Windows.MessageBox;
using Cadence.Core;
using Cadence.Core.Time;

namespace Cadence.App;

public partial class SettingsWindow : Window
{
    public string DataPath =>
        System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Cadence");

    public SettingsWindow()
    {
        InitializeComponent();
        StartupCheck.IsChecked = StartupManager.IsRegistered();
    }

    private void StartupCheck_Checked(object sender, RoutedEventArgs e)
    {
        StartupManager.Register();
    }

    private void StartupCheck_Unchecked(object sender, RoutedEventArgs e)
    {
        StartupManager.Unregister();
    }

    private void RunGitHub_Click(object sender, RoutedEventArgs e)
    {
        var day = Cadence.Core.Time.LocalDate.Today();
        try
        {
            var (exitCode, stdout, stderr) = Cadence.Core.Support.ProcessRunner.Run(
                "gh", $"pr list --search 'updated:{day}' --json number,title,url,state --limit 10");

            if (exitCode != 0)
            {
                MessageBox.Show($"GitHub collector not set up.\n\n{stderr}", "Cadence",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            MessageBox.Show($"GitHub collector ran successfully.\n\n{stdout}", "Cadence",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error: {ex.Message}", "Cadence",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
