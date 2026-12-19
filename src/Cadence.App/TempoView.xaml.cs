using System.Windows.Controls;
using UserControl = System.Windows.Controls.UserControl;

namespace Cadence.App;

/// <summary>
/// Tempo view — the app's animated character (matches macOS CadenceUI/Tempo/TempoView.swift).
/// Shows the current tempo pose and water level. A simplified placeholder; the full animated
/// character canvas can be added later.
/// </summary>
public partial class TempoView : UserControl
{
    public TempoView()
    {
        InitializeComponent();
    }
}
