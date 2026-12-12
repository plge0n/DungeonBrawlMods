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

        // 类型名 → 仅需检查是否存在的成员（字段/属性/方法，含继承自基类的）。
        private static readonly Dictionary<string, string[]> Required = new Dictionary<string, string[]>
        {
            ["vy"] = new[] { "cbkr", "bkjq", "bkjs", "bkku", "bkkl", "bkkg", "bkky", "krx", "ksq", "MaxSkillNum", "MaxEquipNum" },
            ["xo"] = new[] { "lid", "blpw", "blpx" },
            ["cm"] = new[] { "cawc", "cawj", "cawk", "cawm", "cawo", "cawr", "cawu" },
            ["fi"] = new[] { "etr", "eqn", "ewj", "ewm", "euk", "etk", "etm", "ewh", "ewp", "euw", "esu", "esr", "esw", "ets", "ewu", "evm", "ewq" },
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
            ["rv"] = new[] { "bjom", "jty", "bjog", "bjox", "jrz", "jsh", "Init", "kb927266add98463f9cab8ad8c79d5b4d", "bjok", "bjpo", "kf566ee1864d54b6f94e12f92a64cd5f0", "k96186d62fa0f4db1bd594ffd4d560d94", "k8fbdb5450d25459dbc4e24e6accfa9b7" },
            ["AttackType"] = new[] { "Normal", "Skill", "Buff", "AttackEffect", "TrueDamage" },
            ["DamageSourceKind"] = new[] { "Default", "ActiveSkill", "Aura", "Status", "Reflect", "PassiveProc", "IllusoryWeapon" },
            ["xa"] = new[] { "kwz" },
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
                "gzo", "keaf938edf87a4ca0bda5dd39516ee177", "kde6da8b1a56d461eb29465cb3e5d918f",
                "gxk", "grj", "CmdPickItem", "playerAttribute", "roleSkillList", "han", "onPlayerLevelUp", "onPlayerRelife", "addBagItemEvent",
                "gxp", "gyu", "CmdAddNearbyHumanityShield", "onTeammateLevelUp", "CmdCreateItemByPosWithNum",
                "dieEvent", "fch", "CmdCreateSkill", "gxq", "gxn", "gqq",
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
                "brxq", "bryk", "bryh", "brxs", "brxp", "ccbc", "k0636921b0a4f458184fb3601e9d6bfc5", "k2674dccedecc4bbd85644f1691568004",
                "k8a3f4d22be43420e8f3f10e2c104c8be", "k83c9fca3c02c4d88a95acc1f7a4ae12b", "k466b9b05c494462b900f24559faddcb7",
                "k63b7bfca10ee40168d57f49cd3008712", "kc0f806fbbb7940de9a2c9d3daeb9b13a", "brxv", "bryb", "bryr",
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

            // 核心遗物拾取（fix/loot-core-relic）
            var lootRequired = new (string type, string[] members)[]
            {
                ("xq", new[] { "blqr" }),
                ("ia", new[] { "bhlf" }),
                ("xp", new[] { "blqq" }),
                ("hz", new[] { "gkl" }),
                ("fi", new[] { "esx" }),
            };
            foreach (var item in lootRequired)
            {
                var type = AccessTools.TypeByName(item.type);
                if (type == null) missing.Add(item.type);
                else foreach (string member in item.members)
                    if (!HasMember(type, member)) missing.Add(item.type + "." + member);
            }

            // 自动施法与致命伤害结算。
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
            CheckField("gb", "roleModeBase", "RoleModeBase", missing);
            CheckField("PlayerModeBase", "playerBase", "jn", missing);
            var authority = AccessTools.TypeByName("dbd")?.GetProperty("ccqj", DeclaredMembers | BindingFlags.Instance);
            if (authority?.PropertyType != typeof(bool) || authority.GetGetMethod() == null)
                missing.Add("dbd.ccqj (System.Boolean 属性，需公开可读)");

            // 男枪弹药、同步与弹药条。
            CheckSignature("bnc", "qiy", Array.Empty<string>(), "System.Void", missing);
            CheckSignature("bnc", "qiz", Array.Empty<string>(), "System.Void", missing);
            CheckSignature("bnc", "qja", new[] { "System.Single", "System.Single", "System.Single" }, "System.Boolean", missing);
            CheckSignature("bnc", "qjb", Array.Empty<string>(), "System.Void", missing);
            CheckSignature("bnc", "qiw", Array.Empty<string>(), "System.Void", missing);
            CheckSignature("gb", "fmq", new[] { "System.Int32" }, "System.Boolean", missing);
            CheckSignature("PlayerShotgunMode", "nhn", Array.Empty<string>(), "System.Void", missing);
            CheckSignature("PlayerShotgunMode", "qbw", Array.Empty<string>(), "System.Void", missing);
            CheckSignature("bww", "LateUpdate", Array.Empty<string>(), "System.Void", missing);
            CheckField("PlayerShotgunMode", "bpob", "bnc", missing);
            CheckField("PlayerShotgunMode", "bpoj", "System.Single", missing);
            CheckField("PlayerShotgunMode", "tacticalReloadDelay", "System.Single", missing);
            CheckField("PlayerShotgunMode", "bpop", "System.Int32", missing);
            CheckField("bnc", "<bpwl>k__BackingField", "System.Int32", missing);
            CheckField("bnc", "<bpwm>k__BackingField", "System.Boolean", missing);
            CheckField("bnc", "<bpwn>k__BackingField", "System.Single", missing);
            CheckField("bww", "bsqr", "UnityEngine.RectTransform", missing);
            CheckField("bww", "bsqt", "UnityEngine.UI.Image[]", missing);
            CheckField("bww", "bsqu", "UnityEngine.UI.Image[]", missing);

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
