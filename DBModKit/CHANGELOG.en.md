# DBModKit changelog (English)

## 0.52.0

DBModKit 0.52.0 supports DungeonBrawl 7.25. Exit the game and rerun install.bat after the Workshop runtime downloads. We checked main menu loading and tried a development build of ChristmasPost in solo combat. Other gameplay, multiplayer, save writes and ranked submissions have not been fully tested.

## 0.51.0

**DBModKit 0.51.0 supports game version 7.24.** Quit the game and rerun `install.bat` from the Workshop runtime item after the update downloads, or extract the new plugins package over your installation. The build passed and all mods loaded at the main menu. Gameplay, multiplayer, and save writes still need testing.

## 0.50.0

**DBModKit 0.50.0 supports game version 7.23.**

- SmartMove uses the full front and rear hoof arcs without changing sweep angles. Pickup follows the game’s ownership checks and skips vanished loot. New APIs cover Defense waves, human players, kill credit and refunds after mana payment. Hextech can now track the original orb cap and receive auto-cast switch-off events for retry cleanup.
- Quit the game and update the runtime and any installed copies of Hextech, DamageMeter, DBStudio and SmartSkill to 0.50.0. Rerun the Workshop runtime’s install.bat or extract the new plugins ZIP over your installation. Only offline and main-menu checks were performed. These fixes have not been tested in a match or in multiplayer.

## 0.49.0

**DBModKit 0.49.0 supports game version 7.22.** Quit the game and rerun `install.bat` from the Workshop runtime item, or extract the new plugins package over the existing files.

- In Defense mode, you can claim your own core relic within 2.5 meters with a full bag.
- The Shotgun hero can reload to the full expanded capacity, and the ammo bar adjusts without overlapping shells. Base capacity caps at 12 shells, plus vanilla magazine card bonuses. Increasing capacity adds empty slots. Decreasing it trims excess ammo. Disabling or hot-unloading the expansion restores vanilla capacity with magazine card bonuses.
- At the start of a multiplayer run, Hextech stays off by default if players have different runtime versions or gameplay content, or if a player is missing DBModKit. The host can allow mixed setups on DBStudio's Mod page. Teammates on game version 7.22 can then see firing and reload animations through the game's own sync.
- Fixed living players being treated as dead during breaks. This affects DBStudio's wave-end rules and Hextech teammate effects such as gold donations and Juice Box.
- Fatal-hit protection estimates now use the game's rounding rules. Special damage modifiers and multiplayer sync can still affect accuracy. Startup checks also cover more of the game interfaces used by fatal-hit protection, shotgun ammo, bombs, Soul Devourer, and forging.
- The build passed. These changes still need in-match testing.

## 0.48.0

**DBModKit 0.48.0 supports game version 7.22.** Quit the game and rerun `install.bat` from the Workshop runtime item, or extract the new plugins package over the existing files. Verified the build, startup to the main menu, and mod loading. Gameplay, multiplayer, and saves still need testing.

## 0.47.0

**DBModKit 0.47.0 supports game version 7.21.** Quit the game and rerun `install.bat` from the Workshop runtime item, or extract the new plugins package over the existing files. Verified the build, startup to the main menu, and mod loading. Gameplay, multiplayer, and saves still need testing.

## 0.45.0
**For game version 7.20. Quit the game and rerun `install.bat` from the Workshop runtime item** (zip users: extract the new "plugins" package over the existing files).

- Updated game bindings for skills, Steam lobby skin sync, card collection, and forging. Epic forging remains manual. Relic downgrades are unavailable in the new Defense mode.
- Verified the build, startup to the main menu, and mod loading. Gameplay, multiplayer, and saves were not tested. Please export a report from the Mod list if you run into problems.

## 0.44.0
**For game version 7.19. After updating, quit the game and run install.bat in the runtime item again** (zip users: extract the new "plugins" package, overwriting old files).

- Rebuilt obfuscated mappings (type names mostly unchanged this time, many member names renamed) and verified real forging entry points; updated the Steam lobby member-data wrappers and compatibility string lists. Forging works the same as in 7.18; the epic pick-one-of-three is still chosen by hand.
- **Not play-tested**; we only checked that it builds and that every mod loads when the game starts. If something breaks, please export a report.

## 0.43.0
**For game version 7.18. After updating, quit the game and run install.bat in the runtime item again** (zip users: extract the new "plugins" package, overwriting old files).

