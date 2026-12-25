using System;
using System.Collections.Generic;
using DBModKit;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace ChristmasPost
{
    internal sealed class Hats : IDisposable
    {
        private sealed class Anchor
        {
            internal Transform root, head;
            internal Renderer body;
            internal float height;
            internal int seen;
        }
        private readonly Dictionary<Component, Anchor> actors = new Dictionary<Component, Anchor>();
        private readonly List<Component> stale = new List<Component>();
        private readonly Material fabric;
        private readonly Mesh cap, cuff;
        private readonly Texture2D palette;
        private int pass;
        private float refresh, last = -1;
        public int Stolen { get; private set; }

        internal Hats(Shader shader)
        {
            // One opaque material for the entire crowd. Bake the folds into the UV palette.
            palette = new Texture2D(16, 2, TextureFormat.RGBA32, false);
            palette.filterMode = FilterMode.Point;
            for (int x=0; x<16; x++)
            {
                float light = .5f + .5f * Mathf.Cos((x-6)*Mathf.PI/8);
                palette.SetPixel(x,0,Color.Lerp(new Color(.54f,.015f,.06f),new Color(1,.14f,.19f),light));
                palette.SetPixel(x,1,Color.Lerp(new Color(.66f,.73f,.84f),new Color(1,.99f,.91f),light));
            }
            palette.Apply(false,true);
            fabric = new Material(shader);
            fabric.SetTexture(fabric.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex",palette);
            cap = Build(true);
            cuff = Build(false);
        }

        // Profile in units of brim radius, with a bent tip and a separate pompom.
        private static Mesh Build(bool top)
        {
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            void Ring(float y, float r, float x, bool white, bool start=false)
            {
                int b = v.Count;
                for (int j=0;j<16;j++)
                {
                    float a = j*Mathf.PI/8;
                    v.Add(new Vector3(x+r*Mathf.Cos(a),y,r*Mathf.Sin(a)));
                    uv.Add(new Vector2((j+.5f)/16,white ? .75f : .25f));
                    if (start) continue;
                    int i=b+j, k=b+(j+1)%16;
                    triangles.AddRange(new[]{i-16,i,k,k,k-16,i-16});
                }
            }
            Ring(-.06f,.68f,0,true,true);
            Ring(0,1,0,true);
            Ring(.22f,1.02f,0,true);
            Ring(.32f,.88f,0,true);
            Ring(.30f,.89f,0,false,true);
            if (top)
            {
                Ring(.80f,.71f,.06f,false);
                Ring(1.19f,.49f,.26f,false);
                Ring(1.46f,.27f,.56f,false);
                Ring(1.51f,.05f,.93f,false);
                Ring(1.04f,.04f,.96f,true,true);
                Ring(1.14f,.22f,.96f,true);
                Ring(1.34f,.27f,.96f,true);
                Ring(1.53f,.19f,.96f,true);
                Ring(1.60f,0,.96f,true);
            }
            else Ring(.88f,.63f,0,false);
            var mesh = new Mesh { name = top ? "Christmas cap" : "Folded brim" };
            mesh.SetVertices(v);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            return mesh;
        }

        internal void Steal()
        {
            Stolen++;
            last = Time.time;
        }

        private void Track(Role role)
        {
            if (role == null || role.Raw == null || !role.IsAlive) return;
            if (!actors.TryGetValue(role.Raw,out var a) || !a.body || !a.body.gameObject.activeInHierarchy || !a.body.enabled)
            {
                var root = role.Raw.transform;
                Renderer body = null;
                foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>())
                    if (r.enabled && (!body || r.bounds.size.y > body.bounds.size.y)) body = r;
                if (!body) body = root.GetComponentInChildren<MeshRenderer>();
                if (!body) return;
                Transform head = null;
                foreach (var t in root.GetComponentsInChildren<Transform>())
                {
                    var bone = t.name;
                    if (bone == "headAttach") { head=t; break; }
                    if (bone == "head" || bone == "Head" || bone == "mixamorig:Head" ||
                        bone == "Bip001-Head" || bone == "DEF-head") head=t;
                }
                float h = head ? (head.position.y-root.position.y)*1.2f : body.bounds.size.y;
                if (h < .15f) h = body.bounds.size.y;
                a = new Anchor { root=root, head=head, body=body, height=Mathf.Clamp(h,.35f,5f) };
                actors[role.Raw]=a;
            }
            a.seen=pass;
        }

        internal void Draw(Player player)
        {
            if (Time.time >= refresh)
            {
                refresh=Time.time+.2f;
                pass++;
                Track(player);
                foreach (var p in Game.Players()) Track(p);
                foreach (var e in player.Enemies()) Track(e);
                stale.Clear();
                foreach (var kv in actors) if (kv.Value.seen!=pass) stale.Add(kv.Key);
                foreach (var key in stale) actors.Remove(key);
            }
            foreach (var kv in actors)
            {
                var a=kv.Value;
                if (!a.root || !a.body || !a.body.enabled || !a.body.gameObject.activeInHierarchy) continue;
                bool mine=kv.Key==player.Raw;
                float r=a.height*.185f;
                var pos=a.head ? a.head.position+Vector3.up*(a.height*.12f)
                    : new Vector3(a.body.bounds.center.x,a.body.bounds.max.y-.28f*r,a.body.bounds.center.z);
                int n=mine ? Math.Min(Stolen,14) : 0;
                float rise=HatStack.Rise(n);
                float pulse=mine ? Mathf.Sin(Mathf.Clamp01((Time.time-last)/.28f)*Mathf.PI) : 0;
                float bend=n/14f*(.85f+.36f*Mathf.Sin(Time.time*3.6f));
                for(int i=0;i<=n;i++)
                {
                    float f=n==0 ? 0 : (float)i/n;
                    var offset=new Vector3(f*f*bend,f*rise*(1+.06f*pulse),0);
                    var scale=new Vector3(1-.12f*f,i==n ? 1 : rise/n/.70f,1-.12f*f);
                    var matrix=Matrix4x4.TRS(pos+r*offset,Quaternion.Euler(0,0,-f*bend*19),scale*r);
                    Graphics.DrawMesh(i==n ? cap : cuff,matrix,fabric,a.body.gameObject.layer,
                        null,0,null,ShadowCastingMode.Off,false,null,LightProbeUsage.Off);
                }
            }
        }

        internal void Reset()
        {
            actors.Clear();
            stale.Clear();
            Stolen=0;
            refresh=0;
            last=-1;
        }
        public void Dispose()
        {
            Reset();
            Object.Destroy(cap);
            Object.Destroy(cuff);
            Object.Destroy(fabric);
            Object.Destroy(palette);
        }
    }
}
