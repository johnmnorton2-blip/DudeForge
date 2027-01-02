# Source code guide

DudeForge is organized by responsibility. The 0.6.0 beta separates per-stat configuration from native hook sessions and the desktop controller.

## Desktop application

All app files live in `src/DudeForge/`. Keep them together when running the trainer.

| File | Responsibility |
|---|---|
| `DudeForge.cs` | Preferences, palettes, desktop controller, event handlers, presets, status and application entry point |
| `HookSession.cs` | Recruitment hook attachment, configuration and restoration |
| `CombatSession.cs` | Verified friendly combat-stat hook sessions (33 call sites) |
| `CombatProfile.cs` | 31 independent settings, master inheritance, shared attack-speed paths, caps and reset |
| `CashSession.cs` | Battle cash multiplier session |
| `MainWindow.xaml` | Main dashboard layout |
| `SettingsWindow.xaml` | Settings pages and controls |
| `Theme.xaml` | Shared styling and component templates |
| `DudeForge.ps1` | Local source compilation and WPF initialization |
| `Launch-DudeForge.vbs` | Hidden-console application launcher |
| `*.S`, `*.bin` | Native hook assembly and matching byte templates |
| `tests/` | Native simulation tests for recruitment, combat and cash; PowerShell test for profile settings |

## Project website

`docs/` contains the separate static GitHub Pages website, including its download bundle. `docs/config.js` is the maintainer's public repository and optional support-link configuration. An existing live config.js must be preserved during updates; config.example.js is supplied for new configurations. Neither file is required by or included in the desktop trainer.

## Verification

All three native test harnesses compiled and passed. The 33 original executable call contexts and 31 individual UI rows were checked. The new PowerShell profile test is included for Windows testing, but it has not been executed in the non-Windows build environment. The cash fix in v0.4.1 was user-confirmed in game; the cash and recruitment hook implementations are byte-identical. Full Windows and gameplay validation of v0.6.0 remains pending.
