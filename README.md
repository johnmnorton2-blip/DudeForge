# DudeForge

**Forge stronger dudes. Not bigger hordes.**

A customizable Windows desktop companion for *How Many Dudes?*, designed for ordinary offline single-player runs.

[Download v0.4.0 beta](docs/downloads/DudeForge-0.4.0-beta.zip) · [Checksum](docs/downloads/SHA256SUMS.txt) · [Setup and publishing guide](PUBLISHING.md) · [Source](src/DudeForge) · [Changelog](CHANGELOG.md)

## Features

| Control | Range / behavior |
|---|---|
| Performance mode | Normal (1×) recruitment to limit crowd growth |
| Combat power | Damage 1–1000×, effective durability 1–1000×, speed 1–10×, healing received 1–100× |
| Recruitment | Fixed, per-recruit random or timed random; 1–1000× |
| Timed random | Adjustable interval, default 45 seconds |
| Cash earnings | Independent 1–1000× multiplier for battle cash rewards |
| Appearance | Midnight and six other themes, custom accent, opacity, scale, resize, always on top |
| Convenience | Hidden-console desktop launcher, settings persistence, save snapshots, diagnostics |

## Installation

1. Extract the entire release ZIP to its own folder.
2. Open your legitimate copy of *How Many Dudes?* at the main menu.
3. Double-click `Launch-DudeForge.vbs` and choose **Attach to game**.
4. Begin an offline test run with Performance mode on: 10× damage, 5× effective durability, normal speed and healing. Start a fresh run to see the entity-count benefit.
5. Change settings using **Customize** or the gear. Disable Performance mode to use large recruitment multipliers.
6. Click **Detach / restore** before closing the manager. Restart the game to reset cached stats.

## Compatibility

64-bit Windows with Windows PowerShell 5.1, .NET Framework/WPF and Windows Script Host. The mod verifies the inspected game's executable SHA-256:

`817e0b069e197083a624a6f4998d0ee15c1c0b8f43a304eef125ca17e668578d`

**Beta notice:** Native hook simulation tests passed, but the new Windows UI and combat behavior need live game verification. Unknown executable versions are rejected. Use disposable runs, keep backups, and verify the results before depending on them. Durability changes damage reduction rather than displayed HP. Effects refresh with game stats; detaching does not undo already-cached values until refresh/restart. Performance gains vary. High attack speed or recruitment can still create lag.

See [the included manual](src/DudeForge/README.txt) for details, recovery and troubleshooting.

## Feedback and support

Open a GitHub issue for a bug report or feature request. Include your app version and a sanitized diagnostic log (no save files or personal information).

DudeForge is free to download. Optional tips can help support maintenance once the maintainer's Buy Me a Coffee page has been configured.

This project is independent and unaffiliated with the game developer. It contains no game executable, game assets or Steam bypass. Use it only with your own game in ordinary offline single-player runs, not Daily Dude or leaderboard runs.

Source is supplied for inspection; the maintainer should select an appropriate license before inviting reuse or contributions.
