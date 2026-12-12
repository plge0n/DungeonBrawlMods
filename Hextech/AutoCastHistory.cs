using System;
using System.Collections.Generic;

namespace Hextech
{
    // 见过的技能不重复打开。只有实际从关变开的实例需要撤销。
    internal sealed class AutoCastHistory<T>
    {
        private readonly HashSet<T> seen = new HashSet<T>();
        private readonly Dictionary<T, bool> originals = new Dictionary<T, bool>();

        public void Visit(T slot, Func<T, bool> isOn, Action<T> enable)
        {
            if (!seen.Add(slot))
            {
                if (!isOn(slot)) originals.Remove(slot); // 玩家关过，之后再打开归玩家
                return;
            }
            bool before = isOn(slot);
            if (before) return;
            enable(slot);
            if (isOn(slot)) originals[slot] = before;
        }

        // 关掉后再手动打开也不归本 Mod，即便两次操作在同一次轮询之间。
        public void SwitchedOff(T slot) => originals.Remove(slot);

        public void Leave(T slot)
        {
            seen.Remove(slot);
            originals.Remove(slot);
        }

        public void Clear()
        {
            seen.Clear();
            originals.Clear();
        }

        public Action Capture()
        {
            var visited = new HashSet<T>(seen);
            var saved = new Dictionary<T, bool>(originals);
            return () =>
            {
                Clear();
                seen.UnionWith(visited);
                foreach (var pair in saved) originals.Add(pair.Key, pair.Value);
            };
        }

        public void Revert(Func<T, bool> isOn, Action<T, bool> set)
        {
            // set 也会同步触发开关通知。
            var changes = new List<KeyValuePair<T, bool>>(originals);
            Clear();
            foreach (var pair in changes)
                if (isOn(pair.Key) != pair.Value) set(pair.Key, pair.Value);
        }
    }
}
