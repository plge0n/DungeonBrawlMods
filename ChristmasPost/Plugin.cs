using BepInEx;
using DBModKit;
using UnityEngine;

namespace ChristmasPost
{
    [BepInPlugin(Guid, Name, Version)]
    [BepInDependency(ModKitPlugin.Guid, ModKit.Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "plge0n.dungeonbrawl.christmaspost";
        public const string Name = "ChristmasPost";
        public const string Version = "0.52.0";
        private ModContext mod;
        private Parcel parcel;
        private float shown;
        private string message;
        private GUIStyle label;

        private void Awake() => mod = ModContext.Start(this, Logger, Load, Unload);
        private void OnDestroy() => mod?.Dispose();
        private Hats hats;
        private void Clear()
        {
            parcel = null;
            hats?.Reset();
        }
        private void Unload()
        {
            Clear();
            hats?.Dispose();
            hats = null;
        }

        private void LateUpdate()
        {
            if (parcel == null || hats == null || !Solo) return;
            var player = Game.LocalPlayer;
            if (player == null || player.Raw == null) return;
            try { hats.Draw(player); }
            catch (System.Exception ex)
            {
                Logger.LogError(ex);
                hats.Dispose();
                hats = null;
            }
        }
        private static bool Solo => Multiplayer.GameplayAllowed && Multiplayer.Policy == RoomPolicy.Solo;

        private void Load(ModContext context)
        {
            context.DeclareGameplay();
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader || !shader.isSupported) shader = Shader.Find("Unlit/Texture");
            if (shader && shader.isSupported)
            {
                hats = new Hats(shader);
                Logger.LogInfo("圣诞帽模型已创建 · " + shader.name);
            }
            else Logger.LogWarning("未找到圣诞帽材质，保留礼盒玩法");
            context.OnBattleStarted(() =>
            {
                hats?.Reset();
                parcel = new Parcel();
                label = null;
                Show("圣诞邮局开张啦！击杀 25 只拆礼物");
            });
            context.OnBattleEnded(Clear);
            context.OnGameEvent(e =>
            {
                if (e.Kind == GameEventKind.GameOver) { Clear(); return; }
                if (parcel == null || e.Kind != GameEventKind.EnemyKilled || !Solo) return;
                var p = Game.LocalPlayer;
                if (p == null || p.Hp <= 0 || p.MaxHp <= 0) return;
                if (e.IsPersonalKill) hats?.Steal();
                switch (parcel.Kill(Time.time, p.Hp >= p.MaxHp))
                {
                    case Gift.Cocoa:
                        p.Heal(System.Math.Max(1, p.MaxHp / 10));
                        Show("热可可 · 回复 10% 生命，接着刮痧！");
                        break;
                    case Gift.Courier:
                        Show("满血拒收？下一只怪替你签收了！");
                        break;
                    case Gift.Coins:
                        int gold = p.AddGold(25);
                        Show($"快递员已倒地 · 金币 +{gold}");
                        break;
                }
            });
        }

        private void Show(string text)
        {
            shown = Time.time;
            message = text;
        }

        private static void Box(float x, float y, float w, float h, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(new Rect(x,y,w,h), Texture2D.whiteTexture);
        }

        private void OnGUI()
        {
            if (parcel == null || Event.current.type != EventType.Repaint || !Solo) return;
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 17 };
                if (NativeUi.Load()) label.font = NativeUi.Font;
                label.normal.textColor = Color.white;
            }
            var old = GUI.color;
            var matrix = GUI.matrix;
            try
            {
                float s = Screen.height / 900f;
                if (s <= 0) return;
                GUI.matrix = Matrix4x4.Scale(new Vector3(s,s,1));
                float width = Screen.width / s;
                float age = Time.time - shown;
                var gold = new Color(1,.82f,.42f);
                var red = new Color(.84f,.15f,.21f);
                var ice = new Color(.88f,.98f,1,age < 3 ? .9f : .55f);
                for (int i=0; i<36; i++)
                {
                    float x = 9 + i*43%108 + 7*Mathf.Sin(Time.time+i);
                    float y = (i*137 + Time.time*(26+i%5*9)) % 900;
                    if (i%2 == 0) x = width-x;
                    Box(x-3,y,7,1.5f,ice);
                    Box(x,y-3,1.5f,7,ice);
                }
                bool open = age < 4 || parcel.Waiting;
                float w = open ? 388 : 130;
                float left = width-w-18;
                const float top = 258;
                Box(left,top,w,44,new Color(.025f,.17f,.15f,.9f));
                Box(left,top+42,w*parcel.Count/25f,2,gold);
                float lift = age < 1 ? 9*Mathf.Sin(age*Mathf.PI) : 0;
                Box(left+12,top+19,24,15,red);
                Box(left+10,top+13-lift,28,6,red);
                Box(left+21,top+19,5,15,gold);
                Box(left+21,top+13-lift,5,6,gold);
                Box(left+16,top+9-lift,6,4,gold);
                Box(left+25,top+9-lift,6,4,gold);
                GUI.color = gold;
                GUI.Label(new Rect(left+41,top,w-46,42),open ? message :
                    parcel.Count == 25 ? "配送中" : $"{parcel.Count} / 25",label);
                if (hats != null)
                {
                    Box(width-170,top+45,152,32,new Color(.34f,.04f,.07f,.9f));
                    GUI.color = Color.white;
                    GUI.Label(new Rect(width-170,top+45,152,32),$"抢帽 × {hats.Stolen}",label);
                }
            }
            finally { GUI.color = old; GUI.matrix = matrix; }
        }
    }
}
