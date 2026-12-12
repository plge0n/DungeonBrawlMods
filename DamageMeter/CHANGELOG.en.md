# DamageMeter changelog (English)

## 0.50.0

- Defense wave changes reset wave totals and keep run totals. Personal kills exclude teammates’ kills. The roster excludes clones and mirror bosses. Monkey King clone damage counts toward its owner when the owner can be identified.
- Quit the game and update the runtime and any installed copies of Hextech, DamageMeter, DBStudio and SmartSkill to 0.50.0. Rerun the Workshop runtime’s install.bat or extract the new plugins ZIP over your installation. Only offline and main-menu checks were performed. These fixes have not been tested in a match or in multiplayer.

## 0.4.1
- Fix: "max hit" stopped growing. The game caps recorded damage at the target's remaining HP, so one-shots only counted the monster's HP. Max hit now uses the damage dealt including overkill (requires DBModKit 0.25.1); totals, DPS and shares still use actual damage

## 0.4.0
- The "passives & equipment" bucket is split by actual source: equipment, passive, relic and buff names are shown separately
