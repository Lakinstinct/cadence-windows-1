using System.Windows;

namespace Cadence.App;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        WindowStyle = WindowStyle.None;
        ShowInTaskbar = false;
        Visibility = Visibility.Hidden;
        Width = 0;
        Height = 0;
    }
}