- Rebuilt obfuscated mappings and verified real forging entry points; updated the Steam lobby member-data wrappers, reflected method names for auto-cast, skill tuning and custom relics, and compatibility string lists.
- Game 7.18 added a manual pick-one-of-three (epic tier) to the epic forging panel. It does not go through the regular/gold forger entry, so ModKit does not auto-pick it; you choose by hand.
- **Not play-tested**; we only checked that it builds and that every mod loads when the game starts. If something breaks, please export a report.

## 0.42.0
**For game version 7.16. After updating, quit the game and run install.bat in the runtime item again** (zip users: extract the new "plugins" package, overwriting old files).

- Rebuilt obfuscated mappings and verified real forging entry points; updated the optional card-save parameter, Steam lobby member-data wrappers and compatibility string lists.
- **Not play-tested**; we only checked that it builds and that every mod loads when the game starts. If something breaks, please export a report.

## 0.41.0
**For game version 7.15. After updating, quit the game and run install.bat in the runtime item again** (zip users: extract the new "plugins" package, overwriting old files).

- Rebuilt obfuscated mappings; verified real forging entry points, the new casting parameter and level-up event parameters; corrected compatibility string lists. The game removed epic forging choices; the API enum remains, but opening that tier returns false.
- **Not play-tested**; we only checked that it builds and that every mod loads when the game starts. If something breaks, please export a report.

## 0.40.0
**For game version 7.13. After updating, quit the game and run install.bat in the runtime item again** (zip users: extract the new "plugins" package, overwriting old files).

- **Leaderboard whitelist**: with the game author's approval, DBModKit, DamageMeter, SmartSkill, AutoPickup, SmartMove and AutoForge can upload scores. Ranked Mode is optional if you only use these mods.
- **Ranked Mode**: enable it in the main-menu Mod window and restart to disable Hextech, DBStudio, content packs and other gameplay mods. Turn it off and restart to restore them.
- **Upload eligibility**: other plugins, content packs, ScriptEngine, UnityExplorer, additional patches or ineligible teammates block uploads; the game explains why. Everyone in a multiplayer team must qualify; teammates with older ModKit versions need to update.
- **AutoForge 0.40.0: automatic forging choices**. Use custom attribute weights or balanced mode, toggle with F10, and configure under Mod → AutoForge → Settings. If all offered attributes have weight 0, choose manually as usual. It never buys forging items and only controls the local player in multiplayer.
- Added a forging-choice API for mods such as AutoForge to select offers automatically. Mod settings can open from the Mod window without DBStudio.
- **No gameplay testing**; only compilation and main-menu startup were checked. Real upload allow/block, king snapshots, multiplayer eligibility changes, Ranked Mode restart/restore, automatic forging choices and retry restoration remain untested.

## 0.39.0
**For game version 7.13. After updating, quit the game and run install.bat in the runtime item again** (zip users: extract the new "plugins" package, overwriting old files).

- Added a single-player loadout API for active skills, passives, equipment and relics, including registered mod content. Equipment and relic levels can be adjusted.
- Added an optional runtime card unlock, off by default. It provides at least 7 copies of every available card and 50 memory capacity, preserves real progress when saving, and restores the original decks when disabled. Crafting, dismantling and capacity upgrades are blocked while enabled.
- Added permanent card unlock outside combat, with a save backup first. Steam Cloud syncs the permanent result, which remains after uninstalling the mod.
- Passives currently support adding and removing only.

## 0.38.0
**Updated for game version 7.13. After updating, quit the game and run install.bat in the runtime item again** (zip users: extract the new "plugins" package), otherwise all mods stay disabled.

- Rebuilt the mappings with `tools/Remap`; manually checked lobby member data access, overloaded method signatures and callers, and reverted unintended changes to the content-pack `do` field and a UI object name
- **Not play-tested**; we only checked that it builds and that every mod loads when the game starts. If something breaks, please export a report and let us know

## 0.37.0
**Updated for game version 7.11. After updating, quit the game and run install.bat in the runtime item again** (zip users: extract the new "plugins" package), otherwise all mods stay disabled.

