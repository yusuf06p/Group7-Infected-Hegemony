// Efektler: blood_splash.tscn (CPUParticles3D), corpse_fx.gd blood_pool (Decal), iz lekeleri.
// Unity yerleşik çizim hattında Decal yok: zemine/duvara yatırılmış dörtgenlerle çizilir.
using UnityEngine;

namespace Hegemony.Port
{
    public static class PortFX
    {
        static Mesh cube, quad;
        static Material splashMat;

        static Mesh Cube
        {
            get
            {
                if (cube != null) return cube;
                cube = new Mesh { name = "KanKutusu" };
                var v = new Vector3[24]; var t = new int[36];
                Vector3[] n = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
                for (int f = 0; f < 6; f++)
                {
                    Vector3 a = n[f], b = new Vector3(a.y, a.z, a.x), c = Vector3.Cross(a, b);
                    v[f * 4 + 0] = (a - b - c) * 0.5f; v[f * 4 + 1] = (a + b - c) * 0.5f;
                    v[f * 4 + 2] = (a + b + c) * 0.5f; v[f * 4 + 3] = (a - b + c) * 0.5f;
                    int[] idx = { 0, 1, 2, 0, 2, 3 };
                    for (int i = 0; i < 6; i++) t[f * 6 + i] = f * 4 + idx[i];
                }
                cube.vertices = v; cube.triangles = t; cube.RecalculateNormals();
                return cube;
            }
        }

        public static Mesh Quad
        {
            get
            {
                if (quad != null) return quad;
                quad = new Mesh { name = "Dortgen" };
                quad.vertices = new[] { new Vector3(-.5f, -.5f, 0), new Vector3(-.5f, .5f, 0), new Vector3(.5f, .5f, 0), new Vector3(.5f, -.5f, 0) };
                quad.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
                quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                quad.RecalculateNormals();
                return quad;
            }
        }

        // Dominant opaque red sampled from blood_pool.png.
        public static readonly Color Blood = new Color32(130,4,6,255);
        static readonly RaycastHit[] hits = new RaycastHit[12];
        static readonly System.Collections.Generic.List<MeshCollider> surfaces = new System.Collections.Generic.List<MeshCollider>();
        static readonly System.Collections.Generic.Queue<GameObject> marks = new System.Collections.Generic.Queue<GameObject>();
        static Transform deck;
        static DeckRunoff runoff;
        static PortLeaks leaks;
        static Texture2D tread;
        static Texture2D[] splatters;

        public static void BindSurfaces()
        {
            surfaces.Clear();
            marks.Clear();
            var root = GameObject.Find("Servis koridoru");
            bool quarantine=!root;
            if(quarantine)root=GameObject.Find("Karantina • Mimari");
            deck = root ? root.transform : null;
            runoff = null;
            if (!deck) return;
            runoff = deck.GetComponent<DeckRunoff>();
            if (!runoff) runoff = deck.gameObject.AddComponent<DeckRunoff>();
            runoff.origin=quarantine?new Vector3(-2,0,0):Vector3.zero;
            runoff.maskScale=quarantine?new Vector3(.625f,2f/3f,32f/40f):Vector3.one;
            foreach (var filter in deck.GetComponentsInChildren<MeshFilter>())
            {
                if (!filter.sharedMesh || (!quarantine && !filter.sharedMesh.name.StartsWith("Module"))) continue;
                var existing = filter.transform.Find("FX_Surface");
                if (existing && existing.TryGetComponent<MeshCollider>(out var old)) { surfaces.Add(old); continue; }
                // Exclude all physical contacts and gameplay queries. Only explicitly raycast these meshes.
                var child = new GameObject("FX_Surface") { layer = PortPlayer.CORPSE_LAYER };
                child.transform.SetParent(filter.transform,false);
                var collider = child.AddComponent<MeshCollider>();
                collider.excludeLayers = ~0;
                collider.sharedMesh = filter.sharedMesh;
                surfaces.Add(collider);
            }
        }

