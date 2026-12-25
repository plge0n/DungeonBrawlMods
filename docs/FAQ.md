# FAQ

中文：[常见问题.md](常见问题.md)

## ChristmasPost

ChristmasPost 0.52.0 is an optional download excluded from both regular bundles. In solo combat each personal kill steals a hat. The stack shows up to 15 hats and keeps counting. Every 25 kills, cocoa restores 10% of maximum HP. At full health the next kill pays 25 gold instead. Deliveries have a 12-second cooldown.

Install the runtime for game 7.25, subscribe to ChristmasPost and approve loading in game. For manual installation instead, extract the ChristmasPost ZIP into the game folder with DBModKit 0.52.0 installed. Loading it disables ranked uploads. The UI is in Chinese. Notices may overlap the damage meter and some hats may sit unevenly. Solo testing confirmed stacked hats, snow and the cocoa notice. Individual models and reward amounts were not exhaustively tested.

## What's included

| Mod | Summary |
|---|---|
| DBModKit | Shared library required by all other mods; main-menu "Mod" button, mod list, multiplayer handshake, Workshop loader, content packs |
| SmartSkill | Per-skill conditions for auto-cast (HP, enemy count, bosses, execute thresholds, …) |
| SmartMove | Automatically steps out of red ground telegraphs (toggle with F8) |
| AutoForge | Automatic forging choices: weighted / balanced mode, F10 toggle, leaderboard eligible |
| AutoPickup | Picks up nearby drops during combat, filterable by category |
| DamageMeter | Damage breakdown by basic attacks, skills, summons, equipment…; shows teammates' damage in Steam lobbies |
| Hextech | Hextech augments: 4 picks per run — signature-skill upgrades plus generic and teammate augments inspired by ARAM: Mayhem and Arena; in multiplayer everyone needs the same mods |
| DBStudio | In-game mod workbench (F9): debug, rules, augments, values, skins, mod settings |

See `INSTALL-EN.txt` in the package for installation and usage.

