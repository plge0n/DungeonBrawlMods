using System;
using System.Collections.Generic;

namespace DBModKit
{
    /// <summary>
    /// 男枪（冲锋装填）的弹药：原版基础容量是 2 发，冲锋装填 1 发。
    /// Mod 可以修改本地玩家的基础容量和冲锋装填数，弹匣仍计入原版卡牌加成。
    /// 多个 Mod 同时设置时取最大值。用 <see cref="ModContext.SetShotgunAmmo"/> 设置，卸载时自动撤销。
    /// </summary>
    public static class Shotgun
    {
        public const int BaseMax = 2;
        /// <summary>Mod 能设置的基础容量上限，卡牌加成另计。</summary>
        public const int Cap = 12;

        public static bool Available { get; internal set; }

        private static readonly Dictionary<string, (Func<int> max, int dash)> entries = new Dictionary<string, (Func<int>, int)>();

        internal static bool Active => entries.Count > 0;

        internal static void Set(string owner, Func<int> max, int dashLoad)
        {
            if (max == null) entries.Remove(owner);
            else entries[owner] = (max, dashLoad);
            RunLog.Info(owner, "男枪弹药", max == null ? "恢复原版" : "设置弹药", ("冲锋装填", max == null ? (int?)null : dashLoad));
        }

        internal static void ClearOwner(string owner) => entries.Remove(owner);

        /// <summary>Mod 设置的基础容量（没有 Mod 设置时是 2），卡牌加成另计。</summary>
        public static int Max
        {
            get
            {
                int m = BaseMax;
                foreach (var e in entries.Values)
                {
                    int v;
                    try { v = e.max(); }
                    catch (Exception ex) { Safe.Report("男枪弹药上限", ex); continue; }
                    m = Math.Max(m, v);
                }
                return Math.Min(Cap, m);
            }
        }

        internal static int DashLoad
        {
            get
            {
                int d = 1;
                foreach (var e in entries.Values) d = Math.Max(d, e.dash);
                return d;
            }
        }

        /// <summary>本地玩家现在有几发（不是男枪时为 -1）。</summary>
        public static int Ammo
        {
            get
            {
                if (!ModKit.Compatible) return -1;
                var a = GameRaw.LocalShotgunAmmo();
                return a == null ? -1 : GameRaw.AmmoCount(a);
            }
        }
    }

    internal static class ShotgunHooks
    {
        internal static bool CapacityPrefix(object __instance)
        {
            if (!Shotgun.Available || !Shotgun.Active) return true;
            try
            {
                if (!GameRaw.IsLocalShotgun(__instance)) return true;
                GameRaw.ApplyShotgunCapacity(__instance, Shotgun.Max);
                return false;
            }
            catch (Exception ex)
            {
                Safe.Report("男枪弹药（容量）", ex);
                return true;
            }
        }

        internal static bool DashPrefix(object __instance)
        {
            if (!Shotgun.Available || !Shotgun.Active || !ReferenceEquals(__instance, GameRaw.LocalShotgunAmmo())) return true;
            int count = Shotgun.DashLoad;
            if (count == 1) return true;
            return Safe.Skip("男枪弹药（冲锋）", () => GameRaw.AmmoAdd(__instance, count));
        }
    }
}