        public static bool Surface(Vector3 at, Vector3 dir, float length, out RaycastHit best)
        {
            best = default;
            bool found = false;
            RaycastHit fallback = default;
            bool hasFallback = false;
            int count = Physics.RaycastNonAlloc(at,dir,hits,length,PortPlayer.WorldMask,QueryTriggerInteraction.Ignore);
            for (int i=0; i<count; ++i)
            {
                var h = hits[i];
                if (h.distance > length || (PortPlayer.Instance && h.collider == PortPlayer.Instance.body)) continue;
                if (surfaces.Count > 0 && h.transform == deck)
                {
                    if (!hasFallback || h.distance < fallback.distance) fallback = h;
                    hasFallback = true;
                    continue;
                }
                length = h.distance;
                best = h;
                found = true;
            }
            Ray ray = new Ray(at,dir);
            foreach (var surface in surfaces)
            {
                if (!surface || !surface.Raycast(ray,out var panel,length)) continue;
                length = panel.distance;
                best = panel;
                found = true;
            }
            if (!found && hasFallback) { best = fallback; found = true; }
            return found;
        }

        static Texture2D BootTread()
        {
            if (tread) return tread;
            tread = new Texture2D(16,32,TextureFormat.RGBA32,false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[16*32];
            for(int y=0; y<32; ++y)
            for(int x=0; x<16; ++x)
            {
                float d = Mathf.Abs(x-7.5f);
                float width = y<2 ? 4 : y<10 ? 6 : y<14 ? 3 : y<27 ? 7 : 7-(y-27);
                if(d>width || (y>=9 && y<12) || (y+(int)d/2)%4==0 || (x*31+y*13)%17==0) continue;
                pixels[y*16+x] = new Color32(255,255,255,(byte)(d>width-2?250:175));
            }
            tread.SetPixels32(pixels);
            tread.Apply(false,true);
            return tread;
        }

        public static void Print(RaycastHit hit, Vector3 forward, int side, float strength)
        {
            Color c = Blood;
            c.a = .12f + strength*.85f;
            var go = Stain("Bot izi",hit.point,hit.normal,0,new Vector2(.34f,.64f),c,BootTread());
            go.transform.rotation = Quaternion.LookRotation(-hit.normal,Vector3.ProjectOnPlane(forward,hit.normal))
                * Quaternion.Euler(0,0,side*6);
            Object.Destroy(go,16f);
        }

        static Texture2D PixelSplatter()
        {
            if (splatters == null)
            {
                splatters = new Texture2D[8];
                var rng = new System.Random(1337);
                for (int k = 0; k < splatters.Length; ++k)
                {
                    const int S = 32;
                    var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                    var px = new Color32[S * S];
                    void Dab(int cx, int cy, int rad, byte a)
                    {
                        for (int j = -rad; j <= rad; ++j)
                        for (int i = -rad; i <= rad; ++i)
                        {
                            if (i * i + j * j > rad * rad) continue;
                            int x = cx + i, y = cy + j;
                            if (x < 0 || x >= S || y < 0 || y >= S) continue;
                            int idx = y * S + x;
                            if (px[idx].a >= a) continue;
                            px[idx] = new Color32(130, 4, 6, a);
                        }
                    }
                    int c = S / 2;
                    Dab(c, c, 4, 245);
                    for (int i = 0; i < 24; ++i)
                    {
                        float ang = (float)(rng.NextDouble() * 6.2831853);
                        float reach = (float)(0.15 + rng.NextDouble() * (i % 5 == 0 ? 1.15 : 0.7));
                        int rad = reach > 0.8f ? 0 : rng.Next(1, 3);
                        byte a = (byte)rng.Next(165, 250);
                        Dab(c + Mathf.RoundToInt(Mathf.Cos(ang) * reach * 9f),
                            c + Mathf.RoundToInt(Mathf.Sin(ang) * reach * 9f), rad, a);
                    }
                    tex.SetPixels32(px);
                    tex.Apply(false, true);
                    splatters[k] = tex;
                }
            }
            return splatters[Random.Range(0, splatters.Length)];
        }

        public static void Spot(Vector3 pos,Vector3 normal,float size)
        {
            if (runoff && runoff.Covers(pos)) { runoff.Paint(pos,size); return; }
            GameObject go;
            if (Mathf.Abs(normal.y) <= 0.55f && size >= 0.28f)
                go = WallDrip.Spawn(pos, normal, size);
            else
                go = Stain("Sıçrama", pos, normal, Random.Range(0f, 6.28f), new Vector2(size, size * Random.Range(.75f, 1.25f)), Color.white, PixelSplatter());
            if (marks.Count >= 180)
            {
                var oldest = marks.Dequeue();
                if (oldest) Object.Destroy(oldest);
            }
            marks.Enqueue(go);
            if (normal.y > .55f) Object.Destroy(go,32f);
        }

        public static void CeilingLeak(Vector3 from,Vector3 to,float delay)
        {
            if (!leaks)
            {
                var host = new GameObject("PortLeaks");
                leaks = host.AddComponent<PortLeaks>();
            }
            leaks.Add(from, to, delay);
        }

        public static void BloodSplash(Vector3 at, bool lethal, int shells)
        {
            if(lethal && HelmetHud.Active)HelmetHud.Instance.SplashGlass(at,shells);
            var go = new GameObject("BloodSplash");
            go.transform.position = at;
            go.AddComponent<PortSplash>().Init(lethal, shells);
            Object.Destroy(go,8f);
        }
        static Material splash;
        public static Material SplashMaterial
        {
            get
            {
                if (splash == null)
                {
                    splash = new Material(Resources.Load<Material>("Port/PortSprite"));
                    splash.mainTexture = Texture2D.whiteTexture;
                    splash.color = Blood;
                }
                return splash;
            }
        }
        public static Mesh SplashCube { get { return Cube; } }

        // Düz leke: zemine ya da duvara yapışık dörtgen (Godot Decal karşılığı)
        public static GameObject Stain(string name, Vector3 pos, Vector3 normal, float spin, Vector2 size, Color tint, Texture texture = null)
        {
            var go = new GameObject(name);
            go.transform.position = pos + normal * 0.012f;
            Vector3 hint = Mathf.Abs(normal.y) > 0.9f ? Vector3.forward : Vector3.up;
            go.transform.rotation = Quaternion.LookRotation(-normal, hint) * Quaternion.Euler(0, 0, spin * Mathf.Rad2Deg);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            go.AddComponent<MeshFilter>().sharedMesh = Quad;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Resources.Load<Material>("Port/PortDecal");
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var b = new MaterialPropertyBlock();
            b.SetTexture("_MainTex", texture ? texture : PortData.Tex("blood_pool"));
            b.SetColor("_Color", tint);
            mr.SetPropertyBlock(b);
            return go;
        }

        // corpse_fx.gd blood_pool: cesedin altında yavaşça büyüyen kan gölü
        public static void BloodPool(Vector3 ground, float size = 1.6f, float growTime = 2.5f)
        {
            var go = Stain("KanGolu", ground, Vector3.up, Random.value * Mathf.PI * 2f, new Vector2(size, size), Color.white);
            var g = go.AddComponent<PortGrow>();
            g.full = go.transform.localScale;
            g.time = growTime;
        }
    }

