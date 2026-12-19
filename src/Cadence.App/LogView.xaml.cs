using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows.Controls;
using UserControl = System.Windows.Controls.UserControl;
using System.Windows.Media;
using Cadence.Core;
using Cadence.Core.Store;
using StoreDb = Cadence.Core.Store.Store;

namespace Cadence.App;

public sealed class LogEntryViewModel
{
    public string Day { get; set; } = string.Empty;
    public string Time { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Origin { get; set; } = string.Empty;
}

/// <summary>
/// Log view — browse all entries with filtering.
/// Matches macOS CadenceUI/Log/LogView.swift + LogModel/LogContent/LogLine.
/// </summary>
public partial class LogView : UserControl
{
    private readonly StoreDb _store;

    public LogView(StoreDb store)
    {
        InitializeComponent();
        _store = store;
        Refresh();
    }

    public void Refresh()
    {
        var allEvents = _store.ReadLedger(); // all days
        var vms = new List<LogEntryViewModel>();
        foreach (var evt in allEvents.OrderByDescending(e => e.OccurredAt))
        {
            var payload = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(evt.PayloadJson);
            vms.Add(new LogEntryViewModel
            {
                Day = evt.Day,
                Time = evt.OccurredAt.ToString("HH:mm"),
                Description = payload.TryGetProperty("description", out var d) ? d.GetString() ?? string.Empty : string.Empty,
                Origin = evt.Origin.ToString(),
            });
        }
        LogEntries.ItemsSource = vms;
    }

    private void ExportProof_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        // Open a save file dialog
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Title = "Export Proof",
            FileName = $"cadence-proof-{DateTime.UtcNow:yyyy-MM-dd}.json",
            DefaultExt = ".json",
            Filter = "JSON files (*.json)|*.json",
        };
        if (dlg.ShowDialog() == true)
        {
            var from = DateTime.UtcNow.AddDays(-30).ToString("yyyy-MM-dd");
            var to = DateTime.UtcNow.ToString("yyyy-MM-dd");

            using var store = _store;
            var exporter = new Cadence.Core.Proof.ProofExport();
            var allEvents = new System.Collections.Generic.List<Cadence.Core.LedgerEvent>();
            var fromDate = DateTime.Parse(from);
            var toDate = DateTime.Parse(to);
            for (var d = fromDate; d <= toDate; d = d.AddDays(1))
            {
                allEvents.AddRange(store.ReadLedger(d.ToString("yyyy-MM-dd")));
            }

            var proofJson = exporter.Export(allEvents, from, to);
            File.WriteAllText(dlg.FileName, proofJson);
        }
    }
}
