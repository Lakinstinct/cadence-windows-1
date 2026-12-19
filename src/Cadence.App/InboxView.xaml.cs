using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Controls;
using UserControl = System.Windows.Controls.UserControl;
using Cadence.Core;
using Cadence.Core.Day;
using Cadence.Core.Model;
using Cadence.Core.Store;
using Cadence.Core.Time;
using StoreDb = Cadence.Core.Store.Store;

namespace Cadence.App;

/// <summary>
/// View-model for one inbox entry row.
/// </summary>
public sealed class InboxEntryViewModel
{
    public string Title { get; set; } = string.Empty;
    public string Line { get; set; } = string.Empty;
    public string Origin { get; set; } = string.Empty;
    public string FamilyColor { get; set; } = "#8E8E93";
}

/// <summary>
/// Inbox view — proposed entries waiting for accept or dismiss.
/// Matches macOS CadenceUI/Inbox/InboxView.swift + InboxScreen.
/// </summary>
public partial class InboxView : UserControl
{
    private readonly StoreDb _store;

    public InboxView(StoreDb store)
    {
        InitializeComponent();
        _store = store;
        Refresh();
    }

    public void Refresh()
    {
        var now = DateTimeOffset.UtcNow;
        var context = DayContextReader.Read(_store, null, now);
        var entries = context.Found.Where(e => e.Status == EntryStatus.Proposed).ToList();

        InboxItems.ItemsSource = entries.Select(e => new InboxEntryViewModel
        {
            Title = e.Description,
            Line = $"Proposed by {e.Origin} · {e.Day}",
            Origin = e.Origin.ToString(),
            FamilyColor = FamilyColor(e.Family),
        }).ToList();
    }

    private static string FamilyColor(Cadence.Core.Family family)
    {
        return family switch
        {
            Cadence.Core.Family.Delivery => "#22C98A",
            Cadence.Core.Family.Review => "#5B93FF",
            Cadence.Core.Family.Initiative => "#FF8438",
            Cadence.Core.Family.Ownership => "#FFBE16",
            Cadence.Core.Family.Leadership => "#FF5FA2",
            Cadence.Core.Family.Ai => "#8A66FF",
            _ => "#8E8E93",
        };
    }
}