    // Evrensel piksel-art duvar kanı ve yerçekimiyle akma animasyonu (tüm oda ve arenalar için).
    public sealed class WallDrip : MonoBehaviour
    {
        const int Density = 32;
        Texture2D tex;
        Color32[] pixels;
        int w, h;
        bool dirty;
        float nextTick;
        static int seedSeq;
        readonly System.Random rng = new System.Random(System.Environment.TickCount ^ (++seedSeq * 7919));

        struct Stream
        {
            public int x, y, top, limit;
            public float next;
        }
        Stream[] streams;

        static float Between(System.Random r, float a, float b) => Mathf.Lerp(a, b, (float)r.NextDouble());

        public static GameObject Spawn(Vector3 pos, Vector3 normal, float size)
        {
            Vector3 wallUp = Vector3.ProjectOnPlane(Vector3.up, normal);
            if (wallUp.sqrMagnitude < 1e-4f) wallUp = Vector3.up;
            wallUp.Normalize();

            float maxDrop = 1.35f;
            if (PortFX.Surface(pos + normal * 0.05f, Vector3.down, maxDrop + 0.1f, out var floorHit))
                maxDrop = Mathf.Max(0.22f, floorHit.distance - 0.03f);

            float worldW = Mathf.Clamp(size * 1.15f, 0.35f, 1.1f);
            float topHalf = worldW * 0.5f;
            float bottomHalf = Mathf.Max(topHalf, Mathf.Min(maxDrop, Random.Range(0.45f, 1.35f)));
            float worldH = topHalf + bottomHalf;

            var go = new GameObject("DuvarKani");
            go.transform.position = pos + normal * 0.014f + wallUp * ((topHalf - bottomHalf) * 0.5f);
            go.transform.rotation = Quaternion.LookRotation(-normal, wallUp);
            go.transform.localScale = new Vector3(worldW, worldH, 1f);
            go.AddComponent<MeshFilter>().sharedMesh = PortFX.Quad;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Resources.Load<Material>("Port/PortDecal");
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var drip = go.AddComponent<WallDrip>();
            drip.Init(mr, worldW, worldH, bottomHalf, size);
            return go;
        }

