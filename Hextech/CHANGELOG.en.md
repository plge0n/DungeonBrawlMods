# Hextech changelog (English)

## 0.50.0

- Extra casts such as Magic Missile now use the Defense casting path. Combat effects and per-wave limits follow Defense waves. Picks exclude rewards requiring a shop break. Ally selection uses the human player roster. The native area shields from Defensive Maneuvers and Divine Intervention also cover nearby allied clones. On retry with Hextech disabled, the checkpoint tracks the original orb cap and which auto-cast settings Hextech enabled. Skills already set to auto-cast by the player stay on. Unloading avoids a second stat deduction. Mana refunds use the amount actually spent.
- Quit the game and update the runtime and any installed copies of Hextech, DamageMeter, DBStudio and SmartSkill to 0.50.0. Rerun the Workshop runtime’s install.bat or extract the new plugins ZIP over your installation. Only offline and main-menu checks were performed. These fixes have not been tested in a match or in multiplayer.

## 0.49.0

- After a solo wave retry returns you to the shop, queued Hextech picks and attribute forging open during the same break once the game's choice panel is free.
- Turning off Hextech mid-run keeps it off through retries and later waves. Turning it back on takes effect next run.
- The Shotgun hero's Cannon and its prismatic upgrade have a base capacity cap of 12 shells, plus vanilla magazine card bonuses. When critical damage crosses a threshold, increasing capacity adds empty slots and decreasing it trims excess ammo.
- Gold donations, Juice Box, and other break effects can recognize living teammates. Combat effects such as Slow Cook, Clothesline, and Echo check the combat state before triggering.
- Requires DBModKit 0.49.0. Multiplayer requires matching versions and gameplay content by default. The host can allow mixed setups on DBStudio's Mod page. These changes still need in-match testing.

## 0.46.0 (aligned with suite release 0.46)
No runtime reinstall needed (DBModKit stays at 0.45.0); the Workshop update is enough. In multiplayer everyone needs Hextech 0.46.0.

- Missed Hextech picks carry over to later breaks, up to one per break.
- Runs with 20, 30, 40, and 50 waves now default to 4, 5, 6, and 7 picks respectively, including the opening pick. Set `General/Rounds` to 4–8 to choose a fixed count.
- If picks are paused mid-run in multiplayer, a screen notice and the F7 list explain why. Hextech announces when the runtime allows picks again. The current runtime keeps a mid-run block in place until the run ends.
- Checked with offline tests and a main-menu launch. In-match behavior remains untested.

## 0.31.0 (aligned with suite release 0.31: development versions 0.4.0–0.7.0 and the planned 0.8.0 ship together as 0.31.0)
**Needs runtime DBModKit 0.31.0: after updating, quit the game and run install.bat in the runtime item again.** In multiplayer everyone needs the same version.
Nothing from 0.4.0 to 0.31.0 has been tested in game yet.

- Signature augments (3 tiers each): Goblin King's Bite growth (Stackosaurus, host only in multiplayer), Bomber's bomb range (Nuke), Raiden's Thunder Flash orb cap

## 0.7.0
- 6 medium trigger augments: Magic Missile, Dawnbringer's Resolve, Flying Sword, Still Here (cheat death once per wave), Sky Strike, Undying (cheat death 3 times per run)

## 0.6.0
- 14 new generic augments: Dive Bomber, Slow Cooker, Restless Restoration, Scopes, two stat conversions, Prismatic Egg and Urf's Champion (quests), Transmute: Gold, Mystic Punch, Auto-cast, and three trade-off prismatics (Glass Cannon, All or Nothing, Heavy)

## 0.5.0
- 4 "feed the carry" augments: give gold to the teammate you support, grow when teammates level up, skill haste for your supported teammate
- 9 teammate augments inspired by Arena (only offered when you have teammates; they use the game's own heal, shield and buff, so teammates don't need mods)

## 0.4.0
- Multiplayer: works when everyone in the room has the same mods (or the host allows it in DBStudio); if that stops being true mid-run, no more picks are offered but existing ones stay
- In multiplayer the pick only appears during the rest phase (the game can't be paused)
- Enemy augments follow the host's setting: enemy HP applies to the whole room, enemy attack only to players with Hextech; teammates with Hextech see what the enemies got

## 0.3.0
- Shotgun hero signature (three tiers): more ammo, two shells per dash, and ammo from crit damage (up to 12)
- New generic augments: Get Excited, Fruitify, Tank Engine, Porcupine, Archmage, Dual Wield
- 9 new hand-drawn icons
- Get Excited no longer triggers on kills that land after the wave has ended

## 0.2.1
- Desert Reaper's signature now has three tiers (Bonk / Bonk! / Bonk Bonk Bonk!) so it can show up in any pick
- Fix: two signature-skill cards with the same name in one pick
- Hand-drawn crayon-style icons for generic and signature augments, paper color by tier

## 0.2.0
- Generic augments inspired by LoL ARAM: Mayhem — every hero can roll them (2 signature-skill cards + 1 generic per pick; heroes without skill cards get 3 generic), including attribute forges that open during the rest phase, and a mana build (Mind to Matter, Manamune, and a prismatic loop card that feeds them back)
- First hand-made signature augment: "Bonk!" for Desert Reaper — the empowered strike splashes to nearby enemies and splash kills grant stacks
- Optional "enemy augments" (config `EnemyAugments`, off by default): enemies get an augment of the same tier each time you pick, and you get one extra reroll per pick

## 0.1.1
- Heroes whose signature skill isn't supported yet (the 10 passives without parameters) now get a notice at the start of the run instead of nothing
