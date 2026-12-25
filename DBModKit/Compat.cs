using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace DBModKit
{
    // 游戏每次更新都可能重新混淆，混淆名全部改变。启动时先用字符串+反射确认 GameRaw / Hooks 用到的成员都在，
    // 对不上就整体停用，避免补丁打到错误的方法上。这里不能直接引用游戏类型，否则类型改名时 JIT 阶段就会崩。
    internal static class Compat
    {
        // 测试过的游戏版本（Application.version）
        public static readonly string[] TestedVersions = { "7.25" };

        // 类型名 → 仅需检查是否存在的成员（字段/属性/方法，含继承自基类的）。
        private static readonly Dictionary<string, string[]> Required = new Dictionary<string, string[]>
        {
            ["bcp"] = new[] { "chrc", "bqhs", "bqhu", "bqiw", "bqin", "bqii", "bqja", "npt", "nqm", "MaxSkillNum", "MaxEquipNum" },
            ["bef"] = new[] { "oge", "brny", "brnz" },
            ["co"] = new[] { "cgxk", "cgxr", "cgxs", "cgxu", "cgxw", "cgxz", "cgyc", "cgxy" },
            ["fk"] = new[] { "fau", "exo", "fdm", "fdp", "fbn", "fam", "fap", "fdk", "fds", "fbz", "ezv", "ezs", "ezx", "fav", "fdx", "fcp", "fdt", "ezy" },
            ["bxl"] = new[] { "uhf" },
            ["bfi"] = new[] { "bruq", "brvd", "osb" },
            ["he"] = new[] { "bkcs" },
            ["bxd"] = new[] { "cigq", "bwux", "bwuz", "bwut", "bwva", "UpdateSkill", "Clear" },
            // 伤害来自哪个被动 / 装备 / 遗物 / Buff
            ["bgo"] = new[] { "lhl", "Exit" },
            ["zf"] = new[] { "bprd", "bpre", "bprf", "bprg", "bprh", "Init", "Clear", "mtm", "mud", "mue" },
            ["baq"] = new string[0],
            ["bhn"] = new[] { "bsft", "bsfv", "bsfz", "bsga", "bsgc", "lzo", "Exit", "pdi", "pdk", "bsfq", "bsfr", "bsfu", "bsgb", "peo", "pep" },
            ["wp"] = new[] { "bpfm" },
            ["yz"] = new[] { "bpmo", "mrq", "bpmi", "bpmz", "mpr", "mpz", "Init", "k15c52aa89d814cceb526be36a658326e", "bpmm", "bpnq", "k50dc7c468a244bccb436adc3f4b4e294", "kf8c67e3e386b4f639f017a980646aa7a", "k3b6763cc69f84fbeb0435a1c2fed4706" },
            ["AttackType"] = new[] { "Normal", "Skill", "Buff", "AttackEffect", "TrueDamage" },
            ["DamageSourceKind"] = new[] { "Default", "ActiveSkill", "Aura", "Status", "Reflect", "PassiveProc", "IllusoryWeapon" },
            ["bdr"] = new[] { "nuw" },
            ["bds"] = new[] { "brib", "bric", "brie", "brif", "brig", "brih" },
            ["bcy"] = new[] { "bram" },
            ["bva"] = new[] { "bweg", "tpq" },
            ["ProgressCombatFact"] = new[] { "Amount", "ShieldDamage", "SkillId", "Active", "Critical", "Normal" },
            // 存活判定（fix/rest-alive）
            ["RoleState"] = new[] { "Attack", "Dead", "None" },
            ["RoleModeBase"] = new[] { "addRange", "qnr", "myAnim", "qgi" },

            ["RoleType"] = new[] { "King", "Summon", "Player" },
            ["BattleModeId"] = new[] { "Defense" },
            ["ctv"] = new[] { "zfl", "zfv" },
            ["ctt"] = new string[0],
            ["LeaderboardUploadFailure"] = new[] { "InvalidData" },
            ["LeaderboardUploadStage"] = new string[0],
            ["hh"] = new[]
            {
                "maxHp", "authorityId", "fww", "fxd", "localRoleBuffDic", "gam", "fzi", "fvr", "chcg", "chcj", "chbl", "cixc", "roleName", "chbi", "bkfo", "fvs", "chch", "roleType",
                "henShinSkillId", "timer", "fzd", "fze", "isCheckAttack",
                "enemyDefeatedEvent", "activeSkillCastEvent", "criticalEvent", "dogeEvent",
                "chci", "chbz", "chby", "chbx", "chbk", "chbu", "chbv", "chbt", "chca", "chce", "chbh", "fxl", "fwt",
                "localActiveSkillCastEvent", "frb", "fry", "roleBuffManager",
                "k9385898d81114bc5a19d66b1bbbf9f84", "ke251d3339c01436a9475340d218f3fb8", "fyr", "gai", "fzh", "fzf", "fvq", "fvp", "fqi", "fvt", "overrideAnimSkillId",
            },
            ["od"] = new[]
            {
                "heroType", "jts", "chlu", "bmwk", "bmwl", "jgq", "AttackUpdate", "addDamagePercent", "addBossEnemy", "addEliteEnemy", "addNormalEnemy",
                "jit", "k839b4e2c03aa49e49e30b550c87190d8", "k2b63628f4adc4e508747ea2be6c1a71f",
                "k5c1b66eb095c4a3b8b55253f3f98aec7", "jar", "CmdPickItem", "playerAttribute", "roleSkillList", "jjs", "onPlayerLevelUp", "onPlayerRelife", "addBagItemEvent",
                "jgv", "jhz", "CmdAddNearbyHumanityShield", "onTeammateLevelUp", "CmdCreateItemByPosWithNum",
                "dieEvent", "CmdCreateSkill", "kaa5e98bc61514dcd8add4bf636922f6b", "ke07480b56b234156b39b545666f73211", "izy",
            },
            ["EnemyDefeatContext"] = new[] { "IsBoss", "IsElite", "ActualKillerNetId", "IsPveTeamCredit" },
            ["bse"] = Array.Empty<string>(),
            ["bqw"] = Array.Empty<string>(),
            ["DefenseStateMessage"] = new[] { "run", "sequence", "phase", "wave" },
            ["DefensePhase"] = new[] { "Running", "FinalDrain" },
            ["MyServerNetworkManager"] = new[] { "gtm", "chem" },
            ["ClientNetMessage"] = new[] { "clientNetOperation" },
            ["ClientNetOperation"] = new[] { "OnStartGame", "OnStartRest", "EnemyEnterTip", "OnGameOver" },
            ["RemainsData"] = new[] { "grade", "conditions", "isUnique", "isTeam", "runAcquireLimit", "mapTypes" },
            // 掉落物拾取
            ["beg"] = new[] { "broo", "oiz", "bros" },
            ["beh"] = new[] { "brou", "brov", "brow", "broy", "brot" },
            ["mr"] = new[] { "bmms" },
            ["mq"] = new[] { "isw" },
            ["bsr"] = new[] { "ssa", "bvfa", "bvfb", "bvff", "ssl", "k03e20832cd1243f8a7162718dc8ab8e4", "ka148b9b5e0b144fcbc7e7456c4bd3687", "k7d9c8e6b79004a0aa44395ab5423d5d8" },
            ["AudioManager"] = new[] { "ear" },
            ["ItemType"] = new[] { "Gold", "Gem", "STRBook", "Active_Book_D", "Passsive_Book_D", "GoldCoinBag_LV1", "Talisman_Roar", "Card_0" },
            ["clo"] = new[] { "xcw", "bjnd" },
            ["RoguelikeUIData"] = new[] { "name", "dec", "icon", "quality", "data" },
            ["GoldIncomeSource"] = new[] { "Gameplay" },
            ["LocalBuffType"] = new[] { "SacredEmberBlessing", "SkillHaste", "IronArmor" },
            ["bwc"] = new[] { "txp" },
            ["div"] = new[] { "cexw", "cexp" },
            ["dii"] = new[] { "cixg", "ceuy" },
            ["bni"] = new[] { "isBoss", "isElite" },
            ["bdw"] = new[] { "brji", "brjg", "brje", "brjf", "oas", "oaq", "oaa", "brjh", "brjv" },
            ["bct"] = new[] { "bqsg" },
            ["dc"] = new[] { "bjie" },
            ["HeroType"] = new string[0],
            ["EnemyType"] = new string[0],
            ["EnemySpawnKind"] = new string[0],
            ["RoleAttribute"] = new[]
            {
                "hp", "mp", "attackPower", "armor", "STR", "STRadd", "AGI", "AGIadd", "STA", "STAadd",
                "attackSpeed", "moveSpeed", "hpRecover", "mpRecover", "shiled",
            },
            ["ed"] = new[] { "erc", "bjnl" },
            ["cq"] = new[] { "efb", "efc", "bjed" },
            // 自定义被动
            ["bsd"] = new[] { "smc" },
            ["MirrorBossPlayerSnapshot"] = new[] { "skills", "player", "relics" },
            // 自定义遗物
            ["MirrorBossRelicSource"] = new[] { "relic" },
            ["ItemData"] = new[] { "name", "quality", "model" },
            ["EntryConditions"] = new[] { "None" },
            ["RelicValueType"] = new[] { "Normal", "Percent", "PercentConst", "InversePercent" },
            ["bda"] = new[] { "brav" },
            ["MirrorBossSkillSource"] = new[] { "activeSkill", "skillName" },
            ["PasssiveSkillEnum"] = new string[0],
            // 自定义装备（jy、ke、bba、oo、ez、de、cl、bpe、nn 在别的条目里）
            ["bfc"] = new[] { "ooc", "oog" },
            ["EquipSkillType"] = new[] { "None" },
            // Mod 资源
            ["bb"] = new[] { "dyf" },
            // 施法动作
            ["bcu"] = new[] { "bqtd" },
            // 自定义主动技能
            ["bxe"] = new string[0],
            ["Mirror.NetworkManager"] = new[] { "cewz" },
            ["cal"] = new[] { "uqq" },
            // 嵌套类型 dm.PlayerKingData / PlayerKingSkillData 的名字没混淆，按成员检查（映射重建工具不认 "de+X" 这种写法）
            ["dm"] = new[] { "PlayerKingData", "PlayerKingSkillData", "PlayerKingRelicData", "PlayerKingEquipData" },
            ["ckp"] = new[] { "cahn", "ciks", "wxb", "wwu" },
            ["ckq"] = new[] { "cajt", "cajv", "cajs", "wzu", "caju" },
            ["cak"] = new[]
            {
                "bxwf", "bxwz", "bxww", "bxwh", "bxwe", "cihr", "k030e7d738d07456e9fa292081e464f9f", "kf5207d2c46de468b9b7ffbb14e27ca63",
                "k065a18522fec4693a24ad8d03b9514d7", "kad096db1b84f47248edbdba14438d7c5", "k876fc4ea78724eb9b259f1401c2f960f",
                "kefdbb24a8cdb4a599267dd51a42f20d8", "kf72ac5291dac4e03b902d78eeaaebbe6", "bxwk", "bxwq", "bxxg",
                "k4eedfa060e1f4c23b02387398d1ee4fc", "lho", "uql", "bxwg",
            },
            // 英雄专属技能：buff、重试波次、波次配置、开场界面（被动基类 qp、bff、AttackType、DamageSourceKind 在上面，
            // 字典初始化器里重复的键会让后一条覆盖前一条，这里不能再写一遍）
            ["bws"] = new[] { "uby" },
            ["Buff无敌"] = new string[0],
            ["blp"] = new[] { "piv", "pix", "chtn" },
            ["SOSpawnConfig"] = new[] { "enemySpawnData" },
            ["RoguelikeEventType"] = new[] { "Roguelike" },
            ["cfu"] = new[] { "bjnd" },
            ["cfn"] = new[] { "vue" },
            ["PlayerDamageFeedbackKind"] = new string[0],
            ["ActiveSkillData"] = new[]
            {
                "tags", "indicator", "castingRange", "range", "cd", "canAuto", "icon",
                "damageBase", "damageValue", "cost", "duration", "interval", "chargingNum", "chargingCd",
            },
            ["ActiveSkillEnum"] = new[]
            {
                "None", "D_Execution", "S_Execution", "D_Alchemy", "S_Alchemy", "Bite", "ChickenDance", "RealChickenDance",
                "C_SpellThunder", "B_SwordMove", "A_SpellThunder",
            },
            ["SkillTag"] = new[] { "Heal", "Revive", "Shield", "Defense", "Buff", "Summon", "Aura", "Area", "Move", "Control", "Henshin", "Duration" },
            // 英雄皮肤
            ["cse"] = new[] { "yse", "yrw", "yrx", "yrr", "yrp", "ytl" },
            ["csk"] = new[] { "yug" },
            ["csp"] = new[] { "yvz", "ywa", "cinx", "yvu" },
            ["csj"] = new[] { "ccch" },
            ["csh"] = new[] { "yts" },
            ["bzj"] = new[] { "unq" },
            ["bth"] = new[] { "tfp" },
            ["csm"] = new[] { "yut" },
            // 皮肤同步：Steam 大厅成员数据
            ["bfp"] = new[] { "chss" },
            ["cf"] = new[] { "edn" },
            ["dfq"] = new[] { "hfi", "bdam", "bdaf", "bdag", "bdax" },
            ["dgf"] = new[] { "bdot" },
            ["WorkshopItemStatus"] = new[] { "publishedFileId", "installed", "heroId", "installFolder" },
            ["LocalWorkshopManifest"] = new[] { "heroId", "title", "heroName", "heroIcon", "author", "contentType", "bundleRelativePath", "bundleAssetName" },
        };

        // 卡牌保护单独检查。它失败时仅停用卡牌，其他 Mod 继续使用原来的兼容检查。
        private static readonly (string type, string[] members)[] CardRequired =
        {
            ("dm", new[] { "bjke", "bjkh", "cgyo", "cgyq", "bjlc", "elk", "elz", "emh", "emg", "eli", "ely" }),
            ("dm+GameSaveData", new[] { "maxCapacity", "cardCapacityProgressionVersion", "equipCards", "equipCardPresets", "currentEquipCardPresetIndex", "haveCardDataDic" }),
            ("dm+EquipCardPresetData", new[] { "presetName", "equipCards", "isSaved" }),
            ("bpb", new[] { "rpf", "rpn", "rpg", "bufe" }),
            ("bpb+HaveCardData", new[] { "cardId", "haveNum", "curProgress" }),
            ("cjh", new[] { "wps", "wpt", "wpm", "wpn", "wpz", "woy", "bjnd" }),
            ("bdw", new[] { "brjm" }),
            ("CardData", new[] { "capacity", "progress" }),
        };

        // 独立检查失败仅停用自动锻造。
        public static List<string> FindForgingMissing()
        {
            var forgingTier = NestedTypeName("bfc", "ForgingTier");
            var required = new (string type, string[] members)[] {
                (forgingTier, new[] { "Normal", "Gold" }),
                ("clo", new[] { "bjnd" }),
                ("RoguelikeUIData", new[] { "name", "quality", "data" }),
                ("co", new[] { "cgxu" }), ("bdw", new[] { "brjk" }), ("bcp", new[] { "chrc" }),
                ("ForgingData", new[] { "type", "isPercent" }),
            };
            var missing = new List<string>();
            foreach (var item in required) {
                var type = AccessTools.TypeByName(item.type);
                if (type == null) missing.Add(item.type);
                else foreach (string member in item.members) if (!HasMember(type, member)) missing.Add(item.type + "." + member);
            }
            CheckSignature("bfc", "oqe", new[] { forgingTier }, "System.Void", missing);
            CheckSignature("bfc", "oqf", new[] { "RoguelikeUIData" }, "System.Void", missing);
            CheckSignature("clo", "xcw", new[]
            {
                "RoguelikeUIData[]", "System.Action`1[RoguelikeUIData]", "System.String", NestedTypeName("clo", "RefreshActionEvent"),
                "System.Action", "System.Single", ListTypeName(NestedTypeName("dm", "TeamBuildData")), "System.String",
            }, "System.Void", missing);
            CheckSignature("clo", "xdg", new[] { "RoguelikeUIData" }, "System.Void", missing);
            CheckField("clo", "capl", "System.Action`1[RoguelikeUIData]", missing);
            return missing;
        }

        public static List<string> FindCardMissing()
        {
            var missing = new List<string>();
            foreach (var item in CardRequired)
            {
                var type = AccessTools.TypeByName(item.type);
                if (type == null) missing.Add(item.type);
                else foreach (string member in item.members)
                    if (!HasMember(type, member)) missing.Add(item.type + "." + member);
            }
            return missing;
        }

        public static string GameVersion => Application.version;

        public static bool IsTestedVersion => TestedVersions.Contains(GameVersion);

        // 这一版适配的游戏版本，给玩家看（游戏作者会放出历史版本，玩家可以把游戏固定在这个版本）
        public static string TargetVersion => string.Join("、", TestedVersions);

        // 返回缺失项；为空表示兼容
        public static List<string> FindMissing()
        {
            var missing = new List<string>();
            foreach (var kv in Required)
            {
                var type = AccessTools.TypeByName(kv.Key);
                if (type == null)
                {
                    missing.Add(kv.Key);
                    continue;
                }
                foreach (var member in kv.Value)
                    if (!HasMember(type, member))
                        missing.Add($"{kv.Key}.{member}");
            }

            CheckSignature("hh", "fop", new[] { "ActiveSkillEnum", "UnityEngine.Vector3", "System.Single", "System.Int32", "System.Int32" }, "System.Void", missing);
            CheckSignature("js", "Receive", new[] { "DefenseStateMessage" }, "System.Void", missing, isStatic: true);
            // 混淆后的访问器名不一定是 get_ + 属性名。
            var defense = AccessTools.TypeByName("js")?.GetProperty("blfj", DeclaredMembers | BindingFlags.Static);
            if (defense?.PropertyType != typeof(DefenseStateMessage) || defense.GetGetMethod()?.GetParameters().Length != 0)
                missing.Add("js.blfj (DefenseStateMessage 静态可读属性)");
            CheckSignature("EnemyLamentingSteed", "qcg", Array.Empty<string>(), "System.Void", missing);
            CheckField("EnemyLamentingSteed", "bsyr", "bds", missing);
            var generation = AccessTools.TypeByName("bds")?.GetProperty("brii", DeclaredMembers | BindingFlags.Instance);
            if (generation?.PropertyType != typeof(uint) || generation.GetGetMethod(true)?.GetParameters().Length != 0)
                missing.Add("bds.brii (uint 实例可读属性)");
            CheckSignature("bmd", "pky", new[] { "hh" }, "od", missing, isStatic: true);
            CheckField("beo", "brqb", "System.Collections.Generic.Dictionary`2[System.UInt32,od]", missing);
            CheckField("od", "bmsn", "System.UInt32", missing);
            CheckField("bxl", "bwwx", "hh", missing);
            CheckSignature("fk", "fap", new[] { "od", "ActiveSkillEnum", "UnityEngine.Vector3", "ActiveSkillData", "System.Single", "System.Int32", "System.Int32", "System.Boolean" }, "System.Boolean", missing, isStatic: true);
            CheckSignature("od", "jit", new[] { "System.Int32" }, "System.Void", missing);

            // 自动施法与致命伤害结算。
            CheckSignature("cak", "uql", Array.Empty<string>(), "System.Void", missing);
            CheckField("cak", "bxwz", "System.Boolean", missing);
            CheckSignature("fk", "ezz", new[] { "ActiveSkillEnum", "od", "System.Int32" }, "System.Boolean", missing, isStatic: true);
            CheckSignature("fk", "fac", new[] { "od", "System.Single", "System.Boolean" }, "hh", missing, isStatic: true);
            CheckSignature("bcp", "nrd", Array.Empty<string>(), "System.Single", missing, isStatic: true);
            CheckSignature("bcq", "nsq", new[] { "System.Double" }, "System.Int64", missing, isStatic: true);
            CheckSignature("hh", "fwx", new[]
            {
                "System.Double", "AttackType", "hh", "System.Single", "System.Boolean", "System.Boolean", "RoleHitFeedbackType",
                "ActiveSkillEnum", "in " + NestedTypeName("bva", "Origin"), "PlayerDamageFeedbackKind",
            }, "System.Int64", missing);

            // 三选一卡片和 Mod 资源。
            CheckSignature("cli", "xbm", new[] { "RoguelikeUIData", "System.Int32", "System.Boolean", "System.Int32" }, "System.Void", missing);
            CheckField("cli", "iconImg", "UnityEngine.UI.Image", missing);
            CheckSignature("UnityEngine.Resources", "Load", new[] { "System.String", "System.Type" }, "UnityEngine.Object", missing, isStatic: true);

            // 角色模式与网络控制权。
            CheckField("PlayerModeBase", "playerBase", "od", missing);
            var authority = AccessTools.TypeByName("dib")?.GetProperty("cixb", DeclaredMembers | BindingFlags.Instance);
            if (authority?.PropertyType != typeof(bool) || authority.GetGetMethod() == null)
                missing.Add("dib.cixb (System.Boolean 属性，需公开可读)");

            // 男枪容量与弹药（fix/shotgun-capacity）
            CheckSignature("PlayerShotgunMode", "tal", Array.Empty<string>(), "System.Void", missing);
            CheckField("PlayerShotgunMode", "bvmq", "btv", missing);
            CheckSignature("btv", "thk", new[] { "System.Int32", "System.Boolean" }, "System.Void", missing);
            CheckSignature("btv", "ths", Array.Empty<string>(), "System.Void", missing);
            CheckSignature("btv", "tht", new[] { "System.Int32", "System.Boolean" }, "System.Void", missing);
            var ammoType = AccessTools.TypeByName("btv");
            foreach (var name in new[] { "bvuz", "bvva" })
            {
                var property = ammoType?.GetProperty(name, DeclaredMembers | BindingFlags.Instance);
                if (property?.PropertyType != typeof(int) || property.GetGetMethod() == null)
                    missing.Add($"bnc.{name} (System.Int32 属性，需公开可读)");
            }
            CheckSignature("yn", "mlx", new[] { "PlayerShotgunMode" }, "System.Int32", missing, isStatic: true);

            // 技能形态：撕咬成长、炸弹初始化与噬魂一击。
            var biteGrowth = AccessTools.TypeByName("od")?.GetProperty("chlr", DeclaredMembers | BindingFlags.Instance);
            if (biteGrowth?.PropertyType != typeof(long) || !biteGrowth.CanRead || !biteGrowth.CanWrite)
                missing.Add("od.chlr (System.Int64 属性，需可读写)");
            CheckSignature("hh", "fxi", new[] { "System.Int64" }, "System.Void", missing);
            CheckSignature("PlayerBiteMode", "skd", Array.Empty<string>(), "System.Void", missing);
            CheckSignature("cab", "InitSkill", new[]
            {
                "ActiveSkillEnum", "hh", "UnityEngine.Vector3", "ActiveSkillData", "System.Int32", "System.Single", "System.Single",
            }, "System.Void", missing);
            CheckField("cab", "bxui", "System.Single", missing);
            CheckField("cab", "bxuj", "UnityEngine.GameObject", missing);
            CheckSignature("PlayerKoboldMode", "swl", Array.Empty<string>(), "System.Void", missing);
            CheckField("PlayerKoboldMode", "bvij", "System.Boolean", missing);
            CheckSignature("PlayerKoboldMode", "swh", new[] { "hh" }, "System.Void", missing);
            CheckSignature("PlayerKoboldMode", "swi", new[] { "System.Int32" }, "System.Void", missing);
            CheckSignature("PlayerKoboldMode", "sjz", new[] { "System.Int64" }, "System.Int64", missing);
            CheckField("PlayerThunderMode", "maxOrbCount", "System.Int32", missing);

            // 其余反射访问：属性加成、遗物工厂、血量、预警、技能表及特效池。
            CheckSignature("fk", "fei", new[] { "System.String", "System.Int32" }, "System.Void", missing, isStatic: true);
            CheckSignature("od", "jgu", new[] { "System.String" }, "bhn", missing, isStatic: true);
            CheckField("hh", "hp", "System.Int64", missing);
            CheckField("bdr", "brhy", ListTypeName("bds"), missing);
            CheckField("bfi", "brus", "System.Collections.Generic.Dictionary`2[System.String,System.Collections.Generic.List`1[System.Object]]", missing);
            CheckField("bfi", "brut", "System.Collections.Generic.Dictionary`2[System.String,System.Collections.Generic.List`1[System.Object]]", missing);
            CheckField("cak", "bxwr", "System.Single[]", missing);
            CheckField("bb", "biyd", "System.Collections.Generic.Dictionary`2[System.String,UnityEngine.GameObject]", missing, isStatic: true);
            CheckField("bb", "biye", "System.Collections.Generic.Dictionary`2[System.String,System.Collections.Generic.Queue`1[UnityEngine.GameObject]]", missing, isStatic: true);
            return missing;
        }

        private static bool HasMember(Type type, string name)
        {
            const BindingFlags all = DeclaredMembers | BindingFlags.Instance | BindingFlags.Static;
            for (var t = type; t != null; t = t.BaseType)
                if (t.GetMember(name, all).Length > 0)
                    return true;
            return false;
        }

        private const BindingFlags DeclaredMembers = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        // 外层及元素类型名作为实参传入，供 Remap 识别。嵌套声明仍按 Remap README 复核。
        private static string NestedTypeName(string declaringType, string nestedType) => $"{declaringType}+{nestedType}";

        private static string ListTypeName(string elementType) => $"{typeof(List<>).FullName}[{elementType}]";

        private static void CheckSignature(string typeName, string name, string[] parameters, string returns, List<string> missing, bool isStatic = false)
        {
            var flags = DeclaredMembers | (isStatic ? BindingFlags.Static : BindingFlags.Instance);
            var type = AccessTools.TypeByName(typeName);
            var ok = type?.GetMethods(flags).Any(m => m.Name == name && !m.IsGenericMethod
                && m.ReturnType.ToString() == returns
                && m.GetParameters().Select(p => p.IsIn && p.ParameterType.IsByRef && !p.IsOut
                    ? $"in {p.ParameterType.GetElementType()}"
                    : p.ParameterType.ToString()).SequenceEqual(parameters)) == true;
            if (!ok) missing.Add($"{typeName}.{name}({string.Join(", ", parameters)}) 签名");
        }

        private static void CheckField(string typeName, string name, string fieldType, List<string> missing, bool isStatic = false)
        {
            var flags = DeclaredMembers | (isStatic ? BindingFlags.Static : BindingFlags.Instance);
            var field = AccessTools.TypeByName(typeName)?.GetField(name, flags);
            if (field?.FieldType.ToString() != fieldType)
                missing.Add($"{typeName}.{name} ({fieldType} 字段)");
        }
    }
}