        void Init(MeshRenderer mr, float worldW, float worldH, float bottomHalf, float size)
        {
            w = Mathf.Clamp(Mathf.RoundToInt(worldW * Density), 16, 40);
            h = Mathf.Clamp(Mathf.RoundToInt(worldH * Density), 24, 64);
            pixels = new Color32[w * h];
            tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "WallDrip",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            int cx = w / 2;
            int cy = Mathf.Clamp(Mathf.RoundToInt((bottomHalf / worldH) * (h - 1)), 4, h - 4);
            int r = Mathf.Max(2, Mathf.RoundToInt(size * Density * 0.42f));
            Dab(cx, cy, Mathf.Max(1, r / 2), 248);
            for (int i = 0; i < r * 4; ++i)
            {
                float a = Between(rng, 0f, 6.2831853f);
                float reach = Between(rng, 0.12f, i % 5 == 0 ? 1.4f : 0.85f);
                int rad = reach > 0.82f ? 0 : rng.Next(1, Mathf.Max(2, r / 2));
                Dab(cx + Mathf.RoundToInt(Mathf.Cos(a) * reach * r),
                    cy + Mathf.RoundToInt(Mathf.Sin(a) * reach * r * 0.76f),
                    rad, (byte)rng.Next(162, 252));
            }

            int count = r >= 7 ? 2 : 1;
            streams = new Stream[count];
            for (int i = 0; i < count; ++i)
            {
                int tx = Mathf.Clamp(cx + (i == 0 ? 0 : rng.Next(-r / 2, r / 2 + 1)), 1, w - 2);
                int dropPx = rng.Next(Mathf.Max(6, cy / 3), Mathf.Max(8, cy - 1));
                streams[i] = new Stream
                {
                    x = tx,
                    y = cy,
                    top = cy,
                    limit = Mathf.Max(1, cy - dropPx),
                    next = Time.time + Between(rng, 0.12f, 0.65f)
                };
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);

            var block = new MaterialPropertyBlock();
            block.SetTexture("_MainTex", tex);
            block.SetColor("_Color", Color.white);
            mr.SetPropertyBlock(block);
        }

        void Dab(int cx, int cy, int rad, byte a)
        {
            for (int j = -rad; j <= rad; ++j)
            for (int i = -rad; i <= rad; ++i)
            {
                if (i * i + j * j > rad * rad) continue;
                int x = cx + i, y = cy + j;
                if (x < 0 || x >= w || y < 0 || y >= h) continue;
                int idx = y * w + x;
                if (pixels[idx].a >= a) continue;
                pixels[idx] = new Color32(130, 4, 6, a);
                dirty = true;
            }
        }

