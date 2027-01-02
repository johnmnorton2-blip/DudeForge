DudeForge v0.6.0 beta
A standalone Windows companion for How Many Dudes?
====================================================

QUICK START
1. Close older versions of DudeForge and completely restart your game.
2. Extract the entire ZIP into a new folder, not the game folder.
3. Launch your own legitimate copy of How Many Dudes? normally. Stay at
   the main menu. Use an ordinary offline single-player run only.
4. Double-click Launch-DudeForge.vbs. It opens the WPF desktop application
   with hidden Windows PowerShell; no persistent Command Prompt is needed.
5. Leave Performance mode on for normal recruitment. Enable Combat power
   and set the master slider to 2x initially. Click Attach to game. Start
   a disposable fresh run so newly calculated/cached stats pick up the
   changes. Check the combat status and the in-game stats.
6. Click Individual stats to adjust any supported stat independently.
   Check Override beside a stat and move its slider. Its custom value
   replaces the master value; it does not stack with it. Uncheck Override
   to follow the master again. Overrides save automatically.
7. Clear overrides restores master inheritance. Reset all to 1x resets
   both the master and every override. Disable Combat power or detach
   to suppress all changes. Fully restart the game to clear cached stats.

MASTER COMBAT SLIDER
One 1–10x slider controls 32 original mapped stat update paths for friendly Dudes
and player roster stat templates. It does not multiply enemy stats or
create extra units. It aims to improve overall combat effectiveness, not
multiply every displayed percentage literally. The Individual stats page
adds 31 sliders (33 verified hook sites, three of which share the attack
speed control), including general damage vulnerability instead of the
unmapped distinct visual-scale vulnerability field.

INDIVIDUAL CONTROLS
- Each stat has a saved Override checkbox and a 1–10x slider (size 1–2x).
- Set the master to 1x to boost only explicitly overridden stats.
- Example: master 3x, Attack power override 5x, Attack speed override 1x,
  Size override 1x. The other main stats still follow the 3x master.
- Extra DPS ability scaling defaults to 1x, even if the master is higher.
  This new hook scales the actual calculated DPS field after attack power
  and speed, for mechanics reading that value. It is not a separate
  multiplier on ordinary attack damage. An additional 2x setting on top
  of attack power 5x and speed 1x targets up to 10x baseline ability DPS.
- Only requested non-normal paths are attached when needed. Changes are
  coalesced as sliders move and apply at the game's next stat refresh.

- Offense: attack power, attack timer/speed, DPS calculation, cleave,
  cleave damage penalty, crit chance, crit damage, piercing, miss chance.
- Defense: Max HP (template recalculation), toughness, block, evasion,
  deflection, crit avoidance, reduced damage vulnerability, reduced
  crit exposure and crit vulnerability.
- Healing: lifesteal, regeneration, healing received, healing resistance.
- Utility: run speed, knockout rounds, stun and taunt resistance, throw
  chance, throw targets, throw resistance, thrown cooldown and size.

Scaling notes:
- Damage and attack speed both scale, so nominal DPS may scale by the
  square of the multiplier. The extra DPS ability slider is independent
  and defaults to 1x, so the master does not multiply DPS a third time.
- Bounded beneficial probabilities scale their odds; penalties are reduced.
  Cleave can exceed 100%. Zero baseline stats generally stay zero.
- Knockout duration decreases when positive, with a minimum of one round.
  Own thrown cooldown increases to help prevent repeated throws.
- Size is capped at 2x to limit collision and rendering strain.
- General damage vulnerability is reduced. A distinct Visual Scale
  Vulnerability stat was not reliably isolated and is not directly edited.
- Current HP and cached values may not immediately reflect Max HP changes.
- Even with normal recruitment, high attack speed, cleave, throwing and
  movement can cause lag or unforeseen interactions. Start at 2x.
- Native hooks have been simulated, but their live in-game stat effects,
  scope, UI integration and refresh behavior need Windows playtesting.

OTHER FEATURES
- Performance mode overrides recruitment to 1x without deleting units.
- Recruitment: fixed, random per recruit, or timed random, 1–1000x;
  configurable reroll interval (1–3600 seconds, default 45).
- Cash: optional independent 1–1000x battle cash credit multiplier.
  Compare your actual wallet after collecting rather than the reward
  screen's original amount. The cash/recruitment hooks are unchanged
  from v0.4.1, whose cash behavior was confirmed by the user.
- Midnight styling, six additional themes, custom accent, window and
  card opacity, scale, resizable windows and always-on-top.
- Save snapshots on attach by default; copyable diagnostics.

COMPATIBILITY AND LIMITATIONS
- 64-bit Windows with Windows PowerShell 5.1, .NET Framework/WPF and
  Windows Script Host (VBScript); no additional mod loader required.
- Only the inspected executable is supported:
  SHA-256 817e0b069e197083a624a6f4998d0ee15c1c0b8f43a304eef125ca17e668578d
- Game version and original-call verification reject unknown builds.
  Restart the game before upgrading from previous manager releases.
- Native hook simulations passed. This release has not been run or
  compiled in Windows; test on a disposable offline run before relying
  on it. Crashes, incompatibility and changes to saves are possible.
- No game files are included or modified on disk. Temporary in-memory
  changes are restored on detach; cached stats can remain until refresh
  or game restart. Stat activation counters show hook calls, not whether
  every associated gameplay effect worked correctly.
- The launcher uses hidden, process-local Windows PowerShell with a
  process-specific execution-policy flag. It does not change system-wide
  policy. If your system blocks scripts, respect that policy.
- If startup fails, check %LOCALAPPDATA%\DudeForge\startup-error.txt.
  Settings and default backup snapshots are in the same directory.
- Not affiliated with the game's developer. Do not use in competitive
  or online modes or distribute the game itself.

SOURCE
DudeForge.cs, HookSession.cs, CashSession.cs, CombatSession.cs:
  Desktop manager and attach/restore implementation.
CombatProfile.cs: per-stat overrides and master inheritance.
DudeForge.ps1, Launch-DudeForge.vbs: local compilation and hidden launch.
MainWindow.xaml, SettingsWindow.xaml, Theme.xaml: WPF desktop design.
hook.S, cash_hook.S, combat_hook.S and corresponding .bin files:
  Original hook sources and byte templates.
tests/: native hook harnesses. Requires Linux x86-64 and a C compiler.
  From this folder, for each test:
  gcc -O2 -o /tmp/df-test tests/combat_hook_test.c && /tmp/df-test
  (replace filename with hook_test.c or cash_hook_test.c as needed).

  On Windows, tests/combat_profile_test.ps1 tests profile logic; this
  script was included but not run in our non-Windows build environment.
