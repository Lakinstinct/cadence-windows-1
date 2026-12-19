using System.CommandLine;
using System.Text.Json;
using Cadence.Core;
using Cadence.Core.Store;
using Cadence.Core.Time;
using StoreDb = Cadence.Core.Store.Store;

namespace Cadence.Cli;

public static class Phase3Commands
{
    public static void Add(Command root)
    {
        // --- tray ---
        var trayCmd = new Command("tray", "Open the Cadence tray app (system tray + panel)");
        trayCmd.SetHandler(() =>
        {
            var app = new System.Windows.Application();
            var mainWin = new Cadence.App.MainWindow();
            var cadenceApp = new Cadence.App.App();
            cadenceApp.Run(mainWin);
        });
        root.AddCommand(trayCmd);

        // --- settings ---
        var settingsCmd = new Command("settings", "Open Cadence settings window");
        settingsCmd.SetHandler(() =>
        {
            var app = new System.Windows.Application();
            var settings = new Cadence.App.SettingsWindow();
            app.Run(settings);
        });
        root.AddCommand(settingsCmd);
    }
}
