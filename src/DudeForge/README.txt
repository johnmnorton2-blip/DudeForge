DudeForge v0.4.0 beta
A standalone Windows companion for How Many Dudes?
====================================================

QUICK START
1. Extract the entire ZIP into its own folder, not the game folder.
2. Launch your own legitimate copy of How Many Dudes? normally. Stay at
   the main menu or a stable screen. Use an ordinary offline single-player
   run only, never Daily Dude or leaderboard runs.
3. Double-click Launch-DudeForge.vbs. It opens the WPF application with
   hidden Windows PowerShell; no persistent Command Prompt is needed.
4. Leave Performance mode on for normal recruitment, 10x damage,
   5x effective durability, normal attack speed and healing. Click
   Attach to game, then start a fresh test run to check the effects.
5. Click Customize or the gear icon to change combat, recruitment,
   cash and appearance. The cash multiplier is independently optional.
6. Detach / restore before closing. Exiting the game clears its in-memory
   modifications. Restart the game to reset any previously cached stats.

FEATURES
- Performance mode overrides recruitment to 1x without deleting any units.
  It is intended to limit entity growth, not guarantee an FPS increase.
- Friendly combat power: damage 1–1000x, effective durability 1–1000x,
  attack speed 1–10x, and healing received 1–100x. Durability adjusts
  damage reduction (toughness), not displayed maximum HP. Special damage
  may behave differently. Values apply at the game's next stat refresh.
  High attack speed can add projectile load, so 1x is recommended.
- Recruitment: fixed, random per recruit, or timed random; 1–1000x,
  configurable reroll interval (1–3600 seconds, default 45). Turn off
  Performance mode to use multipliers >1. High counts can cause lag.
- Battle cash rewards: independently adjustable 1–1000x; does not change
  shop prices or Dude Coins. Default disabled.
- Midnight styling, six additional themes, custom accent, window and
  card opacity, scale, resizable windows and always-on-top.
- Save snapshots on attach by default; copyable diagnostics.

COMPATIBILITY AND LIMITATIONS
- 64-bit Windows with Windows PowerShell 5.1, .NET Framework/WPF and
  Windows Script Host (VBScript); no additional mod loader required.
- Only the specific inspected executable is supported:
  SHA-256 817e0b069e197083a624a6f4998d0ee15c1c0b8f43a304eef125ca17e668578d
- A hash and original-call verification gate rejects unknown versions.
  Restart the game before upgrading from previous manager releases.
- Native hook simulations passed; the new controller and combat behavior
  have NOT been tested in the live Windows game. This is a beta. Test
  modest settings on a disposable run before relying on it. Changes may
  affect progression and saves; crashes and incompatibility are possible.
- No game files are included or modified on disk. This tool modifies
  in-memory game code while attached. Detaching restores verified calls;
  existing cached combat stats can remain until refresh/restart.
- The launcher uses hidden, process-local Windows PowerShell with a
  process-specific execution-policy flag. It does not change system-wide
  policy. If your system blocks scripts, respect that policy.
- If startup fails, check %LOCALAPPDATA%\DudeForge\startup-error.txt.
  Settings are in that same folder; old ForeverDudes settings are imported
  if present and no new settings exist. New save snapshots are in Backups.
  Existing old backups remain in the previous folder.
- Not affiliated with the game's developer. Do not use in competitive
  or online modes or distribute the game itself.

SOURCE
DudeForge.cs, HookSession.cs, CashSession.cs, CombatSession.cs:
  Desktop manager and attach/restore implementation.
DudeForge.ps1, Launch-DudeForge.vbs: local compilation and hidden launch.
MainWindow.xaml, SettingsWindow.xaml, Theme.xaml: WPF desktop design.
hook.S, cash_hook.S, combat_hook.S and corresponding .bin files:
  Original hook source and byte templates.
tests/: native hook harnesses. Requires Linux x86-64 and a C compiler.
  From this folder, for each test: gcc -O2 -o /tmp/df-test
  tests/combat_hook_test.c && /tmp/df-test
  (replace filename with hook_test.c or cash_hook_test.c as needed).
