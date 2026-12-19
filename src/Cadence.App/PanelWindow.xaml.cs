using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using UserControl = System.Windows.Controls.UserControl;
using System.Windows.Input;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using Cadence.Core;
using Cadence.Core.Store;
using Cadence.Core.Time;
using StoreDb = Cadence.Core.Store.Store;

namespace Cadence.App;

public partial class PanelWindow : Window
{
    private readonly StoreDb _store;
    private string _today => Cadence.Core.Time.LocalDate.Today();

    public class PlanItemViewModel
    {
        public string Description { get; set; } = string.Empty;
        public string? Ticket { get; set; }
        public bool Done { get; set; }
    }

    public class EntryItemViewModel
    {
        public string Time { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }

    public ObservableCollection<PlanItemViewModel> PlanItems { get; } = new();
    public ObservableCollection<EntryItemViewModel> EntryItems { get; } = new();

    public PanelWindow()
    {
        InitializeComponent();

        var dataDir = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Cadence");
        _store = new StoreDb(System.IO.Path.Combine(dataDir, "cadence.db"));

        PlanItemsList.ItemsSource = PlanItems;
        EntryItemsList.ItemsSource = EntryItems;

        Refresh();
    }

    private void Refresh()
    {
        PlanItems.Clear();
        EntryItems.Clear();

        var events = _store.ReadLedger(_today);
        var planEvents = events.Where(e => e.Kind == Cadence.Core.EntryKind.PlanTask).ToList();
        var activityEvents = events.Where(e => e.Kind == Cadence.Core.EntryKind.Activity).ToList();

        foreach (var evt in planEvents)
        {
            var payload = Cadence.Core.CanonicalJson.Deserialize<System.Text.Json.JsonElement>(evt.PayloadJson);
            PlanItems.Add(new PlanItemViewModel
            {
                Description = payload.TryGetProperty("description", out var d) ? d.GetString() ?? string.Empty : string.Empty,
                Ticket = payload.TryGetProperty("ticket", out var t) && t.ValueKind != System.Text.Json.JsonValueKind.Null ? t.GetString() : null,
                Done = payload.TryGetProperty("status", out var s) && s.GetString() == "done",
            });
        }

        foreach (var evt in activityEvents)
        {
            var payload = Cadence.Core.CanonicalJson.Deserialize<System.Text.Json.JsonElement>(evt.PayloadJson);
            EntryItems.Add(new EntryItemViewModel
            {
                Time = evt.OccurredAt.ToString("HH:mm"),
                Description = payload.TryGetProperty("description", out var d) ? d.GetString() ?? string.Empty : string.Empty,
            });
        }
    }

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
            DragMove();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Hide();
    }

    private void CaptureInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        var text = CaptureInput.Text.Trim();
        if (string.IsNullOrEmpty(text))
            return;

        var occurredAt = DateTimeOffset.UtcNow;
        var payload = new
        {
            description = text,
            origin = "self",
        };
        _store.AppendEvent(_today, occurredAt,
            new Cadence.Core.Store.Actor { Id = "user", Type = "user" },
            "activity.log",
            System.Text.Json.JsonSerializer.Serialize(payload),
            kind: Cadence.Core.EntryKind.Activity);

        CaptureInput.Text = string.Empty;
        Refresh();

        Cadence.App.SoundCues.CaptureSaved();
    }

    private void PlanButton_Click(object sender, RoutedEventArgs e)
    {
        // Quick plan entry from capture input
        var text = CaptureInput.Text.Trim();
        if (string.IsNullOrEmpty(text))
            return;

        var occurredAt = DateTimeOffset.UtcNow;
        var payload = new
        {
            description = text,
            day = _today,
            action = "plan_add",
        };
        _store.AppendEvent(_today, occurredAt,
            new Cadence.Core.Store.Actor { Id = "user", Type = "user" },
            "plan.add",
            System.Text.Json.JsonSerializer.Serialize(payload),
            kind: Cadence.Core.EntryKind.PlanTask);

        CaptureInput.Text = string.Empty;
        Refresh();
        Cadence.App.SoundCues.PlanSet();
    }

    private void SealButton_Click(object sender, RoutedEventArgs e)
    {
        var occurredAt = DateTimeOffset.UtcNow;
        _store.AppendEvent(_today, occurredAt,
            new Cadence.Core.Store.Actor { Id = "user", Type = "user" },
            "day.seal",
            System.Text.Json.JsonSerializer.Serialize(new { action = "seal", day = _today }),
            kind: Cadence.Core.EntryKind.DaySealed);

        Refresh();
        Cadence.App.SoundCues.DaySeal();
        Cadence.App.Notifications.Show("Cadence", "Day sealed — well done.");
    }

    private void DayOff_Click(object sender, RoutedEventArgs e)
    {
        System.Windows.Forms.MessageBox.Show("Day off: leave / sick / holiday — placeholder.", "Panel",
            System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Information);
    }

    private void OpenCadence_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        App.CurrentApp.ShowMainWindowPublic();
    }

    private void OpenInsights_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        App.CurrentApp.ShowMainWindowPublic();
        var mainWindow = System.Windows.Application.Current.Windows.OfType<WindowRoot>().FirstOrDefault();
        mainWindow?.NavigateTo("insights");
    }

    private void OpenRecap_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        App.CurrentApp.ShowMainWindowPublic();
        var mainWindow = System.Windows.Application.Current.Windows.OfType<WindowRoot>().FirstOrDefault();
        mainWindow?.NavigateTo("recap");
    }

    private void StandupButton_Click(object sender, RoutedEventArgs e)
    {
        var witness = Cadence.Core.Witness.Witness.Generate(_store.GetHeadHash());
        var events = _store.ReadLedger(_today);
        var text = $"Stand-up for {_today}\nEvents: {events.Count}\nWitness: {witness}";

        System.Windows.Clipboard.SetText(text);
        Cadence.App.Notifications.Show("Cadence", "Stand-up copied to clipboard.");
    }
}
