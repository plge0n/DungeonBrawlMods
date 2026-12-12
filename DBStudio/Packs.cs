using System.Collections.Generic;
using DBModKit;
using Newtonsoft.Json;

namespace DBStudio
{
    // 玩法包：玩家做的改动（数值、规则、强化）。存在 BepInEx/config/DBStudio/packs/，复制文件就能分享
    internal sealed class Pack
    {
        public string Name = "我的玩法";
        // 玩家的总开关；即使打开，联机时握手不通过也会自动停用
        public bool Enabled = true;
        // 表 → 键（技能枚举名 / 英雄编号 / 怪物枚举名）→ 字段 → 值；怪物的值是倍率
        public Dictionary<DataTable, Dictionary<string, Dictionary<string, double>>> Values =
            new Dictionary<DataTable, Dictionary<string, Dictionary<string, double>>>();
        public List<Rule> Rules = new List<Rule>();
        public List<Augment> Augments = new List<Augment>();
        public AugmentOffer Offer = new AugmentOffer();
    }

    // 当前玩法包的加载、保存，以及联机时按 ModKit 的握手结果（Multiplayer）启停
    internal static class Packs
    {
        private static JsonConfig<Pack> config;
        private static ModContext context;
        private static Pack frozen;
        private static bool dirty, awaiting, valuesChanged;
        private static uint declaredAt;

        // 编辑器始终持有配置对象，联机局内的执行器只读开局副本（包括规则、强化和弹出设置）。
        public static Pack Current => config.Data;
        public static Pack Runtime => frozen ?? Current;
        public static bool Deferred => frozen != null;
        public static bool IsActive => GameData.Active;

        public static void MarkDirty()
        {
            config.MarkDirty();
            dirty = true;
            if (!Deferred) ApplyEdits();
        }

        public static double Get(DataTable table, string key, string field)
            => Current.Values.TryGetValue(table, out var rows) && rows.TryGetValue(key, out var row)
                && row.TryGetValue(field, out var value) ? value : GameData.Original(table, key, field);

        public static bool IsModified(DataTable table, string key, string field = null)
            => Current.Values.TryGetValue(table, out var rows) && rows.TryGetValue(key, out var row)
                && (field == null ? row.Count > 0 : row.ContainsKey(field));

        // GameData.Set/Reset 会同步写表，所以编辑器只改配置，统一在 ApplyEdits 加载。
        public static void Set(DataTable table, string key, string field, double value)
        {
            if (!GameData.Ready || double.IsNaN(value) || double.IsInfinity(value)) return;
            value = System.Math.Max(0, GameData.Field(table, field).Whole ? System.Math.Round(value) : value);
            if (System.Math.Abs(value - GameData.Original(table, key, field)) < 1e-6)
            {
                Reset(table, key, field);
                return;
            }
            if (!Current.Values.TryGetValue(table, out var rows))
                Current.Values[table] = rows = new Dictionary<string, Dictionary<string, double>>();
            if (!rows.TryGetValue(key, out var row)) rows[key] = row = new Dictionary<string, double>();
            row[field] = value;
            ValuesChanged();
        }

        public static void Reset(DataTable table, string key, string field = null)
        {
            if (!Current.Values.TryGetValue(table, out var rows) || !rows.TryGetValue(key, out var row)) return;
            if (field == null) row.Clear();
            else row.Remove(field);
            if (row.Count == 0) rows.Remove(key);
            if (rows.Count == 0) Current.Values.Remove(table);
            ValuesChanged();
        }

        public static void ResetAll()
        {
            Current.Values.Clear();
            ValuesChanged();
        }

        private static void ValuesChanged()
        {
            valuesChanged = true;
            MarkDirty();
        }

        public static string Status
        {
            get
            {
                if (Deferred) return (IsActive ? "本局生效中" : "本局停用") + "，改动下局生效";
                if (!Current.Enabled) return "已关闭";
                if (awaiting) return "等待联机握手";
                if (!GameData.Ready) return "等游戏加载完";
                return IsActive ? "<color=#9fd08a>生效中</color>" : Multiplayer.Status + "，已停用";
            }
        }

        public static void Init(ModContext mod)
        {
            config = mod.LoadJson<Pack>("DBStudio/packs/default.json");
            context = mod;
            var owner = new object();
            GameData.Owner = owner;
            valuesChanged = true;
            ApplyEdits();
            mod.AddCleanup(() =>
            {
                if (GameData.Owner != owner) return;
                GameData.Owner = null;
                GameData.Active = false;
                GameData.Load(null);
            });
            mod.OnBattleStarted(Freeze);
            mod.OnBattleEnded(() =>
            {
                frozen = null;
                if (dirty) ApplyEdits();
            });
            mod.OnUpdate(UpdateActive);
        }

        private static void Freeze()
        {
            if (!Deferred && Game.InBattle && !Game.IsSolo)
                frozen = JsonConvert.DeserializeObject<Pack>(JsonConvert.SerializeObject(Current));
        }

        public static void SetEnabled(bool enabled)
        {
            if (Current.Enabled == enabled) return;
            Current.Enabled = enabled;
            MarkDirty();
        }

        private static void ApplyEdits()
        {
            dirty = false;
            awaiting = !Game.IsSolo;
            if (awaiting || !Current.Enabled) GameData.Active = false;
            if (valuesChanged)
            {
                GameData.Load(Current.Values);
                valuesChanged = false;
            }
            Declare();
            declaredAt = Multiplayer.HandshakeRevision;
            UpdateActive();
        }

        private static void UpdateActive()
        {
            Freeze();
            if (Game.IsSolo || Multiplayer.HandshakeRevision != declaredAt) awaiting = false;
            bool want = !awaiting && Runtime.Enabled && Multiplayer.GameplayAllowed && GameData.Ready;
            if (GameData.Active == want) return;
            GameData.Active = want;
            if (want) EventLog.Add("玩法包生效");
            else if (Runtime.Enabled && GameData.Ready) EventLog.Add($"{Multiplayer.Status}，玩法包停用，数值已恢复原版");
            else EventLog.Add("玩法包已关闭");
        }

        private static void Declare()
        {
            if (!Current.Enabled)
            {
                context.RetractGameplay();
                return;
            }
            // 旧包可能存有空行或空表。只对有效改动排序，规则和强化保留玩家设置的顺序。
            var values = new SortedDictionary<DataTable, SortedDictionary<string, SortedDictionary<string, double>>>();
            foreach (var table in Current.Values)
            {
                var rows = new SortedDictionary<string, SortedDictionary<string, double>>(System.StringComparer.Ordinal);
                foreach (var row in table.Value)
                    if (row.Value != null && row.Value.Count > 0)
                        rows[row.Key] = new SortedDictionary<string, double>(row.Value, System.StringComparer.Ordinal);
                if (rows.Count > 0) values[table.Key] = rows;
            }
            string json = JsonConvert.SerializeObject(new { Values = values, Current.Rules, Current.Augments, Current.Offer });
            uint hash = 2166136261;
            foreach (char c in json)
                hash = (hash ^ c) * 16777619;
            context.DeclareGameplay(hash.ToString("x8"));
        }
    }
}
