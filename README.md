# DudeForge

<img src="docs/assets/weird-cheats.jpg" alt="Weird Cheats mascot" width="120" align="right" />

A project by **Weird Cheats** — custom game trainers and save editors.

**Forge stronger dudes. Not bigger hordes.**

A customizable Windows desktop companion for *How Many Dudes?*, designed for ordinary offline single-player runs.

[**Download v0.6.0 beta**](docs/downloads/DudeForge-0.6.0-beta.zip) · [Project website](https://johnmnorton2-blip.github.io/DudeForge/) · [SHA-256 checksum](docs/downloads/SHA256SUMS.txt) · [Changelog](CHANGELOG.md) · [Source guide](CODE-GUIDE.md)

## What's new in 0.6.0 beta

- **31 individual stat controls:** customize offense, defense, healing, movement and crowd control.
- **Master combat slider:** multiply inherited combat stats from 1× to 10×.
- **Independent overrides:** pin any supported stat to a custom multiplier; disable its override to inherit the master again.
- Extra DPS ability scaling, separate from ordinary attack damage.
- Saved settings, individual override toggles, clear overrides and reset all to 1×.
- Kept the existing recruitment, battle-cash and appearance controls, including the hidden-console launcher.

## Features

| Control | Range / behavior |
|---|---|
| Master combat power | 1–10×; friendly combat stats and player roster templates |
| Individual combat stats | 31 sliders with saved overrides; 33 mapped update paths |
| Performance mode | Normal 1× recruitment to limit crowd growth |
| Recruitment | Fixed, per-recruit random or timed random; 1–1000× |
| Timed random | Adjustable interval; default 45 seconds |
| Cash earnings | Independent 1–1000× multiplier for battle-wallet credits |
| Appearance | Midnight and six other themes, custom accent, opacity, scale, resize, always on top |
| Convenience | Hidden-console desktop launcher, settings persistence, save snapshots, diagnostics |

### Individual stat coverage

| Category | Controls |
|---|---|
| Offense | Attack power, attack speed, extra DPS ability scaling, cleave, cleave damage down, crit chance, crit damage, piercing, miss chance |
| Defense | Max HP, toughness, block, evasion, deflection, crit avoidance, crit exposure, crit vulnerability, general damage vulnerability |
| Healing and recovery | Lifesteal, regeneration, healing received, healing resistance, knockout rounds |
| Mobility and crowd control | Run speed, stun resistance, taunt resistance, throw chance, throw targets, throw resistance, thrown cooldown, size |

The sliders represent positive effectiveness, not raw stat values. Harmful penalties decrease when their multiplier increases. Probabilities use bounded scaling; zero-valued bonuses generally stay zero. Size is capped at 2×. General damage vulnerability is supported; a distinct visual-scale vulnerability stat has not been reliably isolated. Max HP requires template recalculation. Extra DPS ability scaling defaults to 1×, and is an additional multiplier on the calculated value used by abilities, not an independent multiplier on normal attacks.

## Installation

1. **Close any older DudeForge version and completely restart the game.**
2. Extract the entire release ZIP to its own folder. Keep all files together.
3. Open your legitimate copy of *How Many Dudes?* at the main menu.
4. Double-click `Launch-DudeForge.vbs`. Enable Combat power, select **Attach to game**, and start a disposable offline test run.
5. Click **Individual stats**, check **Override** beside a stat, and adjust its slider. Overrides replace the master, rather than stacking on it.
6. Leave Performance mode enabled if you want to avoid additional recruits. Disable it to use larger recruitment multipliers.
7. Click **Detach / restore** before closing. Restart the game to clear cached combat stats.

### Suggested low-entity configuration

Set the master to 1×, enable individual attack power (5×) and Max HP (5×) overrides, leave speed, cleave and size at 1×, and keep Performance mode enabled. Increase cautiously after testing. This is a suggested configuration, not a guaranteed performance result.

## Compatibility and verification

Requires 64-bit Windows, Windows PowerShell 5.1, .NET Framework/WPF and Windows Script Host. No additional mod loader is required.

Supported executable SHA-256:

`817e0b069e197083a624a6f4998d0ee15c1c0b8f43a304eef125ca17e668578d`

**Pre-release status:** All three native hook simulations passed, and all 33 combat call contexts were checked against the supported executable. The normal battle cash multiplier was confirmed in-game on v0.4.1; its hook and the recruitment hook remain unchanged. The new Windows UI/profile integration and live combat gameplay have not been tested in Windows. Test on disposable saves before relying on this version. Unknown executable versions are rejected. No game files are modified on disk. Temporary stat changes may remain cached until refresh or restart. High attack speed, cleave, throwing and recruitment may increase lag.

See [the included manual](src/DudeForge/README.txt) for recovery, detailed scaling and troubleshooting.

## Feedback and support

- [Report a bug or suggest a feature](https://github.com/johnmnorton2-blip/DudeForge/issues/new/choose). Include your version, steps to reproduce and sanitized diagnostics.
- [☕ Buy Weird Cheats a coffee](https://buymeacoffee.com/johnmnortoh). Optional tips support future projects, including the upcoming GTA save editor. Downloads remain free.

DudeForge is independent and unaffiliated with the game developer. Contains no game executable, game assets, private saves or Steam bypass. Use only with your own game in ordinary offline single-player runs, not Daily Dude or leaderboard runs.

Source is provided for inspection. The maintainer should select an appropriate license before inviting reuse or contributions.
