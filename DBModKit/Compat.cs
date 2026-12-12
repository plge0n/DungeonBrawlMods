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
        public static readonly string[] TestedVersions = { "7.22" };

        // 类型名 → Mod 用到的成员（字段/属性/方法，含继承自基类的）
        private static readonly Dictionary<string, string[]> Required = new Dictionary<string, string[]>
        {
            ["vy"] = new[] { "cbkr", "bkjq", "bkjs", "bkku", "bkkl", "bkkg", "bkky", "krx", "ksq", "MaxSkillNum", "MaxEquipNum" },
            ["xo"] = new[] { "lid", "blpw", "blpx" },
            ["cm"] = new[] { "cawc", "cawj", "cawk", "cawm", "cawo", "cawr", "cawu" },
            ["fi"] = new[] { "esy", "etb", "etr", "eqn", "ewj", "ewm", "euk", "etk", "etm", "ewh", "ewp", "euw", "esu", "esr", "esw", "ets", "ewu", "evm", "ewq" },
            ["bqt"] = new[] { "rir" },
            ["yr"] = new[] { "blwn", "blwp", "blwq", "blxa", "ltz" },
            ["fy"] = new[] { "bgtm" },
            ["bql"] = new[] { "ccab", "bqwi", "bqwk", "bqwe", "bqwl", "UpdateSkill", "Clear" },
            // 伤害来自哪个被动 / 装备 / 遗物 / Buff
            ["zx"] = new[] { "lzh", "Exit" },
            ["sg"] = new[] { "bjtb", "bjtc", "bjtd", "bjte", "bjtf", "Init", "Clear", "jvs", "jwi", "jwj" },
            ["tw"] = new string[0],
            ["bax"] = new[] { "bmhq", "bmhs", "bmhw", "bmhx", "bmhz", "jca", "Exit", "mfm", "mfo", "bmhn", "bmho", "bmhr", "bmhy", "mgs", "mgt" },
            ["pg"] = new[] { "bjhk" },
            ["rv"] = new[] { "bjom", "jty", "bjog", "bjox", "jrz", "jsh", "Init", "kb927266add98463f9cab8ad8c79d5b4d", "bjok", "bjpo", "kf566ee1864d54b6f94e12f92a64cd5f0", "k96186d62fa0f4db1bd594ffd4d560d94", "k8fbdb5450d25459dbc4e24e6accfa9b7" },
            ["AttackType"] = new[] { "Normal", "Skill", "Buff", "AttackEffect", "TrueDamage" },
            ["DamageSourceKind"] = new[] { "Default", "ActiveSkill", "Aura", "Status", "Reflect", "PassiveProc", "IllusoryWeapon" },
            ["xa"] = new[] { "bljw", "kwz" },
            ["xb"] = new[] { "bljz", "blka", "blkc", "blkd", "blke", "blkf" },
            ["wh"] = new[] { "blck" },
            ["boi"] = new[] { "bqfr", "qqy" },
            ["ProgressCombatFact"] = new[] { "Amount", "ShieldDamage", "SkillId", "Active", "Critical", "Normal" },
            ["RoleState"] = new[] { "Attack", "Dead" },
            ["RoleType"] = new[] { "King", "Summon" },
            ["cna"] = new[] { "wfx", "wgh" },
            ["cmy"] = new string[0],
            ["LeaderboardUploadFailure"] = new[] { "InvalidData" },
            ["LeaderboardUploadStage"] = new string[0],
            ["gb"] = new[]
            {
                "hp", "maxHp", "authorityId", "fja", "fjh", "localRoleBuffDic", "fmo", "fll", "fhv", "cbar", "cbau", "cazw", "ccqk", "roleName", "cazt", "bgwi", "fhw", "cbas", "roleType",
                "henShinSkillId", "timer", "flg", "flh", "isCheckAttack",
                "enemyDefeatedEvent", "activeSkillCastEvent", "criticalEvent", "dogeEvent",
                "cbat", "cbak", "cbaj", "cbai", "cazv", "cbaf", "cbag", "cbae", "cbal", "cbap", "cazs", "fjp", "fix",
                "localActiveSkillCastEvent", "fda", "fdw", "roleBuffManager", "fja",
                "fhl", "fhh", "fku", "fmk", "flk", "fli", "fhu", "fht", "fhx", "overrideAnimSkillId",
            },
            ["jn"] = new[]
            {
                "heroType", "hkd", "cbfp", "bhuc", "bhud", "gxh", "AttackUpdate", "addDamagePercent", "addBossEnemy", "addEliteEnemy", "addNormalEnemy",
                "gzo", "keaf938edf87a4ca0bda5dd39516ee177", "kde6da8b1a56d461eb29465cb3e5d918f",
                "gxk", "grj", "CmdPickItem", "playerAttribute", "roleSkillList", "han", "onPlayerLevelUp", "onPlayerRelife", "addBagItemEvent",
                "gxm", "gxp", "gyu", "CmdAddNearbyHumanityShield", "onTeammateLevelUp", "CmdCreateItemByPosWithNum",
                "dieEvent", "fch", "fjb", "CmdCreateSkill", "gxq", "gxn", "gqq",
            },
            ["EnemyDefeatContext"] = new[] { "IsBoss", "IsElite" },
            ["MyServerNetworkManager"] = new[] { "iee", "cbhf" },
            ["ClientNetMessage"] = new[] { "clientNetOperation" },
            ["ClientNetOperation"] = new[] { "OnStartGame", "OnStartRest", "EnemyEnterTip", "OnGameOver" },
            ["RemainsData"] = new[] { "grade", "conditions", "isUnique", "isTeam", "runAcquireLimit", "mapTypes" },
            // 掉落物拾取
            ["xp"] = new[] { "blqm", "lky" },
            ["xq"] = new[] { "blqs", "blqt", "blqu", "blqw" },
            ["blz"] = new[] { "pto", "bpgp", "bpgq", "bpgu", "pub", "kcefd84e16ca4427e8e6dc04ff97dba26", "kdf628c43e70a40fe85eaae555f9920bd", "k0c06cbab815e4d3492ea653c5b3eeb74" },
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
            ["u"] = new[] { "drk", "bfxm", "bfxn" },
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
                "brxq", "bryk", "bryh", "brxs", "brxp", "ccbc", "k0636921b0a4f458184fb3601e9d6bfc5", "k2674dccedecc4bbd85644f1691568004",
                "k8a3f4d22be43420e8f3f10e2c104c8be", "k83c9fca3c02c4d88a95acc1f7a4ae12b", "k466b9b05c494462b900f24559faddcb7",
                "k63b7bfca10ee40168d57f49cd3008712", "kc0f806fbbb7940de9a2c9d3daeb9b13a", "brxv", "bryb", "bryc", "bryr",
                "k74eab15ac5504b2a983137c8647eeea5", "lzo", "rsa", "brxr",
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
            ["RoleModeBase"] = new[] { "addRange", "npu", "myAnim" },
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

        // 独立检查失败仅停用自动锻造；反射签名由安装过程再次核验。
        public static List<string> FindForgingMissing()
        {
            var required = new (string type, string[] members)[] {
                ("yl", new[] { "lsc", "lsd" }), ("yl+ForgingTier", new[] { "Normal", "Gold" }),
                ("cew", new[] { "udz", "uej", "bupb", "bgmh" }),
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

        // 男枪容量（fix/shotgun-capacity）
        private static void CheckShotgunCapacity(List<string> missing)
        {
            var mode = AccessTools.TypeByName("PlayerShotgunMode");
            var magazine = AccessTools.TypeByName("bnc");
            var card = AccessTools.TypeByName("ri");
            if (mode == null) missing.Add("PlayerShotgunMode");
            else
            {
                CheckSignature(mode, "qbv", Array.Empty<string>(), "Void", missing, BindingFlags.Instance);
                if (AccessTools.DeclaredField(mode, "bpob")?.FieldType.FullName != "bnc")
                    missing.Add("PlayerShotgunMode.bpob (bnc)");
            }
            if (magazine == null) missing.Add("bnc");
            else
            {
                CheckSignature(magazine, "qit", new[] { "Int32", "Boolean" }, "Void", missing, BindingFlags.Instance);
                CheckSignature(magazine, "qjb", Array.Empty<string>(), "Void", missing, BindingFlags.Instance);
                CheckSignature(magazine, "qjc", new[] { "Int32", "Boolean" }, "Void", missing, BindingFlags.Instance);
                if (AccessTools.DeclaredProperty(magazine, "bpwk")?.PropertyType != typeof(int))
                    missing.Add("bnc.bpwk (Int32)");
                if (AccessTools.DeclaredProperty(magazine, "bpwl")?.PropertyType != typeof(int))
                    missing.Add("bnc.bpwl (Int32)");
            }
            if (card == null) missing.Add("ri");
            else CheckSignature(card, "jof", new[] { "PlayerShotgunMode" }, "Int32", missing);

            var playerBase = AccessTools.DeclaredField(AccessTools.TypeByName("PlayerModeBase"), "playerBase");
            if (playerBase == null || playerBase.IsStatic || playerBase.FieldType.FullName != "jn")
                missing.Add("PlayerModeBase.playerBase (jn)");

            var authority = AccessTools.DeclaredProperty(AccessTools.TypeByName("dbd"), "ccqj");
            if (authority?.PropertyType != typeof(bool) || authority.GetGetMethod(true)?.IsStatic != false)
                missing.Add("dbd.ccqj (Boolean)");
        }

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

            // 自动施法和选目标还要核对完整参数与返回类型。
            var skillUtility = AccessTools.TypeByName("fi");
            if (skillUtility != null)
            {
                CheckSignature(skillUtility, "esy", new[] { "ActiveSkillEnum", "jn", "Int32" }, "Boolean", missing);
                CheckSignature(skillUtility, "etb", new[] { "jn", "Single", "Boolean" }, "gb", missing);
            }
            CheckShotgunCapacity(missing);
            return missing;
        }

        private static bool HasMember(Type type, string name)
        {
            const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            for (var t = type; t != null; t = t.BaseType)
                if (t.GetMember(name, all).Length > 0)
                    return true;
            return false;
        }

        private static void CheckSignature(Type type, string name, string[] parameters, string returns, List<string> missing,
            BindingFlags scope = BindingFlags.Static)
        {
            var ok = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly | scope)
                .Any(m => m.Name == name
                    && m.ReturnType.Name == returns
                    && m.GetParameters().Select(p => p.ParameterType.Name).SequenceEqual(parameters));
            if (!ok) missing.Add($"{type.FullName}.{name}({string.Join(", ", parameters)}) 签名");
        }
    }
}
