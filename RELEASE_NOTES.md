# 地下城竞技场 Mods 0.49 · 修复防守核心遗物拾取、男枪扩容等

适配游戏 **7.22**。

## 升级

1. 退出游戏。
2. 创意工坊用户：等 Steam 把更新下载完，到运行环境的条目文件夹（`<Steam 库>\steamapps\workshop\content\4246640\3824690979\`）**重新运行 `install.bat`**。
   压缩包用户：把「仅插件」包（plugins）解压到游戏目录，覆盖旧文件。
3. 启动游戏，点主菜单的「Mod」按钮，确认 DBModKit 为 0.49.0，已安装的 AutoPickup 和 Hextech 也应为 0.49.0。打榜模式开启时 DBStudio 会停用，这是正常现象。

升级不会改动设置和存档；使用永久写入功能会修改存档。Mod 没恢复、联机提示"装的不一样"等情况见[常见问题](https://github.com/plge0n/DungeonBrawlMods/blob/main/docs/%E5%B8%B8%E8%A7%81%E9%97%AE%E9%A2%98.md)。

## 本版改动

- **防守模式核心遗物。** 满包也能在 2.5 米内手动领取自己的核心遗物。AutoPickup 会把核心奖励留给你比较、翻页和选择。
- **男枪扩容与弹药条。** 战术装填可按扩容后的容量补满，弹药条随容量调整。基础容量最多 12 发，原版弹匣卡另计。升容时增加空槽，降容时截掉多余弹药。
- **海克斯重试漏弹。** 单人重试回商店后，待选海克斯和待开的属性锻造会等原版选择结束，再在同一次休息弹出。局内关闭海克斯后，重试也保持停用。
- **休息阶段的存活判定。** 「波次结束」规则、海克斯的金币供养和果汁盒等效果可识别仍存活的玩家。慢炖、晾衣绳、回响等追加攻击按战斗状态触发。
- **保命取整与兼容检查。** 保命估算按游戏规则取整，特殊伤害修正和联机同步仍可能带来偏差。启动时会检查更多接口，提早发现保命、男枪、锻造等功能的不兼容。

本版已通过编译。此前三个修复分支检查到主菜单。以上五项都没有进局实测，遇到问题请从「Mod」列表导出报告反馈。

## 适配的游戏版本

每个 Mod 版本只适配一个游戏版本。游戏作者会在 Steam 放出历史版本，想固定游戏版本就下载下表里对应的「仅插件」包，步骤见[常见问题](https://github.com/plge0n/DungeonBrawlMods/blob/main/docs/%E5%B8%B8%E8%A7%81%E9%97%AE%E9%A2%98.md)。

| Mod 版本 | 适配游戏版本 | DBModKit |
|---|---|---|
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

## DungeonBrawl Mods 0.49 · Defense core relic, shotgun capacity, and other fixes

Supports game version **7.22**.

### Upgrading

1. Quit the game.
2. Workshop users: once Steam has downloaded the update, **run `install.bat` again** in the runtime item's folder (`<Steam library>\steamapps\workshop\content\4246640\3824690979\`).
   Zip users: extract the "plugins" package into the game folder, overwriting the old files.
3. Start the game, click the main-menu "Mod" button and check that DBModKit is at 0.49.0, along with AutoPickup and Hextech if installed. DBStudio is disabled when Ranked Mode is active; this is expected.

Upgrading leaves settings and saves intact; permanent card unlock modifies the save. If the mods don't come back or multiplayer says "installed differently", see the [FAQ](https://github.com/plge0n/DungeonBrawlMods/blob/main/docs/FAQ.md).

### Changes

- **Defense mode core relics.** You can claim your own core relic within 2.5 meters with a full bag. AutoPickup leaves core rewards for you to compare, browse, and choose manually.
- **Shotgun capacity and ammo bar.** Tactical reload fills the expanded magazine, and the ammo bar follows the current capacity. Base capacity caps at 12 shells, plus vanilla magazine card bonuses. Increasing capacity adds empty slots. Decreasing it trims excess ammo.
- **Missing Hextech rewards after retries.** After a solo retry returns you to the shop, queued Hextech picks and attribute forging open during the same break once the game's choice panel is free. Hextech stays off through retries if you turned it off mid-run.
- **Living players during breaks.** Wave-end rules and Hextech effects such as gold donations and Juice Box can recognize living players. Extra attacks such as Slow Cook, Clothesline, and Echo check the combat state before triggering.
- **Fatal-hit rounding and compatibility checks.** Fatal-hit protection estimates use the game's rounding rules. Special damage modifiers and multiplayer sync can still affect accuracy. Startup checks cover more game interfaces used by fatal-hit protection, shotgun ammo, forging, and other features.

This release passed the build. Three earlier fix branches were checked through main-menu startup. These five changes still need in-match testing. Please export a report from the Mod list if you run into a problem.

### Game versions

Each mod release works with exactly one game version. The game's author is publishing older game versions on Steam; to stay on one, download the matching "plugins" package from the table below (steps in the [FAQ](https://github.com/plge0n/DungeonBrawlMods/blob/main/docs/FAQ.md)).

| Mods version | Game version | DBModKit |
|---|---|---|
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
