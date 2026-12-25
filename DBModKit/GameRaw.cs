using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace DBModKit
{
    // 游戏混淆名只出现在这个文件（以及 Compat 的检查清单和 Hooks 的补丁签名）。
    // 游戏更新后用 tools/Remap 自动改成新名字（见 README"游戏更新后"），Mod 无需改动。
    // 只在 ModKit.Compatible 时调用；每个方法单独 JIT，类型缺失时不会提前崩溃。
    internal static class GameRaw
    {
        // 本地玩家 bcp.chrc（bbe : yb）
        public static Component LocalPlayer() => bcp.chrc;

        // co.cgxr.dff：找不到 key 时返回默认值，不打警告
        public static string Localize(string key, string fallback) => co.cgxr.efb(key, fallback);
        // cq.cgyd：游戏设置里的语言（LanguageType）。不在兼容检查清单里：读不到时 Localization 退回中文，不必停用整个 ModKit
        public static int LanguageIndex() => (int)co.cgxr.cgyd;

        // ---- 角色 yb ----
        // 7.06 起 ym 里有个混淆后也叫 hp 的方法，源码里写 .hp 会解析成那个方法，字段只能用访问器读
        private static readonly AccessTools.FieldRef<hh, long> roleHp = AccessTools.FieldRefAccess<hh, long>("hp");
        public static long Hp(Component r) => roleHp((hh)r);
        public static long MaxHp(Component r) => ((hh)r).maxHp;
        public static bool IsAlive(Component r)
        {
            if (r == null) return false;
            var role = (hh)r;
            if (role.chcg == null || !role.gameObject.activeInHierarchy || role.chch == RoleState.None || role.fzh())
                return false;

            // 保留原生在场检查，休息阶段仍按角色状态判定存活。
            var mode = role.chcj;
            return (object)mode == null || mode.qgi();
        }

        public static bool CanBeCombatTarget(Component r) => r != null && ((hh)r).chcg != null && ((hh)r).fzi();
        public static Vector3 Position(Component r) => ((hh)r).chcg.position;
        // 水平距离
        public static float Distance(Component from, Vector3 to) => ((hh)from).fvr(to);
        // 体型补偿：大体型敌人判定距离更远
        public static float HitRadius(Component r) => ((hh)r).chcj != null ? ((hh)r).chcj.addRange : 0f;
        public static bool IsPlayer(Component r) => r is od;
        public static bool IsBoss(Component r) => r is bni e && e.isBoss;
        public static bool IsElite(Component r) => r is bni e && e.isElite;
        // 召唤物 roleType = Summon，authorityId = 召唤者的 netId（bni.pvd）
        public static bool IsSummon(Component r) => ((hh)r).roleType == RoleType.Summon;
        public static uint AuthorityId(Component r) => ((hh)r).authorityId;
        public static List<hh> Enemies(Component r) => ((hh)r).gam();
        // 护盾 bpgz；无敌 beqd（受到的伤害记为 0）
        public static long Shield(Component r) => ((hh)r).chbi;
        public static bool IsInvulnerable(Component r) => ((hh)r).bkfo;
        // 普攻距离 roleModeBase.ico()（判定时还要加上对方体型半径）
        public static float AttackRange(Component r) => ((hh)r).chcj != null ? ((hh)r).chcj.qnr() : 0f;
        public static float MoveSpeed(Component r) => ((hh)r).fvs();
        public static string State(Component r) => ((hh)r).chch.ToString();
        // 变身中 henShinSkillId > 0（默认 -1）
        public static bool IsTransformed(Component r) => ((hh)r).henShinSkillId > 0;

        // ---- 普攻节奏：hh.timer 在开始攻击时清零，> iyi() 时可以再攻击；攻击动作长 iyj()。
        // isCheckAttack 由近战/弹道模式在出手时置位；远程模式不置位，按动作进度 0.41 出手，这里用 0.5 兜底 ----
        public static float AttackTimer(Component r) => ((hh)r).timer;
        public static float AttackInterval(Component r) => ((hh)r).fzd();
        public static bool IsAttacking(Component r) => ((hh)r).chch == RoleState.Attack;
        public static bool AttackHitDone(Component r)
        {
            var role = (hh)r;
            return role.isCheckAttack || role.timer / role.fze() >= 0.5f;
        }

        // ---- 属性（yb，bbe 有部分重写）----
        public static long Attack(Component r) => ((hh)r).chci;
        public static int Strength(Component r) => ((hh)r).chbz;
        public static int Agility(Component r) => ((hh)r).chby;
        public static int Stamina(Component r) => ((hh)r).chbx;
        public static float AttackSpeed(Component r) => ((hh)r).chbk;
        // 暴击率是 0~1 的概率（Random.value < bphl）
        public static float CriticalRate(Component r) => ((hh)r).chbu;
        public static float CriticalDamage(Component r) => ((hh)r).chbv;
        public static int Armor(Component r) => ((hh)r).chbt;
        public static int Dodge(Component r) => ((hh)r).chca;
        public static float LifeSteal(Component r) => ((hh)r).chce;

        // ---- 玩家 bbe ----
        public static int Mana(Component p) => ((od)p).bmwk;
        public static int MaxMana(Component p) => ((od)p).bmwl;
        public static int Gold(Component p) => ((od)p).k839b4e2c03aa49e49e30b550c87190d8;

        // 以下都是游戏自己加数值的方法：金币、力敏体等有影子副本校验（bcp.nrz），不能直接写字段
        // hh.fxl(量, 来源)：回血，内部走 CmdUpdateHp 同步
        public static void Heal(Component r, double amount) => ((hh)r).fxl(amount, (hh)r);
        // od.jit：加蓝（自动限制在 0~上限）
        public static void AddMana(Component p, int amount) => ((od)p).jit(amount);
        // bbe.kfd63a19…(飘字位置, 数量, 吃金币加成, 吃关卡倍率, 允许负债, 来源)：返回实际到账数量
        public static int AddGold(Component p, int amount)
            => ((od)p).k2b63628f4adc4e508747ea2be6c1a71f(((od)p).fwt(), amount, c: false, d: false, e: false, GoldIncomeSource.Gameplay);

        // od.jar(力, 敏, 体, 攻击)：加到加成字段 bfpj/bfpk/bfpl/bfpi（不是被防篡改校验的基础值），负数撤销；
        // 体力变化会自动同步生命上限。游戏的卡牌、装备也用它
        public static void AddStats(Component p, int str, int agi, int sta, long attack) => ((od)p).jar(str, agi, sta, attack);

        // 当前波次，从 0 开始（游戏显示 bcp.bqhs + 1）
        public static bool Defense => he.bkcs == BattleModeId.Defense;

        public static int Wave() => bcp.bqhs;

        // ---- 本地玩家的战斗回调（多播委托字段，只在拥有者客户端触发）----
        // 只挂没有返回值、不带 ref 的回调：damageEvent 之类的返回值会替换伤害，多挂一个就会改掉游戏结果
        private sealed class PlayerBinding
        {
            public od Player;
            public hh.EnemyDefeated Defeated;
            public hh.ActiveSkillCastEvent SkillCast;
            public hh.Critical Critical;
            public hh.DogeEvent Dodge;
            public Action<int> LevelUp;
            public Action Relife;
            public Action<od, int> TeammateLevelUp;
            public hh.DieEvent Died;
            public od.AddBagItem BagItem;
            public hh.LocalActiveSkillCastEvent LocalCast;
        }

        public static object BindPlayerEvents(Component player)
        {
            var p = (od)player;
            var b = new PlayerBinding
            {
                Player = p,
                Defeated = (killer, dead, ctx) =>
                {
                    if (dead is bni) GameEvents.Raise(new GameEvent(GameEventKind.EnemyKilled, Role.Wrap(dead), isBoss: ctx.IsBoss, isElite: ctx.IsElite, killer: ctx.ActualKillerNetId, shared: ctx.IsPveTeamCredit));
                },
                SkillCast = (caster, skill) => GameEvents.Raise(new GameEvent(GameEventKind.SkillCast, skill: SkillInfo.Get((int)skill))),
                Critical = (hurt, damage, type) => GameEvents.Raise(new GameEvent(GameEventKind.Critical, Role.Wrap(hurt), amount: damage)),
                Dodge = () => GameEvents.Raise(new GameEvent(GameEventKind.Dodged)),
                LevelUp = _ => GameEvents.Raise(new GameEvent(GameEventKind.LevelUp)),
                Relife = () => GameEvents.Raise(new GameEvent(GameEventKind.Revived)),
                // onTeammateLevelUp：队友升级时本地玩家身上触发（bbe.cs 10844，伙伴之刃被动用它）
                TeammateLevelUp = (mate, _) => GameEvents.Raise(new GameEvent(GameEventKind.TeammateLevelUp, Role.Wrap(mate))),
                // dieEvent(参数名叫 attackRole，实际传的是死者自己：hh.fws 里 dieEvent?.Invoke(this))
                Died = dead => GameEvents.Raise(new GameEvent(GameEventKind.Died, Role.Wrap(dead))),
                BagItem = item => GameEvents.Raise(new GameEvent(GameEventKind.ItemPicked, itemId: (int)item)),
                // localActiveSkillCastEvent(玩家, 技能, 目标点, 朝向, 目标 netId, 技能书编号, 是否免费)：只在 fk.fap 末尾触发（真正放出技能时），
                // 免费释放（dyf 的 h = true）也会触发
                LocalCast = (_, skill, pos, rot, target, book, free) => TuningHooks.Notify(p, new SkillCast((int)skill, pos, rot, target, book, free)),
            };
            p.enemyDefeatedEvent += b.Defeated;
            p.activeSkillCastEvent += b.SkillCast;
            p.criticalEvent += b.Critical;
            p.dogeEvent += b.Dodge;
            p.onPlayerLevelUp += b.LevelUp;
            p.onPlayerRelife += b.Relife;
            p.onTeammateLevelUp += b.TeammateLevelUp;
            p.dieEvent += b.Died;
            p.addBagItemEvent += b.BagItem;
            p.localActiveSkillCastEvent += b.LocalCast;
            return b;
        }

        public static void UnbindPlayerEvents(object binding)
        {
            var b = (PlayerBinding)binding;
            var p = b.Player;
            if (ReferenceEquals(p, null)) return;
            p.enemyDefeatedEvent -= b.Defeated;
            p.activeSkillCastEvent -= b.SkillCast;
            p.criticalEvent -= b.Critical;
            p.dogeEvent -= b.Dodge;
            p.onPlayerLevelUp -= b.LevelUp;
            p.onPlayerRelife -= b.Relife;
            p.onTeammateLevelUp -= b.TeammateLevelUp;
            p.dieEvent -= b.Died;
            p.addBagItemEvent -= b.BagItem;
            p.localActiveSkillCastEvent -= b.LocalCast;
        }

        // ---- 遗物：bcry（ItemType → RemainsData），名字/图标在原始 remains 表和本地化 "pickitem_" + 编号 ----
        public static List<RelicInfo> ReadRelics()
        {
            var list = new List<RelicInfo>();
            foreach (var kv in co.cgxu.brji.OrderBy(kv => (int)kv.Key))
            {
                int id = (int)kv.Key;
                string icon = null;
                if (dc.bjie.TryGetValue("remains", out var t) && t is Dictionary<string, object> rows
                    && rows.TryGetValue(id.ToString(), out var r) && r is Dictionary<string, object> row)
                    icon = Cell(row, "icon");
                list.Add(new RelicInfo(id, co.cgxr.efb("pickitem_" + id, kv.Key.ToString()), kv.Value.grade, IconPath("Remains/", icon)));
            }
            return list;
        }

        // od.k5c1b66eb095c4a3b8b55253f3f98aec7(编号, 等级)：游戏的遗物三选一（fk.fcg）就调它；超过本局获取上限、或王者模式禁用时返回 null
        public static bool GiveRelic(Component p, int id) => co.cgxu.brji.ContainsKey((ItemType)id) && ((od)p).k5c1b66eb095c4a3b8b55253f3f98aec7(id, 0) != null;

        // ---- 卡牌。所有快照均深拷贝，避免编卡组/改预设污染真实收藏 ----
        private sealed class CardSnapshot
        {
            public dm.GameSaveData Save;
            public Dictionary<int, bpb.HaveCardData> Cards;
            public List<bpb.HaveCardData> SavedCards;
            public int Capacity, PresetIndex;
            public List<int> Deck;
            public List<dm.EquipCardPresetData> Presets;

            public static CardSnapshot Capture() => new CardSnapshot
            {
                Save = dm.bjkh,
                Cards = new Dictionary<int, bpb.HaveCardData>(dm.bjke),
                SavedCards = dm.bjkh.haveCardDataDic == null ? null : new List<bpb.HaveCardData>(dm.bjkh.haveCardDataDic),
                Capacity = dm.bjkh.maxCapacity,
                PresetIndex = dm.bjkh.currentEquipCardPresetIndex,
                Deck = dm.bjkh.equipCards == null ? null : new List<int>(dm.bjkh.equipCards),
                Presets = dm.bjkh.equipCardPresets?.Select(p => p == null ? null : new dm.EquipCardPresetData
                {
                    presetName = p.presetName, isSaved = p.isSaved,
                    equipCards = p.equipCards == null ? null : new List<int>(p.equipCards),
                }).ToList(),
            };

            // 只做字段交换，finally 中不分配、不调用游戏 UI 或成就事件。
            public void Apply()
            {
                dm.bjke = Cards;
                Save.haveCardDataDic = SavedCards;
                Save.maxCapacity = Capacity;
                Save.currentEquipCardPresetIndex = PresetIndex;
                Save.equipCards = Deck;
                Save.equipCardPresets = Presets;
            }
        }

        private static CardSnapshot realCards;
        private static int cardReadDepth, cardSaveDepth, cardReturnDepth;

        public static bool CardSaveReady() => cardReadDepth == 0 && cardSaveDepth == 0 && dm.cgyo && dm.bjkh != null && dm.bjke != null && TablesReady();

        public static void EnableCardUnlock()
        {
            if (!CardSaveReady() || cardReadDepth != 0 || cardSaveDepth != 0) return;
            if (realCards != null && ReferenceEquals(realCards.Save, dm.bjkh)) return;
            var snapshot = CardSnapshot.Capture();
            // 先完整准备，再切换，异常时仍保留原数据。
            var unlocked = new Dictionary<int, bpb.HaveCardData>(dm.bjke);
            FillUnlockedCards(unlocked);
            realCards = snapshot;
            dm.bjke = unlocked;
            dm.bjkh.maxCapacity = 50;
            RunLog.Info(ModKitPlugin.Name, "卡牌", "运行时全解锁已应用", ("卡牌种类", co.cgxu.brjm.Count));
        }

        private static void FillUnlockedCards(Dictionary<int, bpb.HaveCardData> cards)
        {
            // beip 在加载时已经排除了 lock=TRUE。保留超出 7 张的库存和原有进度。
            foreach (int id in co.cgxu.brjm.Keys)
            {
                cards.TryGetValue(id, out var card);
                card.cardId = id;
                card.haveNum = Math.Max(7, card.haveNum);
                cards[id] = card;
            }
        }

        public static void DisableCardUnlock()
        {
            // 保存回调中改变开关时，等外层 finally 恢复后再处理，期间保留真实快照以保护后续保存。
            if (realCards == null || cardSaveDepth != 0) return;
            if (ReferenceEquals(realCards.Save, dm.bjkh)) realCards.Apply();
            realCards = null;
        }

        private sealed class CardSaveScope : IDisposable
        {
            private readonly CardSnapshot overlay;
            private bool disposed;
            public CardSaveScope(CardSnapshot overlay) { this.overlay = overlay; }
            public void Dispose()
            {
                if (disposed) return;
                disposed = true;
                try
                {
                    if (overlay != null && ReferenceEquals(overlay.Save, dm.bjkh)) overlay.Apply();
                }
                finally { cardSaveDepth--; }
            }
        }

        public static IDisposable BeginCardSave()
        {
            CardSnapshot overlay = null;
            if (cardSaveDepth == 0 && realCards != null && ReferenceEquals(realCards.Save, dm.bjkh))
                overlay = CardSnapshot.Capture();
            var scope = new CardSaveScope(overlay);
            cardSaveDepth++;
            if (overlay != null) realCards.Apply();
            return scope;
        }

        public static void BeginCardRead()
        {
            DisableCardUnlock();
            cardReadDepth++;
        }

        public static void EndCardRead(bool success)
        {
            cardReadDepth--;
            if (success && cardReadDepth == 0 && ModKit.Compatible && CardCollection.Available && CardCollection.Enabled) EnableCardUnlock();
        }

        public static void BeginCardReturn() => cardReturnDepth++;
        public static void EndCardReturn() => cardReturnDepth--;

        public static void TrackCardGain(int id)
        {
            if (realCards == null || cardReturnDepth != 0 || cardSaveDepth != 0 || !ReferenceEquals(realCards.Save, dm.bjkh)) return;
            realCards.Cards.TryGetValue(id, out var card);
            card.cardId = id;
            card.haveNum = Math.Min(999, card.haveNum + 1);
            realCards.Cards[id] = card;
        }

        public static void TrackCardProgress(int id, int amount)
        {
            if (realCards == null || cardSaveDepth != 0 || !ReferenceEquals(realCards.Save, dm.bjkh)
                || !co.cgxu.brjm.TryGetValue(id, out var data) || data.progress <= 0) return;
            realCards.Cards.TryGetValue(id, out var card);
            card.cardId = id;
            long progress = (long)card.curProgress + amount;
            if (progress >= data.progress)
            {
                card.haveNum = (int)Math.Min(999L, card.haveNum + progress / data.progress);
                progress %= data.progress;
            }
            card.curProgress = (int)progress;
            realCards.Cards[id] = card;
        }

        public static string CardCollectionSummary() => dm.bjkh == null || dm.bjke == null ? "存档未加载"
            : $"收藏 {dm.bjke.Count} 种，库存共 {dm.bjke.Values.Sum(c => (long)c.haveNum)} 张，容量 {dm.bjkh.maxCapacity}";

        public static void RefreshCardCollection()
        {
            if (!CardSaveReady()) return;
            var cards = cf.edn<bpb>();
            if (cards != null)
                cards.bufe = dm.bjkh.equipCards.Sum(id => co.cgxu.brjm.TryGetValue(id, out var data) ? data.capacity : 0);
            // 不调用 kfk，它会触发容量成就事件。这里只更新已打开界面的显示。
            var ui = co.cgxk?.erc<cjh>();
            if (ui != null && ui.bjnd) ui.woy();
        }

        public static string BackupCardSave()
        {
            if (!CardSaveReady()) throw new InvalidOperationException("存档尚未加载");
            string directory = dm.cgyq;
            string backup = Path.Combine(directory, "DBModKit-backup-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            if (Directory.Exists(backup)) throw new IOException("同名备份已存在，请稍后重试");
            var files = Directory.GetFiles(directory, "save.json*");
            if (!files.Any(p => Path.GetFileName(p) == "save.json")) throw new IOException("找不到 save.json，已中止");
            Directory.CreateDirectory(backup);
            foreach (string file in files)
            {
                // save.json.lock 是游戏独占的空锁文件，不用备份
                if (Path.GetFileName(file) == "save.json.lock") continue;
                File.Copy(file, Path.Combine(backup, Path.GetFileName(file)), false);
            }
            return backup;
        }

        public static bool WriteCardsPermanently()
        {
            if (!CardSaveReady() || bcp.chrc != null || realCards != null) return false;
            var before = CardSnapshot.Capture();
            int oldVersion = dm.bjkh.cardCapacityProgressionVersion;
            bool saved = false;
            try
            {
                FillUnlockedCards(dm.bjke);
                dm.bjkh.maxCapacity = 50;
                dm.bjkh.cardCapacityProgressionVersion = Math.Max(1, oldVersion);
                dm.bjkh.haveCardDataDic = new List<bpb.HaveCardData>(dm.bjke.Values);
                if (!dm.ely(JsonUtility.ToJson(dm.bjkh))) return false;
                dm.eli();
                // dou 内部捕获 IO 异常，不能把方法正常返回当成保存成功。
                if (dm.bjlc != null) return false;
                string json = File.ReadAllText(Path.Combine(dm.cgyq, "save.json"));
                if (!dm.ely(json)) return false;
                var disk = JsonUtility.FromJson<dm.GameSaveData>(json);
                var counts = disk.haveCardDataDic.ToDictionary(c => c.cardId, c => c.haveNum);
                saved = disk.maxCapacity == 50 && disk.cardCapacityProgressionVersion >= 1
                    && co.cgxu.brjm.Keys.All(id => counts.TryGetValue(id, out int count) && count >= Math.Max(7, before.Cards.TryGetValue(id, out var card) ? card.haveNum : 0));
                return saved;
            }
            finally
            {
                if (!saved)
                {
                    before.Apply();
                    dm.bjkh.cardCapacityProgressionVersion = oldVersion;
                }
            }
        }

        // ---- 工作台构筑。主动和被动共用 roleSkillList / MaxSkillNum ----
        public static int LoadoutCapacity(LoadoutKind kind) => kind == LoadoutKind.Equipment ? bcp.MaxEquipNum : bcp.MaxSkillNum;

        // 可选条目按种类缓存（构筑页每秒刷新 4 次），进入战斗时清空，跟上内容包和语言
        private static readonly Dictionary<LoadoutKind, List<LoadoutEntry>> loadoutEntries = new Dictionary<LoadoutKind, List<LoadoutEntry>>();

        public static void ClearLoadoutCache() => loadoutEntries.Clear();

        public static List<LoadoutEntry> LoadoutEntries(LoadoutKind kind)
        {
            if (!loadoutEntries.TryGetValue(kind, out var list)) loadoutEntries[kind] = list = BuildLoadoutEntries(kind);
            return list;
        }

        private static List<LoadoutEntry> BuildLoadoutEntries(LoadoutKind kind)
        {
            var list = new List<LoadoutEntry>();
            if (kind == LoadoutKind.Active)
            {
                foreach (var kv in co.cgxu.brjg.OrderBy(k => (int)k.Key))
                    if (kv.Key != ActiveSkillEnum.None)
                        list.Add(new LoadoutEntry(kind, (int)kv.Key, Localize("a_" + (int)kv.Key, ((int)kv.Key).ToString()), IconPath("Skill/", kv.Value.icon)));
                return list;
            }
            string table = kind == LoadoutKind.Passive ? "passsiveSkill" : kind == LoadoutKind.Equipment ? "equipment" : "remains";
            foreach (var row in RawRows(table))
            {
                if (!int.TryParse(Cell(row, "id"), out int id)) continue;
                if (kind == LoadoutKind.Relic && !co.cgxu.brji.ContainsKey((ItemType)id)) continue;
                string key = kind == LoadoutKind.Passive ? "p_" : kind == LoadoutKind.Equipment ? "equip_" : "pickitem_";
                string folder = kind == LoadoutKind.Passive ? "Skill/" : kind == LoadoutKind.Equipment ? "Equipment/" : "Remains/";
                string icon = Cell(row, kind == LoadoutKind.Equipment ? "equipmentIcon" : "icon");
                list.Add(new LoadoutEntry(kind, id, Localize(key + id, id.ToString()), IconPath(folder, icon)));
            }
            return list.OrderBy(e => e.Id).ToList();
        }

        public static List<LoadoutItem> LoadoutCurrent(LoadoutKind kind)
        {
            var p = bcp.chrc;
            var result = new List<LoadoutItem>();
            if (p == null || p.playerAttribute == null) return result;
            var entries = LoadoutEntries(kind).ToDictionary(e => e.Id);
            LoadoutEntry Entry(int id, string icon) => entries.TryGetValue(id, out var e) ? e : new LoadoutEntry(kind, id, id.ToString(), icon);
            if (kind == LoadoutKind.Active || kind == LoadoutKind.Passive)
            {
                for (int i = 0; i < p.roleSkillList.Count; i++)
                {
                    var s = p.roleSkillList[i];
                    if (s == null || (s is bgo) != (kind == LoadoutKind.Passive)) continue;
                    int id = kind == LoadoutKind.Active ? (int)s.bxwf : int.TryParse(s.bxwk, out var n) ? n : 0;
                    result.Add(new LoadoutItem(Entry(id, IconPath("Skill/", s.bxwg)), i, s.k4eedfa060e1f4c23b02387398d1ee4fc, -1, false, s, p));
                }
            }
            else if (kind == LoadoutKind.Equipment)
            {
                for (int i = 0; i < p.playerAttribute.bvfa.Count; i++)
                {
                    var e = p.playerAttribute.bvfa[i];
                    if (e == null) continue;
                    int.TryParse(e.bpmi, out int id);
                    result.Add(new LoadoutItem(Entry(id, IconPath("Equipment/", e.bpmm)), i, e.k50dc7c468a244bccb436adc3f4b4e294, e.bpnq,
                        e.k50dc7c468a244bccb436adc3f4b4e294 < e.bpnq, e, p));
                }
            }
            else
            {
                for (int i = 0; i < p.playerAttribute.bvfb.Count; i++)
                {
                    var r = p.playerAttribute.bvfb[i];
                    if (r == null) continue;
                    int.TryParse(r.bsft, out int id);
                    result.Add(new LoadoutItem(Entry(id, IconPath("", r.bsfq)), i, r.bsfz, r.peo(), r.bsfz < int.MaxValue && r.pep(), r, p));
                }
            }
            return result;
        }

        private static bool OwnsLoadoutItem(LoadoutItem item)
        {
            var p = bcp.chrc;
            if (item == null || p == null || item.Owner != p) return false;
            if (item.Native is cak s) return p.roleSkillList.Contains(s);
            if (item.Native is yz e) return p.playerAttribute.bvfa.Contains(e);
            return item.Native is bhn r && p.playerAttribute.bvfb.Contains(r);
        }

        private static readonly AccessTools.FieldRef<od, uint> reservation = AccessTools.FieldRefAccess<od, uint>("bmsn");

        internal static LoadoutResult TryAdd(LoadoutKind kind, int id)
        {
            var player = bcp.chrc;
            uint before = reservation(player);
            bool added = LoadoutAdd(kind, id, null);
            // 只有真正提交了预留请求，gpl 才递增序号。已有申请被拒时序号不变。
            return BattleMath.Result(added, before, reservation(player));
        }

        public static bool LoadoutAdd(LoadoutKind kind, int id, LoadoutItem replace)
        {
            var p = bcp.chrc;
            if (!LoadoutEntries(kind).Any(e => e.Id == id)) return false;
            if (replace != null && (!OwnsLoadoutItem(replace) || replace.Entry.Kind != LoadoutKind.Active || kind != LoadoutKind.Active)) return false;
            if (kind == LoadoutKind.Active || kind == LoadoutKind.Passive)
            {
                if (replace == null && p.roleSkillList.Count >= bcp.MaxSkillNum) return false;
                // 现有 GiveSkill 只在满格时传替换句柄，这里必须始终传具体实例。
                if (kind == LoadoutKind.Active) p.ke251d3339c01436a9475340d218f3fb8((ActiveSkillEnum)id, replace?.Native as cak);
                else
                {
                    int before = p.roleSkillList.Count;
                    return GivePassive(id, -1) && p.roleSkillList.Count == before + 1;
                }
                return p.roleSkillList.Any(s => (int)s.bxwf == id && !(s is bgo));
            }
            if (kind == LoadoutKind.Equipment) return GiveEquipment(id);
            return GiveRelic(p, id, 0);
        }

        public static bool LoadoutRemove(LoadoutItem item)
        {
            if (!OwnsLoadoutItem(item)) return false;
            var p = bcp.chrc;
            if (item.Native is cak s) return fk.fbz(s) >= 0;
            if (item.Native is yz e)
            {
                p.playerAttribute.ka148b9b5e0b144fcbc7e7456c4bd3687(e, true);
                return !p.playerAttribute.bvfa.Contains(e);
            }
            p.jgv((bhn)item.Native);
            return !p.playerAttribute.bvfb.Contains((bhn)item.Native);
        }

        public static bool LoadoutSetLevel(LoadoutItem item, int level)
        {
            if (!OwnsLoadoutItem(item) || level < 0) return false;
            var p = bcp.chrc;
            if (item.Native is yz e)
            {
                if (level > e.bpnq) return false;
                int old = e.k50dc7c468a244bccb436adc3f4b4e294;
                // 绝对等级 setter 只改基础属性。用正式升降入口，同时更新 kj 和共享装备特效。
                if (level > old) e.kf8c67e3e386b4f639f017a980646aa7a(false, level - old);
                else if (level < old)
                {
                    e.k3b6763cc69f84fbeb0435a1c2fed4706(level);
                    foreach (var effect in e.mrq()) effect.mue(old - level);
                    p.playerAttribute.k7d9c8e6b79004a0aa44395ab5423d5d8(e, level - old);
                }
                co.cgxk?.erc<ckp>()?.wxb();
                return e.k50dc7c468a244bccb436adc3f4b4e294 == level;
            }
            if (!(item.Native is bhn r)) return false;
            int max = r.peo();
            if (max >= 0 && level > max) return false;
            if (level >= r.bsfz)
            {
                while (r.bsfz < level && r.pep()) p.kaa5e98bc61514dcd8add4bf636922f6b(r);
                co.cgxk?.erc<ckp>()?.wwu();
                return r.bsfz == level;
            }
            if (he.bkcs == BattleModeId.Defense) return false;
            // 工厂先建新实例，再移除旧实例；使用正式挂载入口，不走重新获取次数限制。
            var next = (bhn)AccessTools.Method(typeof(od), "jgu", new[] { typeof(string) }).Invoke(null, new object[] { Cell(r.bsfr, "skill") });
            if (next == null) return false;
            next.bsft = r.bsft;
            next.bsfr = r.bsfr;
            next.bsfu = r.bsfu;
            next.bsfz = level;
            next.bsga = r.bsga == null ? null : (float[])r.bsga.Clone();
            next.bsgb = r.bsgb == null ? null : (RelicValueType[])r.bsgb.Clone();
            next.bsgc = r.bsgc == null ? null : (float[])r.bsgc.Clone();
            p.jgv(r);
            try { p.ke07480b56b234156b39b545666f73211(next, r.bsfq); }
            catch
            {
                if (p.playerAttribute.bvfb.Contains(next)) p.jgv(next);
                p.ke07480b56b234156b39b545666f73211(r, r.bsfq);
                throw;
            }
            return p.playerAttribute.bvfb.Contains(next) && next.bsfz == level;
        }

        // ---- 掉落物：co.cgxz（ot）.bctu，ou 的 bcty = 编号、bctz = 所属玩家 netId（0 = 公共）、bcua = ItemType、bcuc = 位置 ----
        public static void ReadLoot(List<LootItem> output)
        {
            output.Clear();
            var items = co.cgxz?.broo;
            if (items == null) return;
            foreach (var kv in items)
            {
                var o = kv.Value;
                if (o == null) continue;
                bool coreRelic = IsCoreRelic(o);
                output.Add(new LootItem(o.brou, (int)o.brow, o.broy, beg.oiz(o),
                    !coreRelic && fk.fdm(o.brow), fk.fdp(o.brow), coreRelic));
            }
        }

        public static string ItemName(int itemType) => co.cgxr.efb("pickitem_" + itemType, ((ItemType)itemType).ToString());

        // cdu.Pick（点击单个物品）的判断：死了不能捡（bcp.bqii 时除外）
        public static bool CanPickNow(Component p) => bcp.bqii || (Hp(p) > 0 && ((hh)p).chch != RoleState.Dead);

        // 背包 bsr.bvfc，上限 6 格；金币、宝石、阳光、力量/敏捷/耐力之书、护符不占格子（fk.fdm；全属性之书、金币袋占格子）
        public static int BagCount(Component p) => ((od)p).playerAttribute.ssa();

        // 护符需按键拾取（设置项 IsKeyPickTalisman）；关掉时护符靠碰到自动拾取，按 C 也不捡
        public static bool KeyPickTalisman() => bcp.bqja;

        private static bool IsCoreRelic(beh item) => item.brot?.bmms == true;

        // cdu.vhz：距离 → 拾取权限 → 背包。核心遗物走防守模式的单独奖励流程。
        public static PickResult TryPickItem(Component p, LootItem item)
        {
            var player = (od)p;
            var drops = co.cgxz;
            beh drop = null;
            drops?.broo.TryGetValue(item.Id, out drop);
            if (drop == null) return PickResult.Expired;
            var position = drop.broy;
            bool coreRelic = IsCoreRelic(drop);
            float distance = Distance(player, position);
            if (coreRelic && distance > Loot.CoreRelicPickRange) return PickResult.TooFar;
            // beg.oiz → lkz 先检查区域和归属，再检查自己的核心遗物同步距离。
            if (drops?.bros != true && !(distance < Loot.PickRange)) return PickResult.TooFar;
            if (!beg.oiz(drop)) return PickResult.NotYours;

            bool usesBagSlot = !coreRelic && fk.fdm(drop.brow);
            if (usesBagSlot && BagCount(player) >= Loot.BagSize) return PickResult.BagFull;
            player.CmdPickItem(item.Id);
            return PickResult.Requested;
        }

        public static void PlayPickSound() => cf.edn<AudioManager>()?.ear("Audio/Battle_Audio/UI/拾取物品", 0.9f);

        // ---- 三选一界面 bqa（ui_roguelike）----
        // 和游戏自己弹遗物前的判断一致（MyServerNetworkManager.gtr）：三选一界面开着，或技能栏的子面板（ckp.ciks）开着；
        // 另外开场界面开着时也算忙（它一关游戏就弹开局遗物，抢在前面打开会被游戏随机选掉）
        public static bool ChoiceBusy()
        {
            var ui = co.cgxk?.erc<clo>();
            if (ui != null && ui.bjnd) return true;
            var bar = co.cgxk?.erc<ckp>();
            return (bar != null && bar.ciks) || OpeningPending();
        }

        // clo.xcw(选项, 选中回调, 标题, 刷新(null = 不能刷新), 关闭回调, 延迟, 队伍数据, 来源)：fk.fcf 用的真方法。
        // 来源传 null：非空时 cx.eft 会把选项计入游戏的统计
        public static void ShowChoice(string title, IList<ChoiceOption> options, Action<int> onPick)
        {
            var data = new RoguelikeUIData[options.Count];
            for (int i = 0; i < options.Count; i++)
            {
                var o = options[i];
                data[i] = new RoguelikeUIData
                {
                    name = o.Name ?? "",
                    dec = o.Description ?? "",
                    icon = o.IconPath ?? "",
                    quality = o.Quality >= 0 && o.Quality <= 4 ? o.Quality : -1,
                    data = i.ToString(),
                };
            }
            var ui = (clo)co.cgxk.eqv<clo>();
            ui.xcw(data, d => onPick(int.TryParse(d.data, out int i) ? i : 0), title, null, null, 0f, null, null);
        }

        // ---- 联机（Mirror：ciy = NetworkServer，cik = NetworkClient）----
        public static bool ServerActive() => div.cexw;
        public static bool ClientActive() => dii.cixg;
        // 主机上的连接数，包含主机自己
        public static int ServerConnections() => div.cexp.Count;

        // ---- 输入、UI ----
        // bef.oge()：持有期间屏蔽移动、技能、Tab 商店、ESC 菜单（bef.eau 在计数非 0 时提前返回）
        public static IDisposable BlockInput() => bef.oge();
        // 游戏 UI 的 Canvas（UIRoot 第 0 个子节点）；主菜单之前可能还没创建
        public static Canvas UiCanvas() => co.cgxk?.bjnl != null ? co.cgxk.bjnl.GetComponent<Canvas>() : null;
        // 主菜单（ui_startGame/trans_bg/trans_main，竖排布局）里的"创意工坊"按钮；主菜单没显示时为 null。
        // 只用预制体里的对象名、不碰混淆代码，ModKit 不兼容时也能用
        public static GameObject MainMenuWorkshopButton()
        {
            var go = GameObject.Find("btn_workShop");
            return go != null && go.transform.parent != null && go.transform.parent.name == "trans_main" ? go : null;
        }

        // 普攻、技能共用的增伤，以及对 Boss / 精英 / 普通敌人的额外增伤（见 hh.fww）
        public static float DamageBonus(Component p, Component target)
        {
            var player = (od)p;
            float bonus = player.addDamagePercent;
            if (target is bni e)
                bonus += e.isBoss ? player.addBossEnemy : e.isElite ? player.addEliteEnemy : player.addNormalEnemy;
            return bonus;
        }

        // ---- 全局开关 ----
        public static bool AutoBattleOn() => bcp.bqiw;
        // bcp.bqin：角色被锁定（过场等），kqi 里直接站着不动
        public static bool ControlLocked() => bcp.bqin;
        public static bool IsKing(Component p) => ((hh)p).roleType == RoleType.King;
        // 场地边界（圆形/多边形/矩形）内且离边缘至少 margin
        public static bool InsideArena(Vector3 pos, float margin) => bcp.npt(pos, margin);
        // 玩家的 CharacterController（od.bmwb，公开访问器 bpmb），移动时被场景碰撞体挡住
        public static CharacterController Controller(Component p) => ((od)p).chkq;
        // 碰撞体属于某个角色（玩家、敌人、召唤物），不算障碍物
        public static bool IsRoleCollider(Collider c) => c.GetComponentInParent<hh>() != null;

        // ---- 技能伤害估算（未计暴击、减伤、各种事件），各技能的实际公式见 NOTES.md ----
        public static long? BaseSkillDamage(int id, Component p, Component target)
        {
            var skill = (ActiveSkillEnum)id;
            if (!co.cgxu.brjg.TryGetValue(skill, out var d)) return null;
            var player = (od)p;
            switch (skill)
            {
                case ActiveSkillEnum.D_Execution:
                case ActiveSkillEnum.C_Execution:
                case ActiveSkillEnum.B_Execution:
                case ActiveSkillEnum.A_Execution:
                case ActiveSkillEnum.S_Execution:
                    // byv.UpdateLocalSkill：表内公式 + 目标最大血量 20%
                    return fk.fau(d, player) + (long)bcp.nqm((hh)target, ((hh)target).maxHp * 0.2);
                case ActiveSkillEnum.D_Alchemy:
                case ActiveSkillEnum.C_Alchemy:
                case ActiveSkillEnum.B_Alchemy:
                case ActiveSkillEnum.A_Alchemy:
                case ActiveSkillEnum.S_Alchemy:
                    return fk.fau(d, player);
                case ActiveSkillEnum.Bite:
                    // bxl.uhf：自身最大血量 × exV[0]% + bphq × damageValue + damageBase
                    return (long)bxl.uhf(player.maxHp, player.chbz, d);
                default:
                    return null;
            }
        }

        // ---- 正在生效的技能实例 co.cgxw.bcxi（bfe：bgwf 施法者、bgwi 技能、bgwg 剩余时间） ----
        public static float SkillEffectRemaining(Component p, int id)
        {
            var effects = co.cgxw?.bruq;
            if (effects == null) return 0f;
            float best = 0f;
            foreach (var e in effects.Values)
                if (e != null && e.cigq == (hh)p && (int)e.bwuz == id && e.bwux > best)
                    best = e.bwux;
            return best;
        }

        // ---- 地面预警 co.cgxs.bcqp（ok）：bcqt 变换、bcqw 已过时间、bcqx 总时长、bcqy 0=圆/扇形 1/2=矩形 ----
        private static readonly AccessTools.FieldRef<bdr, List<bds>> warnings = AccessTools.FieldRefAccess<bdr, List<bds>>("brhy");

        // xb 每次回池都会递增代次，不能让下一个使用同一对象的横扫继承半角标记。
        private sealed class HoofMark { public uint Generation; }
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<bds, HoofMark> hooves =
            new System.Runtime.CompilerServices.ConditionalWeakTable<bds, HoofMark>();
        private static readonly Func<bds, uint> generation =
            AccessTools.MethodDelegate<Func<bds, uint>>(AccessTools.PropertyGetter(typeof(bds), "brii"));

        internal static void MarkHoof(bds warning)
        {
            if (warning != null && warning.brih == 0)
                hooves.GetOrCreateValue(warning).Generation = generation(warning);
        }

        public static void ReadTelegraphs(List<Telegraph> output)
        {
            output.Clear();
            var mgr = co.cgxs;
            if (mgr == null) return;
            foreach (var w in warnings(mgr))
            {
                if (w?.bric == null || w.brib == null || !w.brib.activeInHierarchy) continue;
                var t = w.bric;
                float left = w.brig - w.brif;
                if (w.brih == 0)
                {
                    // fvj：缩放 = 直径，_Range = 扇形全角，旋转 (90, 朝向+180, 0)，所以 -up 指向扇形朝向
                    Vector3 dir = -t.up;
                    dir.y = 0f;
                    float angle = w.brie != null ? w.brie.GetFloat(bcy.bram) : 360f;
                    angle = BattleMath.SectorAngle(angle, hooves.TryGetValue(w, out var mark) && mark.Generation == generation(w));
                    output.Add(Telegraph.Sector(t.position, t.localScale.x / 2f, dir, angle, left));
                }
                else
                {
                    // fvl / fvr：从 position 沿朝向延伸 scale.z，宽 scale.x
                    output.Add(Telegraph.Rect(t.position, t.forward, t.localScale.x, t.localScale.z, left));
                }
            }
        }

        // ---- 命中事件 bva.bweg：攻击方客户端上每次造成伤害时触发 ----
        // 伤害类型、来源、技能实例取自外层的 hh.fww / hh.fxd（DamageContextHooks）：bgfu 在 iwk → iwl → bva.tpq 里触发，
        // fact 只有来源标成 ActiveSkill 时才带技能，很多技能结算伤害时没标
        private static readonly AccessTools.FieldRef<bxl, hh> biteTarget = AccessTools.FieldRefAccess<bxl, hh>("bwwx");

        public static void SubscribeHits(System.Action<RawHit> handler)
        {
            bva.bweg += hit =>
            {
                var raw = new RawHit
                {
                    Source = hit.source,
                    Target = hit.target,
                    Damage = hit.fact.Amount + System.Math.Max(0L, hit.fact.ShieldDamage),
                    Hp = hit.targetHp,
                    Shield = hit.targetShield,
                    SkillId = hit.fact.Active ? hit.fact.SkillId : (int?)null,
                    Critical = hit.fact.Critical,
                    Normal = hit.fact.Normal,
                    Type = HitType.Unknown,
                    Origin = HitOrigin.Unknown,
                };
                raw.RawDamage = RawDamageHooks.TryGet(hit.target, hit.source, out long rawDamage)
                    ? System.Math.Max(rawDamage, raw.Damage)
                    : raw.Damage;
                if (DamageContextHooks.TryGet(hit.target, hit.source, out var ctx))
                {
                    raw.PrimaryBite = ctx.Skill is bxl bite && biteTarget(bite) == hit.target;
                    raw.Type = MapEnum(ctx.Type, HitType.Unknown);
                    raw.Origin = MapEnum(ctx.Source, HitOrigin.Unknown);
                    if (ctx.Skill != null && ctx.Skill.bwuz != ActiveSkillEnum.None) raw.SourceSkillId = (int)ctx.Skill.bwuz;
                    else if (ctx.Caller != null) ResolveEffect(ctx.Caller, ctx.Target, ref raw);
                }
                handler(raw);
            };
        }

        // ---- 伤害来自哪个被动 / 装备特效 / 遗物 / Buff ----
        // DamageContextHooks 在调用栈里找到的类型是下面这几类之一；到本地玩家身上（Buff 在目标身上）找这个类型的实例取名字
        // 只认这几个基类：qp（被动，bht 子类）、ke / lm（装备特效）、rn（遗物）、hm（Buff）
        public static bool IsEffectType(Type t)
            => typeof(bgo).IsAssignableFrom(t) || typeof(zf).IsAssignableFrom(t) || typeof(baq).IsAssignableFrom(t)
               || typeof(bhn).IsAssignableFrom(t) || typeof(wp).IsAssignableFrom(t);

        // 被动、装备、遗物的名字按类型缓存（Buff 每次按目标查）；进战斗时清空
        private static readonly Dictionary<Type, (HitEffectKind kind, string name)> effectNames = new Dictionary<Type, (HitEffectKind, string)>();
        private static Component effectNamesFor;

        private static void ResolveEffect(Type t, hh target, ref RawHit raw)
        {
            if (typeof(wp).IsAssignableFrom(t))
            {
                raw.EffectKind = HitEffectKind.Buff;
                // 同一个目标身上同类型的 Buff 只有一个（localRoleBuffDic 以 LocalBuffType 为键）
                foreach (var b in target.localRoleBuffDic.Values)
                    if (b != null && b.GetType() == t)
                    {
                        raw.EffectName = co.cgxr.efb("Buff_" + b.bpfm, b.bpfm.ToString());
                        return;
                    }
                return;
            }
            var me = bcp.chrc;
            if (me != effectNamesFor)
            {
                effectNames.Clear();
                effectNamesFor = me;
            }
            if (!effectNames.TryGetValue(t, out var found))
            {
                found = FindEffect(me, t);
                // 没找到（比如刚换了装备）不缓存，下次再找
                if (found.name != null) effectNames[t] = found;
            }
            raw.EffectKind = found.kind;
            raw.EffectName = found.name;
        }

        private static (HitEffectKind, string) FindEffect(od me, Type t)
        {
            if (me == null) return (HitEffectKind.None, null);
            // 被动：cak.bxwv 是本地化后的名字（"p_" + 编号）
            if (typeof(bgo).IsAssignableFrom(t))
            {
                foreach (var s in me.roleSkillList)
                    if (s != null && s.GetType() == t) return (HitEffectKind.Passive, s.bxwv);
                return (HitEffectKind.Passive, null);
            }
            var attr = me.playerAttribute;
            if (attr == null) return (HitEffectKind.None, null);
            // 装备技能 lm：同类型全身共享一个，用技能名（"equipSkill_" + EquipSkillType）
            if (typeof(baq).IsAssignableFrom(t))
            {
                foreach (var kv in attr.bvff)
                    if (kv.Value != null && kv.Value.GetType() == t)
                        return (HitEffectKind.Equipment, co.cgxr.efb("equipSkill_" + kv.Key, kv.Key.ToString()));
                return (HitEffectKind.Equipment, null);
            }
            // 装备特效 ke：属于某件装备（bbcl），用装备名 yz.bpmo
            if (typeof(zf).IsAssignableFrom(t))
            {
                foreach (var equip in attr.bvfa)
                {
                    if (equip == null) continue;
                    foreach (var k in equip.mrq())
                        if (k != null && k.GetType() == t) return (HitEffectKind.Equipment, equip.bpmo);
                }
                return (HitEffectKind.Equipment, null);
            }
            // 遗物：名字是 "pickitem_" + 编号
            if (typeof(bhn).IsAssignableFrom(t))
            {
                foreach (var r in attr.bvfb)
                    if (r != null && r.GetType() == t) return (HitEffectKind.Relic, co.cgxr.efb("pickitem_" + r.bsft, r.bsft));
                return (HitEffectKind.Relic, null);
            }
            return (HitEffectKind.None, null);
        }

        // 按名字对应游戏的枚举：游戏更新时就算调整了顺序也不会对错
        private static TOut MapEnum<TIn, TOut>(TIn value, TOut fallback) where TOut : struct
            => Enum.TryParse(value.ToString(), out TOut result) ? result : fallback;

        // ---- 技能数据 ActiveSkillData，表在 co.cgxu.bcrw ----
        public static SkillInfo ReadSkillInfo(int id)
        {
            var skill = (ActiveSkillEnum)id;
            if (!co.cgxu.brjg.TryGetValue(skill, out var d)) return null;
            var tags = new List<string>();
            if (d.tags != null)
                foreach (var t in d.tags) tags.Add(t.ToString());
            return new SkillInfo(id, skill.ToString(), d.indicator, d.castingRange, d.range, d.cd, d.canAuto, tags);
        }

        // ---- 可改数值的配置表：技能 bcrw、英雄/怪物 bcru（都是 struct，改完要写回字典）----
        // 第一次改某一行时记下原版，之后每次都从原版重新计算，恢复时写回原版
        private static readonly Dictionary<(DataTable, string), object> originals = new Dictionary<(DataTable, string), object>();
        private static readonly Dictionary<(DataTable, string), FieldInfo> fieldInfos = new Dictionary<(DataTable, string), FieldInfo>();

        // 配置表在 co.Init 里创建（cf.edn 不会懒创建，之前是 null）
        public static bool TablesReady() => co.cgxu != null && dc.bjie.Count > 0;

        public static List<DataEntry> ReadEntries(DataTable table)
        {
            var list = new List<DataEntry>();
            switch (table)
            {
                case DataTable.Skill:
                    foreach (var kv in co.cgxu.brjg.OrderBy(kv => (int)kv.Key))
                    {
                        if (kv.Key == ActiveSkillEnum.None) continue;
                        string name = co.cgxr.efb("a_" + (int)kv.Key, kv.Key.ToString());
                        list.Add(new DataEntry(table, kv.Key.ToString(), name, IconPath("Skill/", kv.Value.icon)));
                    }
                    break;
                case DataTable.Hero:
                    // 英雄的键是 HeroType 的数字，头像是 Player_<HeroType 名字最后一段>
                    foreach (var row in RawRows("hero"))
                    {
                        string id = Cell(row, "id");
                        if (id == null || !co.cgxu.brje.ContainsKey(id) || !int.TryParse(id, out int n)) continue;
                        string head = ((HeroType)n).ToString().Split('_').Last();
                        // 英雄名的本地化 key 是 "hero_" + 编号（见 fk.exo；不直接调 dvm，它会返回工坊模型的名字）
                        list.Add(new DataEntry(table, id, co.cgxr.efb("hero_" + id, id), IconPath("HeadIcon/Player_", head)));
                    }
                    break;
                case DataTable.Enemy:
                    // 怪物在每局开始时才加入 bcru，这里从原始表列出
                    foreach (var row in RawRows("enemy"))
                    {
                        string id = Cell(row, "id");
                        if (id == null) continue;
                        // 怪物名的本地化 key 就是 id（EnemyType 名字，见 EnemyDragonBoss 的 Boss 提示）；没有翻译的（多半是没用到的怪）显示 id
                        list.Add(new DataEntry(table, id, co.cgxr.efb(id, id), IconPath("HeadIcon/Enemy_", Cell(row, "model"))));
                    }
                    break;
            }
            return list;
        }

        public static double ReadOriginal(DataTable table, string key, string field)
        {
            if (!originals.TryGetValue((table, key), out var row) && !TryGetRow(table, key, out row)) return double.NaN;
            var fi = Field(table, field);
            return fi == null ? double.NaN : Convert.ToDouble(fi.GetValue(row));
        }

        // fields 为空表示恢复原版；怪物的值是倍率
        public static void WriteRow(DataTable table, string key, Dictionary<string, double> fields)
        {
            if (!TryGetRow(table, key, out var current)) return; // 怪物表还没加载，等 gad 之后再写
            bool restore = fields == null || fields.Count == 0;
            if (!originals.TryGetValue((table, key), out var original))
            {
                if (restore) return;
                originals[(table, key)] = original = current;
            }
            var row = CopyRow(original);
            if (!restore)
            {
                foreach (var f in fields)
                {
                    var fi = Field(table, f.Key);
                    if (fi == null) continue;
                    double v = table == DataTable.Enemy ? Convert.ToDouble(fi.GetValue(row)) * f.Value : f.Value;
                    fi.SetValue(row, ToFieldType(v, fi.FieldType));
                }
            }
            if (table == DataTable.Skill) co.cgxu.brjg[(ActiveSkillEnum)Enum.Parse(typeof(ActiveSkillEnum), key)] = (ActiveSkillData)row;
            else co.cgxu.brje[key] = (RoleAttribute)row;
            if (restore) originals.Remove((table, key));
        }

        private static bool TryGetRow(DataTable table, string key, out object row)
        {
            row = null;
            if (table == DataTable.Skill)
            {
                if (!Enum.TryParse(key, out ActiveSkillEnum skill) || !co.cgxu.brjg.TryGetValue(skill, out var d)) return false;
                row = d;
                return true;
            }
            if (!co.cgxu.brje.TryGetValue(key, out var r)) return false;
            row = r;
            return true;
        }

        public static int? SkillIdOf(string key) => Enum.TryParse(key, out ActiveSkillEnum skill) ? (int)skill : (int?)null;

        // 拆箱再装箱得到独立的副本，改它不会影响记下的原版
        private static object CopyRow(object row) => row is ActiveSkillData a ? (object)a : (RoleAttribute)row;

        private static FieldInfo Field(DataTable table, string name)
        {
            if (!fieldInfos.TryGetValue((table, name), out var fi))
            {
                var type = table == DataTable.Skill ? typeof(ActiveSkillData) : typeof(RoleAttribute);
                fi = type.GetField(name, BindingFlags.Public | BindingFlags.Instance);
                fieldInfos[(table, name)] = fi;
            }
            return fi;
        }

        private static object ToFieldType(double v, Type type)
        {
            if (type == typeof(int)) return (int)Math.Round(Math.Max(int.MinValue, Math.Min(int.MaxValue, v)));
            if (type == typeof(long)) return (long)Math.Round(Math.Max(long.MinValue, Math.Min(long.MaxValue, v)));
            if (type == typeof(float)) return (float)v;
            return Convert.ChangeType(v, type);
        }

        // 原始表 dc.bjie[表名]：id → 行（列名 → 值）
        private static IEnumerable<Dictionary<string, object>> RawRows(string table)
        {
            if (!dc.bjie.TryGetValue(table, out var t) || !(t is Dictionary<string, object> rows)) yield break;
            foreach (var row in rows.Values)
                if (row is Dictionary<string, object> r) yield return r;
        }

        private static string Cell(Dictionary<string, object> row, string column)
            => row.TryGetValue(column, out var v) && v != null && v.ToString() != "" ? v.ToString() : null;

        private static string IconPath(string folder, string name) => string.IsNullOrEmpty(name) ? null : "Bundles/UI/Icon/" + folder + name;

        // ---- 创意工坊英雄模型（buj 换模型，bup 读 manifest.json，buu 工坊服务）----
        // 启动参数 -disable-mods 时为 true，游戏不加载任何工坊内容
        public static bool ModsDisabled() => csj.ccch;

        // 同 cse.ysf：manifest 的英雄编号对得上，模型包文件存在；另外排除召唤物模型（csh.yts，它的 manifest 也可能带 heroId）
        public static bool IsValidSkinFolder(string dir, int heroId)
            => ReadSkinManifest(dir, out var m) && m.heroId == heroId && !csh.yts(m.contentType);

        private static bool ReadSkinManifest(string dir, out LocalWorkshopManifest m)
        {
            m = null;
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return false;
            if (!csk.yug(dir, out m) || m == null || m.heroId <= 0) return false;
            if (string.IsNullOrEmpty(m.bundleRelativePath) || string.IsNullOrEmpty(m.bundleAssetName)) return false;
            try
            {
                return File.Exists(Path.Combine(dir, m.bundleRelativePath));
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        // 召唤物模型（csh.yts）也带 manifest，但不是英雄模型
        public static HeroSkin ReadSkin(string id, string dir)
        {
            if (!ReadSkinManifest(dir, out var m) || csh.yts(m.contentType)) return null;
            string title = !string.IsNullOrWhiteSpace(m.title) ? m.title.Trim()
                : !string.IsNullOrWhiteSpace(m.heroName) ? m.heroName.Trim()
                : Path.GetFileName(dir);
            return new HeroSkin(id, m.heroId, title, m.author?.Trim() ?? "", dir);
        }

        // csp.yvz()：已订阅的物品和状态（游戏自己每秒也调用一次）；bptc：Steam 可用
        public static List<HeroSkin> ReadWorkshopSkins()
        {
            var list = new List<HeroSkin>();
            var service = co.cgyc;
            if (service == null || !service.cinx) return list;
            foreach (var item in service.yvz())
            {
                if (item == null || !item.installed || item.heroId <= 0) continue;
                var skin = ReadSkin(HeroSkins.WorkshopId(item.publishedFileId), item.installFolder);
                if (skin != null) list.Add(skin);
            }
            return list;
        }

        // csp.ywa：已安装物品的文件夹
        public static string WorkshopFolder(ulong id)
            => co.cgyc != null && co.cgyc.ywa(id, out var item) && item != null ? item.installFolder : null;

        // cse.yrp(文件夹, manifest, out 图)：manifest.previewImage，游戏的工坊列表也用它。
        // 很多工坊物品没填 previewImage，但文件夹里有 preview.png / hero_icon.png（cse.ytl 按相对路径读图）
        public static Sprite SkinPreview(string dir)
        {
            if (!csk.yug(dir, out var m)) return null;
            if (cse.yrp(dir, m, out var sprite)) return sprite;
            foreach (var name in new[] { "preview.png", m.heroIcon, "hero_icon.png" })
                if (!string.IsNullOrWhiteSpace(name) && File.Exists(Path.Combine(dir, name)) && cse.ytl(dir, name, out sprite))
                    return sprite;
            return null;
        }

        public static int LocalHeroId() => bcp.chrc is od p ? (int)p.heroType : 0;

        // cse.yrw：本地玩家正在用这个英雄时，撤掉当前模型（cse.yrx）再按 cse.yse 的结果重新换（cse.yrr）
        // 血条上的英雄名 roleName 只在出生时按模型的 heroName 算一次（hh.fup → fk.exo），换完重新算；
        // 王者模式的 roleName 是 kingName，不动
        public static void ReapplyLocalHeroModel(int heroId)
        {
            cse.yrw(heroId);
            if (bcp.chrc is od p && (int)p.heroType == heroId && p.roleType == RoleType.Player)
                p.roleName = HeroVariants.LocalName(heroId) ?? fk.exo(p.heroType);
        }

        // 在 HeroSkinHooks 的角色上下文里撤掉模型（cse.yrx）再换（cse.yrr），名字（roleName）也按这个角色重新算
        public static void ReapplyHeroModel(Component p)
        {
            var player = (od)p;
            if (player.chcj == null) return;
            HeroSkinHooks.WithOwner(player, () =>
            {
                cse.yrx(player.chcj);
                cse.yrr(player);
                if (player.roleType == RoleType.Player)
                    player.roleName = (player.chbl ? HeroVariants.LocalName((int)player.heroType) : null) ?? fk.exo(player.heroType);
            });
        }

        // 游戏自己的工坊绑定（主菜单"工坊 Mod"里启用的物品），没有时为 0
        public static ulong GameSkinBinding(int heroId) => co.cgyb != null && co.cgyb.yut(heroId, out ulong id) ? id : 0UL;

        // csp.yvu：打开物品的创意工坊页面（游戏的工坊界面也用它）
        public static void OpenWorkshopPage(ulong id) => co.cgyc?.yvu(id);

        // ---- 玩家 ----
        // hh.chbl：Mirror 的 isLocalPlayer
        public static bool IsLocalPlayer(Component r) => r is hh role && role.chbl;
        // Mirror 的 netId（NetworkBehaviour.bqbx），同一局里每个客户端看到的都一样
        public static uint NetId(Component r) => ((hh)r).cixc;
        public static int HeroIdOf(Component p) => (int)((od)p).heroType;
        // od.chlu：Steam 昵称（服务器生成角色时写入的 SyncVar）
        public static string PlayerName(Component p) => ((od)p).chlu;
        public static IEnumerable<Component> Humans()
        {
            var players = co.cgxy?.brqb;
            if (players == null) yield break;
            foreach (var p in players.Values)
                if (p != null && p.roleType == RoleType.Player && !(p is bse) && !(p is bqw))
                    yield return p;
        }

        public static Component CloneOwner(Component source)
        {
            if (!(source is bse clone)) return null;
            var owner = bmd.pky(clone);
            return owner is bqw ? null : owner;
        }

        public static od[] AllPlayers() => UnityEngine.Object.FindObjectsOfType<od>();

        // ---- Steam 大厅（cft = SteamMatchmaking，cgi = SteamUser）----
        // bfp.chss：当前大厅，房主是 bcp.bqlb、客户端是 bcp.bqlc；进地牢后不离开大厅。本地（KCP）模式没有大厅，返回 0
        public static ulong LobbyId()
        {
            var lobby = cf.edn<bfp>();
            return lobby != null ? lobby.chss.m_SteamID : 0UL;
        }

        public static ulong MySteamId() => dgf.bdot().m_SteamID;

        // dfq.bdax = GetLobbyOwner（游戏在 qy 里用它；同类里还有没人调用的副本）
        public static ulong LobbyOwner(ulong lobby) => dfq.bdax(new Steamworks.CSteamID(lobby)).m_SteamID;

        // 成员数据：每个成员只能写自己的，所有成员都能读。游戏不用它，bfp.otu 收到成员数据的更新时直接返回
        public static void SetLobbyMemberData(ulong lobby, string key, string value)
            => dfq.hfi(new Steamworks.CSteamID(lobby), key, value);

        // 离开房间时游戏会先关掉 Steam 联机（Player.log 里的"steam结束"），之后写成员数据会抛异常；那时已经离开大厅，不用清
        public static void TryClearLobbyMemberData(ulong lobby, string key)
        {
            try
            {
                dfq.hfi(new Steamworks.CSteamID(lobby), key, "");
            }
            catch (InvalidOperationException)
            {
            }
        }

        public static string LobbyMemberData(ulong lobby, ulong member, string key)
            => dfq.bdam(new Steamworks.CSteamID(lobby), new Steamworks.CSteamID(member), key);

        public static List<ulong> LobbyMembers(ulong lobby)
        {
            var id = new Steamworks.CSteamID(lobby);
            var list = new List<ulong>();
            int count = dfq.bdaf(id);
            for (int i = 0; i < count; i++) list.Add(dfq.bdag(id, i).m_SteamID);
            return list;
        }

        // ---- 自定义被动（PassiveSkills）----
        // 被动表 dc.bjie["passsiveSkill"]：编号 → 行（列名 → 值）。学习时 hh.k9385898d81114bc5a19d66b1bbbf9f84 读 class 列 → fk.fdk(类名) 创建 qp 实例，
        // 再 msz(行) 解析数值、gou() 生效、fk.fcb 放进技能栏（roleSkillList，最多 bcp.MaxSkillNum 格，被动也占格）。
        // 技能书候选池是 pj（co.cgxw）的私有字段 bcxj：品级 → 行，在 pj 构造时（gjs）从被动表建好，之后加的行要自己放进去
        private static readonly AccessTools.FieldRef<bfi, Dictionary<string, List<object>>> passivePool =
            AccessTools.FieldRefAccess<bfi, Dictionary<string, List<object>>>("brus");
        private static readonly Dictionary<int, Dictionary<string, object>> injectedPassives = new Dictionary<int, Dictionary<string, object>>();

        public const string ModPassiveClassPrefix = "DBModKit.Passive:";

        private static Dictionary<string, object> PassiveTable()
            => dc.bjie.TryGetValue("passsiveSkill", out var t) ? t as Dictionary<string, object> : null;

        public static void InjectPassive(PassiveSkillInfo info)
        {
            var table = PassiveTable();
            if (table == null) return;
            var def = info.Def;
            // 以现有的一行为模板，保证列齐全、类型和游戏读到的一致
            var template = table.Values.OfType<Dictionary<string, object>>().FirstOrDefault();
            var row = template != null ? new Dictionary<string, object>(template) : new Dictionary<string, object>();
            void Set(string column, object value)
            {
                if (template != null && template.TryGetValue(column, out var old) && old != null && value != null && old.GetType() != value.GetType())
                {
                    try
                    {
                        value = Convert.ChangeType(value, old.GetType(), System.Globalization.CultureInfo.InvariantCulture);
                    }
                    catch (Exception)
                    {
                        // 类型转不过去就保留原值，游戏读的时候会再转换
                    }
                }
                row[column] = value;
            }
            // 空的写 ""，和游戏读表的结果一致：cak.upn 用 dwb<string>("value") 直接 ToString，null 会空引用
            string Join(float[] values) => values == null || values.Length == 0 ? ""
                : string.Join("|", values.Select(v => v.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            Set("id", info.Id.ToString());
            Set("class", ModPassiveClassPrefix + info.Id);
            Set("name", def.Name);
            Set("lock", !info.InSkillBook);
            // 国王对决里的拟人玩家不会拿到（构筑数据本来也会去掉自定义被动）
            Set("kingLock", true);
            Set("repeat", def.Repeatable);
            Set("quality", def.Quality.ToString());
            Set("attribute", "无属性");
            Set("tags", string.Join(",", def.Tags ?? new string[0]));
            Set("icon", def.Icon);
            Set("info", def.Description);
            Set("cost", 0);
            Set("cd", 0);
            Set("range", 0);
            // value / levelup 是 "|" 分隔的字符串（cak.upn → fk.eyg），不按模板转换
            row["value"] = Join(def.Values);
            row["levelup"] = Join(def.LevelUp);

            EjectPassive(info.Id);
            table[info.Id.ToString()] = row;
            injectedPassives[info.Id] = row;
            if (info.InSkillBook && co.cgxw != null)
            {
                var pool = passivePool(co.cgxw);
                string quality = def.Quality.ToString();
                if (!pool.TryGetValue(quality, out var list)) pool[quality] = list = new List<object>();
                list.Add(row);
            }
        }

        public static bool PassiveInjected(int id)
        {
            if (!injectedPassives.TryGetValue(id, out var row)) return false;
            var table = PassiveTable();
            if (table == null || !table.TryGetValue(id.ToString(), out var current) || current != row) return false;
            // pj 重建时会从被动表重新建池（gjs），我们的行还在表里就也在池里
            bool wantPool = !(row.TryGetValue("lock", out var l) && Convert.ToBoolean(l));
            return !wantPool || co.cgxw == null || passivePool(co.cgxw).Values.Any(list => list.Contains(row));
        }

        public static void EjectPassive(int id)
        {
            var table = PassiveTable();
            string key = id.ToString();
            if (table != null && table.TryGetValue(key, out var row) && IsModPassiveRow(row))
                table.Remove(key);
            if (co.cgxw != null)
                foreach (var list in passivePool(co.cgxw).Values)
                    list.RemoveAll(r => r is Dictionary<string, object> d && d.TryGetValue("id", out var v) && v?.ToString() == key && IsModPassiveRow(d));
            injectedPassives.Remove(id);
        }

        private static bool IsModPassiveRow(object row)
            => row is Dictionary<string, object> d && d.TryGetValue("class", out var c) && c is string s && s.StartsWith(ModPassiveClassPrefix);

        // fk.fdk 的后缀：类名是我们的前缀时创建 ModPassive（原版对未知类名返回 null）
        public static bgo CreateModPassive(string className)
        {
            if (className == null || !className.StartsWith(ModPassiveClassPrefix)) return null;
            if (!int.TryParse(className.Substring(ModPassiveClassPrefix.Length), out int id) || !PassiveSkills.IsCustom(id)) return null;
            return new ModPassive(id);
        }

        // hh.k9385898d81114bc5a19d66b1bbbf9f84(被动, 要替换的格子)：技能书学被动走它（真方法）。技能栏满、又不指定格子时，fk.fcb 会替换第 2 格，所以这里先判断
        public static bool GivePassive(int id, int replaceSlot)
        {
            var p = bcp.chrc;
            if (p == null) return false;
            cak replace = null;
            if (p.roleSkillList.Count >= bcp.MaxSkillNum)
            {
                if (replaceSlot < 0 || replaceSlot >= p.roleSkillList.Count) return false;
                replace = p.roleSkillList[replaceSlot];
            }
            p.k9385898d81114bc5a19d66b1bbbf9f84((PasssiveSkillEnum)id, replace);
            return true;
        }

        // fk.fbz：游戏的移除（dzp 里调 bgo.Exit，再刷新技能栏）
        public static void RemoveLocalPassives(int id)
        {
            var p = bcp.chrc;
            if (p == null) return;
            foreach (var s in p.roleSkillList.OfType<ModPassive>().Where(s => s.DefId == id).ToList())
                fk.fbz(s);
        }

        public static void LocalModPassives(List<object> output)
        {
            output.Clear();
            var p = bcp.chrc;
            if (p == null) return;
            foreach (var s in p.roleSkillList)
                if (s is ModPassive m) output.Add(m);
        }

        public static int ModPassiveInstance(object native) => ((ModPassive)native).Instance;
        public static Component PassiveOwner(object native) => ((cak)native).bxwe;
        // 等级 bht.kb03f1…；数值 bhnp = value + levelup × 等级（msz → mtm 算好）
        public static int PassiveLevel(object native) => ((cak)native).k4eedfa060e1f4c23b02387398d1ee4fc;

        public static float PassiveValue(object native, int i)
        {
            var values = ((cak)native).bxwq;
            return values != null && i >= 0 && i < values.Length ? values[i] : 0f;
        }

        // ---- 自定义遗物（CustomRelics）----
        // 原始表 dc.bjie["remains"]：编号 → 行（skill 列是效果名，od.jec 按它创建 rn 子类，未知名字返回什么都不做的 new rn()）。
        // oo 构造时转换成 bcry（ItemType → RemainsData，三选一的候选池 fk.fcp 从这里按品级筛）和 bcrx（物品表）。
        // 发放 od.k5c1b66eb095c4a3b8b55253f3f98aec7(编号, 等级)：读行 → kql → 填 values/levelup/valueTypes → kqm 放进 playerAttribute.bfna 并调 gtb()。
        // runAcquireLimit 为 0 时 kto 不发 CmdClaimRelicRunAcquisition；isTeam 为假时 fk.fcg 不发 CmdAddAllPlayerItem，所以选遗物不会发消息
        private static readonly Dictionary<int, Dictionary<string, object>> injectedRelics = new Dictionary<int, Dictionary<string, object>>();

        public const string ModRelicSkillPrefix = "DBModKit.Relic:";

        private static Dictionary<string, object> RelicTable()
            => dc.bjie.TryGetValue("remains", out var t) ? t as Dictionary<string, object> : null;

        public static bool IsRelicValueType(string name) => Enum.TryParse(name, false, out RelicValueType _);

        public static void InjectRelic(CustomRelicInfo info)
        {
            var table = RelicTable();
            if (table == null || co.cgxu == null) return;
            var def = info.Def;
            var template = table.Values.OfType<Dictionary<string, object>>().FirstOrDefault();
            var row = template != null ? new Dictionary<string, object>(template) : new Dictionary<string, object>();
            // 空格子写 ""（游戏读表的结果就是 ""，按 dwb<string> 读的地方遇到 null 会空引用）
            string Join<T>(IEnumerable<T> values) => values == null || !values.Any() ? ""
                : string.Join("|", values.Select(v => Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture)));
            string grade = def.Quality.ToString();
            row["id"] = info.Id;
            row["name"] = def.Name;
            row["grade"] = grade;
            row["icon"] = def.Icon;
            row["isTeam"] = 0;
            row["skill"] = ModRelicSkillPrefix + info.Id;
            // 国王对决里的拟人玩家不会拿到（构筑数据本来也会去掉自定义遗物）
            row["kingLock"] = true;
            row["info"] = def.Description;
            row["condition"] = "";
            // values / levelup / valueTypes 都是 "|" 分隔的字符串（bhn.pem → fk.eyg，bhn.pen）
            row["values"] = Join(def.Values);
            row["levelup"] = Join(def.LevelUp);
            row["valueTypes"] = Join(def.ValueTypes);
            row["maxLevel"] = def.MaxLevel;
            row["isUnique"] = def.Unique;
            row["mapTypes"] = "";
            row["runAcquireLimit"] = 0;

            EjectRelic(info.Id);
            table[info.Id.ToString()] = row;
            // 和 oo 的转换一致：grade 是 bda.brav（D C B A S）里的下标
            int gradeIndex = bda.brav.IndexOf(grade);
            co.cgxu.brji[(ItemType)info.Id] = new RemainsData
            {
                grade = gradeIndex,
                conditions = EntryConditions.None,
                isUnique = def.Unique,
                isTeam = false,
                runAcquireLimit = 0,
                mapTypes = "",
            };
            co.cgxu.brjh[(ItemType)info.Id] = new ItemData { name = "pickitem_" + info.Id, quality = gradeIndex, model = "Remains" };
            injectedRelics[info.Id] = row;
        }

        public static bool RelicInjected(int id)
        {
            if (!injectedRelics.TryGetValue(id, out var row)) return false;
            var table = RelicTable();
            return table != null && table.TryGetValue(id.ToString(), out var current) && current == row
                   && co.cgxu != null && co.cgxu.brji.ContainsKey((ItemType)id);
        }

        public static void EjectRelic(int id)
        {
            var table = RelicTable();
            if (table != null && injectedRelics.TryGetValue(id, out var ours) && table.TryGetValue(id.ToString(), out var row) && row == ours)
                table.Remove(id.ToString());
            // 只删我们自己的编号段（3000000 起），不会碰到游戏的遗物
            if (id >= CustomRelics.FirstId && co.cgxu != null)
            {
                co.cgxu.brji.Remove((ItemType)id);
                co.cgxu.brjh.Remove((ItemType)id);
            }
            injectedRelics.Remove(id);
        }

        // od.jec 的后缀：效果名是我们的前缀时创建 ModRelic（原版对未知名字返回空的 rn）
        public static bhn CreateModRelic(string skill)
        {
            if (skill == null || !skill.StartsWith(ModRelicSkillPrefix)) return null;
            if (!int.TryParse(skill.Substring(ModRelicSkillPrefix.Length), out int id) || !CustomRelics.IsCustom(id)) return null;
            return new ModRelic(id);
        }

        // fk.fcp 的后缀：三选一候选池（品级 → 遗物）里去掉不该出现的自定义遗物
        public static void FilterRelicPool(Dictionary<int, List<ItemType>> pool)
        {
            if (pool == null) return;
            foreach (var list in pool.Values)
                list.RemoveAll(t => (int)t >= CustomRelics.FirstId && CustomRelics.IsCustom((int)t) && !CustomRelics.InPool((int)t));
        }

        public static bool GiveRelic(Component p, int id, int level) => co.cgxu.brji.ContainsKey((ItemType)id) && ((od)p).k5c1b66eb095c4a3b8b55253f3f98aec7(id, level) != null;

        // od.jgv：游戏的移除（调 gtc，再刷新遗物栏）
        public static void RemoveLocalRelics(int id)
        {
            var p = bcp.chrc;
            if (p == null) return;
            foreach (var r in p.playerAttribute.bvfb.OfType<ModRelic>().Where(r => r.DefId == id).ToList())
                p.jgv(r);
        }

        public static void LocalModRelics(List<object> output)
        {
            output.Clear();
            var p = bcp.chrc;
            if (p == null || p.playerAttribute == null) return;
            foreach (var r in p.playerAttribute.bvfb)
                if (r is ModRelic m) output.Add(m);
        }

        public static int ModRelicInstance(object native) => ((ModRelic)native).Instance;
        public static Component RelicOwner(object native) => ((bhn)native).bsfv;
        public static int RelicLevel(object native) => ((bhn)native).bsfz;

        // 同 bhn.pdn：values[i] + levelup[i] × 等级
        public static float RelicValue(object native, int i, int level)
        {
            var r = (bhn)native;
            if (r.bsga == null || i < 0 || i >= r.bsga.Length) return 0f;
            float up = r.bsgc != null && i < r.bsgc.Length ? r.bsgc[i] : 0f;
            return r.bsga[i] + up * level;
        }

        // fk.fdx 的后缀：构筑数据（同步给队友、上传国王对决、信息面板、结算）去掉自定义遗物
        public static void FilterKingRelics(ref dm.PlayerKingData data)
        {
            if (data.relic == null || !data.relic.Any(r => CustomRelics.IsCustom(r.relicName))) return;
            data.relic = data.relic.Where(r => !CustomRelics.IsCustom(r.relicName)).ToArray();
        }

        // 去掉构筑数据里的自定义被动：fk.fds（技能列表，"p_"+编号）给 fk.fdx 用，ebj 的结果会同步给队友、上传成国王对决数据；
        // bsd.smc 的镜像 Boss 快照另有一份技能来源（activeSkill = None 的是被动）
        public static dm.PlayerKingSkillData[] FilterKingSkills(dm.PlayerKingSkillData[] skills)
        {
            if (skills == null || !skills.Any(s => IsCustomSkillName(s.skillName))) return skills;
            return skills.Where(s => !IsCustomSkillName(s.skillName)).ToArray();
        }

        public static void FilterMirrorSnapshot(MirrorBossPlayerSnapshot snapshot)
        {
            if (snapshot == null) return;
            bool Custom(MirrorBossSkillSource s) => s.activeSkill == ActiveSkillEnum.None ? IsCustomSkillName(s.skillName) : ActiveSkills.IsCustom((int)s.activeSkill);
            if (snapshot.skills != null && snapshot.skills.Any(Custom))
                snapshot.skills = snapshot.skills.Where(s => !Custom(s)).ToArray();
            snapshot.player.skill = FilterKingSkills(snapshot.player.skill);
            // 自定义遗物：镜像 Boss 按 relics 和 player.relic 重新发遗物，没装 Mod 的人那边不认识
            if (snapshot.relics != null && snapshot.relics.Any(r => CustomRelics.IsCustom(r.relic.relicName)))
                snapshot.relics = snapshot.relics.Where(r => !CustomRelics.IsCustom(r.relic.relicName)).ToArray();
            FilterKingRelics(ref snapshot.player);
        }

        // "p_" + 被动编号 / "a_" + 主动技能编号
        private static bool IsCustomSkillName(string name)
            => name != null && name.Length > 2 && (name.StartsWith("p_") && PassiveSkills.IsCustom(name.Substring(2))
                                                   || name.StartsWith("a_") && ActiveSkills.IsCustom(name.Substring(2)));

        // 本地化 cq.efc 的前缀："p_<编号>" / "a_<编号>" 是名字，后面加 "_m" 是说明。游戏的编号都很小，先按长度和前缀排除
        public static string SkillText(string key)
        {
            // 自定义遗物："pickitem_<编号>" 是名字，后面加 "_m" 是说明
            if (key != null && key.Length >= 16 && key.StartsWith("pickitem_"))
            {
                bool desc = key.EndsWith("_m");
                string rest = desc ? key.Substring(9, key.Length - 11) : key.Substring(9);
                return int.TryParse(rest, out int rid) && rid >= CustomRelics.FirstId ? CustomRelics.Text(rid, desc) : null;
            }
            // 自定义装备特效："equipSkill_<编号>"；自定义装备："equip_<编号>"。后面加 "_m" 是说明
            if (key != null && key.Length >= 13 && key.StartsWith("equip"))
            {
                bool desc = key.EndsWith("_m");
                if (key.StartsWith("equipSkill_"))
                {
                    string rest = desc ? key.Substring(11, key.Length - 13) : key.Substring(11);
                    return int.TryParse(rest, out int eid) && eid >= CustomEquipEffects.FirstId ? CustomEquipEffects.Text(eid, desc) : null;
                }
                if (key.StartsWith("equip_"))
                {
                    string rest = desc ? key.Substring(6, key.Length - 8) : key.Substring(6);
                    return int.TryParse(rest, out int qid) && qid >= CustomEquipment.FirstId ? CustomEquipment.Text(qid, desc) : null;
                }
                return null;
            }
            if (key == null || key.Length < 9 || key[1] != '_' || key[0] != 'p' && key[0] != 'a') return null;
            bool description = key.EndsWith("_m");
            string id = description ? key.Substring(2, key.Length - 4) : key.Substring(2);
            if (!int.TryParse(id, out int n)) return null;
            if (key[0] == 'p') return n >= PassiveSkills.FirstId ? PassiveSkills.Text(n, description) : null;
            return n >= ActiveSkills.FirstId ? ActiveSkills.Text(n, description) : null;
        }

        // ---- 自定义装备（CustomEquipEffects、CustomEquipment）----
        // 装备表 dc.bjie["equipment"]：编号 → 行。yz.Init(RoleType) 读行：skill 列 Enum.Parse 成 EquipSkillType（数字字符串也行，所以枚举外的编号可用）、
        // skillValue / skillValueUp 是 "|" 分隔的数值；不是 King 时 etc() 读图标、说明（"equip_"+编号+"_m"）、强化配置，属性优先读 bdw.brjv（yz.mpr(行)）。
        // 特效配置表 dc.bjie["equipmentSkill"]：特效名 → 行（onlySkill、kingLock）。穿上 bba.k08fba…(jy)：对 yz.mqt() 的每个特效 kdc → khf 按类型创建
        // lm（全身共享）或 ke（每件装备一个，khh 设拥有者、等级、数值后 Init），卸下 bba.kb163…(jy) 对每个 ke 调 Clear。
        // 特效说明 yz.msp 先查本地化表 cq.bjed 里有没有 "equipSkill_"+编号+"_m"（没有就不显示），再按 dfe 取文字，所以两边都要有
        private static readonly Dictionary<int, Dictionary<string, object>> injectedEquipEffects = new Dictionary<int, Dictionary<string, object>>();
        private static readonly Dictionary<int, Dictionary<string, object>> injectedEquipment = new Dictionary<int, Dictionary<string, object>>();
        private static readonly Dictionary<int, List<yz.EquipAttributeData>> injectedEquipAttributes = new Dictionary<int, List<yz.EquipAttributeData>>();

        private static Dictionary<string, object> EquipTable()
            => dc.bjie.TryGetValue("equipment", out var t) ? t as Dictionary<string, object> : null;

        private static Dictionary<string, object> EquipEffectTable()
            => dc.bjie.TryGetValue("equipmentSkill", out var t) ? t as Dictionary<string, object> : null;

        public static IReadOnlyList<string> EquipAttributeNames() => yz.bpmz;

        // 属性名的别名（例如 physicalDamage → normalAttackAddDamage），和游戏读表时一样
        public static string NormalizeEquipAttribute(string name) => yz.mpz(name);

        public static bool IsGameEquipEffect(string name)
            => !string.IsNullOrEmpty(name) && !char.IsDigit(name[0]) && name[0] != '-'
               && Enum.TryParse(name, false, out EquipSkillType t) && t != EquipSkillType.None;

        // 按模板行的类型写格子（表里同一列的类型一致，游戏读的时候按 dwb<T> 转换）
        private static Dictionary<string, object> CopyRow(Dictionary<string, object> template, IEnumerable<(string column, object value)> cells)
        {
            var row = template != null ? new Dictionary<string, object>(template) : new Dictionary<string, object>();
            foreach (var (column, raw) in cells)
            {
                object value = raw ?? "";
                if (template != null && template.TryGetValue(column, out var old) && old != null && old.GetType() != value.GetType()
                    && !(old is string) && !(value is string && ((string)value).Length == 0))
                {
                    try
                    {
                        value = Convert.ChangeType(value, old.GetType(), System.Globalization.CultureInfo.InvariantCulture);
                    }
                    catch (Exception)
                    {
                        // 类型转不过去就保留原值，游戏读的时候会再转换
                    }
                }
                row[column] = value;
            }
            return row;
        }

        private static string JoinValues(IEnumerable<float> values) => values == null || !values.Any() ? ""
            : string.Join("|", values.Select(v => v.ToString(System.Globalization.CultureInfo.InvariantCulture)));

        private static void LocalizationKey(string key, string text)
        {
            var zuj = co.cgxr?.bjed;
            // 只是让 yz.mqf 认这个键；文字由 cq.efc 的前缀（SkillText）给，这里写中文原文兜底
            if (zuj != null) zuj[key] = new Dictionary<string, object> { ["Chinese"] = text ?? "" };
        }

        private static void RemoveLocalizationKey(string key)
        {
            var zuj = co.cgxr?.bjed;
            if (zuj != null && zuj.TryGetValue(key, out var v) && v is Dictionary<string, object> d && d.Count == 1 && d.ContainsKey("Chinese"))
                zuj.Remove(key);
        }

        public static void InjectEquipEffect(CustomEquipEffectInfo info)
        {
            var table = EquipEffectTable();
            if (table == null || co.cgxr == null) return;
            string key = info.Id.ToString();
            var template = table.Values.OfType<Dictionary<string, object>>().FirstOrDefault();
            // 国王对决里的拟人玩家不创建（kdc 里 King 且 kingLock 时跳过）
            var row = CopyRow(template, new (string, object)[] { ("skill", key), ("onlySkill", false), ("kingLock", true), ("note", "") });
            EjectEquipEffect(info.Id);
            table[key] = row;
            injectedEquipEffects[info.Id] = row;
            LocalizationKey("equipSkill_" + key, info.Def.Name);
            LocalizationKey("equipSkill_" + key + "_m", info.Def.Description);
        }

        public static bool EquipEffectInjected(int id)
        {
            if (!injectedEquipEffects.TryGetValue(id, out var row)) return false;
            var table = EquipEffectTable();
            string key = id.ToString();
            return table != null && table.TryGetValue(key, out var current) && current == row
                   && co.cgxr != null && co.cgxr.bjed.ContainsKey("equipSkill_" + key + "_m");
        }

        public static void EjectEquipEffect(int id)
        {
            var table = EquipEffectTable();
            string key = id.ToString();
            if (table != null && injectedEquipEffects.TryGetValue(id, out var ours) && table.TryGetValue(key, out var row) && row == ours)
                table.Remove(key);
            if (id >= CustomEquipEffects.FirstId)
            {
                RemoveLocalizationKey("equipSkill_" + key);
                RemoveLocalizationKey("equipSkill_" + key + "_m");
            }
            injectedEquipEffects.Remove(id);
        }

        // 游戏特效的数值：用装备表里第一件带这个特效的装备的 skillValue / skillValueUp
        private static (float[] values, float[] up) GameEquipEffectValues(Dictionary<string, object> table, string name)
        {
            float[] Parse(object cell)
            {
                string s = cell?.ToString();
                if (string.IsNullOrEmpty(s)) return new float[0];
                return s.Split('|').Select(x => float.TryParse(x, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float f) ? f : 0f).ToArray();
            }
            foreach (var kv in table)
                if (kv.Value is Dictionary<string, object> r && r.TryGetValue("skill", out var s) && s?.ToString() == name
                    && !(int.TryParse(kv.Key, out int n) && n >= CustomEquipment.FirstId))
                    return (Parse(r.TryGetValue("skillValue", out var v) ? v : null), Parse(r.TryGetValue("skillValueUp", out var u) ? u : null));
            return (new float[0], new float[0]);
        }

        // 自定义装备的特效：(EquipSkillType 编号, 数值, 成长)，第一个写进 skill 列，其余在 yz.Init 的后缀里追加
        private static List<(int type, float[] values, float[] up)> EquipmentEffects(CustomEquipmentInfo info, Dictionary<string, object> table)
        {
            var list = new List<(int, float[], float[])>();
            foreach (var e in info.Effects)
                if (CustomEquipEffects.IsCustom(e.Id))
                    list.Add((e.Id, (e.Def.Values ?? new float[0]).ToArray(), (e.Def.LevelUp ?? new float[0]).ToArray()));
            foreach (var name in info.GameEffects)
                if (IsGameEquipEffect(name) && Enum.TryParse(name, false, out EquipSkillType t))
                {
                    var (values, up) = GameEquipEffectValues(table, name);
                    list.Add(((int)t, values, up));
                }
            return list;
        }

        public static void InjectEquipment(CustomEquipmentInfo info)
        {
            var table = EquipTable();
            if (table == null || co.cgxu == null) return;
            var def = info.Def;
            string key = info.Id.ToString();
            var template = (table.TryGetValue("1", out var first) ? first as Dictionary<string, object> : null)
                           ?? table.Values.OfType<Dictionary<string, object>>().FirstOrDefault();
            var attributes = (def.Attributes ?? new Dictionary<string, float>()).Where(kv => !string.IsNullOrEmpty(kv.Key)).ToList();
            var effects = EquipmentEffects(info, table);
            var main = effects.Count > 0 ? effects[0] : (0, new float[0], new float[0]);
            // 空格子写 ""（游戏读表的结果就是 ""，按 dwb<string> 读的地方遇到 null 会空引用）
            var row = CopyRow(template, new (string, object)[]
            {
                ("id", key),
                ("name", def.Name),
                ("equipmentIcon", def.Icon ?? ""),
                ("info", def.Description),
                ("skill", effects.Count > 0 ? main.Item1.ToString() : ""),
                ("skillValue", JoinValues(main.Item2)),
                ("skillValueUp", JoinValues(main.Item3)),
                // 第一版不能强化：maxLevel = 0；etc() 会把 levelUpGold 按 "|" 拆成 2 段、levelUpChance 拆成 3 段直接取下标，不能写空
                ("maxLevel", 0),
                ("levelUpData", ""),
                ("levelUpValue", ""),
                ("levelUpRatio", ""),
                ("levelUpGold", "0|0"),
                ("levelUpGem", 0),
                ("levelUpChance", "0|0|0"),
                ("shopStreng", false),
                ("attributeType", string.Join("|", attributes.Select(kv => kv.Key))),
                ("attributeValue", JoinValues(attributes.Select(kv => kv.Value))),
                ("conflict", ""),
                ("mapTypes", ""),
                ("humanityType", ""),
                ("humanityValue", 0),
                ("isArtifact", def.Artifact),
                ("artifactFaction", ""),
                ("canTransmute", false),
            });
            EjectEquipment(info.Id);
            table[key] = row;
            // 和 oo 构造时一样，属性从原始行转换
            var parsed = yz.mpr(row);
            co.cgxu.brjv[key] = parsed;
            injectedEquipment[info.Id] = row;
            injectedEquipAttributes[info.Id] = parsed;
        }

        public static bool EquipmentInjected(int id)
        {
            if (!injectedEquipment.TryGetValue(id, out var row)) return false;
            var table = EquipTable();
            string key = id.ToString();
            return table != null && table.TryGetValue(key, out var current) && current == row
                   && co.cgxu != null && co.cgxu.brjv.TryGetValue(key, out var attrs) && injectedEquipAttributes.TryGetValue(id, out var ours) && attrs == ours;
        }

        public static void EjectEquipment(int id)
        {
            var table = EquipTable();
            string key = id.ToString();
            if (table != null && injectedEquipment.TryGetValue(id, out var ours) && table.TryGetValue(key, out var row) && row == ours)
                table.Remove(key);
            // 只删我们自己的编号段（5000000 起），不会碰到游戏的装备
            if (id >= CustomEquipment.FirstId && co.cgxu != null) co.cgxu.brjv.Remove(key);
            injectedEquipment.Remove(id);
            injectedEquipAttributes.Remove(id);
        }

        // bsr.ssl 的后缀：特效编号是我们的时创建 ModEquipEffect（原版对未知类型两个都返回 null）
        public static zf CreateModEquipEffect(EquipSkillType type)
        {
            int id = (int)type;
            if (id < CustomEquipEffects.FirstId || !CustomEquipEffects.IsCustom(id)) return null;
            return new ModEquipEffect(id);
        }

        // yz.Init(RoleType) 的后缀：自定义装备追加第二个起的特效；游戏装备追加 AttachTo 里写了它的自定义特效（联机握手允许时）
        public static void AttachEquipEffects(yz item, RoleType role)
        {
            if (item == null || role == RoleType.King || !int.TryParse(item.bpmi, out int id)) return;
            if (id >= CustomEquipment.FirstId)
            {
                var info = CustomEquipment.Get(id);
                var table = EquipTable();
                if (info == null || table == null) return;
                var effects = EquipmentEffects(info, table);
                for (int i = 1; i < effects.Count; i++)
                    item.k15c52aa89d814cceb526be36a658326e((EquipSkillType)effects[i].type, effects[i].values, effects[i].up);
                return;
            }
            if (!Multiplayer.GameplayAllowed) return;
            foreach (var e in CustomEquipEffects.AttachedTo(id))
                // 一定要传数组（可以是空的）：esg 查不到时会退回主特效的数值
                item.k15c52aa89d814cceb526be36a658326e((EquipSkillType)e.Id, (e.Def.Values ?? new float[0]).ToArray(), (e.Def.LevelUp ?? new float[0]).ToArray());
        }

        // bfc.oog(编号, 行) 的后缀：神器三选一的候选条件，联机握手不允许时去掉自定义装备
        public static bool ArtifactAllowed(int id) => id < CustomEquipment.FirstId || !CustomEquipment.IsCustom(id) || CustomEquipment.InPool(id);

        // fk.fdt 的后缀：构筑数据（同步给队友、上传国王对决、镜像 Boss）去掉自定义装备；没有装备时原版返回 null
        public static dm.PlayerKingEquipData[] FilterKingEquip(dm.PlayerKingEquipData[] equip)
        {
            if (equip == null) return null;
            // 魔剑吞噬过的装备编号也会带上（zn.mym）
            for (int i = 0; i < equip.Length; i++)
            {
                var devoured = equip[i].demonBladeDevouredEquipIds;
                if (devoured != null && devoured.Any(CustomEquipment.IsCustom))
                {
                    equip[i].demonBladeDevouredEquipIds = devoured.Where(e => !CustomEquipment.IsCustom(e)).ToArray();
                }
            }
            if (!equip.Any(e => CustomEquipment.IsCustom(e.equip))) return equip;
            var kept = equip.Where(e => !CustomEquipment.IsCustom(e.equip)).ToArray();
            return kept.Length == 0 ? null : kept;
        }

        // bfc.ooc("equip_"+编号)：new jy → Init → 穿上 → 刷新装备栏。它不检查装备栏满没满（上限 bcp.MaxEquipNum）
        public static bool GiveEquipment(int id)
        {
            var p = bcp.chrc;
            if (p == null || p.playerAttribute == null || p.playerAttribute.bvfa.Count >= bcp.MaxEquipNum) return false;
            return bfc.ooc("equip_" + id) != null;
        }

        public static int LocalEquipmentCount(int id)
        {
            var p = bcp.chrc;
            if (p == null || p.playerAttribute == null) return 0;
            string key = id.ToString();
            return p.playerAttribute.bvfa.Count(e => e != null && e.bpmi == key);
        }

        // bba.kb163…：游戏的卸下（对每个 ke 调 Clear，再同步），然后刷新装备栏
        public static void RemoveLocalEquipment(int id)
        {
            var p = bcp.chrc;
            if (p == null || p.playerAttribute == null) return;
            string key = id.ToString();
            var list = p.playerAttribute.bvfa.Where(e => e != null && e.bpmi == key).ToList();
            foreach (var e in list) p.playerAttribute.k03e20832cd1243f8a7162718dc8ab8e4(e);
            if (list.Count > 0) co.cgxk?.erc<ckp>()?.wxb();
        }

        public static void LocalModEquipEffects(List<object> output)
        {
            output.Clear();
            var p = bcp.chrc;
            if (p == null || p.playerAttribute == null) return;
            foreach (var equip in p.playerAttribute.bvfa)
            {
                if (equip == null) continue;
                foreach (var k in equip.mrq())
                    if (k is ModEquipEffect m && m.Instance != 0) output.Add(m);
            }
        }

        public static int ModEquipEffectInstance(object native) => ((ModEquipEffect)native).Instance;
        public static Component EquipEffectOwner(object native) => ((zf)native).bpre;
        public static int EquipEffectLevel(object native) => ((zf)native).bprf;

        public static int EquipEffectEquipment(object native)
        {
            var equip = ((zf)native).bprd;
            return equip != null && int.TryParse(equip.bpmi, out int id) ? id : 0;
        }

        // 同 yz.msy：数值 bbco[i] + 成长 bbcp[i] × 等级（khh 从 esg / esh 填）
        public static float EquipEffectValue(object native, int i, int level)
        {
            var k = (zf)native;
            if (k.bprg == null || i < 0 || i >= k.bprg.Length) return 0f;
            float up = k.bprh != null && i < k.bprh.Length ? k.bprh[i] : 0f;
            return k.bprg[i] + up * level;
        }

        // ---- 自定义主动技能（ActiveSkills）----
        // 技能表两份：原始表 dc.bjie["activeSkill"]（技能书候选池、图鉴读它）和 bdw.brjg（ActiveSkillEnum → ActiveSkillData，施法、冷却、描述读它，
        // 由 oo 构造时从原始表转换，见 oo.cs 读 activeSkill 的循环）。学技能 hh.ke251d3339c01436a9475340d218f3fb8 → new bht → fk.fcb 进技能栏。
        // 释放：fb.ecj → dyf（默认分支：切 RoleState.Skill、CmdCreateSkill）→ 服务器不校验直接 RpcCreateSkill → 每个客户端 fk.fbn
        // 按编号的大 switch 创建 bfe 实例放进 co.cgxw.bcxi，bfi.eau 每帧推进（bgwg 剩余时间 < 0 时移除并 Clear）。
        // 技能书主动候选池是 pj 的私有字段 bcxk（品级 → 原始表的行）
        private static readonly AccessTools.FieldRef<bfi, Dictionary<string, List<object>>> skillPool =
            AccessTools.FieldRefAccess<bfi, Dictionary<string, List<object>>>("brut");
        private static readonly Dictionary<int, Dictionary<string, object>> injectedSkills = new Dictionary<int, Dictionary<string, object>>();

        private static Dictionary<string, object> SkillTable()
            => dc.bjie.TryGetValue("activeSkill", out var t) ? t as Dictionary<string, object> : null;

        private static readonly string[] IndicatorNames = { "None", "Range", "Vector", "Target" };

        public static void InjectSkill(ActiveSkillInfo info)
        {
            var table = SkillTable();
            if (table == null || co.cgxu == null) return;
            var def = info.Def;
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            string Num(float v) => v.ToString(inv);
            string indicator = IndicatorNames[(int)def.Indicator];
            string tags = string.Join(",", def.Tags ?? new string[0]);
            string values = def.Values == null || def.Values.Length == 0 ? null : string.Join("|", def.Values.Select(Num));

            var template = table.Values.OfType<Dictionary<string, object>>().FirstOrDefault();
            var row = template != null ? new Dictionary<string, object>(template) : new Dictionary<string, object>();
            row["id"] = info.Id.ToString();
            row["name"] = def.Name;
            row["quality"] = def.Quality.ToString();
            row["attribute"] = "无属性";
            row["tags"] = tags;
            row["icon"] = def.Icon;
            row["info"] = def.Description;
            row["cost"] = def.Cost;
            row["cd"] = def.Cooldown;
            row["indicator"] = indicator;
            row["castingRange"] = def.CastingRange;
            row["range"] = def.Range;
            row["lock"] = !info.InSkillBook;
            row["kingLock"] = true;
            row["auto"] = def.CanAuto;
            row["chargingNum"] = def.Charges;
            row["chargingCd"] = def.ChargeTime;
            row["total"] = false;
            row["damageBase"] = def.DamageBase;
            row["damageType"] = def.DamageType;
            row["damageValue"] = Num(def.DamageValue);
            row["interval"] = Num(def.Interval);
            row["duration"] = Num(def.Duration);
            row["damageExValue"] = values ?? "";

            // 和 oo 的转换一致
            var data = new ActiveSkillData
            {
                name = def.Name,
                id = info.Id.ToString(),
                info = def.Description,
                quality = def.Quality.ToString(),
                cost = def.Cost,
                cd = def.Cooldown,
                indicator = indicator,
                range = def.Range,
                castingRange = def.CastingRange,
                icon = def.Icon,
                damageBase = def.DamageBase,
                damageType = def.DamageType,
                damageValue = def.DamageValue,
                interval = def.Interval,
                duration = def.Duration,
                attribute = bdw.oaa("无属性"),
                tags = cal.uqq(tags),
                canAuto = def.CanAuto,
                total = false,
                chargingNum = def.Charges,
                chargingCd = def.ChargeTime,
                isKingLock = true,
            };
            if (values != null)
            {
                data.damageExStr = values.Split('|');
                data.damageExValue = def.Values.ToArray();
            }

            EjectSkill(info.Id);
            table[info.Id.ToString()] = row;
            co.cgxu.brjg[(ActiveSkillEnum)info.Id] = data;
            injectedSkills[info.Id] = row;
            if (info.InSkillBook && co.cgxw != null)
            {
                var pool = skillPool(co.cgxw);
                string quality = def.Quality.ToString();
                if (!pool.TryGetValue(quality, out var list)) pool[quality] = list = new List<object>();
                list.Add(row);
            }
        }

        public static bool SkillInjected(int id)
        {
            if (!injectedSkills.TryGetValue(id, out var row)) return false;
            var table = SkillTable();
            if (table == null || !table.TryGetValue(id.ToString(), out var current) || current != row) return false;
            if (co.cgxu == null || !co.cgxu.brjg.ContainsKey((ActiveSkillEnum)id)) return false;
            bool wantPool = !(row.TryGetValue("lock", out var l) && Convert.ToBoolean(l));
            return !wantPool || co.cgxw == null || skillPool(co.cgxw).Values.Any(list => list.Contains(row));
        }

        public static void EjectSkill(int id)
        {
            string key = id.ToString();
            var table = SkillTable();
            if (table != null && injectedSkills.TryGetValue(id, out var ours) && table.TryGetValue(key, out var row) && row == ours)
                table.Remove(key);
            // 只删我们自己的编号段（2000000 起），不会碰到游戏的技能
            if (id >= ActiveSkills.FirstId && co.cgxu != null) co.cgxu.brjg.Remove((ActiveSkillEnum)id);
            if (co.cgxw != null)
                foreach (var list in skillPool(co.cgxw).Values)
                    list.RemoveAll(r => r is Dictionary<string, object> d && d.TryGetValue("id", out var v) && v?.ToString() == key);
            injectedSkills.Remove(id);
        }

        // hh.ke251d3339c01436a9475340d218f3fb8(技能, 要替换的格子)：技能书学主动技能走它（真方法；yh.njw 是诱饵）
        public static bool GiveSkill(int id, int replaceSlot)
        {
            var p = bcp.chrc;
            if (p == null) return false;
            cak replace = null;
            if (p.roleSkillList.Count >= bcp.MaxSkillNum)
            {
                if (replaceSlot < 0 || replaceSlot >= p.roleSkillList.Count) return false;
                replace = p.roleSkillList[replaceSlot];
            }
            p.ke251d3339c01436a9475340d218f3fb8((ActiveSkillEnum)id, replace);
            return true;
        }

        // 被动（qp）也是 bht，bhne 是 None；主动技能格子的 bhne 是技能编号
        public static void RemoveLocalSkills(int id)
        {
            var p = bcp.chrc;
            if (p == null) return;
            foreach (var s in p.roleSkillList.Where(s => !(s is bgo) && (int)s.bxwf == id).ToList())
                fk.fbz(s);
            // 正在生效的实例也结束掉（Clear 里会调 OnEnd）
            var effects = co.cgxw?.bruq;
            if (effects == null) return;
            foreach (var kv in effects.Where(kv => kv.Value is ModSkill m && m.DefId == id).ToList())
            {
                effects.Remove(kv.Key);
                kv.Value.Clear(-1);
            }
        }

        // fk.fbn 的后缀。原方法会先做通用的事（检查表、触发"技能创建"事件），再在大 switch 里按编号创建实例；
        // switch 没有我们的分支，所以在后缀里创建 ModSkill 放进 bcxi。原方法开头的两个提前返回（bfi.brvd、主机 bpue）这里照样判断。
        // dzc(实例编号, 技能, 位置, 施法者, _, 朝向, 目标 netId, 技能书编号, 工厂)
        public static void CreateModSkill(uint instanceId, ActiveSkillEnum skill, Vector3 position, hh caster, float rotation, int targetId)
        {
            int id = (int)skill;
            if (id < ActiveSkills.FirstId || !ActiveSkills.IsCustom(id)) return;
            if (caster == null || co.cgxw == null || co.cgxw.brvd || co.cgxu == null || !co.cgxu.brjg.TryGetValue(skill, out var data)) return;
            if (Mirror.NetworkManager.cewz is MyServerNetworkManager server && server.chem) return;
            if (co.cgxw.bruq.ContainsKey(instanceId)) return;
            // dii.ceuy：Mirror 客户端的 netId → NetworkIdentity（游戏的处决技能 bhe.ncn 也这样找目标）
            Component target = null;
            if (targetId > 0 && dii.ceuy.TryGetValue((uint)targetId, out var identity) && identity != null)
                target = identity.GetComponent<hh>();
            var s = new ModSkill(id)
            {
                bwut = instanceId,
                bwuz = skill,
                bwva = data,
                cigq = caster,
                // 没有持续时间的技能也要活过 OnCast 这一帧
                bwux = data.duration > 0f ? data.duration : 0.01f,
            };
            co.cgxw.bruq.Add(instanceId, s);
            // hh.fwg(range)：表里的范围 × 施法者的技能范围加成（dzc 里给所有技能用的就是它）
            s.Instance = ActiveSkills.Cast(id, s, position, rotation, target, caster.fyr(data.range));
        }

        // ---- 施法动作：照游戏的 bfh（旋风斩、鸡舞、处决都用它）----
        // 新建 AnimatorOverrideController，把待机片段 H_Idle2（bcu.bqtd）换成要播的片段，重新赋值控制器（动画机回到入口的待机状态，
        // 于是播的就是新片段），再 hh.fzf() 锁住动画（bepi：ive 不再切别的动作，bsr.srg 也不会把施法状态切回待机）。
        // 结束时还原控制器、hh.fvq() 解锁、切回待机。overrideAnimSkillId 记着是哪个技能实例换的，变身（bgt）会先结束它
        public static bool PlaySkillAnimation(object native, AnimationClip clip, float speed)
        {
            var s = (ModSkill)native;
            var caster = s.cigq;
            var anim = caster?.chcj?.myAnim;
            if (anim == null || clip == null) return false;
            // 别的换动作技能还在生效（游戏的或者另一个 Mod 技能）：先结束它，免得两边互相把对方的控制器当成原版
            if (caster.overrideAnimSkillId >= 0 && caster.overrideAnimSkillId != (int)s.bwut && co.cgxw != null)
                co.cgxw.osb((uint)caster.overrideAnimSkillId);
            if (s.SavedController == null || s.SavedAnimator != anim)
            {
                s.SavedAnimator = anim;
                s.SavedController = anim.runtimeAnimatorController;
            }
            var controller = new AnimatorOverrideController(s.SavedController);
            controller[bcu.bqtd] = clip;
            s.OurController = controller;
            caster.fvp(speed);
            anim.runtimeAnimatorController = null;
            anim.runtimeAnimatorController = controller;
            caster.fzf();
            caster.overrideAnimSkillId = (int)s.bwut;
            return true;
        }

        public static void StopSkillAnimation(object native)
        {
            var s = (ModSkill)native;
            var caster = s.cigq;
            if (s.SavedController == null || caster == null) return;
            // 换了模型（皮肤）后 myAnim 是新的动画机，旧的已经不用了，只还原我们改过的那个
            bool stacked = caster.overrideAnimSkillId != (int)s.bwut;
            if (s.SavedAnimator != null)
            {
                if (!stacked) s.SavedAnimator.runtimeAnimatorController = s.SavedController;
                // 游戏自己的换动作技能（bfh，不检查别人）在我们之后开始了：它把我们的控制器当成原版存着，结束时会换回来。
                // 现在不动它，记下来，等它还原之后再换回真正的原版（见 FixStrayAnimations）
                else strayAnimations.Add((s.SavedAnimator, s.OurController, s.SavedController, caster));
            }
            s.SavedController = null;
            s.SavedAnimator = null;
            s.OurController = null;
            if (stacked) return;
            caster.fvq();
            if (!caster.fzh()) caster.fvt(RoleState.Idle);
            caster.overrideAnimSkillId = -1;
        }

        private static readonly List<(Animator Anim, RuntimeAnimatorController Ours, RuntimeAnimatorController Original, hh Caster)> strayAnimations =
            new List<(Animator, RuntimeAnimatorController, RuntimeAnimatorController, hh)>();

        // 每帧：上面那种情况下，等叠在后面的换动作技能结束（overrideAnimSkillId 回到 -1）后，如果控制器又被换回成我们的，就还原成原版
        public static void FixStrayAnimations()
        {
            for (int i = strayAnimations.Count - 1; i >= 0; i--)
            {
                var (anim, ours, original, caster) = strayAnimations[i];
                if (anim == null || caster == null)
                {
                    strayAnimations.RemoveAt(i);
                    continue;
                }
                if (caster.overrideAnimSkillId >= 0) continue;
                if (anim.runtimeAnimatorController == ours) anim.runtimeAnimatorController = original;
                strayAnimations.RemoveAt(i);
            }
        }

        public static bool HasStrayAnimations => strayAnimations.Count > 0;

        // 游戏自带的动作片段（Resources/Bundles/Animator/ 下），见 ActiveSkill.PlayAnimation
        public static AnimationClip GameAnimation(string name) => Resources.Load<AnimationClip>("Bundles/Animator/" + name);

        public static Component SkillCaster(object native) => ((bxd)native).cigq;
        // hh.chbl：本机的角色（bxd.ugf 也用它决定是否结算伤害 mmn）
        public static bool SkillIsMine(object native) => ((bxd)native).cigq != null && ((bxd)native).cigq.chbl;
        public static float SkillRemaining(object native) => ((bxd)native).bwux;
        public static void SetSkillRemaining(object native, float value) => ((bxd)native).bwux = value;
        public static long SkillFormulaDamage(object native) => ((bxd)native).cigq == null ? 0 : fk.fau(((bxd)native).bwva, ((bxd)native).cigq);

        // 照 bfi（闪电）的结算：施法者的敌人（izk）里活着的、在圆内的（加上对方体型 addRange），fk.ezi 造成技能伤害
        // dxt(攻击者, 目标, 伤害, 方向角, 类型, 是否技能暴击 izi, 暴伤 dyl, 来源, 技能, 实例)
        public static int SkillDamageArea(object native, Vector3 center, float radius, long? damage)
        {
            var s = (bxd)native;
            var caster = s.cigq;
            if (caster == null) return 0;
            long amount = damage ?? fk.fau(s.bwva, caster);
            bool crit = caster.gai(AttackType.Skill);
            int hits = 0;
            var list = Enemies(caster);
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var t = list[i];
                if (t == null || !t.gameObject.activeSelf || t.fzh() || t.chcj == null) continue;
                if (!fk.ezs(center, t.chcg.position, radius + t.chcj.addRange)) continue;
                fk.ezv(caster, t, amount, fk.ezx(t.chcg.position, center), AttackType.Skill, crit, fk.fav(s.bwva, caster), DamageSourceKind.ActiveSkill, ActiveSkillEnum.None, s);
                hits++;
            }
            return hits;
        }

        public static long SkillDamage(object native, Component target, long? damage)
        {
            var s = (bxd)native;
            var caster = s.cigq;
            if (caster == null || !(target is hh t) || t.fzh()) return 0;
            long amount = damage ?? fk.fau(s.bwva, caster);
            return fk.ezv(caster, t, amount, fk.ezx(t.chcg.position, caster.chcg.position), AttackType.Skill, caster.gai(AttackType.Skill),
                fk.fav(s.bwva, caster), DamageSourceKind.ActiveSkill, ActiveSkillEnum.None, s);
        }

        // bdr.nuw(路径, 时长, 位置, 缩放)：从对象池取 Bundles/路径 的预制体，到时自动回收（游戏的闪电等技能都用它）
        public static void SpawnEffect(string path, Vector3 position, float duration, float scale) => co.cgxs?.nuw(path, duration, position, scale);

        // ---- Mod 资源（ModAssets）----
        // 游戏的预制体对象池 m：zop 路径 → 模板（第一次用时 bb.dyf 从 Resources 加载），zoq 路径 → 回收的实例。
        // 只在切场景时整体清空（bb.Clear），所以 Mod 注销特效时要自己把这条路径的缓存清掉
        private static readonly AccessTools.FieldRef<Dictionary<string, GameObject>> pooledTemplates =
            AccessTools.StaticFieldRefAccess<Dictionary<string, GameObject>>(AccessTools.Field(typeof(bb), "biyd"));
        private static readonly AccessTools.FieldRef<Dictionary<string, Queue<GameObject>>> pooledInstances =
            AccessTools.StaticFieldRefAccess<Dictionary<string, Queue<GameObject>>>(AccessTools.Field(typeof(bb), "biye"));

        public static void ForgetPooledEffect(string path)
        {
            pooledTemplates()?.Remove(path);
            var pools = pooledInstances();
            if (pools == null || !pools.TryGetValue(path, out var queue)) return;
            pools.Remove(path);
            foreach (var go in queue)
                if (go != null) UnityEngine.Object.Destroy(go);
        }

        // 技能按钮 ckq.wzu(技能, 按键) 里 bjgj.sprite = Resources.Load("Bundles/UI/Icon/Skill/" + cak.bxwg)；
        // Resources.Load 补丁没装上时，技能栏这里单独补上（最常看到的地方）
        public static void FixSkillButtonIcon(object button, object skill)
        {
            var s = (cak)skill;
            if (s == null || !ModAssets.IsOurs(s.bxwg)) return;
            var sprite = ModAssets.IconFor(s.bxwg);
            if (sprite != null) ((ckq)button).cajs.sprite = sprite;
        }

        // ---- 变体英雄（HeroVariants）----
        // 出生 od.jts：属性取 co.cgxu.bcru[英雄编号] 传给 hh.fup（成长值在这里拷进角色字段，之后不再读表），
        // 本地玩家再读原始表 dc.bjie["hero"][编号] 的 skill / zhuDong 列发专属技能（iuz 被动 / iuy 主动）。
        // kzz 期间把这两行临时换成改过的副本，结束后换回原版，所以别的玩家、下一次出生都不受影响。
        // 防篡改的影子副本（bcp.nrs）在 iuh 之后才建立，改过的值和影子一致
        private sealed class VariantRestore
        {
            public string Key;
            public RoleAttribute Attribute;
            public bool HasAttribute;
            public Dictionary<string, object> HeroTable;
            public object HeroRow;
        }

        public static object ApplyVariantTables(int heroId, HeroVariantInfo variant)
        {
            string key = heroId.ToString();
            var r = new VariantRestore { Key = key };
            var d = variant.Def;
            if (co.cgxu != null && co.cgxu.brje.TryGetValue(key, out var attr))
            {
                r.Attribute = attr;
                r.HasAttribute = true;
                if (d.Strength.HasValue) attr.STR = d.Strength.Value;
                if (d.Agility.HasValue) attr.AGI = d.Agility.Value;
                if (d.Stamina.HasValue) attr.STA = d.Stamina.Value;
                if (d.StrengthGrowth.HasValue) attr.STRadd = d.StrengthGrowth.Value;
                if (d.AgilityGrowth.HasValue) attr.AGIadd = d.AgilityGrowth.Value;
                if (d.StaminaGrowth.HasValue) attr.STAadd = d.StaminaGrowth.Value;
                if (d.Attack.HasValue) attr.attackPower = d.Attack.Value;
                if (d.Armor.HasValue) attr.armor = d.Armor.Value;
                if (d.Hp.HasValue) attr.hp = d.Hp.Value;
                if (d.Mp.HasValue) attr.mp = d.Mp.Value;
                if (d.HpRecover.HasValue) attr.hpRecover = d.HpRecover.Value;
                if (d.MpRecover.HasValue) attr.mpRecover = d.MpRecover.Value;
                if (d.MoveSpeed.HasValue) attr.moveSpeed = d.MoveSpeed.Value;
                if (d.AttackSpeed.HasValue) attr.attackSpeed = d.AttackSpeed.Value;
                co.cgxu.brje[key] = attr;
            }
            if (variant.SkillOverride(out int skill, out bool active)
                && dc.bjie.TryGetValue("hero", out var t) && t is Dictionary<string, object> heroes
                && heroes.TryGetValue(key, out var row) && row is Dictionary<string, object> original)
            {
                // 整行换成副本，原来的行对象不动
                var copy = new Dictionary<string, object>(original)
                {
                    ["skill"] = skill.ToString(),
                    ["zhuDong"] = active,
                };
                r.HeroTable = heroes;
                r.HeroRow = original;
                heroes[key] = copy;
            }
            return r;
        }

        public static void RestoreVariantTables(object restore)
        {
            if (!(restore is VariantRestore r)) return;
            if (r.HasAttribute && co.cgxu != null) co.cgxu.brje[r.Key] = r.Attribute;
            if (r.HeroTable != null) r.HeroTable[r.Key] = r.HeroRow;
        }

        public static bool IsLocalSpawn(Component player) => player is od p && p.chbl;

        // 出生结束后：血条上的名字（hh.fup 里按 fk.exo 算过一次，之后每帧读 roleName）
        public static void ApplyVariantName(Component player)
        {
            var p = (od)player;
            string name = HeroVariants.LocalName((int)p.heroType);
            if (name != null && p.roleType == RoleType.Player) p.roleName = name;
        }

        // ---- 技能实例 bht ----
        // 被动（qp）的 bhne 是默认值 0，而 0 是 D_SpellThunder，所以被动返回 None（-1）
        public static int SkillId(object s) => s is bgo ? (int)ActiveSkillEnum.None : (int)((cak)s).bxwf;
        public static bool IsAutoCastOn(object s) => ((cak)s).bxwz;

        // 在技能栏上：按钮 bhng 正显示这个技能
        public static bool IsOnSkillBar(object s) => ((cak)s).bxwh is ckq b && ReferenceEquals(b.cajt, s);

        // 自动释放开关：右键技能图标时游戏调 cak.uql()（翻转 bhny 并显示按钮上的自动标记 bhng.bjgl）；不在技能栏上（没有按钮）时只改字段
        public static void SetAutoCast(object s, bool on)
        {
            var b = (cak)s;
            if (b.bxwz == on) return;
            // 按钮换绑到别的技能后旧技能的 bhng 不清，这时 mtt 会改错格子的标记：只在按钮正显示这个技能时走 mtt
            if (b.bxwh != null && b.bxwh.caju != null && ReferenceEquals(b.bxwh.cajt, b)) b.uql();
            else b.bxwz = on;
        }

        // 免费放一个现成技能：hh.CmdCreateSkill(技能, 位置, 朝向角度, 目标, 技能书) → 服务器 → RpcCreateSkill，每个客户端都生成技能实例。
        // 不扣蓝、不进冷却、不播动作、不触发施法事件，身上也不需要有这个技能。原版用法：装备落雷 sc.cs（D_SpellThunder 落在敌人位置，目标 -1）、
        // 月光大剑 mh.cs（在自己位置朝敌人方向，角度 fk.ezx(目标, 自己)）。伤害在施法者本机算、归施法者
        public static void CastSkillFree(Component me, int skillId, Vector3 pos, float rotation) => ((hh)me).fop((ActiveSkillEnum)skillId, pos, rotation, -1, 0);

        // 从 from 看向 to 的朝向角度（游戏的 fk.ezx）
        public static float Facing(Vector3 from, Vector3 to) => fk.ezx(to, from);

        // 雷之一闪的雷球上限：PlayerThunderMode.maxOrbCount（序列化字段，默认 10，读的时候限制在 1~32），英雄模式在 hh.chcj。
        // 改过的实例都记下原值：英雄模型从对象池取（下一局可能还是这个实例）、变身时 bpia 会换成别的组件，所以撤销时把记下的全部改回去，
        // 不依赖撤销那一刻的本地玩家
        private static readonly List<(WeakReference mode, int original)> thunderTouched = new List<(WeakReference, int)>();
        private static AccessTools.FieldRef<PlayerThunderMode, int> maxOrbCount;

        // 本地玩家当前的雷电模式（变身中、不是雷电时为 null）
        public static object ThunderMode(Component p) => ((hh)p).chcj as PlayerThunderMode;

        // 快照独立保留写入前的值。重试时注册可能已撤销，不能再从当前上限倒推。
        public static Action CaptureThunderUndo(object target)
        {
            if (!(target is PlayerThunderMode mode) || mode == null) return null;
            int index = thunderTouched.FindIndex(t => ReferenceEquals(t.mode.Target, mode));
            if (index < 0) return null;
            int original = thunderTouched[index].original;
            return () =>
            {
                if (mode == null) return;
                thunderTouched.RemoveAll(t => ReferenceEquals(t.mode.Target, mode));
                maxOrbCount(mode) = original;
            };
        }

        public static void SetThunderOrbs(object target, int extra)
        {
            if (maxOrbCount == null)
                using (AsciiPath.Enter())
                    maxOrbCount = AccessTools.FieldRefAccess<PlayerThunderMode, int>("maxOrbCount");
            // 先把其他改过的实例改回原值、清掉已经销毁的
            for (int i = thunderTouched.Count - 1; i >= 0; i--)
            {
                var mode = thunderTouched[i].mode.Target as PlayerThunderMode;
                if (mode == null)
                {
                    thunderTouched.RemoveAt(i);
                    continue;
                }
                if (ReferenceEquals(mode, target) && extra > 0) continue;
                maxOrbCount(mode) = thunderTouched[i].original;
                thunderTouched.RemoveAt(i);
            }
            if (!(target is PlayerThunderMode current) || extra <= 0) return;
            int index = thunderTouched.FindIndex(t => ReferenceEquals(t.mode.Target, current));
            if (index < 0)
            {
                thunderTouched.Add((new WeakReference(current), maxOrbCount(current)));
                index = thunderTouched.Count - 1;
            }
            maxOrbCount(current) = thunderTouched[index].original + extra;
        }

        // 攻击距离：hh.fpd(加量)，遗物"瞄准镜"用的同一个，会同步给服务器（fbk 是诱饵）
        public static void AddAttackRange(Component p, float amount) => ((hh)p).fqi(amount);
        public static float CooldownRemaining(object s) => ((cak)s).k030e7d738d07456e9fa292081e464f9f;
        public static int Cost(object s, Component p) => ((cak)s).kf5207d2c46de468b9b7ffbb14e27ca63((od)p);
        // PayToWin 技能花的是金币不是蓝
        public static bool CostsGold(object s) => ((cak)s).cihr;
        // 开关类技能（献祭等）当前开着
        public static bool IsToggledOn(object s) => ((cak)s).bxww;
        public static int Charges(object s) => ((cak)s).k065a18522fec4693a24ad8d03b9514d7;
        public static int MaxCharges(object s) => ((cak)s).kad096db1b84f47248edbdba14438d7c5;
        // cak.bxwh 技能按钮、bhnd 所属玩家
        public static object ButtonSkill(object s) => ((cak)s).bxwh?.cajt;
        public static Component SkillOwner(object s) => ((cak)s).bxwe;

        // ---- 英雄专属技能：hero 表 skill 列是编号，zhuDong 为真时是主动技能（ActiveSkillEnum），否则是被动（PasssiveSkillEnum）。
        // 出生时 od.jts 按它发放（主动 hh.k6477b237d4fa4f8987c48f0d710403e0、被动 hh.kd251e80757dd45d7ad2785fc00903e7c） ----
        public static bool ReadHeroSkill(int heroId, out int skillId, out bool active)
        {
            skillId = 0;
            active = false;
            if (!dc.bjie.TryGetValue("hero", out var t) || !(t is Dictionary<string, object> rows)
                || !rows.TryGetValue(heroId.ToString(), out var r) || !(r is Dictionary<string, object> row))
                return false;
            if (!int.TryParse(Cell(row, "skill"), out skillId)) return false;
            active = row.TryGetValue("zhuDong", out var z) && z != null && (z is bool b ? b : bool.TryParse(z.ToString(), out b) && b);
            return true;
        }

        // 被动技能表 passsiveSkill：class（脚本类名）、icon、value（"|" 分隔）。名字的本地化 key 是 "p_" + 编号（hh.kd251e80757dd45d7ad2785fc00903e7c）
        public static bool ReadPassive(int id, out string icon, out float[] values)
        {
            icon = null;
            values = new float[0];
            if (!dc.bjie.TryGetValue("passsiveSkill", out var t) || !(t is Dictionary<string, object> rows)
                || !rows.TryGetValue(id.ToString(), out var r) || !(r is Dictionary<string, object> row))
                return false;
            icon = IconPath("Skill/", Cell(row, "icon"));
            string raw = Cell(row, "value");
            if (raw != null)
                values = raw.Split('|').Select(s => float.TryParse(s, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out float v) ? v : 0f).ToArray();
            return true;
        }

        // 主动技能的完整参数（SkillInfo 之外的数值）
        public static bool ReadSkillNumbers(int id, out float cost, out float duration, out int charges, out float damageBase, out float damageValue)
        {
            cost = duration = damageBase = damageValue = 0f;
            charges = 0;
            if (!co.cgxu.brjg.TryGetValue((ActiveSkillEnum)id, out var d)) return false;
            cost = d.cost;
            duration = d.duration;
            charges = d.chargingNum;
            damageBase = d.damageBase;
            damageValue = d.damageValue;
            return true;
        }

        public static string SkillIcon(int id) => co.cgxu.brjg.TryGetValue((ActiveSkillEnum)id, out var d) ? IconPath("Skill/", d.icon) : null;

        // 玩家身上的技能 od.roleSkillList：主动技能看 bhne，被动技能（qp）看 bhnj（= 被动表的 id，见 cak.upn）
        public static object FindActiveSkill(Component p, int id)
        {
            foreach (var s in ((od)p).roleSkillList)
                if (s != null && !(s is bgo) && (int)s.bxwf == id) return s;
            return null;
        }

        // 游戏后来替换掉的专属技能：拿到"鸡舞"卡牌后 xy.mlc 把 ChickenDance 换成 RealChickenDance
        public static object FindReplacedSkill(Component p, int id)
            => id == (int)ActiveSkillEnum.ChickenDance ? FindActiveSkill(p, (int)ActiveSkillEnum.RealChickenDance) : null;

        public static object FindPassiveSkill(Component p, int id)
        {
            string key = id.ToString();
            foreach (var s in ((od)p).roleSkillList)
                if (s is bgo && s.bxwk == key) return s;
            return null;
        }

        // ---- bht 上从表里拷来的数值（hh.ke251d3339c01436a9475340d218f3fb8 / hh.k6477b237d4fa4f8987c48f0d710403e0 获得技能时拷贝；yh.njw 是诱饵）。bcp.nrz 不校验这些，游戏自己（xw.mlh）也直接写 ----
        public static float CooldownTotal(object s) => ((cak)s).kefdbb24a8cdb4a599267dd51a42f20d8;
        public static void SetCooldownTotal(object s, float v) => ((cak)s).kefdbb24a8cdb4a599267dd51a42f20d8 = v;
        public static void SetCooldownRemaining(object s, float v) => ((cak)s).k030e7d738d07456e9fa292081e464f9f = v;
        // 按键时判断蓝够不够用它；真正扣蓝时 fk.faq 重新查表（所以 TuningHooks 还要临时替换表）
        public static int BaseCost(object s) => ((cak)s).kf72ac5291dac4e03b902d78eeaaebbe6;
        public static void SetBaseCost(object s, int v) => ((cak)s).kf72ac5291dac4e03b902d78eeaaebbe6 = v;
        public static void SetMaxCharges(object s, int v)
        {
            var skill = (cak)s;
            skill.kad096db1b84f47248edbdba14438d7c5 = v;
            if (skill.k065a18522fec4693a24ad8d03b9514d7 > v) skill.k065a18522fec4693a24ad8d03b9514d7 = v;
        }

        // 被动技能的数值：获得时 cak.upn 把表里的 value 解析进私有 bhnq，再由 mtm 算出 bhnp = bhnq + levelup × 等级；
        // 多数被动每次触发都读 bhnp。升级（grs）会用 bhnq 重算覆盖，所以两个一起改
        private static readonly AccessTools.FieldRef<cak, float[]> passiveBase = AccessTools.FieldRefAccess<cak, float[]>("bxwr");

        public static float[] PassiveValues(object s) => ((cak)s).bxwq;

        // 504 内部折扣在 gou 里把折扣加进 shopDiscount、gov 按值删除；511 电锯恶魔在 gou 里把数值缓存到私有字段。
        // 这两个要先 gov（按旧值撤销），改完再 gou（按新值生效）
        private static readonly HashSet<string> rebindPassives = new HashSet<string> { "504", "511" };

        public static void SetPassiveValues(object s, float[] values)
        {
            var skill = (bgo)s;
            bool rebind = rebindPassives.Contains(skill.bxwk);
            if (rebind) skill.Exit();
            var current = skill.bxwq;
            var baseValues = passiveBase(skill);
            for (int i = 0; i < values.Length; i++)
            {
                if (current != null && i < current.Length) current[i] = values[i];
                if (baseValues != null && i < baseValues.Length) baseValues[i] = values[i];
            }
            if (rebind) skill.lhl();
        }

        // ---- 只改本地玩家的技能参数：施法者是本地玩家时，在 fk.fbn / dye / dyf 执行期间把 bcrw[技能] 换成调过的副本，结束后换回原版。
        // 表本身一直是原版，镜像 Boss（zq 复制英雄技能）和其他玩家的同名技能不受影响 ----
        private static readonly List<(ActiveSkillEnum key, ActiveSkillData original)> swaps = new List<(ActiveSkillEnum, ActiveSkillData)>();

        public static bool BeginSwap(Component caster, int id)
        {
            if (caster == null || caster != bcp.chrc) return false;
            var tune = SkillTuning.Get(id);
            if (tune.Cost == 1f && tune.Duration == 1f) return false;
            var key = (ActiveSkillEnum)id;
            // 嵌套调用（dyf 里会再走到 dzc）时表已经换过了
            foreach (var s in swaps)
                if (s.key == key) return false;
            if (!co.cgxu.brjg.TryGetValue(key, out var original)) return false;
            var tuned = original;
            tuned.cost = Mathf.Max(0, Mathf.RoundToInt(original.cost * tune.Cost));
            tuned.duration = original.duration * tune.Duration;
            co.cgxu.brjg[key] = tuned;
            swaps.Add((key, original));
            return true;
        }

        public static void EndSwap()
        {
            if (swaps.Count == 0) return;
            var (key, original) = swaps[swaps.Count - 1];
            swaps.RemoveAt(swaps.Count - 1);
            co.cgxu.brjg[key] = original;
        }

        // 换过之后 dyf 的参数也要换成调过的那份
        public static ActiveSkillData CurrentRow(ActiveSkillEnum key) => co.cgxu.brjg[key];

        // fk.fap(玩家, 技能, 目标点, 技能数据, 朝向, 目标 netId, 技能书编号, h = true)：游戏的免费释放（被动"长老的多重施法"就这么用）。
        // 不查蓝、不扣蓝、不进冷却，技能自己的检查和状态切换照常。不要用 h = false：冷却会扣到最后按下的那一格
        public static bool FreeCast(Component p, int skill, Vector3 pos, float rotation, int target, int book)
            => co.cgxu.brjg.TryGetValue((ActiveSkillEnum)skill, out var d)
               && fk.fap((od)p, (ActiveSkillEnum)skill, pos, d, rotation, target, book, h: true);

        // ---- 属性加成（都是累加，负数撤销；不在 bcp.nrz 的校验范围内）----
        // hh.frb：攻速加成（比例，0.25 = +25%）；fk.fei 的 "AttackSpeed" 就是它
        public static void AddAttackSpeed(Component p, float ratio) => ((hh)p).frb(ratio);
        // hh.fry：护甲（会刷新属性面板）
        public static void AddArmor(Component p, int amount) => ((hh)p).fry(amount);

        // ---- 男枪弹药：原生容量统一供装填、同步和弹药条使用 ----
        private static readonly AccessTools.FieldRef<PlayerShotgunMode, btv> shotgunAmmo = AccessTools.FieldRefAccess<PlayerShotgunMode, btv>("bvmq");

        public static object LocalShotgunAmmo()
        {
            var player = bcp.chrc;
            return player != null && player.chcj is PlayerShotgunMode mode ? shotgunAmmo(mode) : null;
        }

        public static int AmmoCount(object ammo) => ((btv)ammo).bvva;

        public static bool IsLocalShotgun(object mode)
        {
            var player = ((PlayerShotgunMode)mode).playerBase;
            return player != null && player == bcp.chrc && player.cixb;
        }

        public static void ApplyShotgunCapacity(object mode, int baseCapacity)
        {
            var shotgun = (PlayerShotgunMode)mode;
            // 只刷新容量。暴伤跨档新增的空槽由正常装填或冲锋补上。
            shotgunAmmo(shotgun).thk(baseCapacity + yn.mlx(shotgun), false);
        }

        public static void AmmoAdd(object ammo, int count)
        {
            var magazine = (btv)ammo;
            int extra = Math.Min(count, magazine.bvuz - magazine.bvva);
            magazine.tht(magazine.bvva + extra, false);
        }

        // 多重攻击：多重攻击被动（B多重攻击）就是 attackNum += n，再 CmdAttackNum 同步
        public static void AddAttackNum(Component p, int n)
        {
            var b = (od)p;
            b.attackNum += n;
            if (b.cixb) b.CmdAttackNum(b.attackNum);
        }

        public static int AttackNum(Component p) => ((hh)p).attackNum;

        // 在地上掉道具（ItemType 编号）：od.CmdCreateItemByPosWithNum，Remains_19、转变之石都这么掉
        public static void DropItem(Component p, int itemType, Vector3 pos, int count) => ((od)p).CmdCreateItemByPosWithNum((ItemType)itemType, pos, count, false);

        // 范围伤害：bcp.nrr（死灵祭司"对死者的供奉"用的）——范围内的敌人各吃一次技能伤害（暴击照常判定），再播特效
        public static void DamageArea(Component p, float damage, Vector3 center, float radius, string effect, float effectScale, bool spareTeammates = false)
        {
            // 游戏按 (int) 转：float 的 int.MaxValue 是 2147483648，转过去溢出成负数
            damage = Mathf.Min(damage, 2e9f);
            if (effect != null && !spareTeammates)
            {
                bcp.nrr((hh)p, damage, center, radius, effect, effectScale);
                return;
            }
            // 照抄 fsp 的伤害部分：不播特效（频繁调用时每次都 CmdPlayEffect 会刷屏，也占网络），或者跳过队友的怪
            var a = (hh)p;
            bool crit = a.gai(AttackType.Skill);
            foreach (hh item in co.cgxx.nwh(radius, center))
            {
                if (spareTeammates && IsTeammateMonster(p, item)) continue;
                fk.ezv(a, item, (int)damage, fk.ezx(item.chcg.position, center), AttackType.Skill, crit, 0f);
            }
            if (effect != null) ((od)p).CmdPlayEffect(effect, 1f, center, effectScale);
        }

        // 联机时每个玩家有自己的怪（authorityId = 主人的 netId），打别人的怪收益归动手的人。bwc.txp 是原版"队友的怪"判断
        public static bool IsTeammateMonster(Component me, Component enemy) => bwc.txp((od)me, ((hh)enemy).authorityId);

        // 送金币：照抄商店"丢金币"（od.gyr）——先用官方方法扣自己的钱，再在指定位置生成无主金币（谁都能捡）。
        // drop 可以大于 pay：服务器不校验生成的数量（伙伴之刃分收益也是凭空发）
        public static void GiveGold(Component me, Vector3 pos, int pay, int drop)
        {
            var p = (od)me;
            if (pay > 0) p.k2b63628f4adc4e508747ea2be6c1a71f(p.fwt(), -pay, c: false);
            if (drop > 0) p.CmdCreateItemByPosWithNum(ItemType.Gold, pos, drop, false);
        }

        // 特效：od.CmdPlayEffect(路径, 速度, 位置, 缩放)，广播给所有人（fsp 也这么播）
        public static void PlayEffect(Component p, string effect, Vector3 pos, float scale) => ((od)p).CmdPlayEffect(effect, 1f, pos, scale);

        // ---- 队友（都是原版的命令，队友没装 Mod 也能正常处理）----
        // hh.fxl(量, 目标)：治疗目标，内部 CmdUpdateHp(+量, 目标 netId)，服务器不校验发送者（装备 MadMan 治疗队友就这么用）
        public static void HealOther(Component me, Component target, double amount) => ((hh)me).fxl(amount, (hh)target);

        // od.CmdAddNearbyHumanityShield(范围, 比例)：服务器 kxp 给自己周围的所有玩家（含自己）各加 最大生命 × 比例 的护盾，范围 ≤ 50、比例 ≤ 1
        public static void ShieldNearbyPlayers(Component me, float radius, float ratio) => ((od)me).CmdAddNearbyHumanityShield(radius, ratio);

        // od.jhz(目标, 来源, 类型, 值, 时长, 等级) → 服务器 lcp → 目标 RpcAddBuff → yb 里按类型 new 效果类（yb.cs 4240 起的 switch）：
        // SkillHaste → hy：skillCdReduce += 值（技能急速）；IronArmor → ha：护甲 bepy += 值；
        // SacredEmberBlessing → hu：值加在 buffAddDamage 上——只有 AttackType.Buff（持续伤害）读它，普攻和技能不吃
        public static void GiveBuff(Component me, Component target, PlayerBuff buff, float value, float seconds)
        {
            LocalBuffType type = buff == PlayerBuff.SkillHaste ? LocalBuffType.SkillHaste
                : buff == PlayerBuff.Armor ? LocalBuffType.IronArmor : LocalBuffType.SacredEmberBlessing;
            ((od)me).jhz(((hh)target).cixc, ((hh)me).cixc, type, value, seconds, 0);
        }

        // ---- 通用加成（海克斯通用强化）----
        // fk.fei(键, 整数)：遗物、卡牌、锻体读"键|值"时走的就是它，作用于本地玩家 bcp.chrc。百分比类的键传 25 表示 25%。
        // 有的分支直接写字段（skillCdReduce、addDamagePercent……），不经过防篡改校验，也不会自动撤销，撤销就传负数
        private static Action<string, int> addAttribute;

        public static void AddAttribute(string key, int amount)
        {
            addAttribute = addAttribute ?? AccessTools.MethodDelegate<Action<string, int>>(
                AccessTools.Method(typeof(fk), "fei", new[] { typeof(string), typeof(int) }));
            addAttribute(key, amount);
        }

        // 身上的主动技能（roleSkillList 里除了被动 qp 的都算，包括技能书学到的）
        public static List<object> ActiveSkillsOf(Component p)
        {
            var result = new List<object>();
            foreach (var s in ((od)p).roleSkillList)
                if (s != null && !(s is bgo) && s.bxwf != ActiveSkillEnum.None) result.Add(s);
            return result;
        }

        // 属性锻造器：商店购买走 bfc.oob → bfc.oqe(ForgingTier)；选中后经 bfc.oqf 应用属性。
        private static Action<bfc, bfc.ForgingTier> forge;

        // 只在 lhz 的调用栈内识别来源；史诗面板走 ler，不参与自动选择。
        internal static int? ForgingTierContext;
        internal static ForgeOffer ReadForgeOffer(RoguelikeUIData[] options)
        {
            if (!ForgingTierContext.HasValue || bcp.chrc == null || !Game.InBattle) return null;
            var candidates = new List<ForgeCandidate>();
            foreach (var option in options)
            {
                var stats = new List<ForgeStat>();
                foreach (string part in option.data.Split('|'))
                {
                    var pair = part.Split('_');
                    if (pair.Length != 2 || !Enum.TryParse(pair[0], out ForgeAttribute type)
                        || !float.TryParse(pair[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float value)
                        || float.IsNaN(value) || float.IsInfinity(value)) throw new InvalidOperationException("未知锻造属性：" + part);
                    var row = co.cgxu.brjk.Values.FirstOrDefault(r => r.type == pair[0]);
                    if (string.IsNullOrEmpty(row.type)) throw new InvalidOperationException("没有锻造表项：" + pair[0]);
                    stats.Add(new ForgeStat(type, value, row.isPercent));
                }
                if (stats.Count < 1 || stats.Count > 2) throw new InvalidOperationException("未知锻造候选格式");
                candidates.Add(new ForgeCandidate(option.name, option.quality, stats));
            }
            return new ForgeOffer((ForgeTier)ForgingTierContext.Value, candidates);
        }
        internal static bool ConfirmForge(clo ui, RoguelikeUIData option, Action<RoguelikeUIData> callback)
        {
            // tic 内不检查淡入；确认锁、禁用项仍由游戏检查。绑定已变化时绝不确认旧候选。
            if (!ui.bjnd || !ReferenceEquals(AccessTools.Field(typeof(clo), "capl").GetValue(ui), callback)) return false;
            var confirm = AccessTools.MethodDelegate<Action<clo, RoguelikeUIData>>(AccessTools.Method(typeof(clo), "xdg", new[] { typeof(RoguelikeUIData) }));
            confirm(ui, option);
            return !ReferenceEquals(AccessTools.Field(typeof(clo), "capl").GetValue(ui), callback);
        }

        public static bool CanForge() => !bcp.bqip && !ChoiceBusy() && cf.edn<bfc>() != null;

        public static void Forge(int tier)
        {
            if (tier < 0 || tier > 1) throw new ArgumentOutOfRangeException(nameof(tier), "此入口仅支持普通和黄金锻造");
            forge = forge ?? AccessTools.MethodDelegate<Action<bfc, bfc.ForgingTier>>(
                AccessTools.Method(typeof(bfc), "oqe", new[] { typeof(bfc.ForgingTier) }));
            forge(cf.edn<bfc>(), tier == 1 ? bfc.ForgingTier.Gold : bfc.ForgingTier.Normal);
        }

        // 沙漠死神的普攻组件 PlayerKoboldMode：噬魂一击把 bftv 置为 true（下一次普攻强化），lko 在出手时结算：
        // 伤害 kcm(kse(out 普攻增伤))，dxt 返回值 ≥ 目标生命 + 护盾算击杀，击杀调 lkp(目标) 叠层（普通 4 / 精英 12 / Boss 75），
        // 多重攻击的额外目标是 kqs 返回的共享列表 bcp.bqiu。结算完调 lkt 清掉强化——补丁挂在 lkt 前面，这时 bftv 还是 true
        private static readonly AccessTools.FieldRef<PlayerKoboldMode, bool> koboldEmpowered = AccessTools.FieldRefAccess<PlayerKoboldMode, bool>("bvij");
        private static Action<PlayerKoboldMode, hh> koboldKillStack;
        private static Action<PlayerKoboldMode, int> koboldAddStacks;
        private static Func<PlayerKoboldMode, long, long> koboldDamage;
        private static readonly List<hh> splashTargets = new List<hh>();

        // 镜像 Boss 用的子类、别人的英雄、没有强化的普攻都不算
        public static bool IsLocalEmpoweredStrike(object mode)
            => mode is PlayerKoboldMode m && m.GetType() == typeof(PlayerKoboldMode) && koboldEmpowered(m)
               && m.playerBase != null && m.playerBase == bcp.chrc && m.playerBase.cixb && m.playerBase.trackRoleBase != null;

        // 对主目标周围的敌人再打一次（伤害 × ratio），击杀照常叠层；hitStacks > 0 时没打死也加这么多层（休息阶段不加）。返回打到几个
        public static int SoulSplash(object mode, float radius, float ratio, int hitStacks)
        {
            var m = (PlayerKoboldMode)mode;
            koboldKillStack = koboldKillStack ?? AccessTools.MethodDelegate<Action<PlayerKoboldMode, hh>>(AccessTools.Method(typeof(PlayerKoboldMode), "swh"));
            koboldAddStacks = koboldAddStacks ?? AccessTools.MethodDelegate<Action<PlayerKoboldMode, int>>(AccessTools.Method(typeof(PlayerKoboldMode), "swi"));
            koboldDamage = koboldDamage ?? AccessTools.MethodDelegate<Func<PlayerKoboldMode, long, long>>(AccessTools.Method(typeof(PlayerKoboldMode), "sjz"));
            var p = m.playerBase;
            var main = p.trackRoleBase;
            Vector3 center = main.chcg.position;
            splashTargets.Clear();
            foreach (var e in Enemies(p))
            {
                if (e == null || e == main || !e.gameObject.activeInHierarchy || e.chcj == null || !e.fzi()) continue;
                if (p.attackNum > 1 && bcp.bqiu.Contains(e)) continue;
                if (fk.ezy(e.chcg.position, center) <= radius + e.chcj.addRange) splashTargets.Add(e);
            }
            if (splashTargets.Count == 0) return 0;
            long damage = (long)Math.Round(koboldDamage(m, p.jiu(out float bonus)) * (double)ratio);
            float angle = p.chcg.eulerAngles.y;
            foreach (var e in splashTargets)
            {
                long before = Hp(e) + e.chbi;
                long dealt = fk.ezv(p, e, damage, angle, AttackType.Normal, p.gai(AttackType.Normal), bonus);
                if (dealt >= before) koboldKillStack(m, e);
                else if (hitStacks > 0 && !bcp.bqig && e is bni) koboldAddStacks(m, hitStacks);
            }
            return splashTargets.Count;
        }
        // 游戏的无敌药水 buff（roleBuffManager.mim<T>(名字, 秒)，同名 buff 重复添加时刷新时长）
        public static void GiveInvulnerable(Component p, float seconds) => ((hh)p).roleBuffManager.uby<Buff无敌>("Buff无敌", seconds);

        // ---- 悬停提示框 bka：技能（wh）、遗物和 buff（iq）、三选一卡片（clo.xdc）都用它。njb(true, 信息) 显示、njb(false, default) 隐藏；
        // 还没创建时用 dqk 打开（同 clo.xdc）----
        public static void ShowTip(string name, string info, string icon, Vector3 position, int quality)
        {
            var tip = co.cgxk?.erc<cfn>() ?? co.cgxk?.eqv<cfn>() as cfn;
            tip?.vue(true, new cfn.TipInfo
            {
                nameStr = name ?? "",
                info = info ?? "",
                iconPath = icon ?? "",
                showPos = position,
                quality = quality,
                isRelic = false,
            });
        }

        public static void HideTip() => co.cgxk?.erc<cfn>()?.vue(false, default(cfn.TipInfo));

        // cak.bxxg：技能悬停提示末尾的附加说明（blv.OnPointerEnter 拼在描述后面）。游戏自己也会写（五五开的外挂、土豆兄弟），所以只追加
        public static string SkillExtraInfo(object s) => ((cak)s).bxxg;
        public static void SetSkillExtraInfo(object s, string v) => ((cak)s).bxxg = v;

        // ---- 波次配置 bcp.bqhu（SOSpawnConfig）：enemySpawnData[i] 是第 i+1 波，eventList 带 Roguelike 时，
        // 进入这一波前的休息阶段弹遗物三选一（服务器先 bbsr++ 再发 OnStartRest）----
        public static int TotalWaves() => bcp.bqhu?.enemySpawnData?.Length ?? 0;

        public static bool RelicBeforeWave(int index)
        {
            var waves = bcp.bqhu?.enemySpawnData;
            if (waves == null || index < 0 || index >= waves.Length) return false;
            var events = waves[index].eventList;
            return events != null && Array.IndexOf(events, RoguelikeEventType.Roguelike) >= 0;
        }

        // 开场界面 bkh：关闭时（bift = MyServerNetworkManager.gtt）游戏弹开局遗物
        public static bool OpeningPending()
        {
            var ui = co.cgxk?.erc<cfu>();
            return ui != null && ui.bjnd;
        }

        // 重试波次的快照有效（blp.chtn）
        public static bool CheckpointValid() => blp.chtn;

        // ---- 技能栏 ckp.cahn（bpf 按钮，ckq.cajt 技能实例，ckq.cajv 图标上的 bpa 组件） ----
        public static void ReadSkillBar(List<(object button, object skill, RectTransform icon)> output)
        {
            output.Clear();
            var bar = co.cgxk?.erc<ckp>();
            if (bar?.cahn == null) return;
            foreach (var b in bar.cahn)
            {
                if (b == null || b.cajv == null) continue;
                object skill = b.cajt != null && b.cajt.bxwf != ActiveSkillEnum.None ? b.cajt : null;
                output.Add((b, skill, (RectTransform)b.cajv.transform));
            }
        }
    }

    // 自定义被动在游戏里的实例：游戏按被动表的 class 列（fk.fdk）创建它，它把获得、移除、每帧转给 PassiveSkills 里 Mod 的行为对象。
    // 字段只放整数：重试波次（wb）会反射深拷贝技能实例的全部字段
    internal sealed class ModPassive : bgo
    {
        public readonly int DefId;
        public readonly int Instance;

        public ModPassive(int defId)
        {
            DefId = defId;
            Instance = PassiveSkills.Created(defId);
        }

        public override void lhl()
        {
            base.lhl();
            PassiveSkills.Added(Instance, this);
        }

        public override void Exit()
        {
            base.Exit();
            PassiveSkills.Removed(Instance);
        }

        public override void lho()
        {
            base.lho();
            if (bxwe != null && bxwe == bcp.chrc) PassiveSkills.Update(Instance, this);
        }
    }

    // 自定义遗物在游戏里的实例：od.jec 的后缀创建，kqm 放进 bfna 后调 gtb；bba 每帧对列表里的每个遗物调 gtf
    internal sealed class ModRelic : bhn
    {
        public readonly int DefId;
        public readonly int Instance;

        public ModRelic(int defId)
        {
            DefId = defId;
            Instance = CustomRelics.Created(defId);
        }

        public override void lzo()
        {
            base.lzo();
            CustomRelics.Added(Instance, this);
        }

        public override void Exit()
        {
            base.Exit();
            CustomRelics.Removed(Instance);
        }

        protected override void pdi(int a, int b)
        {
            base.pdi(a, b);
            CustomRelics.LevelChanged(Instance, this, a, b);
        }

        public override void pdk()
        {
            base.pdk();
            if (bsfv != null && bsfv == bcp.chrc) CustomRelics.Update(Instance, this);
        }
    }

    // 自定义装备特效在游戏里的实例：bsr.ssl 的后缀创建，khh 设好拥有者 bbcm、等级 bbcn、数值 bbco / bbcp 后调 Init；
    // 卸下时 Clear，强化 evl / 降级 evm，装备每帧调 euv。远程玩家、镜像 Boss 身上的也会创建，只有本地玩家的才接 Mod 的行为。
    // 字段只放整数：重试波次（btq.tgs）会把快照里的字段写回特效对象
    internal sealed class ModEquipEffect : zf
    {
        public readonly int DefId;
        public int Instance;

        public ModEquipEffect(int defId) => DefId = defId;

        private bool Local => bpre != null && bpre == bcp.chrc;

        public override void Init(yz equipBaseValue)
        {
            base.Init(equipBaseValue);
            if (!Local) return;
            if (Instance == 0) Instance = CustomEquipEffects.Created(DefId);
            CustomEquipEffects.Added(Instance, this);
        }

        public override void Clear()
        {
            base.Clear();
            if (Instance != 0) CustomEquipEffects.Removed(Instance);
        }

        public override void mud()
        {
            int old = bprf;
            base.mud();
            if (Instance != 0) CustomEquipEffects.LevelChanged(Instance, this, old, bprf);
        }

        public override void mue(int a)
        {
            int old = bprf;
            base.mue(a);
            if (Instance != 0) CustomEquipEffects.LevelChanged(Instance, this, old, bprf);
        }

        public override void mtm()
        {
            base.mtm();
            if (Instance != 0 && Local) CustomEquipEffects.Update(Instance, this);
        }
    }

    // 自定义主动技能在游戏里的实例：fk.fbn 的后缀创建它并放进 bcxi，bfi.eau 每帧推进。
    // kea 每个客户端都执行（mmn 只在施法者那边执行，ModKit 的伤害方法自己判断 IsMine，所以不用它）
    internal sealed class ModSkill : bxd
    {
        public readonly int DefId;
        public int Instance;
        // 换动作前的控制器和动画机（游戏的 bfh 也存控制器字段）
        public RuntimeAnimatorController SavedController;
        public Animator SavedAnimator;
        public RuntimeAnimatorController OurController;

        public ModSkill(int defId) => DefId = defId;

        protected override void UpdateSkill(float a) => ActiveSkills.Update(Instance, a);

        public override void Clear(int clearData)
        {
            // 先通知 Mod（这时施法者还在），再还原动作，最后让基类清字段
            ActiveSkills.End(Instance);
            try
            {
                GameRaw.StopSkillAnimation(this);
            }
            catch (Exception e)
            {
                Safe.Report("施法动作（还原）", e);
            }
            base.Clear(clearData);
        }
    }
}
