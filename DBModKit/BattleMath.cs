using System;

namespace DBModKit
{
    public enum LoadoutResult { Failed, Success, Pending }

    internal static class BattleMath
    {
        internal static float SectorAngle(float angle, bool hoof) => hoof ? angle * 2f : angle;
        internal static bool PersonalKill(uint killer, uint local) => local != 0 && killer == local;
        internal static int Refund(int spent, float ratio)
            => spent <= 0 || !(ratio > 0) ? 0 : (int)Math.Round(spent * Math.Min(1f, ratio));
        internal static LoadoutResult Result(bool added, uint before, uint after)
            => added ? LoadoutResult.Success : before != after ? LoadoutResult.Pending : LoadoutResult.Failed;
    }
}
