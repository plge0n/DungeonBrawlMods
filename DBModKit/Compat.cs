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
        public static readonly string[] TestedVersions = { "7.24" };

        // 类型名 → 仅需检查是否存在的成员（字段/属性/方法，含继承自基类的）。
        private static readonly Dictionary<string, string[]> Required = new Dictionary<string, string[]>
        {
            ["vy"] = new[] { "cbkt", "bkjs", "bkju", "bkkw", "bkkn", "bkki", "bkla", "kry", "ksr", "MaxSkillNum", "MaxEquipNum" },
            ["xo"] = new[] { "lie", "blpy", "blpz" },
            ["cm"] = new[] { "cawe", "cawl", "cawm", "cawo", "cawq", "cawt", "caww", "caws" },
            ["fi"] = new[] { "ets", "eqo", "ewk", "ewn", "eul", "etl", "etn", "ewi", "ewq", "eux", "esv", "ess", "esx", "ett", "ewv", "evn", "ewr", "esy" },
            ["bqt"] = new[] { "rit" },
            ["yr"] = new[] { "blwp", "blxc", "lua" },
            ["fy"] = new[] { "bgto" },
            ["bql"] = new[] { "ccad", "bqwk", "bqwm", "bqwg", "bqwn", "UpdateSkill", "Clear" },
            // 伤害来自哪个被动 / 装备 / 遗物 / Buff
            ["zx"] = new[] { "lzi", "Exit" },
            ["sg"] = new[] { "bjtd", "bjte", "bjtf", "bjtg", "bjth", "Init", "Clear", "jvt", "jwj", "jwk" },
            ["tw"] = new string[0],
            ["bax"] = new[] { "bmhs", "bmhu", "bmhy", "bmhz", "bmib", "jcb", "Exit", "mfn", "mfp", "bmhp", "bmhq", "bmht", "bmia", "mgt", "mgu" },
            ["pg"] = new[] { "bjhm" },
            ["rv"] = new[] { "bjoo", "jtz", "bjoi", "bjoz", "jsa", "jsi", "Init", "k64dc56e0b2d94878b9409bd0a9efc93b", "bjom", "bjpq", "k888b5b25f6f443c7815c58f508f3930a", "k78cf5a148d05439ba2e9fc1eda21a2e8", "kd9fb3b28bd2542a3ac2614cc653ef73a" },
            ["AttackType"] = new[] { "Normal", "Skill", "Buff", "AttackEffect", "TrueDamage" },
            ["DamageSourceKind"] = new[] { "Default", "ActiveSkill", "Aura", "Status", "Reflect", "PassiveProc", "IllusoryWeapon" },
            ["xa"] = new[] { "kxa" },
            ["xb"] = new[] { "blkb", "blkc", "blke", "blkf", "blkg", "blkh" },
            ["wh"] = new[] { "blcm" },
            ["boi"] = new[] { "bqft", "qra" },
            ["ProgressCombatFact"] = new[] { "Amount", "ShieldDamage", "SkillId", "Active", "Critical", "Normal" },
            // 存活判定（fix/rest-alive）
            ["RoleState"] = new[] { "Attack", "Dead", "None" },
            ["RoleModeBase"] = new[] { "addRange", "npv", "myAnim", "nil" },

            ["RoleType"] = new[] { "King", "Summon", "Player" },
            ["BattleModeId"] = new[] { "Defense" },
            ["cna"] = new[] { "wfz", "wgj" },
            ["cmy"] = new string[0],
            ["LeaderboardUploadFailure"] = new[] { "InvalidData" },
            ["LeaderboardUploadStage"] = new string[0],
            ["gb"] = new[]
            {
                "maxHp", "authorityId", "fjb", "fji", "localRoleBuffDic", "fmp", "flm", "fhw", "cbat", "cbaw", "cazy", "ccqm", "roleName", "cazv", "bgwk", "fhx", "cbau", "roleType",
                "henShinSkillId", "timer", "flh", "fli", "isCheckAttack",
                "enemyDefeatedEvent", "activeSkillCastEvent", "criticalEvent", "dogeEvent",
                "cbav", "cbam", "cbal", "cbak", "cazx", "cbah", "cbai", "cbag", "cban", "cbar", "cazu", "fjq", "fiy",
                "localActiveSkillCastEvent", "fdb", "fdx", "roleBuffManager",
                "fhm", "fhi", "fkv", "fml", "fll", "flj", "fhv", "fhu", "fci", "fhy", "overrideAnimSkillId",
            },
            ["jn"] = new[]
            {
                "heroType", "hke", "cbfr", "bhue", "bhuf", "gxi", "AttackUpdate", "addDamagePercent", "addBossEnemy", "addEliteEnemy", "addNormalEnemy",
                "gzp", "kd509f956e991411c93833852193f96ff", "k8c4867e8ce854beab18bf5097b81d1a6",
                "gxl", "grk", "CmdPickItem", "playerAttribute", "roleSkillList", "hao", "onPlayerLevelUp", "onPlayerRelife", "addBagItemEvent",
                "gxq", "gyv", "CmdAddNearbyHumanityShield", "onTeammateLevelUp", "CmdCreateItemByPosWithNum",
                "dieEvent", "CmdCreateSkill", "gxr", "gxo", "gqr",
            },
            ["EnemyDefeatContext"] = new[] { "IsBoss", "IsElite", "ActualKillerNetId", "IsPveTeamCredit" },
            ["blm"] = Array.Empty<string>(),
            ["bke"] = Array.Empty<string>(),
            ["DefenseStateMessage"] = new[] { "run", "sequence", "phase", "wave" },
            ["DefensePhase"] = new[] { "Running", "FinalDrain" },
            ["MyServerNetworkManager"] = new[] { "ief", "cbhh" },
            ["ClientNetMessage"] = new[] { "clientNetOperation" },
            ["ClientNetOperation"] = new[] { "OnStartGame", "OnStartRest", "EnemyEnterTip", "OnGameOver" },
            ["RemainsData"] = new[] { "grade", "conditions", "isUnique", "isTeam", "runAcquireLimit", "mapTypes" },
            // 掉落物拾取
            ["xp"] = new[] { "blqo", "lkz", "blqs" },
            ["xq"] = new[] { "blqu", "blqv", "blqw", "blqy", "blqt" },
            ["ia"] = new[] { "bhlh" },
            ["hz"] = new[] { "gkm" },
            ["blz"] = new[] { "ptp", "bpgr", "bpgs", "bpgw", "puc", "kcaec1b4ca2454e1383f693cfa40f7089", "kd573dcb4d6254cb6bec5031863aceb02", "k7ff7c28a322449038c0f4bcbd0f8b5a0" },
            ["AudioManager"] = new[] { "dtw" },
            ["ItemType"] = new[] { "Gold", "Gem", "STRBook", "Active_Book_D", "Passsive_Book_D", "GoldCoinBag_LV1", "Talisman_Roar", "Card_0" },
            ["cew"] = new[] { "ueb", "bgmj" },
            ["RoguelikeUIData"] = new[] { "name", "dec", "icon", "quality", "data" },
            ["GoldIncomeSource"] = new[] { "Gameplay" },
            ["LocalBuffType"] = new[] { "SacredEmberBlessing", "SkillHaste", "IronArmor" },
            ["bpk"] = new[] { "qyz" },
            ["dbw"] = new[] { "bywm", "bywf" },
            ["dbj"] = new[] { "ccqq", "byto" },
            ["bgr"] = new[] { "isBoss", "isElite" },
            ["xf"] = new[] { "blli", "bllg", "blle", "bllf", "lcu", "lcs", "lcc", "bllh", "bllv" },
            ["wc"] = new[] { "bkug" },
            ["da"] = new[] { "bghk" },
            ["HeroType"] = new string[0],
            ["EnemyType"] = new string[0],
            ["EnemySpawnKind"] = new string[0],
            ["RoleAttribute"] = new[]
            {
                "hp", "mp", "attackPower", "armor", "STR", "STRadd", "AGI", "AGIadd", "STA", "STAadd",
                "attackSpeed", "moveSpeed", "hpRecover", "mpRecover", "shiled",
            },
            ["eb"] = new[] { "ekb", "bgmr" },
            ["co"] = new[] { "dye", "dyf", "bgdn" },
            // 自定义被动
            ["bll"] = new[] { "pnq" },
            ["MirrorBossPlayerSnapshot"] = new[] { "skills", "player", "relics" },
            // 自定义遗物
            ["MirrorBossRelicSource"] = new[] { "relic" },
            ["ItemData"] = new[] { "name", "quality", "model" },
            ["EntryConditions"] = new[] { "None" },
            ["RelicValueType"] = new[] { "Normal", "Percent", "PercentConst", "InversePercent" },
            ["wj"] = new[] { "blcv" },
            ["MirrorBossSkillSource"] = new[] { "activeSkill", "skillName" },
            ["PasssiveSkillEnum"] = new string[0],
            // 自定义装备（jy、ke、bba、oo、ez、de、cl、bpe、nn 在别的条目里）
            ["yl"] = new[] { "lqb", "lqf" },
            ["EquipSkillType"] = new[] { "None" },
            // Mod 资源
            ["u"] = new[] { "drk" },
            // 施法动作
            ["wd"] = new[] { "bkvd" },
            // 自定义主动技能
            ["bqm"] = new string[0],
            ["Mirror.NetworkManager"] = new[] { "byvp" },
            ["btu"] = new[] { "rsh" },
            // 嵌套类型 dk.PlayerKingData / PlayerKingSkillData 的名字没混淆，按成员检查（映射重建工具不认 "de+X" 这种写法）
            ["dk"] = new[] { "PlayerKingData", "PlayerKingSkillData", "PlayerKingRelicData", "PlayerKingEquipData" },
            ["cdx"] = new[] { "buhr", "ccef", "tyk", "tye" },
            ["cdy"] = new[] { "bujm", "bujo", "bujl", "uax", "bujn" },
            ["btt"] = new[]
            {
                "brxs", "brym", "bryj", "brxu", "brxr", "ccbe", "k6bfaa1c394184933919a77ea0983bd5b", "kc1ab9775073e4ac9b8ac473576645199",
                "k330af61c32ee4fe4b03d9bd3096a2145", "k51b618e8a8b94398994c782fa0566d43", "k11ddfc4220414aaeb86b19a6bf3828e6",
                "kd9cf3873926d47ff9bbb07a3b3a6e0df", "kc504e1b0b8314750b63af2becf8f8943", "brxx", "bryd", "bryt",
                "k086b0fb09d4f4f97b827ddf20dc81d0d", "lzp", "rsc", "brxt",
            },
            // 英雄专属技能：buff、重试波次、波次配置、开场界面（被动基类 qp、bff、AttackType、DamageSourceKind 在上面，
            // 字典初始化器里重复的键会让后一条覆盖前一条，这里不能再写一遍）
            ["bqa"] = new[] { "rdj" },
            ["Buff无敌"] = new string[0],
            ["bey"] = new[] { "mla", "mlc", "cbnd" },
            ["SOSpawnConfig"] = new[] { "enemySpawnData" },
            ["RoguelikeEventType"] = new[] { "Roguelike" },
            ["bza"] = new[] { "bgmj" },
            ["byt"] = new[] { "svy" },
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
            ["cli"] = new[] { "vss", "vsk", "vsl", "vsf", "vsd", "vtz" },
            ["clo"] = new[] { "vuu" },
            ["clt"] = new[] { "vwn", "vwo", "cchh", "vwi" },
            ["cln"] = new[] { "bway" },
            ["cll"] = new[] { "vug" },
            ["bsr"] = new[] { "rpj" },
            ["bmp"] = new[] { "qgz" },
            ["clq"] = new[] { "vvh" },
            // 皮肤同步：Steam 大厅成员数据
            ["yy"] = new[] { "cbmj" },
            ["cc"] = new[] { "dwt" },
            ["cys"] = new[] { "klz", "iwd", "zzs", "zzt", "baak" },
            ["czh"] = new[] { "baoj" },
            ["WorkshopItemStatus"] = new[] { "publishedFileId", "installed", "heroId", "installFolder" },
            ["LocalWorkshopManifest"] = new[] { "heroId", "title", "heroName", "heroIcon", "author", "contentType", "bundleRelativePath", "bundleAssetName" },
        };

        // 卡牌保护单独检查。它失败时仅停用卡牌，其他 Mod 继续使用原来的兼容检查。
        private static readonly (string type, string[] members)[] CardRequired =
        {
            ("dk", new[] { "bgjk", "bgjn", "caxi", "caxj", "bgki", "eek", "eez", "efh", "efg", "eei", "eey" }),
            ("dk+GameSaveData", new[] { "maxCapacity", "cardCapacityProgressionVersion", "equipCards", "equipCardPresets", "currentEquipCardPresetIndex", "haveCardDataDic" }),
            ("dk+EquipCardPresetData", new[] { "presetName", "equipCards", "isSaved" }),
            ("bij", new[] { "oqy", "org", "oqz", "bogs" }),
            ("bij+HaveCardData", new[] { "cardId", "haveNum", "curProgress" }),
            ("ccp", new[] { "tre", "trf", "tqy", "tqz", "trl", "tqk", "bgmj" }),
            ("xf", new[] { "bllm" }),
            ("CardData", new[] { "capacity", "progress" }),
        };

        // 独立检查失败仅停用自动锻造。
        public static List<string> FindForgingMissing()
        {
            var forgingTier = NestedTypeName("yl", "ForgingTier");
            var required = new (string type, string[] members)[] {
                (forgingTier, new[] { "Normal", "Gold" }),
                ("cew", new[] { "bgmj" }),
                ("RoguelikeUIData", new[] { "name", "quality", "data" }),
                ("cm", new[] { "cawo" }), ("xf", new[] { "bllk" }), ("vy", new[] { "cbkt" }),
                ("ForgingData", new[] { "type", "isPercent" }),
            };
            var missing = new List<string>();
            foreach (var item in required) {
                var type = AccessTools.TypeByName(item.type);
                if (type == null) missing.Add(item.type);
                else foreach (string member in item.members) if (!HasMember(type, member)) missing.Add(item.type + "." + member);
            }
            CheckSignature("yl", "lsd", new[] { forgingTier }, "System.Void", missing);
            CheckSignature("yl", "lse", new[] { "RoguelikeUIData" }, "System.Void", missing);
            CheckSignature("cew", "ueb", new[]
            {
                "RoguelikeUIData[]", "System.Action`1[RoguelikeUIData]", "System.String", NestedTypeName("cew", "RefreshActionEvent"),
                "System.Action", "System.Single", ListTypeName(NestedTypeName("dk", "TeamBuildData")), "System.String",
            }, "System.Void", missing);
            CheckSignature("cew", "uel", new[] { "RoguelikeUIData" }, "System.Void", missing);
            CheckField("cew", "bupd", "System.Action`1[RoguelikeUIData]", missing);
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

            CheckSignature("gb", "faq", new[] { "ActiveSkillEnum", "UnityEngine.Vector3", "System.Single", "System.Int32", "System.Int32" }, "System.Void", missing);
            CheckSignature("gj", "fya", new[] { "DefenseStateMessage" }, "System.Void", missing, isStatic: true);
            // 混淆后的访问器名不一定是 get_ + 属性名。
            var defense = AccessTools.TypeByName("gj")?.GetProperty("bgzq", DeclaredMembers | BindingFlags.Static);
            if (defense?.PropertyType != typeof(DefenseStateMessage) || defense.GetGetMethod()?.GetParameters().Length != 0)
                missing.Add("gj.bgzq (DefenseStateMessage 静态可读属性)");
            CheckSignature("EnemyLamentingSteed", "nei", Array.Empty<string>(), "System.Void", missing);
            CheckField("EnemyLamentingSteed", "bnao", "xb", missing);
            var generation = AccessTools.TypeByName("xb")?.GetProperty("blki", DeclaredMembers | BindingFlags.Instance);
            if (generation?.PropertyType != typeof(uint) || generation.GetGetMethod(true)?.GetParameters().Length != 0)
                missing.Add("xb.blki (uint 实例可读属性)");
            CheckSignature("bfm", "mnd", new[] { "gb" }, "jn", missing, isStatic: true);
            CheckField("xx", "blsb", "System.Collections.Generic.Dictionary`2[System.UInt32,jn]", missing);
            CheckField("jn", "bhqy", "System.UInt32", missing);
            CheckField("bqt", "bqyk", "gb", missing);
            CheckSignature("fi", "etn", new[] { "jn", "ActiveSkillEnum", "UnityEngine.Vector3", "ActiveSkillData", "System.Single", "System.Int32", "System.Int32", "System.Boolean" }, "System.Boolean", missing, isStatic: true);
            CheckSignature("jn", "gzp", new[] { "System.Int32" }, "System.Void", missing);

            // 自动施法与致命伤害结算。
            CheckSignature("btt", "rsc", Array.Empty<string>(), "System.Void", missing);
            CheckField("btt", "brym", "System.Boolean", missing);
            CheckSignature("fi", "esz", new[] { "ActiveSkillEnum", "jn", "System.Int32" }, "System.Boolean", missing, isStatic: true);
            CheckSignature("fi", "etc", new[] { "jn", "System.Single", "System.Boolean" }, "gb", missing, isStatic: true);
            CheckSignature("vy", "kti", Array.Empty<string>(), "System.Single", missing, isStatic: true);
            CheckSignature("vz", "kuv", new[] { "System.Double" }, "System.Int64", missing, isStatic: true);
            CheckSignature("gb", "fjc", new[]
            {
                "System.Double", "AttackType", "gb", "System.Single", "System.Boolean", "System.Boolean", "RoleHitFeedbackType",
                "ActiveSkillEnum", "in " + NestedTypeName("boi", "Origin"), "PlayerDamageFeedbackKind",
            }, "System.Int64", missing);

            // 三选一卡片和 Mod 资源。
            CheckSignature("ceq", "ucr", new[] { "RoguelikeUIData", "System.Int32", "System.Boolean", "System.Int32" }, "System.Void", missing);
            CheckField("ceq", "iconImg", "UnityEngine.UI.Image", missing);
            CheckSignature("UnityEngine.Resources", "Load", new[] { "System.String", "System.Type" }, "UnityEngine.Object", missing, isStatic: true);

            // 角色模式与网络控制权。
            CheckField("PlayerModeBase", "playerBase", "jn", missing);
            var authority = AccessTools.TypeByName("dbd")?.GetProperty("ccql", DeclaredMembers | BindingFlags.Instance);
            if (authority?.PropertyType != typeof(bool) || authority.GetGetMethod() == null)
                missing.Add("dbd.ccql (System.Boolean 属性，需公开可读)");

            // 男枪容量与弹药（fix/shotgun-capacity）
            CheckSignature("PlayerShotgunMode", "qbx", Array.Empty<string>(), "System.Void", missing);
            CheckField("PlayerShotgunMode", "bpod", "bnc", missing);
            CheckSignature("bnc", "qiv", new[] { "System.Int32", "System.Boolean" }, "System.Void", missing);
            CheckSignature("bnc", "qjd", Array.Empty<string>(), "System.Void", missing);
            CheckSignature("bnc", "qje", new[] { "System.Int32", "System.Boolean" }, "System.Void", missing);
            var ammoType = AccessTools.TypeByName("bnc");
            foreach (var name in new[] { "bpwm", "bpwn" })
            {
                var property = ammoType?.GetProperty(name, DeclaredMembers | BindingFlags.Instance);
                if (property?.PropertyType != typeof(int) || property.GetGetMethod() == null)
                    missing.Add($"bnc.{name} (System.Int32 属性，需公开可读)");
            }
            CheckSignature("ri", "jog", new[] { "PlayerShotgunMode" }, "System.Int32", missing, isStatic: true);

            // 技能形态：撕咬成长、炸弹初始化与噬魂一击。
            var biteGrowth = AccessTools.TypeByName("jn")?.GetProperty("cbfo", DeclaredMembers | BindingFlags.Instance);
            if (biteGrowth?.PropertyType != typeof(long) || !biteGrowth.CanRead || !biteGrowth.CanWrite)
                missing.Add("jn.cbfo (System.Int64 属性，需可读写)");
            CheckSignature("gb", "fjn", new[] { "System.Int64" }, "System.Void", missing);
            CheckSignature("PlayerBiteMode", "pls", Array.Empty<string>(), "System.Void", missing);
            CheckSignature("btj", "InitSkill", new[]
            {
                "ActiveSkillEnum", "gb", "UnityEngine.Vector3", "ActiveSkillData", "System.Int32", "System.Single", "System.Single",
            }, "System.Void", missing);
            CheckField("btj", "brvv", "System.Single", missing);
            CheckField("btj", "brvw", "UnityEngine.GameObject", missing);
            CheckSignature("PlayerKoboldMode", "pya", Array.Empty<string>(), "System.Void", missing);
            CheckField("PlayerKoboldMode", "bpka", "System.Boolean", missing);
            CheckSignature("PlayerKoboldMode", "pxw", new[] { "gb" }, "System.Void", missing);
            CheckSignature("PlayerKoboldMode", "pxx", new[] { "System.Int32" }, "System.Void", missing);
            CheckSignature("PlayerKoboldMode", "plo", new[] { "System.Int64" }, "System.Int64", missing);
            CheckField("PlayerThunderMode", "maxOrbCount", "System.Int32", missing);

            // 其余反射访问：属性加成、遗物工厂、血量、预警、技能表及特效池。
            CheckSignature("fi", "exf", new[] { "System.String", "System.Int32" }, "System.Void", missing, isStatic: true);
            CheckSignature("jn", "gxn", new[] { "System.String" }, "bax", missing, isStatic: true);
            CheckField("gb", "hp", "System.Int64", missing);
            CheckField("xa", "bljy", ListTypeName("xb"), missing);
            CheckField("yr", "blwr", "System.Collections.Generic.Dictionary`2[System.String,System.Collections.Generic.List`1[System.Object]]", missing);
            CheckField("yr", "blws", "System.Collections.Generic.Dictionary`2[System.String,System.Collections.Generic.List`1[System.Object]]", missing);
            CheckField("btt", "brye", "System.Single[]", missing);
            CheckField("u", "bfxo", "System.Collections.Generic.Dictionary`2[System.String,UnityEngine.GameObject]", missing, isStatic: true);
            CheckField("u", "bfxp", "System.Collections.Generic.Dictionary`2[System.String,System.Collections.Generic.Queue`1[UnityEngine.GameObject]]", missing, isStatic: true);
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