        void LateUpdate()
        {
            if (streams == null || Time.time < nextTick) return;
            float now = Time.time;
            nextTick = now + 0.05f;
            for (int i = 0; i < streams.Length; ++i)
            {
                ref var s = ref streams[i];
                if (now < s.next) continue;
                if (s.y <= s.limit)
                {
                    // Koyu izi koruyup bir süre sonra aynı hattan tekrar ıslatarak akıt.
                    dirty = true;
                    s.y = s.top;
                    s.next = now + Between(rng, 2.2f, 6.8f);
                    s.limit = Mathf.Max(1, s.limit - rng.Next(2, 8));
                    continue;
                }
                --s.y;
                dirty = true;
                Dab(s.x, s.y, 0, (byte)rng.Next(175, 215));
                if (rng.Next(9) == 0) Dab(s.x, s.y, 1, 150);
                s.next = now + (rng.Next(12) == 0 ? Between(rng, 0.22f, 0.55f) : Between(rng, 0.055f, 0.12f));
            }
            if (!dirty) return;
            // Hareket eden damla ucunu parlak kırmızı çiz, sonra eski koyu tona döndür.
            var savedIdx = new int[streams.Length];
            var savedCol = new Color32[streams.Length];
            int saved = 0;
            for (int i = 0; i < streams.Length; ++i)
            {
                var s = streams[i];
                if (s.y >= s.top || s.y < 0 || s.y >= h || s.x < 0 || s.x >= w) continue;
                int idx = s.y * w + s.x;
                savedIdx[saved] = idx;
                savedCol[saved] = pixels[idx];
                pixels[idx] = new Color32(195, 16, 18, 255);
                saved++;
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            for (int i = 0; i < saved; ++i) pixels[savedIdx[i]] = savedCol[i];
            dirty = false;
        }

        void OnDestroy()
        {
            if (tex) Destroy(tex);
        }
    }

    // Evrensel tavandan kan damlaması (tüm oda ve sahnelerde çalışır).
    public sealed class PortLeaks : MonoBehaviour
    {
        sealed class Leak
        {
            public Vector3 start, end;
            public float next, duration;
            public bool landed;
        }
        readonly System.Collections.Generic.List<Leak> leaks = new System.Collections.Generic.List<Leak>();
        static int seedSeq;
        readonly System.Random rng = new System.Random(System.Environment.TickCount ^ (++seedSeq * 7919));
        float Between(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());

        public void Add(Vector3 from, Vector3 to, float delay)
        {
            if (leaks.Count >= 48) leaks.RemoveAt(0);
            if (leaks.Exists(l => (l.start - from).sqrMagnitude < 0.55f * 0.55f)) return;
            leaks.Add(new Leak
            {
                start = from,
                end = to,
                next = Time.time + delay + Between(0.35f, 1.2f),
                duration = Mathf.Sqrt(2f * Vector3.Distance(from, to) / 9.81f)
            });
        }

        void LateUpdate()
        {
            float now = Time.time;
            for (int i = 0; i < leaks.Count; ++i)
            {
                var l = leaks[i];
                if (now < l.next) continue;
                float u = (now - l.next) / Mathf.Max(0.05f, l.duration);
                if (u >= 1f)
                {
                    if (!l.landed) { PortFX.Spot(l.end, Vector3.up, 0.18f); l.landed = true; }
                    l.next = now + Between(1.7f, 6.3f);
                    continue;
                }
                var pos = Vector3.Lerp(l.start, l.end, u * u);
                Graphics.DrawMesh(PortFX.SplashCube, Matrix4x4.TRS(pos, Quaternion.identity,
                    new Vector3(0.032f, 0.036f + 0.056f * u, 0.032f)), PortFX.SplashMaterial, 0);
            }
        }
    }

    // One world-space mask for both walls, overhead surfaces and the floor.
    // The four bands and texel density match Servis.shader.
    public sealed class DeckRunoff : MonoBehaviour
    {
        const int W=1024, H=576, Density=32;
        readonly byte[] pixels = new byte[W*H];
        readonly System.Collections.Generic.Dictionary<int,byte> tips = new System.Collections.Generic.Dictionary<int,byte>();
        Texture2D mask;
        bool dirty;
        float nextTick;
        static int seedSeq;
        readonly System.Random rng = new System.Random(System.Environment.TickCount ^ (++seedSeq * 7919));
        sealed class Stream
        {
            public int x,y,top,bottom,limit;
            public float next;
        }
        sealed class Leak
        {
            public Vector3 start,end;
            public float next,duration;
            public bool landed;
        }
        readonly System.Collections.Generic.List<Stream> streams = new System.Collections.Generic.List<Stream>();
        readonly System.Collections.Generic.List<Leak> leaks = new System.Collections.Generic.List<Leak>();

