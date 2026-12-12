using System.Collections.Generic;
using System.Linq;
using DBModKit;
using UnityEngine;

namespace DamageMeter
{
    // 一个伤害来源（普攻、某个技能、召唤物、其他）的累计
    internal sealed class SourceStats
    {
        public readonly string Name;
        public long Damage;
        public int Hits;
        public int Crits;
        public long MaxHit;

        public SourceStats(string name) => Name = name;

        // damage 是实际伤害（最多到目标剩余血量），rawDamage 是打出的伤害（打死目标时溢出的也算）
        public void Add(long damage, long rawDamage, bool critical)
        {
            Damage += damage;
            Hits++;
            if (critical) Crits++;
            if (rawDamage > MaxHit) MaxHit = rawDamage;
        }
    }

    // 一段时间（一波或一整局）的统计
    internal sealed class Period
    {
        private readonly Dictionary<string, SourceStats> sources = new Dictionary<string, SourceStats>();
        // 战斗时间：只算波次进行中的时间（游戏时间，战斗加速、暂停都会反映进来）
        private float seconds;
        private float runningSince = -1f;

        public long Taken;
        public int Kills;

        public long Total => sources.Values.Sum(s => s.Damage);

        public float Seconds => seconds + (runningSince >= 0f ? Time.time - runningSince : 0f);

        public float Dps => Total / Mathf.Max(1f, Seconds);

        public bool Running => runningSince >= 0f;

        public IEnumerable<SourceStats> Sources => sources.Values.OrderByDescending(s => s.Damage);

        public void Start()
        {
            if (runningSince < 0f) runningSince = Time.time;
        }

        public void Stop()
        {
            if (runningSince < 0f) return;
            seconds += Time.time - runningSince;
            runningSince = -1f;
        }

        public void Add(string source, long damage, long rawDamage, bool critical)
        {
            if (!sources.TryGetValue(source, out var s)) sources[source] = s = new SourceStats(source);
            s.Add(damage, rawDamage, critical);
        }

        public void Clear()
        {
            sources.Clear();
            seconds = 0f;
            runningSince = -1f;
            Taken = 0;
            Kills = 0;
        }
    }

    internal static class Meter
    {
        public const string NormalAttack = "普攻";
        public const string Summons = "召唤物";
        public const string Other = "其他";

        public static readonly Period Wave = new Period();
        public static readonly Period Run = new Period();
        /// <summary>正在统计的波次（0 = 还没开始第一波）。</summary>
        public static int WaveNumber { get; private set; }
        private static bool waveEventSeen;

        public static void Reset()
        {
            Wave.Clear();
            Run.Clear();
            WaveNumber = 0;
            waveEventSeen = false;
        }

        public static void OnHit(HitInfo hit)
        {
            var player = Game.LocalPlayer;
            if (player == null || hit.Damage <= 0 || hit.Source == null || hit.Target == player) return;
            string source;
            if (hit.Source == player || hit.Source.CloneOwner == player)
                source = Classify(hit);
            else if (hit.Source.IsSummonOf(player))
                source = Summons;
            else
                return;
            // 波次之间（休息、商店）打出的伤害照算，但不计时，DPS 只算波次进行中的时间。
            // 第一波开始前还没收到过波次事件时，从第一下开始计时
            if (!waveEventSeen)
            {
                Wave.Start();
                Run.Start();
            }
            // 总伤害按实际伤害算；最高一击按打出的伤害算，否则秒杀时只能到怪物的血量
            Wave.Add(source, hit.Damage, hit.RawDamage, hit.Critical);
            Run.Add(source, hit.Damage, hit.RawDamage, hit.Critical);
        }

        public static void OnEvent(GameEvent e)
        {
            switch (e.Kind)
            {
                case GameEventKind.DefenseWaveStarted:
                case GameEventKind.WaveStarted:
                    waveEventSeen = true;
                    Wave.Clear();
                    WaveNumber = e.Wave;
                    Wave.Start();
                    Run.Start();
                    break;
                case GameEventKind.DefenseWaveEnded:
                case GameEventKind.WaveEnded:
                case GameEventKind.GameOver:
                    waveEventSeen = true;
                    Wave.Stop();
                    Run.Stop();
                    break;
                case GameEventKind.Damaged:
                    Wave.Taken += e.Amount;
                    Run.Taken += e.Amount;
                    break;
                case GameEventKind.EnemyKilled:
                    if (!e.IsPersonalKill) break;
                    Wave.Kills++;
                    Run.Kills++;
                    break;
            }
        }

        // 技能 → 普攻 → 游戏标出的来源 → 伤害类型；都没有的是被动、装备、遗物等直接结算的伤害
        private static string Classify(HitInfo hit)
        {
            if (hit.SourceSkillId is int id) return SkillName(id);
            if (hit.IsNormalAttack) return NormalAttack;
            if (hit.EffectName != null)
            {
                switch (hit.EffectKind)
                {
                    case HitEffectKind.Passive: return hit.EffectName + "（被动）";
                    case HitEffectKind.Equipment: return hit.EffectName + "（装备）";
                    case HitEffectKind.Relic: return hit.EffectName + "（遗物）";
                    case HitEffectKind.Buff: return hit.EffectName + "（持续）";
                }
            }
            switch (hit.Origin)
            {
                case HitOrigin.Aura: return "光环";
                case HitOrigin.Status: return "异常状态";
                case HitOrigin.Reflect: return "反伤";
                case HitOrigin.PassiveProc: return "被动触发";
                case HitOrigin.IllusoryWeapon: return "幻影武器";
            }
            switch (hit.Type)
            {
                case HitType.AttackEffect: return "普攻特效";
                case HitType.Buff: return "持续伤害";
                case HitType.TrueDamage: return "真实伤害";
                case HitType.Skill: return "被动、装备";
            }
            return Other;
        }

        private static readonly Dictionary<int, string> skillNames = new Dictionary<int, string>();

        private static string SkillName(int id)
        {
            if (!skillNames.TryGetValue(id, out var name))
                skillNames[id] = name = SkillInfo.Get(id)?.Name ?? ("技能 " + id);
            return name;
        }

        // 12345 → 1.2万，123456789 → 1.23亿
        public static string Format(double v)
        {
            if (v >= 1e8) return (v / 1e8).ToString(v >= 1e9 ? "0.0" : "0.00") + "亿";
            if (v >= 1e4) return (v / 1e4).ToString(v >= 1e5 ? "0" : "0.0") + "万";
            return v.ToString("0");
        }

        public static string FormatTime(float seconds)
        {
            int s = Mathf.FloorToInt(seconds);
            return $"{s / 60}:{s % 60:00}";
        }
    }
}
