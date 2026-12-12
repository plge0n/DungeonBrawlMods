using System;
using DBModKit;

static void Check(string name, bool ok)
{
    if (!ok) throw new Exception(name);
    Console.WriteLine("PASS " + name);
}

Check("100 - 20 + 30% refund = 86", 80 + BattleMath.Refund(100 - 80, .3f) == 86);
Check("adjusted cost", BattleMath.Refund(10, .3f) == 3);
Check("free cast", BattleMath.Refund(0, .3f) == 0);
Check("front hoof", BattleMath.SectorAngle(70, true) == 140);
Check("rear hoof", BattleMath.SectorAngle(50, true) == 100);
Check("sweep", BattleMath.SectorAngle(120, false) == 120);
Check("own kill including team credit", BattleMath.PersonalKill(2, 2));
Check("teammate kill", !BattleMath.PersonalKill(1, 2));
Check("unknown killer", !BattleMath.PersonalKill(0, 0));
Check("added", BattleMath.Result(true, 1, 1) == LoadoutResult.Success);
Check("denied or busy", BattleMath.Result(false, 1, 1) == LoadoutResult.Failed);
Check("reservation sent", BattleMath.Result(false, 1, 2) == LoadoutResult.Pending);
