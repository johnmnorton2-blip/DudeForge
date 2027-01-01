# Source code guide

DudeForge is organized by responsibility. The 0.4.0 beta formatting refresh improves indentation, method layout, section headings, and markup readability. It does not introduce new gameplay features.

## Desktop application

All app files live in `src/DudeForge/`. Keep them together when running the trainer.

| File | Responsibility |
|---|---|
| `DudeForge.cs` | Preferences, palettes, desktop controller, event handlers, presets, status and application entry point |
| `HookSession.cs` | Recruitment hook attachment, configuration and restoration |
| `CombatSession.cs` | Friendly combat-stat multiplier session |
| `CashSession.cs` | Battle cash multiplier session |
| `MainWindow.xaml` | Main dashboard layout |
| `SettingsWindow.xaml` | Settings pages and controls |
| `Theme.xaml` | Shared styling and component templates |
| `DudeForge.ps1` | Local source compilation and WPF initialization |
| `Launch-DudeForge.vbs` | Hidden-console application launcher |
| `*.S`, `*.bin` | Native hook assembly and matching byte templates |
| `tests/` | Native simulation tests for recruitment, combat and cash |

## Project website

`docs/` contains the separate static GitHub Pages website, including its download bundle. `docs/config.js` is the maintainer's public repository and optional support-link configuration. That file is not required by or included in the desktop trainer.

## Verification

The formatting refresh retains the same C and C# program tokens, original native hook binaries, and XAML control names and attributes. The three native test harnesses were compiled and run successfully. Live Windows validation of the 0.4.0 beta remains pending.
