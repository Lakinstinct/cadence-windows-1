using System.Windows.Controls;
using UserControl = System.Windows.Controls.UserControl;

namespace Cadence.App;

/// <summary>
/// Inbox view — failed envelopes and unparsed hook lines.
/// Matches macOS CadenceUI/Inbox/InboxView.swift + InboxModel/InboxContent.
/// </summary>
public partial class InboxView : UserControl
{
    public InboxView()
    {
        InitializeComponent();
    }
}
