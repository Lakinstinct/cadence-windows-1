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
        // GUI commands (tray, settings) live in Cadence.App (WPF), not the headless CLI.
        // The WPF app starts its tray icon automatically on launch.
    }
}
