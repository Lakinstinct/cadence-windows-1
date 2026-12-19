using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using UserControl = System.Windows.Controls.UserControl;
using MessageBox = System.Windows.MessageBox;
using Cadence.Core.Proof;
using Cadence.Core.Store;
using StoreDb = Cadence.Core.Store.Store;

namespace Cadence.App;

/// <summary>
/// Proof view — generate and verify proof files.
/// Matches macOS CadenceUI/Proof/ProofView.swift + ProofModel/ProofReader/ProofCopy.
/// </summary>
public partial class ProofView : UserControl
{
    private readonly StoreDb _store;

    public ProofView()
    {
        InitializeComponent();
        var dataDir = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Cadence");
        _store = new StoreDb(System.IO.Path.Combine(dataDir, "cadence.db"));

        // Default to last 30 days
        ProofTo.SelectedDate = DateTime.Today;
        ProofFrom.SelectedDate = DateTime.Today.AddDays(-30);
    }

    private void GenerateProof_Click(object sender, RoutedEventArgs e)
    {
        if (!ProofFrom.SelectedDate.HasValue || !ProofTo.SelectedDate.HasValue)
            return;

        var from = ProofFrom.SelectedDate.Value.ToString("yyyy-MM-dd");
        var to = ProofTo.SelectedDate.Value.ToString("yyyy-MM-dd");

        var allEvents = new System.Collections.Generic.List<Cadence.Core.LedgerEvent>();
        var fromDate = DateTime.Parse(from);
        var toDate = DateTime.Parse(to);
        for (var d = fromDate; d <= toDate; d = d.AddDays(1))
        {
            allEvents.AddRange(_store.ReadLedger(d.ToString("yyyy-MM-dd")));
        }

        var exporter = new ProofExport();
        var proofJson = exporter.Export(allEvents, from, to);
        ProofOutput.Text = proofJson;
    }

    private void VerifyProof_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(ProofOutput.Text))
            return;

        var exporter = new ProofExport();
        var valid = exporter.Verify(ProofOutput.Text);
        MessageBox.Show(valid ? "Proof chain is valid." : "Proof chain is INVALID — tampered!",
            "Proof Verification", MessageBoxButton.OK,
            valid ? MessageBoxImage.Information : MessageBoxImage.Warning);
    }

    private void SaveProof_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(ProofOutput.Text))
            return;

        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Title = "Save Proof File",
            FileName = $"cadence-proof-{DateTime.UtcNow:yyyy-MM-dd}.json",
            DefaultExt = ".json",
            Filter = "JSON files (*.json)|*.json",
        };
        if (dlg.ShowDialog() == true)
        {
            File.WriteAllText(dlg.FileName, ProofOutput.Text);
        }
    }
}