        void Awake()
        {
            mask = new Texture2D(W,H,TextureFormat.R8,false,true) {
                name="Corridor surface stains", filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp };
            mask.LoadRawTextureData(pixels);
            mask.Apply(false,false);
            Shader.SetGlobalTexture("_DeckBlood",mask);
            Shader.SetGlobalFloat("_DeckBloodOn",1);
        }
        void OnDestroy()
        {
            Shader.SetGlobalFloat("_DeckBloodOn",0);
            if(mask) Destroy(mask);
        }
        float Between(float a,float b) => Mathf.Lerp(a,b,(float)rng.NextDouble());
        void Dab(int x,int y,int band,int radius,int value)
        {
            int lo=band<256?128:160;
            for(int j=-radius;j<=radius;j++)
            for(int i=-radius;i<=radius;i++)
            {
                if (i*i+j*j>radius*radius || x+i<0 || x+i>=W || y+j<band || y+j>=band+lo) continue;
                int index=(y+j)*W+x+i;
                if(pixels[index]>=value)continue;
                pixels[index]=(byte)value;
                dirty=true;
            }
        }

        public Vector3 origin;
        public Vector3 maskScale=Vector3.one;
        public bool Covers(Vector3 point) => point.z>=origin.z && (point.z-origin.z)*maskScale.z<32 && Mathf.Abs(point.x-origin.x)*maskScale.x<2.5f;
        public void Paint(Vector3 p, float size)
        {
            if(!Covers(p))return;
            p=Vector3.Scale(p-origin,maskScale);
            int x=Mathf.FloorToInt(p.z*Density);
            bool roof=p.y>2.65f && Mathf.Abs(p.x)<1.87f;
            bool floor=p.y<.16f;
            bool wall=!roof && !floor;
            int band=floor?416:roof?256:p.x<0?0:128;
            int y=band+Mathf.FloorToInt((wall?p.y:p.x+2.5f)*Density);
            int r=Mathf.Max(1,Mathf.RoundToInt(size*Density*.42f));
            Dab(x,y,band,Mathf.Max(1,r/2),248);
            for (int i=0;i<r*4;i++)
            {
                float a=Between(0,6.283f);
                float reach=Between(.12f,i%5==0?1.55f:.89f);
                int radius=reach>.85f?0:rng.Next(1,Mathf.Max(2,r/2));
                Dab(x+Mathf.RoundToInt(Mathf.Cos(a)*reach*r),y+Mathf.RoundToInt(Mathf.Sin(a)*reach*r*.76f),
                    band,radius,rng.Next(162,256));
            }
            if(!wall || size<.29f)return;
            for(int i=0;i<(r>=8?2:1);i++)
            {
                int tx=Mathf.Clamp(x+(i==0?0:r/3),1,W-2);
                if(streams.Exists(s=>s.bottom==band && System.Math.Abs(s.x-tx)<2 && System.Math.Abs(s.top-y)<10))continue;
                streams.Add(new Stream {x=tx,y=y,top=y,bottom=band,limit=Mathf.Max(band+1,y-rng.Next(12,51)),
                    next=Time.time+Between(.12f,.7f)});
            }
        }

        public void LeakAt(Vector3 from,Vector3 to,float delay)
        {
            if(leaks.Exists(l=>(l.start-from).sqrMagnitude<.55f*.55f))return;
            leaks.Add(new Leak {start=from,end=to,next=Time.time+delay+Between(.35f,1.2f),
                duration=Mathf.Sqrt(2f*Vector3.Distance(from,to)/9.81f)});
        }

        void Advance(Stream s,float now)
        {
            if(now<s.next)return;
            if(s.y<=s.limit)
            {
                // Re-wet the same track after a pause, leaving its dark base in the mask.
                dirty=true;
                s.y=s.top;
                s.next=now+Between(2,7);
                s.limit=Mathf.Max(s.bottom+1,s.limit-rng.Next(2,10));
                return;
            }
            --s.y;
            dirty=true;
            Dab(s.x,s.y,s.bottom,0,rng.Next(175,211));
            if(rng.Next(9)==0)Dab(s.x,s.y,s.bottom,1,153);
            s.next=now+(rng.Next(12)==0?Between(.22f,.57f):Between(.055f,.12f));
        }

