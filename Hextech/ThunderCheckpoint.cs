using System;
using DBModKit;

namespace Hextech
{
    internal static class ThunderCheckpoint
    {
        public static Action Capture(ModContext mod)
        {
            var undo = mod.CaptureThunderUndo();
            if (undo == null) return null;
            return () =>
            {
                // 变身会清掉原值记录。先撤掉本波的注册，再从快照原值重算其他 Mod 的最大加成。
                mod.SetThunderOrbs(0);
                undo();
            };
        }
    }
}
