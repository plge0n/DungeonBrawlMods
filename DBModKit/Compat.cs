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
        public static readonly string[] TestedVersions = { "7.23" };

        // 类型名 → 仅需检查是否存在的成员（字段/属性/方法，含继承自基类的）。
        private static readonly Dictionary<string, string[]> Required = new Dictionary<string, string[]>
        {
            ["vy"] = new[] { "cbkr", "bkjq", "bkjs", "bkku", "bkkl", "bkkg", "bkky", "krx", "ksq", "MaxSkillNum", "MaxEquipNum" },
            ["xo"] = new[] { "lid", "blpw", "blpx" },
            ["cm"] = new[] { "cawc", "cawj", "cawk", "cawm", "cawo", "cawr", "cawu", "cawq" },
            ["fi"] = new[] { "etr", "eqn", "ewj", "ewm", "euk", "etk", "etm", "ewh", "ewp", "euw", "esu", "esr", "esw", "ets", "ewu", "evm", "ewq", "esx" },
            ["bqt"] = new[] { "rir" },
            ["yr"] = new[] { "blwn", "blxa", "ltz" },
            ["fy"] = new[] { "bgtm" },
            ["bql"] = new[] { "ccab", "bqwi", "bqwk", "bqwe", "bqwl", "UpdateSkill", "Clear" },
            // 伤害来自哪个被动 / 装备 / 遗物 / Buff
            ["zx"] = new[] { "lzh", "Exit" },
            ["sg"] = new[] { "bjtb", "bjtc", "bjtd", "bjte", "bjtf", "Init", "Clear", "jvs", "jwi", "jwj" },
            ["tw"] = new string[0],
            ["bax"] = new[] { "bmhq", "bmhs", "bmhw", "bmhx", "bmhz", "jca", "Exit", "mfm", "mfo", "bmhn", "bmho", "bmhr", "bmhy", "mgs", "mgt" },
            ["pg"] = new[] { "bjhk" },
            ["rv"] = new[] { "bjom", "jty", "bjog", "bjox", "jrz", "jsh", "Init", "keb6fad60a44f45e3a1ef7e9181256127", "bjok", "bjpo", "k81c1988875eb4ec7ac7ab8591bf4666d", "kaead9edbaa6c4a43924d8e55071319da", "kacf61f2cfe2a41dc8cad094a21ed6bf0" },
            ["AttackType"] = new[] { "Normal", "Skill", "Buff", "AttackEffect", "TrueDamage" },
            ["DamageSourceKind"] = new[] { "Default", "ActiveSkill", "Aura", "Status", "Reflect", "PassiveProc", "IllusoryWeapon" },
            ["xa"] = new[] { "kwz" },
            ["xb"] = new[] { "bljz", "blka", "blkc", "blkd", "blke", "blkf" },
            ["wh"] = new[] { "blck" },
            ["boi"] = new[] { "bqfr", "qqy" },
            ["ProgressCombatFact"] = new[] { "Amount", "ShieldDamage", "SkillId", "Active", "Critical", "Normal" },
            // 存活判定（fix/rest-alive）
            ["RoleState"] = new[] { "Attack", "Dead", "None" },
            ["RoleModeBase"] = new[] { "addRange", "npu", "myAnim", "nik" },

            ["RoleType"] = new[] { "King", "Summon", "Player" },
            ["BattleModeId"] = new[] { "Defense" },
            ["cna"] = new[] { "wfx", "wgh" },
            ["cmy"] = new string[0],
            ["LeaderboardUploadFailure"] = new[] { "InvalidData" },
            ["LeaderboardUploadStage"] = new string[0],
            ["gb"] = new[]
            {
                "maxHp", "authorityId", "fja", "fjh", "localRoleBuffDic", "fmo", "fll", "fhv", "cbar", "cbau", "cazw", "ccqk", "roleName", "cazt", "bgwi", "fhw", "cbas", "roleType",
                "henShinSkillId", "timer", "flg", "flh", "isCheckAttack",
                "enemyDefeatedEvent", "activeSkillCastEvent", "criticalEvent", "dogeEvent",
                "cbat", "cbak", "cbaj", "cbai", "cazv", "cbaf", "cbag", "cbae", "cbal", "cbap", "cazs", "fjp", "fix",
                "localActiveSkillCastEvent", "fda", "fdw", "roleBuffManager",
                "fhl", "fhh", "fku", "fmk", "flk", "fli", "fhu", "fht", "fhx", "overrideAnimSkillId",
            },
            ["jn"] = new[]
            {
                "heroType", "hkd", "cbfp", "bhuc", "bhud", "gxh", "AttackUpdate", "addDamagePercent", "addBossEnemy", "addEliteEnemy", "addNormalEnemy",
                "gzo", "kf9a9ede4bfb94aa6829f218bc677e6b5", "ka998f1631f534a2da00dcad8255338a1",
                "gxk", "grj", "CmdPickItem", "playerAttribute", "roleSkillList", "han", "onPlayerLevelUp", "onPlayerRelife", "addBagItemEvent",
                "gxp", "gyu", "CmdAddNearbyHumanityShield", "onTeammateLevelUp", "CmdCreateItemByPosWithNum",
                "dieEvent", "fch", "CmdCreateSkill", "gxq", "gxn", "gqq",
            },
            ["EnemyDefeatContext"] = new[] { "IsBoss", "IsElite", "ActualKillerNetId", "IsPveTeamCredit" },
            ["blm"] = Array.Empty<string>(),
            ["bke"] = Array.Empty<string>(),
            ["DefenseStateMessage"] = new[] { "run", "sequence", "phase", "wave" },
            ["DefensePhase"] = new[] { "Running", "FinalDrain" },
            ["MyServerNetworkManager"] = new[] { "iee", "cbhf" },
            ["ClientNetMessage"] = new[] { "clientNetOperation" },
            ["ClientNetOperation"] = new[] { "OnStartGame", "OnStartRest", "EnemyEnterTip", "OnGameOver" },
            ["RemainsData"] = new[] { "grade", "conditions", "isUnique", "isTeam", "runAcquireLimit", "mapTypes" },
            // 掉落物拾取
            ["xp"] = new[] { "blqm", "lky", "blqq" },
            ["xq"] = new[] { "blqs", "blqt", "blqu", "blqw", "blqr" },
            ["ia"] = new[] { "bhlf" },
            ["hz"] = new[] { "gkl" },
            ["blz"] = new[] { "pto", "bpgp", "bpgq", "bpgu", "pub", "k358f8093a6164454a661559814f270b3", "k1714ef0e199e424b82f4ec55c05e17e9", "k1a852063715743adafc940e56170360f" },
            ["AudioManager"] = new[] { "dtw" },
            ["ItemType"] = new[] { "Gold", "Gem", "STRBook", "Active_Book_D", "Passsive_Book_D", "GoldCoinBag_LV1", "Talisman_Roar", "Card_0" },
            ["cew"] = new[] { "udz", "bgmh" },
            ["RoguelikeUIData"] = new[] { "name", "dec", "icon", "quality", "data" },
            ["GoldIncomeSource"] = new[] { "Gameplay" },
            ["LocalBuffType"] = new[] { "SacredEmberBlessing", "SkillHaste", "IronArmor" },
            ["bpk"] = new[] { "qyx" },
            ["dbw"] = new[] { "bywk", "bywd" },
            ["dbj"] = new[] { "ccqo", "bytm" },
            ["bgr"] = new[] { "isBoss", "isElite" },
            ["xf"] = new[] { "bllg", "blle", "bllc", "blld", "lct", "lcr", "lcb", "bllf", "bllt" },
            ["wc"] = new[] { "bkue" },
            ["da"] = new[] { "bghi" },
            ["HeroType"] = new string[0],
            ["EnemyType"] = new string[0],
            ["EnemySpawnKind"] = new string[0],
            ["RoleAttribute"] = new[]
            {
                "hp", "mp", "attackPower", "armor", "STR", "STRadd", "AGI", "AGIadd", "STA", "STAadd",
                "attackSpeed", "moveSpeed", "hpRecover", "mpRecover", "shiled",
            },
            ["eb"] = new[] { "eka", "bgmp" },
            ["co"] = new[] { "dyd", "dye", "bgdl" },
            // 自定义被动
            ["bll"] = new[] { "pnp" },
            ["MirrorBossPlayerSnapshot"] = new[] { "skills", "player", "relics" },
            // 自定义遗物
            ["MirrorBossRelicSource"] = new[] { "relic" },
            ["ItemData"] = new[] { "name", "quality", "model" },
            ["EntryConditions"] = new[] { "None" },
            ["RelicValueType"] = new[] { "Normal", "Percent", "PercentConst", "InversePercent" },
            ["wj"] = new[] { "blct" },
            ["MirrorBossSkillSource"] = new[] { "activeSkill", "skillName" },
            ["PasssiveSkillEnum"] = new string[0],
            // 自定义装备（jy、ke、bba、oo、ez、de、cl、bpe、nn 在别的条目里）
            ["yl"] = new[] { "lqa", "lqe" },
            ["EquipSkillType"] = new[] { "None" },
            // Mod 资源
            ["u"] = new[] { "drk" },
            // 施法动作
            ["wd"] = new[] { "bkvb" },
            // 自定义主动技能
            ["bqm"] = new string[0],
            ["Mirror.NetworkManager"] = new[] { "byvn" },
            ["btu"] = new[] { "rsf" },
            // 嵌套类型 dk.PlayerKingData / PlayerKingSkillData 的名字没混淆，按成员检查（映射重建工具不认 "de+X" 这种写法）
            ["dk"] = new[] { "PlayerKingData", "PlayerKingSkillData", "PlayerKingRelicData", "PlayerKingEquipData" },
            ["cdx"] = new[] { "buhp", "cced", "tyi", "tyc" },
            ["cdy"] = new[] { "bujk", "bujm", "bujj", "uav", "bujl" },
            ["btt"] = new[]
            {
                "brxq", "bryk", "bryh", "brxs", "brxp", "ccbc", "k93a2ca0fcca846f4a6a34f0ff3459f50", "k7729f9d947604b16b2995e553780397e",
                "k8442dc3251b04ef4846922b603bc3a64", "kce848ea8e8bf4eec9dae44dc720570b7", "k6a18c5395bbe49aa8bc2920a0849423e",
                "k5f5b8c018a404f0ca77474a24c17176d", "ke521107b326a4a83bfe265a87266b64c", "brxv", "bryb", "bryr",
                "kedb5e1cc00064889a1bd9f3e56e9d662", "lzo", "rsa", "brxr",
            },
            // 英雄专属技能：buff、重试波次、波次配置、开场界面（被动基类 qp、bff、AttackType、DamageSourceKind 在上面，
            // 字典初始化器里重复的键会让后一条覆盖前一条，这里不能再写一遍）
            ["bqa"] = new[] { "rdh" },
            ["Buff无敌"] = new string[0],
            ["bey"] = new[] { "mkz", "mlb", "cbnb" },
            ["SOSpawnConfig"] = new[] { "enemySpawnData" },
            ["RoguelikeEventType"] = new[] { "Roguelike" },
            ["bza"] = new[] { "bgmh" },
            ["byt"] = new[] { "svw" },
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
            ["cli"] = new[] { "vsq", "vsi", "vsj", "vsd", "vsb", "vtx" },
            ["clo"] = new[] { "vus" },
            ["clt"] = new[] { "vwl", "vwm", "cchf", "vwg" },
            ["cln"] = new[] { "bwaw" },
            ["cll"] = new[] { "vue" },
            ["bsr"] = new[] { "rph" },
            ["bmp"] = new[] { "qgx" },
            ["clq"] = new[] { "vvf" },
            // 皮肤同步：Steam 大厅成员数据
            ["yy"] = new[] { "cbmh" },
            ["cc"] = new[] { "dws" },
            ["cys"] = new[] { "zzy", "zzx", "zzq", "zzr", "baai" },
            ["czh"] = new[] { "baoh" },
            ["WorkshopItemStatus"] = new[] { "publishedFileId", "installed", "heroId", "installFolder" },
            ["LocalWorkshopManifest"] = new[] { "heroId", "title", "heroName", "heroIcon", "author", "contentType", "bundleRelativePath", "bundleAssetName" },
        };

        // 卡牌保护单独检查。它失败时仅停用卡牌，其他 Mod 继续使用原来的兼容检查。
        private static readonly (string type, string[] members)[] CardRequired =
        {
            ("dk", new[] { "bgji", "bgjl", "caxg", "caxh", "bgkg", "eej", "eey", "efg", "eff", "eeh", "eex" }),
            ("dk+GameSaveData", new[] { "maxCapacity", "cardCapacityProgressionVersion", "equipCards", "equipCardPresets", "currentEquipCardPresetIndex", "haveCardDataDic" }),
            ("dk+EquipCardPresetData", new[] { "presetName", "equipCards", "isSaved" }),
            ("bij", new[] { "oqx", "orf", "oqy", "bogq" }),
            ("bij+HaveCardData", new[] { "cardId", "haveNum", "curProgress" }),
            ("ccp", new[] { "trc", "trd", "tqw", "tqx", "trj", "tqi", "bgmh" }),
            ("xf", new[] { "bllk" }),
            ("CardData", new[] { "capacity", "progress" }),
        };

        // 独立检查失败仅停用自动锻造。
        public static List<string> FindForgingMissing()
        {
            var forgingTier = NestedTypeName("yl", "ForgingTier");
            var required = new (string type, string[] members)[] {
                (forgingTier, new[] { "Normal", "Gold" }),
                ("cew", new[] { "bgmh" }),
                ("RoguelikeUIData", new[] { "name", "quality", "data" }),
                ("cm", new[] { "cawm" }), ("xf", new[] { "blli" }), ("vy", new[] { "cbkr" }),
                ("ForgingData", new[] { "type", "isPercent" }),
            };
            var missing = new List<string>();
            foreach (var item in required) {
                var type = AccessTools.TypeByName(item.type);
                if (type == null) missing.Add(item.type);
                else foreach (string member in item.members) if (!HasMember(type, member)) missing.Add(item.type + "." + member);
            }
            CheckSignature("yl", "lsc", new[] { forgingTier }, "System.Void", missing);
            CheckSignature("yl", "lsd", new[] { "RoguelikeUIData" }, "System.Void", missing);
            CheckSignature("cew", "udz", new[]
            {
                "RoguelikeUIData[]", "System.Action`1[RoguelikeUIData]", "System.String", NestedTypeName("cew", "RefreshActionEvent"),
                "System.Action", "System.Single", ListTypeName(NestedTypeName("dk", "TeamBuildData")), "System.String",
            }, "System.Void", missing);
            CheckSignature("cew", "uej", new[] { "RoguelikeUIData" }, "System.Void", missing);
            CheckField("cew", "bupb", "System.Action`1[RoguelikeUIData]", missing);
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

            CheckSignature("gb", "fap", new[] { "ActiveSkillEnum", "UnityEngine.Vector3", "System.Single", "System.Int32", "System.Int32" }, "System.Void", missing);
            CheckSignature("gj", "fxz", new[] { "DefenseStateMessage" }, "System.Void", missing, isStatic: true);
            // 混淆后的访问器名不一定是 get_ + 属性名。
            var defense = AccessTools.TypeByName("gj")?.GetProperty("bgzo", DeclaredMembers | BindingFlags.Static);
            if (defense?.PropertyType != typeof(DefenseStateMessage) || defense.GetGetMethod()?.GetParameters().Length != 0)
                missing.Add("gj.bgzo (DefenseStateMessage 静态可读属性)");
            CheckSignature("EnemyLamentingSteed", "neh", Array.Empty<string>(), "System.Void", missing);
            CheckField("EnemyLamentingSteed", "bnam", "xb", missing);
            var generation = AccessTools.TypeByName("xb")?.GetProperty("blkg", DeclaredMembers | BindingFlags.Instance);
            if (generation?.PropertyType != typeof(uint) || generation.GetGetMethod(true)?.GetParameters().Length != 0)
                missing.Add("xb.blkg (uint 实例可读属性)");
            CheckSignature("bfm", "mnc", new[] { "gb" }, "jn", missing, isStatic: true);
            CheckField("xx", "blrz", "System.Collections.Generic.Dictionary`2[System.UInt32,jn]", missing);
            CheckField("jn", "bhqw", "System.UInt32", missing);
            CheckField("bqt", "bqyi", "gb", missing);
            CheckSignature("fi", "etm", new[] { "jn", "ActiveSkillEnum", "UnityEngine.Vector3", "ActiveSkillData", "System.Single", "System.Int32", "System.Int32", "System.Boolean" }, "System.Boolean", missing, isStatic: true);
            CheckSignature("jn", "gzo", new[] { "System.Int32" }, "System.Void", missing);

            // 自动施法与致命伤害结算。
            CheckSignature("btt", "rsa", Array.Empty<string>(), "System.Void", missing);
            CheckField("btt", "bryk", "System.Boolean", missing);
            CheckSignature("fi", "esy", new[] { "ActiveSkillEnum", "jn", "System.Int32" }, "System.Boolean", missing, isStatic: true);
            CheckSignature("fi", "etb", new[] { "jn", "System.Single", "System.Boolean" }, "gb", missing, isStatic: true);
            CheckSignature("vy", "kth", Array.Empty<string>(), "System.Single", missing, isStatic: true);
            CheckSignature("vz", "kuu", new[] { "System.Double" }, "System.Int64", missing, isStatic: true);
            CheckSignature("gb", "fjb", new[]
            {
                "System.Double", "AttackType", "gb", "System.Single", "System.Boolean", "System.Boolean", "RoleHitFeedbackType",
                "ActiveSkillEnum", "in " + NestedTypeName("boi", "Origin"), "PlayerDamageFeedbackKind",
            }, "System.Int64", missing);

            // 三选一卡片和 Mod 资源。
            CheckSignature("ceq", "ucp", new[] { "RoguelikeUIData", "System.Int32", "System.Boolean", "System.Int32" }, "System.Void", missing);
            CheckField("ceq", "iconImg", "UnityEngine.UI.Image", missing);
            CheckSignature("UnityEngine.Resources", "Load", new[] { "System.String", "System.Type" }, "UnityEngine.Object", missing, isStatic: true);

            // 角色模式与网络控制权。
            CheckField("PlayerModeBase", "playerBase", "jn", missing);
            var authority = AccessTools.TypeByName("dbd")?.GetProperty("ccqj", DeclaredMembers | BindingFlags.Instance);
            if (authority?.PropertyType != typeof(bool) || authority.GetGetMethod() == null)
                missing.Add("dbd.ccqj (System.Boolean 属性，需公开可读)");

            // 男枪容量与弹药（fix/shotgun-capacity）
            CheckSignature("PlayerShotgunMode", "qbv", Array.Empty<string>(), "System.Void", missing);
            CheckField("PlayerShotgunMode", "bpob", "bnc", missing);
            CheckSignature("bnc", "qit", new[] { "System.Int32", "System.Boolean" }, "System.Void", missing);
            CheckSignature("bnc", "qjb", Array.Empty<string>(), "System.Void", missing);
            CheckSignature("bnc", "qjc", new[] { "System.Int32", "System.Boolean" }, "System.Void", missing);
            var ammoType = AccessTools.TypeByName("bnc");
            foreach (var name in new[] { "bpwk", "bpwl" })
            {
                var property = ammoType?.GetProperty(name, DeclaredMembers | BindingFlags.Instance);
                if (property?.PropertyType != typeof(int) || property.GetGetMethod() == null)
                    missing.Add($"bnc.{name} (System.Int32 属性，需公开可读)");
            }
            CheckSignature("ri", "jof", new[] { "PlayerShotgunMode" }, "System.Int32", missing, isStatic: true);

            // 技能形态：撕咬成长、炸弹初始化与噬魂一击。
            var biteGrowth = AccessTools.TypeByName("jn")?.GetProperty("cbfm", DeclaredMembers | BindingFlags.Instance);
            if (biteGrowth?.PropertyType != typeof(long) || !biteGrowth.CanRead || !biteGrowth.CanWrite)
                missing.Add("jn.cbfm (System.Int64 属性，需可读写)");
            CheckSignature("gb", "fjm", new[] { "System.Int64" }, "System.Void", missing);
            CheckSignature("PlayerBiteMode", "plr", Array.Empty<string>(), "System.Void", missing);
            CheckSignature("btj", "InitSkill", new[]
            {
                "ActiveSkillEnum", "gb", "UnityEngine.Vector3", "ActiveSkillData", "System.Int32", "System.Single", "System.Single",
            }, "System.Void", missing);
            CheckField("btj", "brvt", "System.Single", missing);
            CheckField("btj", "brvu", "UnityEngine.GameObject", missing);
            CheckSignature("PlayerKoboldMode", "pxz", Array.Empty<string>(), "System.Void", missing);
            CheckField("PlayerKoboldMode", "bpjy", "System.Boolean", missing);
            CheckSignature("PlayerKoboldMode", "pxv", new[] { "gb" }, "System.Void", missing);
            CheckSignature("PlayerKoboldMode", "pxw", new[] { "System.Int32" }, "System.Void", missing);
            CheckSignature("PlayerKoboldMode", "pln", new[] { "System.Int64" }, "System.Int64", missing);
            CheckField("PlayerThunderMode", "maxOrbCount", "System.Int32", missing);

            // 其余反射访问：属性加成、遗物工厂、血量、预警、技能表及特效池。
            CheckSignature("fi", "exe", new[] { "System.String", "System.Int32" }, "System.Void", missing, isStatic: true);
            CheckSignature("jn", "gxm", new[] { "System.String" }, "bax", missing, isStatic: true);
            CheckField("gb", "hp", "System.Int64", missing);
            CheckField("xa", "bljw", ListTypeName("xb"), missing);
            CheckField("yr", "blwp", "System.Collections.Generic.Dictionary`2[System.String,System.Collections.Generic.List`1[System.Object]]", missing);
            CheckField("yr", "blwq", "System.Collections.Generic.Dictionary`2[System.String,System.Collections.Generic.List`1[System.Object]]", missing);
            CheckField("btt", "bryc", "System.Single[]", missing);
            CheckField("u", "bfxm", "System.Collections.Generic.Dictionary`2[System.String,UnityEngine.GameObject]", missing, isStatic: true);
            CheckField("u", "bfxn", "System.Collections.Generic.Dictionary`2[System.String,System.Collections.Generic.Queue`1[UnityEngine.GameObject]]", missing, isStatic: true);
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
