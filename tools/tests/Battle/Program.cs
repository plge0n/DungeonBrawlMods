using DBStudio;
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

var history = new Hextech.AutoCastHistory<int>();
bool[] flags = { false, true, false, false };
void Visit(int id) => history.Visit(id, i => flags[i], i => flags[i] = i != 2);
void Revert() => history.Revert(i => flags[i], (i, v) => flags[i] = v);
Visit(0);
Visit(1);
Visit(2);
flags[2] = true;
var restore = history.Capture();
Visit(3);
Revert();
Check("only successful off-to-on changes reverted", !flags[0] && flags[1] && flags[2]);
for (int retry = 1; retry <= 2; retry++)
{
    Array.Fill(flags, true);
    history.Clear();
    restore();
    Revert();
    Check("retry " + retry + " preserves player settings and ignores later visits", !flags[0] && flags[1] && flags[2] && flags[3]);
}
Visit(0);
flags[0] = false;
Visit(0);
Check("manual disable respected", !flags[0]);
flags[0] = true;
Revert();
Check("manual re-enable preserved", flags[0]);

flags[0] = false;
Visit(0);
flags[0] = false;
history.SwitchedOff(0);
flags[0] = true;
var afterToggle = history.Capture();
history.Clear();
afterToggle();
Revert();
Check("rapid manual off/on before checkpoint preserved on retry", flags[0]);

var mod = new ModContext();
Game.IsSolo = true;
Packs.Init(mod);
Packs.Set(DataTable.Skill, "bite", "damage", 24.6);
Packs.Current.Rules.Add(new Rule { Count = 3 });
Packs.Current.Augments.Add(new Augment { Rules = { "old" } });
Packs.MarkDirty();
Check("solo edits immediate", Packs.IsActive && Packs.Runtime.Values[DataTable.Skill]["bite"]["damage"] == 25);
Game.IsSolo = false;
Game.InBattle = true;
mod.Start();
var fingerprint = mod.Fingerprint;
int writes = GameData.Writes;
Packs.Current.Rules[0].Count = 9;
Packs.Current.Augments[0].Rules.Clear();
Packs.Current.Offer.Choices = 5;
Packs.MarkDirty();
Packs.SetEnabled(false);
Packs.Reset(DataTable.Skill, "bite", "damage");
mod.Tick();
Check("multiplayer keeps rules, augments and offer", Packs.Runtime.Rules[0].Count == 3 && Packs.Runtime.Augments[0].Rules[0] == "old" && Packs.Runtime.Offer.Choices == 0);
Check("multiplayer switch and reset deferred", Packs.IsActive && Packs.Runtime.Enabled && Packs.Get(DataTable.Skill, "bite", "damage") == 10 && Packs.Status.Contains("改动下局生效"));
Packs.SetEnabled(true);
Packs.Set(DataTable.Skill, "bite", "damage", 50);
Packs.Reset(DataTable.Skill, "bite");
Packs.ResetAll();
Multiplayer.HandshakeRevision++;
mod.Tick();
Check("no live writes or fingerprint change", GameData.Writes == writes && mod.Fingerprint == fingerprint && Packs.Runtime.Values[DataTable.Skill]["bite"]["damage"] == 25);
Game.InBattle = false;
mod.End();
mod.Tick();
Check("new fingerprint waits for handshake", mod.Fingerprint != fingerprint && !Packs.IsActive);
Multiplayer.GameplayAllowed = false;
Multiplayer.HandshakeRevision++;
mod.Tick();
Check("blocked room stays inactive", !Packs.IsActive);
Multiplayer.GameplayAllowed = true;
Multiplayer.HandshakeRevision++;
mod.Tick();
Check("approved room applies edits", Packs.IsActive && Packs.Runtime.Rules[0].Count == 9 && !Packs.IsModified(DataTable.Skill, "bite"));
