# 地下城竞技场 Mods 0.50 · 适配游戏 7.23

## 升级

1. 退出游戏。
2. 创意工坊用户：等 Steam 把更新下载完，到运行环境的条目文件夹（`<Steam 库>\steamapps\workshop\content\4246640\3824690979\`）**重新运行 `install.bat`**。
   压缩包用户：把「仅插件」包（plugins）解压到游戏目录，覆盖旧文件。
   请同时更新已安装的 Hextech、DamageMeter、DBStudio 和 SmartSkill 至 0.50.0，联机队友也要同步更新。
3. 启动游戏，点主菜单的「Mod」按钮，确认 DBModKit 为 0.50.0。打榜模式开启时 DBStudio 会停用，这是正常现象。

升级不会改动设置和存档；使用永久写入功能会修改存档。Mod 没恢复、联机提示"装的不一样"等情况见[常见问题](https://github.com/plge0n/DungeonBrawlMods/blob/main/docs/%E5%B8%B8%E8%A7%81%E9%97%AE%E9%A2%98.md)。

## 本版改动

- **DBModKit 0.50.0 适配游戏 7.23。** 史诗锻造仍由玩家手选，防守模式继续禁用遗物降级。
- **DBModKit 0.50.0** SmartMove 现在按战马前、后蹄的完整攻击角度避让，横扫角度不变。拾取先按游戏规则检查归属，掉落消失后不再发送请求。新增防守波次、真人名单、击杀归属和扣蓝后返还接口。
- **Hextech 0.50.0** 防守模式下，魔法飞弹、飞剑等追加技能按防守模式的规则施放。慢炖、兴奋和每波计数跟随防守波次，抽卡排除无法兑现的休息奖励。选取队友时使用真人名单。「防御策略」和「神圣干预」沿用游戏的范围护盾，范围内的友方分身也会获得护盾。关闭后重试时，按快照撤销雷球上限加成和海克斯打开的自动释放，保留玩家原先开启的自动释放。卸载时避免重复扣属性。回流在扣蓝后按实扣值返还。
- **DamageMeter 0.50.0** 防守换波时清空本波统计，保留整局数据。个人击杀只算自己打死的敌人。队伍列表排除分身和镜像 Boss，猴王分身的伤害计入本体，找不到本体时忽略。
- **DBStudio 0.50.0** 重试回到快照时的规则冷却、属性加成和强化选择。联机局内修改数值、规则、强化、开关或恢复原版时，只保存设置。只要不热重载 DBStudio，本局就沿用已确认的玩法包，下局通过房间检查后才应用改动。恢复全部数值后，空表不再影响玩法包比对。单人编辑立即应用，已有技能实例仍按游戏原有时机更新。防守模式添加受限遗物会区分成功、失败和等待服务器批准。
- **SmartSkill 0.50.0** 撕咬只用主目标的命中校准斩杀伤害，避免溅射拉低估算值。

以上修复没有进局实测。已通过编译和离线检查，游戏内只验证了主菜单启动和各 Mod 加载，局内玩法、联机和存档写入仍待实测。

## 适配的游戏版本

每个 Mod 版本只适配一个游戏版本。游戏作者会在 Steam 放出历史版本，想固定游戏版本就下载下表里对应的「仅插件」包，步骤见[常见问题](https://github.com/plge0n/DungeonBrawlMods/blob/main/docs/%E5%B8%B8%E8%A7%81%E9%97%AE%E9%A2%98.md)。

| Mod 版本 | 适配游戏版本 | DBModKit |
|---|---|---|
| 0.50 | 7.23 | 0.50.0 |
| 0.49 | 7.22 | 0.49.0 |
| 0.48 | 7.22 | 0.48.0 |
| 0.47 | 7.21 | 0.47.0 |
| 0.46 | 7.20 | 0.45.0 |
| 0.45 | 7.20 | 0.45.0 |
| 0.44 | 7.19 | 0.44.0 |
| 0.43 | 7.18 | 0.43.0 |
| 0.42 | 7.16 | 0.42.0 |
| 0.41 | 7.15 | 0.41.0 |
| 0.40 | 7.13 | 0.40.0 |
| 0.39 | 7.13 | 0.39.0 |
| 0.38 | 7.13 | 0.38.0 |
| 0.37 | 7.11 | 0.37.0 |
| 0.36 | 7.10 | 0.36.0 |
| 0.35 | 7.06 | 0.35.0 |
| 0.34 | 7.03 | 0.34.0 |
| 0.33 | 7.02 | 0.33.0 |
| 0.32 | 7.01 | 0.32.0 |
| 0.31 | 6.45 | 0.31.0 |
| 0.2 | 6.45 | 0.26.0 |
| 0.1、0.1.1 | 6.45 | 0.24.0 |

[完整更新历史](https://github.com/plge0n/DungeonBrawlMods/blob/main/CHANGELOG.md) · [常见问题](https://github.com/plge0n/DungeonBrawlMods/blob/main/docs/%E5%B8%B8%E8%A7%81%E9%97%AE%E9%A2%98.md) · [创意工坊：Mod 运行环境](https://steamcommunity.com/sharedfiles/filedetails/?id=3824690979)

<details>
<summary>English</summary>

## DungeonBrawl Mods 0.50 · updated for game 7.23

### Upgrading

1. Quit the game.
2. Workshop users: once Steam has downloaded the update, **run `install.bat` again** in the runtime item's folder (`<Steam library>\steamapps\workshop\content\4246640\3824690979\`).
   Zip users: extract the "plugins" package into the game folder, overwriting the old files.
   Update installed copies of Hextech, DamageMeter, DBStudio and SmartSkill to 0.50.0 as well. Ask teammates to update before joining.
3. Start the game, click the main-menu "Mod" button and check that DBModKit is at 0.50.0. DBStudio is disabled when Ranked Mode is active; this is expected.

Upgrading leaves settings and saves intact; permanent card unlock modifies the save. If the mods don't come back or multiplayer says "installed differently", see the [FAQ](https://github.com/plge0n/DungeonBrawlMods/blob/main/docs/FAQ.md).

### Changes

- **DBModKit 0.50.0 supports game version 7.23.** Epic forging remains manual, and relic downgrades remain disabled in Defense mode.
- **DBModKit 0.50.0** SmartMove uses the full front and rear hoof arcs without changing sweep angles. Pickup follows the game’s ownership checks and skips vanished loot. New APIs cover Defense waves, human players, kill credit and refunds after mana payment.
- **Hextech 0.50.0** Extra casts such as Magic Missile now use the Defense casting path. Combat effects and per-wave limits follow Defense waves. Picks exclude rewards requiring a shop break. Ally selection uses the human player roster. The native area shields from Defensive Maneuvers and Divine Intervention also cover nearby allied clones. On retry with Hextech disabled, the checkpoint tracks the original orb cap and which auto-cast settings Hextech enabled. Skills already set to auto-cast by the player stay on. Unloading avoids a second stat deduction. Mana refunds use the amount actually spent.
- **DamageMeter 0.50.0** Defense wave changes reset wave totals and keep run totals. Personal kills exclude teammates’ kills. The roster excludes clones and mirror bosses. Monkey King clone damage counts toward its owner when the owner can be identified.
- **DBStudio 0.50.0** Retries restore rule cooldowns, attribute records and augment picks. In multiplayer, unless DBStudio is hot-reloaded, the current run keeps its approved pack. Changes to values, rules, augments and the pack switch, including resets to defaults, apply next run after a fresh room check. Empty tables no longer affect pack comparisons after a reset. Solo edits apply immediately, though existing skills still follow the game's own refresh timing. Adding a restricted Defense relic shows success, failure or pending server approval.
- **SmartSkill 0.50.0** Bite uses only primary hits to calibrate lethal damage, so weaker splash hits no longer lower the estimate.

The build and offline checks passed. These fixes have not been tested in a match. In-game checks covered startup and mod loading at the main menu only. Gameplay, multiplayer, and save writes still need testing.

### Game versions

Each mod release works with exactly one game version. The game's author is publishing older game versions on Steam; to stay on one, download the matching "plugins" package from the table below (steps in the [FAQ](https://github.com/plge0n/DungeonBrawlMods/blob/main/docs/FAQ.md)).

| Mods version | Game version | DBModKit |
|---|---|---|
| 0.50 | 7.23 | 0.50.0 |
| 0.49 | 7.22 | 0.49.0 |
| 0.48 | 7.22 | 0.48.0 |
| 0.47 | 7.21 | 0.47.0 |
| 0.46 | 7.20 | 0.45.0 |
| 0.45 | 7.20 | 0.45.0 |
| 0.44 | 7.19 | 0.44.0 |
| 0.43 | 7.18 | 0.43.0 |
| 0.42 | 7.16 | 0.42.0 |
| 0.41 | 7.15 | 0.41.0 |
| 0.40 | 7.13 | 0.40.0 |
| 0.39 | 7.13 | 0.39.0 |
| 0.38 | 7.13 | 0.38.0 |
| 0.37 | 7.11 | 0.37.0 |
| 0.36 | 7.10 | 0.36.0 |
| 0.35 | 7.06 | 0.35.0 |
| 0.34 | 7.03 | 0.34.0 |
| 0.33 | 7.02 | 0.33.0 |
| 0.32 | 7.01 | 0.32.0 |
| 0.31 | 6.45 | 0.31.0 |
| 0.2 | 6.45 | 0.26.0 |
| 0.1, 0.1.1 | 6.45 | 0.24.0 |

[Release history](https://github.com/plge0n/DungeonBrawlMods/blob/main/CHANGELOG.md) · [FAQ](https://github.com/plge0n/DungeonBrawlMods/blob/main/docs/FAQ.md) · [Workshop: Mod Runtime](https://steamcommunity.com/sharedfiles/filedetails/?id=3824690979)

</details>