- Not play-tested; if something breaks, please export a report and let us know
- When the game version is incompatible, the notice now says which game version this release is for: wait for a mod update, or switch the game back to that version on Steam (the game's author is publishing older versions). The mod list shows it at the top too
- To stay on a game version, download the matching "plugins" package from GitHub Releases and extract it over the game folder; after that, don't run install.bat when this item updates

## 0.36.0
**Updated for game version 7.10. After updating, quit the game and run install.bat in the runtime item again** (zip users: extract the new "plugins" package), otherwise all mods stay disabled.

- Not play-tested; if something breaks, please export a report and let us know

## 0.35.0
**Updated for game version 7.06. After updating, quit the game and run install.bat in the runtime item again** (zip users: extract the new "plugins" package), otherwise all mods stay disabled.

- Not play-tested; if something breaks, please export a report and let us know

## 0.34.0
**Updated for game version 7.03. After updating, quit the game and run install.bat in the runtime item again** (zip users: extract the new "plugins" package), otherwise all mods stay disabled.

- Not play-tested; if something breaks, please export a report and let us know

## 0.33.0
**Updated for game version 7.02. After updating, quit the game and run install.bat in the runtime item again** (zip users: extract the new "plugins" package), otherwise all mods stay disabled.

- Fix: when the game is installed in a folder with non-ASCII characters (the default Steam folder name is Chinese), every Harmony patch failed and all mods were disabled (a Mono path-encoding bug). ModKit now switches the working directory while patching; the installer turns on BepInEx's `LoadDumpedAssemblies`, and if it is off ModKit turns it on and asks you to restart the game once

## 0.32.0
**Updated for game version 7.01. After updating, quit the game and run install.bat in the runtime item again** (zip users: extract the new "plugins" package), otherwise all mods stay disabled.

- Every game update re-obfuscates the code; older ModKit versions detect this and disable every mod (the game itself keeps working)

## 0.31.0
**After updating, quit the game and run install.bat in the runtime item again** (zip users: extract the new "plugins" package), otherwise mods that need it (Hextech 0.31.0) won't load.

- `SkillForms`: `mod.SetBiteGrowth`, `mod.SetBombRange`, `mod.SetThunderOrbs` (signature skill tweaks)

## 0.30.0
- `mod.OnLethalDamage` (cancel a killing blow on the local player), `Player.CastSkillFree` (fire an existing game skill for free)

## 0.29.0
- `GameEventKind.Died`, `Player.AddAttackRange`, `SkillSlot.SetAutoCast`

## 0.28.0
- Teammate APIs using the game's own commands (work even if teammates don't have mods): `Game.Teammates`, `Player.HealAlly`, `Player.ShieldNearbyPlayers`, `Player.GiveBuff` (skill haste, armor, DoT damage), `Player.PlayEffect`; `DamageArea` with a null effect plays no effect, `DamageArea(..., spareTeammates)`, `Role.IsTeammateMonster`, `GameEventKind.TeammateLevelUp`, `Player.GiveGold`

## 0.27.0
- Enemy attack boost now applies wherever the attacking monster is owned (each player owns their own monsters in multiplayer); HP/shield boosts only take effect on the host
- `LobbySync.ReadHost(key)`: read the lobby owner's member data

## 0.26.0
- `mod.SetShotgunAmmo` (Shotgun hero's ammo cap and dash reload), `Player.AddAttackCount`, `Player.DropItem`, `Player.DamageArea`

## 0.25.1
- `HitInfo.RawDamage`: damage dealt including overkill (`Damage` is capped at the target's HP + shield)
- Mod icons in the three-choice panel keep their own colors (the game tints icons by quality)
- Fix: hot-reloaded plugins (ScriptEngine renames the assembly) could not find their lang/ and assets/ folders

## 0.25.0
- New APIs for generic augments: `Player.AddAttribute`, `Player.ActiveSkills`, `SkillSlot.ResetCooldown`, `Forging.Open` (a free attribute forge), `mod.SetEnemyBoost` (enemy HP/attack multipliers), `mod.SetSoulSplash` (Desert Reaper's empowered strike splashes)
- Fix: the workshop loader no longer loads a subscribed plugin that is also in `BepInEx/scripts` (dev setups ran both versions)

## 0.24.0
- Custom equipment: attach custom effects to existing equipment (`RegisterEquipEffect`), or add brand-new equipment (`RegisterEquipment`, `CustomEquipment.Give`) that can appear in the artifact pick
- Content packs support `equipEffects` and `equipment`
- Custom equipment counts towards the multiplayer handshake and is removed from build data sent to other players
- Tested in single-player; not yet tested: multiplayer, upgrading, retrying a wave, picking it from the artifact choice
