# Cadence for Windows

A native Windows port of the macOS Cadence work-log application. Built with **WPF (.NET 9)**, **SQLite**, and **C#**. Local-only by design — nothing leaves your machine.

[![Build Status](https://github.com/lakshanmodules/cadence-windows/actions/workflows/dotnet.yml/badge.svg)](https://github.com/lakshanmodules/cadence-windows/actions/workflows/dotnet.yml)
[![.NET 9](https://img.shields.io/badge/.NET-9.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![WPF](https://img.shields.io/badge/UI-WPF-blue?logo=windows)](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

---

## Screenshots

Below are preview mockups of the Windows UI. Replace `docs/screenshots/*.png` with real captures once the app is built and running.

| Today View | Log View | Insights View |
|:---:|:---:|:---:|
| ![Today](docs/screenshots/today.png) | ![Log](docs/screenshots/log.png) | ![Insights](docs/screenshots/insights.png) |

| Proof View | Recap View | Inbox View |
|:---:|:---:|:---:|
| ![Proof](docs/screenshots/proof.png) | ![Recap](docs/screenshots/recap.png) | ![Inbox](docs/screenshots/inbox.png) |

| Settings View | Panel (floating) |
|:---:|:---:|
| ![Settings](docs/screenshots/settings.png) | ![Panel](docs/screenshots/panel.png) |

> 📸 **Real screenshots needed:** The images above are placeholders. Build the app (`dotnet build -c Release`), run it, and capture each view at 100%, 125%, 150%, 175%, and 200% scaling in both light and dark themes. Save them to `docs/screenshots/` and update the links above. See **UI Parity** below for the full view inventory.

---

## Overview

Cadence is a local-first work-log application originally built for macOS (Swift/SwiftUI). This is a complete rewrite as a native Windows desktop application using WPF and .NET 9 LTS.

**Design philosophy:**
- **Local-only:** Your data stays on your machine in `%LOCALAPPDATA%\Cadence\cadence.db`. No cloud, no telemetry, no WebView2/Electron/Chromium.
- **Design-token faithful:** All colors, typography, spacing, motion, and symbols are ported from the macOS design system (`CadenceColor`, `CadenceType`, `CadenceSpace`, `CadenceMotion`, `CadenceMarkTokens`, `CadenceSymbols`).
- **Parity-tracked:** Every macOS SwiftUI file is mapped to a WPF equivalent in `UI-PARITY.csv` and `UI-INVENTORY.md`.

## What's Included

| Component | Project | Target | Purpose |
|:---|:---|:---|:---|
| **Cadence.Core** | `src/Cadence.Core` | net9.0 | Store, ledger, journal, collectors, proof, witnesses, CLI commands |
| **Cadence.Cli** | `src/Cadence.Cli` | net9.0 | `cadence.exe` — terminal command parity with macOS |
| **Cadence.App** | `src/Cadence.App` | net9.0-windows (WPF) | Native Windows UI — Today, Log, Insights, Proof, Recap, Inbox, Settings, Panel |
| **Cadence.MCP** | `src/Cadence.MCP` | net9.0 | Model Context Protocol server |
| **Cadence.Core.Tests** | `src/Cadence.Core.Tests` | net9.0 | 34 unit tests |

## Screens

| Screen | macOS Source | WPF File | Status |
|:---|:---|:---|:---|
| Today | `TodayView.swift` | `TodayView.xaml` | ✅ Ported |
| Log | `LogView.swift` | `LogView.xaml` | ✅ Ported |
| Insights | `InsightsView.swift` | `InsightsView.xaml` | ✅ Ported |
| Proof | `ProofView.swift` | `ProofView.xaml` | ✅ Ported |
| Recap | `RecapView.swift` | `RecapView.xaml` | ✅ Ported |
| Inbox | `InboxView.swift` | `InboxView.xaml` | ✅ Ported |
| Settings | `SettingsView.swift` | `SettingsView.xaml` | ✅ Ported |
| Panel (floating) | `PanelView.swift` | `PanelWindow.xaml` | ✅ Ported |
| Tempo | `TempoView.swift` | `TempoView.xaml` | ⚠️ Placeholder |
| WindowRoot | `WindowRoot.swift` | `WindowRoot.xaml` | ✅ Ported |

Full inventory with per-file status: [`UI-PARITY.csv`](UI-PARITY.csv) · Summary: [`UI-INVENTORY.md`](UI-INVENTORY.md)

## CLI Commands

The CLI (`cadence.exe`) mirrors macOS command names exactly:

```
cadence demo seed        # Seed demo data into the local store
cadence today            # Show today's log entries
cadence backup run       # Create a backup of the SQLite database
cadence collect run      # Run collectors
```

See `src/Cadence.Cli/Phase1Commands.cs`, `Phase2Commands.cs`, `Phase3Commands.cs` for the full command list.

## Quick Start

### Prerequisites

- Windows 10/11
- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) (LTS)

### Build

```bash
# Clone the repo
git clone https://github.com/lakshanmodules/cadence-windows.git
cd cadence-windows

# Build (Release)
dotnet build Cadence-Windows.sln -c Release

# Run tests
dotnet test Cadence-Windows.sln -c Release

# Run the CLI
dotnet run --project src/Cadence.Cli -- demo seed
dotnet run --project src/Cadence.Cli -- today
```

### Run the WPF App

```bash
dotnet run --project src/Cadence.App -c Release
```

The app launches to **TodayView**. Use the sidebar to navigate between Log, Insights, Proof, Recap, Inbox, and Settings. The floating panel can be toggled with **Ctrl+Shift+C**.

### CI / GitHub Actions

Builds and tests run automatically on every push to `main` via `.github/workflows/dotnet.yml` (windows-latest, .NET 9.x). No local compilation is required — CI handles all builds.

## Data Location

All data is stored locally under:

```
%LOCALAPPDATA%\Cadence\
  cadence.db      # SQLite work-log database
  sounds/         # .wav sound cues
```

Nothing is sent over the network. Backups are managed through the `backup` CLI commands.

## Design Tokens

All visual values come from the macOS design system, ported to WPF resource dictionaries:

| Token File | WPF Dictionary |
|:---|:---|
| `CadenceColor.swift` | `Tokens/Colors.xaml` (dark + light) |
| `CadenceType.swift` | `Tokens/Typography.xaml` |
| `CadenceSpace.swift` | `Tokens/Spacing.xaml` |
| `CadenceMotion.swift` | `Tokens/Motion.xaml` |
| `CadenceMarkTokens.swift` | `Tokens/Marks.xaml` |
| `CadenceSymbols.swift` | `Tokens/Symbols.xaml` |
| `TokenSheet.swift` | `Tokens/TokenSheet.xaml` (merged) |

No hard-coded colors, font sizes, or pixel values exist in any view file — everything resolves through `StaticResource` token keys.

## Roadmap

| Phase | Objective | Status |
|:---|:---|:---|
| Phase 0 | UI inventory from macOS file tree | ✅ Complete |
| Phase 1 | Design tokens (Colors, Type, Space, Motion, Marks, Symbols) | ✅ Complete |
| Phase 2 | Application shell (WindowRoot, PanelController, CaptureController, StatusItem, LoginItems, Housekeeping, Notifications) | 🔲 Next |
| Phase 3 | Sub-components (TodayHero, TodayBandView, DayBrowser, LogSection, etc.) | 🔲 Planned |
| Phase 4 | Screens — one at a time, every state wired | 🔲 Planned |
| Phase 5 | First-run wizard, sound cues, store schema, backup CLI, xUnit tests (140+) | 🔲 Planned |
| Phase 6 | Visual verification — side-by-side screenshots at 5 scalings × 2 themes | 🔲 Planned |

## Contributing

1. Fork the repo
2. Create a feature branch (`git checkout -b feature/your-feature`)
3. Build and test locally (`dotnet build -c Release && dotnet test`)
4. Commit with a descriptive message
5. Open a Pull Request

See the [parity plan](UI-PARITY.csv) for the view porting order and per-file status.

## License

MIT License — see [LICENSE](LICENSE) for details.

---

*Cadence for Windows — a native, local-only port of the macOS Cadence work-log app. Built with .NET 9 and WPF.*
