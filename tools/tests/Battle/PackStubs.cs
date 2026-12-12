// 只模拟玩法包的外部依赖，运行生产 Packs.cs 和实际 JSON 序列化。
using System;
using System.Collections.Generic;

namespace DBStudio
{
    internal class Rule { public int Count; }
    internal class Augment { public List<string> Rules = new(); }
    internal class AugmentOffer { public int Choices; }
    internal static class EventLog { public static void Add(string text) { } }
}

namespace DBModKit
{
    internal enum DataTable { Skill, Hero }
    internal class JsonConfig<T> where T : new()
    {
        public T Data = new();
        public void MarkDirty() { }
    }
    internal static class Game { public static bool InBattle, IsSolo; }
    internal static class Multiplayer
    {
        public static uint HandshakeRevision;
        public static bool GameplayAllowed = true;
        public static string Status => "";
    }
    internal class ModContext
    {
        public Action CaptureThunderUndo() => SkillForms.CaptureThunderUndo("Hextech");
        public void SetThunderOrbs(int extra) => SkillForms.SetThunder("Hextech", extra);
        public Action Start, End, Tick;
        public string Fingerprint;
        public JsonConfig<T> LoadJson<T>(string path) where T : new() => new();
        public void OnBattleStarted(Action action) => Start = action;
        public void OnBattleEnded(Action action) => End = action;
        public void OnUpdate(Action action) => Tick = action;
        public void AddCleanup(Action action) { }
        public void DeclareGameplay(string hash) => Fingerprint = hash;
        public void RetractGameplay() => Fingerprint = null;
    }
    internal static class GameData
    {
        public static object Owner;
        public static bool Ready => true;
        public static int Writes;
        private static bool active;
        public static bool Active { get => active; set { Writes++; active = value; } }
        public static double Original(DataTable table, string key, string field) => 10;
        public static DataField Field(DataTable table, string field) => new();
        public class DataField { public bool Whole => true; }
        public static void Load(Dictionary<DataTable, Dictionary<string, Dictionary<string, double>>> data) => Writes++;
    }
}