        void LateUpdate()
        {
            float now=Time.time;
            if(now>=nextTick)
            {
                nextTick=now+.05f;
                foreach(var s in streams)Advance(s,now);
                if(dirty)
                {
                    // Highlight the moving tip on the GPU, keeping the darker track underneath.
                    foreach(var s in streams)
                    {
                        if(s.y>=s.top || s.x<0 || s.x>=W || s.y>=s.bottom+128)continue;
                        int index=s.y*W+s.x;
                        if(!tips.ContainsKey(index))tips.Add(index,pixels[index]);
                        pixels[index]=255;
                    }
                    mask.LoadRawTextureData(pixels);
                    mask.Apply(false,false);
                    foreach(var tip in tips)pixels[tip.Key]=tip.Value;
                    tips.Clear();
                    dirty=false;
                }
            }
            foreach(var l in leaks)
            {
                if(now<l.next)continue;
                float u=(now-l.next)/l.duration;
                if(u>=1f)
                {
                    if(!l.landed) { Paint(l.end,.18f); l.landed=true; }
                    l.next=now+Between(1.7f,6.3f);
                    continue;
                }
                var pos=Vector3.Lerp(l.start,l.end,u*u);
                Graphics.DrawMesh(PortFX.SplashCube,Matrix4x4.TRS(pos,Quaternion.identity,
                    new Vector3(.032f,.036f+.056f*u,.032f)),PortFX.SplashMaterial,0);
            }
        }
    }

    public sealed class SuitSteps
    {
        readonly PortPlayer player;
        readonly AudioSource boots, wet;
        readonly AudioClip[] metal = new AudioClip[3], liquid = new AudioClip[3];
        int foot = 1, remaining, variant;
        float stopped, expiry, lastStep = -1;
        bool inPool;
        public float Phase { get; private set; }

        public SuitSteps(PortPlayer owner)
        {
            player = owner;
            boots = owner.gameObject.AddComponent<AudioSource>();
            wet = owner.gameObject.AddComponent<AudioSource>();
            boots.playOnAwake = wet.playOnAwake = false;
            for (int i=0; i<3; ++i)
            {
                metal[i] = Resources.Load<AudioClip>("Port/snd/SuitStep"+i);
                liquid[i] = Resources.Load<AudioClip>("Port/snd/WetStep"+i);
            }
            Phase = .73f;
        }

        public void SetPitch(float k) { boots.pitch = wet.pitch = k; }

        bool NearBody(Vector3 feet)
        {
            foreach (var t in PortPlayer.Targets)
            {
                if (!t.IsCorpse || t.Hitbox == null) continue;
                Vector3 d = t.Hitbox.ToWorld(Vector3.up * t.Hitbox.groundY) - feet;
                if (Mathf.Abs(d.y) > .7f) continue;
                d.y = 0;
                if (d.sqrMagnitude < 1.15f * 1.15f) return true;
            }
            return false;
        }

        public void Advance(Vector3 travel, bool grounded, float dt, float rate, float speed)
        {
            if (dt <= 0) return;
            float distance = travel.magnitude;
            if (!grounded || distance < .08f * dt)
            {
                stopped += dt;
                if (stopped > .18f) Phase = .73f;
                if (!grounded) inPool = false;
                return;
            }
            stopped = 0;
            var feet = player.body.bounds.center - Vector3.up * player.body.bounds.extents.y;
            bool inside = NearBody(feet);
            bool entered = inside && !inPool;
            inPool = inside;
            Phase += Mathf.Min(distance * rate / speed, 4.1f * dt);
            bool step = Phase >= 1;
            if (step) Phase -= 1;
            if (entered)
            {
                if (liquid[variant]) wet.PlayOneShot(liquid[variant], .72f);
                remaining = 6;
                expiry = Time.time + 4;
                if (Time.time - lastStep > .15f) { step = true; Phase = 0; }
            }
            if (!step) return;
            lastStep = Time.time;
            variant = (variant + Random.Range(1,3)) % 3;
            if (metal[variant]) boots.PlayOneShot(metal[variant], inside ? .4f : .65f);
            foot = -foot;
            if (inside)
            {
                if (!entered && liquid[variant]) wet.PlayOneShot(liquid[variant], .68f);
                remaining = 6;
                expiry = Time.time + 4;
                return;
            }
            if (remaining <= 0 || Time.time > expiry) return;
            Vector3 forward = travel.normalized;
            Vector3 origin = feet + Vector3.Cross(Vector3.up,forward) * (.205f*foot) + Vector3.up*.36f;
            if (PortFX.Surface(origin,Vector3.down, .85f,out var hit) && hit.normal.y > .6f)
            {
                PortFX.Print(hit,forward,foot,remaining/6f);
                remaining--;
            }
        }
    }
    public class PortSplash : MonoBehaviour
    {
        struct Drop
        {
            public Vector3 from, to, normal;
            public float duration, size, mark;
            public bool done;
        }
        Drop[] drops;
        float age;
        int count;

