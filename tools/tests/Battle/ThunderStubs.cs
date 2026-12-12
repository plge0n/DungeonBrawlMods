// 模拟变身切换和原生快照写回，注册、取最大值、缓存和重试回调使用生产 SkillForms。
using System;

namespace UnityEngine
{
    internal static class Time { public static float unscaledTime; }
}

namespace DBModKit
{
    internal static class ModKit { public static bool Compatible => true; }
    internal static class ModKitPlugin { public const string Name = "ModKit"; }
    internal static class Safe { public static void Run(string name, Action action) => action(); }
    internal static class RunLog { public static void Info(string owner, string what, string text, params object[] fields) { } }

    internal static class GameRaw
    {
        private static readonly object mode = new();
        private static int? original;
        public static int Limit = 10;
        public static bool Transformed;
        public static object LocalPlayer() => mode;
        public static object ThunderMode(object player) => Transformed ? null : mode;

        public static Action CaptureThunderUndo(object target)
        {
            if (target != mode || original is not int saved) return null;
            return () => { original = null; Limit = saved; };
        }

        public static void SetThunderOrbs(object target, int extra)
        {
            if (target == null || extra <= 0)
            {
                Limit = original ?? Limit;
                original = null;
                return;
            }
            original ??= Limit;
            Limit = original.Value + extra;
        }
    }
}
