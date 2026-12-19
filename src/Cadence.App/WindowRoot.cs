using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Button = System.Windows.Controls.Button;
using UserControl = System.Windows.Controls.UserControl;
using System.Windows.Input;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using Cadence.Core;
using Cadence.Core.Store;
using Cadence.Core.Time;
using StoreDb = Cadence.Core.Store.Store;

namespace Cadence.App;

/// <summary>
/// Main window shell — navigation sidebar + content area.
/// Matches macOS CadenceUI/Window/WindowRoot.swift + WindowSections.swift.
/// </summary>
public partial class WindowRoot : Window
{
    private readonly StoreDb _store;
    private UserControl? _currentView;

    public WindowRoot()
    {
        InitializeComponent();

        var dataDir = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Cadence");
        _store = new StoreDb(System.IO.Path.Combine(dataDir, "cadence.db"));

        // Default to Today view
        NavigateTo("today");
    }

    private void NavigateTo(string section)
    {
        // Clear content
        ContentArea.Content = null;

        // Update nav button states
        foreach (var btn in NavPanel.Children.OfType<Button>())
        {
            btn.IsEnabled = btn.Tag?.ToString() != section;
        }

        _currentView = section switch
        {
            "today" => new TodayView(_store),
            "log" => new LogView(_store),
            "insights" => new InsightsView(_store),
            "proof" => new ProofView(_store),
            "recap" => new RecapView(_store),
            "inbox" => new InboxView(_store),
            "settings" => new SettingsView(),
            _ => new TodayView(_store),
        };

        if (_currentView != null)
            ContentArea.Content = _currentView;
    }

    private void NavToday_Click(object sender, RoutedEventArgs e) => NavigateTo("today");
    private void NavLog_Click(object sender, RoutedEventArgs e) => NavigateTo("log");
    private void NavInsights_Click(object sender, RoutedEventArgs e) => NavigateTo("insights");
    private void NavProof_Click(object sender, RoutedEventArgs e) => NavigateTo("proof");
    private void NavRecap_Click(object sender, RoutedEventArgs e) => NavigateTo("recap");
    private void NavInbox_Click(object sender, RoutedEventArgs e) => NavigateTo("inbox");
    private void NavSettings_Click(object sender, RoutedEventArgs e) => NavigateTo("settings");

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        // Global hotkey: Ctrl+Shift+C from App.xaml.cs also works here
        if (e.Key == Key.Escape)
        {
            // Escape closes panel if open, or minimizes
            Hide();
        }
    }
}

/// <summary>
/// Navigation button definition.
/// Matches macOS CadenceUI/Window/WindowSections.swift structure.
/// </summary>
public sealed class NavItem
{
    public string Section { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
}

/// <summary>
/// Issue banner — shows at top of sections when there's a problem.
/// Matches macOS CadenceUI/Window/IssueBanner.swift.
/// </summary>
public sealed class IssueBanner
{
    public string Message { get; set; } = string.Empty;
    public bool IsVisible { get; set; }
    public string Severity { get; set; } = "info"; // info, warn, error
}

/// <summary>
/// App preferences — user settings.
/// Matches macOS CadenceUI/Settings/AppPreferences.swift.
/// </summary>
public sealed class AppPreferences
{
    public bool OpenAtLogin { get; set; }
    public string ReminderTime { get; set; } = "17:30";
    public string TicketPattern { get; set; } = "ACME-\\d{6}";
    public bool RemindersEnabled { get; set; } = true;
    public string DataPath { get; set; } = string.Empty;
}