        public void Init(bool lethal, int shells)
        {
            int spray = (lethal ? 36 : 16) + shells * 9;
            int ceiling = shells >= 2 ? 2*shells : lethal ? 2 : 1;
            drops = new Drop[spray];
            Vector3 origin = transform.position;
            float scale = (lethal ? 1.25f : .8f) + .25f*shells;
            // Direct part of the spray to each side and part onto the ceiling.
            for (int i=0; i<spray; ++i)
            {
                bool up = i<ceiling;
                int lateral = i-ceiling;
                bool wall = lateral >= 0 && lateral < 2*(1+shells+(lethal?1:0));
                Vector3 dir = Random.onUnitSphere;
                if (up) dir = new Vector3(Random.Range(-.38f,.38f),1,Random.Range(-.45f,.45f)).normalized;
                else if (wall) dir = new Vector3(lateral%2==0 ? 1 : -1,Random.Range(-.19f,.34f),Random.Range(-.5f,.5f)).normalized;
                float range = up ? 6.5f : wall ? 5.5f : Random.Range(1.5f,3.4f)*scale;
                bool contact = PortFX.Surface(origin,dir,range,out var hit);
                Vector3 end = contact ? hit.point : origin+dir*range;
                float travel = Vector3.Distance(origin,end)/Random.Range(10f,18f);
                drops[count++] = new Drop {
                    from=origin, to=end, normal=hit.normal, duration=Mathf.Max(.025f,travel),
                    size=Random.Range(.012f,.031f)*scale,
                    mark=contact && (up || wall || i%7==0) ? Random.Range(wall ? .32f : .13f,wall ? .57f : .42f)*scale : 0
                };
                if (!contact || hit.normal.y>-.4f || end.y<2.65f || drops[count-1].mark<=0) continue;
                Vector3 top = end + Vector3.down*.035f;
                if (!PortFX.Surface(top,Vector3.down,8f,out var floor)) continue;
                PortFX.CeilingLeak(top,floor.point,travel);
            }
        }

        void Update()
        {
            age += Time.deltaTime;
            bool active = false;
            for (int i=0;i<count;i++)
            {
                ref Drop d = ref drops[i];
                if (d.done) continue;
                active = true;
                float t = age/d.duration;
                if (t>=1)
                {
                    if (d.mark>0) PortFX.Spot(d.to,d.normal,d.mark);
                    d.done = true;
                    continue;
                }
                Vector3 pos = Vector3.Lerp(d.from,d.to,t);
                Vector3 size = Vector3.one*d.size;
                Graphics.DrawMesh(PortFX.SplashCube,Matrix4x4.TRS(pos,Quaternion.identity,size),PortFX.SplashMaterial,0);
            }
            if (!active) Destroy(gameObject);
        }
    }
    // Tween: ölçek 0,15 -> 1, EASE_OUT + TRANS_CUBIC
    public class PortGrow : MonoBehaviour
    {
        public Vector3 full;
        public float time = 2.5f;
        float t;
        void Start() { Apply(); }
        void Update() { t += Time.deltaTime; Apply(); if (t >= time) enabled = false; }
        void Apply()
        {
            float k = Mathf.Lerp(0.15f, 1f, G.CubicOut(Mathf.Clamp01(t / time)));
            transform.localScale = new Vector3(full.x * k, full.y * k, 1f);
        }
    }
}