You can also install from the Steam Workshop: subscribe to the [Mod Runtime](https://steamcommunity.com/sharedfiles/filedetails/?id=3824690979), quit the game and run `install.bat` in the item's folder, then subscribe to the mods you want ([SmartSkill](https://steamcommunity.com/sharedfiles/filedetails/?id=3824691150), [SmartMove](https://steamcommunity.com/sharedfiles/filedetails/?id=3824691259), [AutoPickup](https://steamcommunity.com/sharedfiles/filedetails/?id=3824691366), [DamageMeter](https://steamcommunity.com/sharedfiles/filedetails/?id=3824691468), [Hextech](https://steamcommunity.com/sharedfiles/filedetails/?id=3824691564), [DBStudio](https://steamcommunity.com/sharedfiles/filedetails/?id=3824691666)). You'll be asked to confirm the first time they load.

Changes in each release are in [CHANGELOG.md](../CHANGELOG.md); per-mod change logs are the `CHANGELOG.en.md` files in the source.

## Read this first

- The in-combat editor on DBStudio's Build page only works in single-player combat. Passives support adding and removing. Equipment and relic levels can be adjusted.
- The runtime card unlock is off by default and remembers its setting. Deck and preset edits made while enabled stay in memory. Disabling restores the original collection and decks while retaining newly earned cards. Crafting, dismantling and capacity upgrades are blocked while enabled. Toggling during combat affects the next run.
- Permanent save writing is available outside combat. The result persists after uninstalling and Steam Cloud syncs it. Recovery requires a backup. Before changing data, the mod copies `save.json*` to `DBModKit-backup-<yyyyMMdd-HHmmss>/` inside the active save directory. A copy failure aborts the operation. The completed backup path is shown on screen. The default save directory is `%USERPROFILE%\AppData\LocalLow\UndergroundCat\DungeonBrawl\`.
- **Leaderboard eligibility**: Whitelisted mods (DBModKit, DamageMeter, SmartSkill, AutoPickup, SmartMove, and AutoForge) may upload leaderboard scores. Other mods, content packs, ScriptEngine, UnityExplorer and preloader patchers block uploads. Enable Ranked Mode in the main-menu Mod window and restart to disable Hextech, DBStudio, content packs and other gameplay mods; turn it off and restart to restore them. Remove other third-party plugins yourself. Upload-time checks include visible ModKit teammates; older ModKit versions are ineligible. Ranked Mode is optional with whitelist-only installs. Card unlocks do not affect eligibility.
- **Multiplayer**: players with the mods compare their "gameplay-changing content" (custom skills, relics, equipment, content packs, DBStudio packs).
  It only takes effect when you're alone, when everyone in the room has exactly the same content, or when the host explicitly allows it; otherwise only cosmetics (skins) stay on for that run. Helper mods (auto-cast, dodging, pickup, damage meter) only affect yourself and always work.
- License: these mods are MIT licensed (`LICENSE` in the package); licenses of BepInEx and other third-party components in the full package are in the `licenses/` folder.
- Problems? In DBStudio (F9), Debug page → "导出" (Export), and send the generated `BepInEx/DBModKit/report-<time>.txt` to the author.

## How can I upload leaderboard scores?

With the game author's approval, DBModKit, DamageMeter, SmartSkill, AutoPickup, SmartMove and AutoForge are eligible. Ranked Mode is optional when you only use these mods. The main-menu Mod window shows current eligibility; it is checked again before uploading. Everyone in a multiplayer team must qualify; teammates with older ModKit versions need to update.

## How do I enable Ranked Mode?

Enable Ranked Mode in the main-menu Mod window, quit and restart the game. Hextech, DBStudio, content packs and other gameplay mods are disabled. Turn the mode off and restart again to restore them. Having DBStudio loaded blocks uploads; Ranked Mode lets you keep it installed while disabling it after restart. Remove other third-party plugins and developer tools yourself.

## Why does it say uploads are blocked?

The Mod window and upload notice explain the specific reasons. Common causes:

- A plugin outside the whitelist is loaded, such as Hextech or DBStudio. Turning its feature switch off is insufficient; enable Ranked Mode and restart.
- Content packs or other custom gameplay content are loaded.
- Developer tools such as ScriptEngine or UnityExplorer, or additional preloader patchers under `BepInEx/patchers`, are installed. BepInEx's original compatibility patches do not affect eligibility.
- An unapproved Harmony patch is present, or a plugin or patch source cannot be verified.
- A teammate is ineligible, uses an older ModKit, or has not yet provided confirmed eligibility information.

Runtime and permanent card unlocks do not affect eligibility. Upload permission, Ranked Mode and AutoForge have not been play-tested; only compilation and main-menu startup were checked. See the untested list below.

## Problems after an update

| Symptom | Cause | Fix |
|---|---|---|
| On start-up: "game version … is not compatible with DBModKit", all mods disabled (the game itself still works) | The game updated and the installed runtime isn't the one made for this game version | If a new mod release is out: quit the game and run `install.bat` in the runtime item again (zip users: extract the new "plugins" package). If not: wait for it, or switch the game back to the version the mods support (see "Staying on a game version" below) |
| You subscribed to the new Workshop version but the game still runs the old one (the mod list says "already installed, using the local copy") | `BepInEx\plugins` has an older copy from the zip; **the local copy wins** | Pick one: to use the Workshop version, delete that mod's folder under `BepInEx\plugins` (e.g. `Hextech`; **don't delete `DBModKit`**, install.bat manages it); to use the zip version, extract the new zip |
| Developer setups: a same-named dll in `BepInEx\scripts` | Same as above, `scripts` wins | Delete the old dll in `scripts` |
| In multiplayer, "installed differently" and Hextech / other gameplay content is disabled | Someone in the room has a different version (the handshake compares DBModKit and every mod's version) | **Everyone updates to the same release**, or the host ticks "allow gameplay content" under F9 → Mod → DBModKit → Multiplayer |
| Hextech's main switch is off but multiplayer still says "installed differently" | From 0.31 a disabled Hextech doesn't count as gameplay content, but a pre-0.31 version on the other side still counts its own | Ask them to update too |
| After updating, errors on start and no mods load | Incomplete runtime files (e.g. install.bat ran while the game was open) | Quit the game, run `uninstall.bat`, then `install.bat`; for the Workshop item you can "verify" it in Steam first |

Your settings (the .cfg / .json files under `BepInEx\config`) and saves are unaffected; don't delete them.

## Staying on a game version

Every game update re-obfuscates the game's code, so each mod release works with exactly one game version (the main-menu "Mod" button shows your game version).
The game's author is publishing older game versions on Steam (right-click the game in your library → Properties → Betas). To stay on a game version instead of following updates:

1. In the "Game versions" table of the release notes (`RELEASE_NOTES.md`, or the latest page on [GitHub Releases](https://github.com/plge0n/DungeonBrawlMods/releases)), find the mod release for that game version and download its "plugins" package.
2. Quit the game and extract it into the game folder, overwriting files. Zip-installed mods (in `BepInEx\plugins`) take priority over the Workshop ones, so later Workshop updates won't interfere.
3. While you stay on an older game version, **don't** run the runtime item's `install.bat` when it updates; you can ignore the in-game "runtime update available" notice.

## Not yet tested in game

These are implemented and compile, but haven't been fully verified in the game yet. They're the most likely to break — reports are welcome.

**0.50 fixes still awaiting play-testing**

- **DBModKit 0.50.0** SmartMove uses the full front and rear hoof arcs without changing sweep angles. Pickup follows the game’s ownership checks and skips vanished loot. New APIs cover Defense waves, human players, kill credit and refunds after mana payment.
- **Hextech 0.50.0** Extra casts such as Magic Missile now use the Defense casting path. Combat effects and per-wave limits follow Defense waves. Picks exclude rewards requiring a shop break. Ally selection uses the human player roster. The native area shields from Defensive Maneuvers and Divine Intervention also cover nearby allied clones. On retry with Hextech disabled, the checkpoint tracks the original orb cap and which auto-cast settings Hextech enabled. Skills already set to auto-cast by the player stay on. Unloading avoids a second stat deduction. Mana refunds use the amount actually spent.
- **DamageMeter 0.50.0** Defense wave changes reset wave totals and keep run totals. Personal kills exclude teammates’ kills. The roster excludes clones and mirror bosses. Monkey King clone damage counts toward its owner when the owner can be identified.
- **DBStudio 0.50.0** Retries restore rule cooldowns, attribute records and augment picks. In multiplayer, unless DBStudio is hot-reloaded, the current run keeps its approved pack. Changes to values, rules, augments and the pack switch, including resets to defaults, apply next run after a fresh room check. Empty tables no longer affect pack comparisons after a reset. Solo edits apply immediately, though existing skills still follow the game's own refresh timing. Adding a restricted Defense relic shows success, failure or pending server approval.
- **SmartSkill 0.50.0** Bite uses only primary hits to calibrate lethal damage, so weaker splash hits no longer lower the estimate.

Only offline and main-menu checks were performed. These fixes have not been tested in a match or in multiplayer.

Shared kills still trigger Hextech and Studio rules. Pending relics require server approval. A failed multiplayer check can disable the pack for the rest of the run.

Version 0.52 supports game version 7.25. The build passed and all mods loaded at the main menu. The five fixes from 0.49 below still need in-match testing.

| Feature | Untested part |
|---|---|
| Defense core relics (0.49) | Manual pickup with a full bag, other rewards in the same group disappearing, AutoPickup skipping core rewards, ordinary relic pickup, and multiplayer loot ownership |
| Shotgun capacity (0.49) | Expanded reloads and ammo bar, critical damage thresholds, dash reloads, restoring vanilla capacity after disabling or hot-unloading, and mixed multiplayer setups |
| Hextech retries (0.49) | Queued augments and forging after a solo retry to the shop, repeated retries, and stats and rewards when retrying after disabling Hextech |
| Living players during breaks (0.49) | DBStudio wave-end rules, teammate effects such as gold donations and Juice Box, downed and revived players, extra attacks in the shop, and training dummies |
| Fatal-hit protection and compatibility (0.49) | Rounding at the lethal threshold, damage in special states and multiplayer, pick icons, regular and gold forging, Goblin Bite scaling, bombs, and Soul Devourer |
| Game 7.25 / DBModKit 0.52.0 | Automatic confirmation for regular and gold forging, manual epic picks, auto-casting, relic and equipment changes, Steam lobby skin sync, card save protection, and ranked submissions still need play-testing. |
| Game 7.22 / DBModKit 0.48.0 | In-game checks covered main-menu startup and mod loading. Defense mode, relic and skill changes, forging, Steam lobby skin sync, card saves, and ranked submissions still need play-testing. Relic downgrades remain disabled in Defense mode to avoid losing an existing relic if the game defers the replacement. |
| Game 7.21 / DBModKit 0.47.0 | In-game checks covered main-menu startup and mod loading. Defense mode, relic and skill changes, forging, Steam lobby skin sync, card saves, and ranked submissions still need play-testing. Relic downgrades remain disabled in Defense mode to avoid losing an existing relic if the game defers the replacement. |
| Game 7.20 / DBModKit 0.45.0 | Only main-menu startup and mod loading were checked in game. Defense mode, skill and relic changes, forging choices, Steam lobby skin sync, and card saves were not play-tested. Relic downgrades are disabled in Defense mode to avoid losing an existing relic if the game defers the replacement. |
| Custom equipment (DBModKit 0.24.0) | Tested in single-player (effects on existing equipment, new equipment, content packs, build-data filtering); untested: multiplayer, upgrading, retrying a wave, actually picking it from the artifact choice |
| Dependencies and conflicts (DBModKit 0.23.0) | Missing-dependency notice and "Subscribe" button, choosing which mod handles auto-cast/movement, warning when two mods change the same value |
| Ranked whitelist / Ranked Mode | No gameplay testing; startup to the main menu only. Verify real upload allow/block, king snapshots, teammate eligibility changes and mode restart/restore behavior. |
| AutoForge 0.40.0 | No gameplay testing; compilation and main-menu startup only. Weighted / balanced choices, all-zero-weight manual fallback, F10 and settings, local-only multiplayer control and retry restoration remain untested |
| King duel | Not sending the king snapshot to the host when you're in someone else's room |
| Rooms with players who don't have the mods | Handshake should show "someone doesn't have it · disabled"; they shouldn't disconnect when you use custom content |
| LAN mode | There's no Steam lobby on LAN, so the mods can't check what others have installed: gameplay-changing content is always disabled, skin sync and team damage aren't supported. Not tested at all |
| Hextech 0.4.0–0.31.0 (new in 0.31, **all untested**) | Multiplayer (handshake, rest-phase picks, host's enemy augments); all teammate and feed-the-carry augments (need two players); batches 3–5 (not even single-player): cheat death, extra lightning / sword waves, extra picks from Prismatic Egg and Transmute, Auto-cast, trade-offs, Bite / Bomb / Thunder Flash signatures |
| Hextech (0.3.0 and earlier) | On-cast effects such as "Echo", Tank Engine losing half on death, restoring the second-batch augments (Shotgun, Tank Engine, Porcupine…) after retrying a wave |
| Hextech 0.46.0 | Extra picks in long runs, missed picks carrying over to later breaks, wave retries, multiplayer pause notices, and enemy augments when the host and clients use different pick counts |
| DamageMeter | Attribution of summon damage in multiplayer |
| SmartSkill execute prediction | The "killable enemies >=" condition for 处决 / 点金术 / 撕咬 and its hit-based calibration |

## Known issues

- **DBStudio hot reload for developers.** Using ScriptEngine to reload DBStudio during a multiplayer run may apply saved edits in that same run. Wait until the run ends before reloading. This has not been tested in multiplayer.

- **Shotgun capacity cap.** Base capacity caps at 12 shells. Vanilla magazine card bonuses can raise the total further.
- **Fatal-hit protection.** Rounding follows the game's rules. Damage is still an estimate, and special damage modifiers and multiplayer sync can affect the outcome.

- **Hextech in Defense mode** schedules only the opening pick. Wave changes reset wave totals and limits without opening a shop break. Rewards requiring a break, including forging and gold transfers, are excluded.

- Custom skills, relics and equipment don't appear in the player info panel or the results screen.
- Players without ModKit don't see the multiplayer handshake notice.
- The in-game UI is Chinese only for now (the mods already have a localization API in place).
