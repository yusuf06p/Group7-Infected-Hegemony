// Kan efekti: piksel patlama kareleri + yerçekimli damlalar + yüzey izleri + yaralıdan damlama.
// Büyüklüğü hasar belirler. Ayarlar: balance.json "blood", "bloodMarks".
using System.Collections.Generic;
using UnityEngine;

namespace Hegemony.Port
{
    // Patlama kareleri açılışta bir kez çizilir. Üç boy, üçer çeşit, sekizer kare; piksel boyu hep aynı.
    static class BloodSheet
    {
        public const int Frames = 8, Kinds = 3, W = 512, H = 512;
        public const float Pixel = 1f / 38f;
        public static readonly int[] Cell = { 28, 44, 64 };
        static readonly int[] top = { 0, 84, 216 };
        public static readonly Color32 Bright = new Color32(180, 13, 15, 255), Mid = new Color32(152, 7, 10, 255),
            Base = PortFX.Blood, Dark = new Color32(78, 3, 6, 255);
        static Texture2D tex;
        static Material mat, amberMat;
        // Kan tonunu aynı koyuluk sırasıyla Öz rengine çevirir. Şekil, saydamlık ve akış aynı kalır.
        static readonly int[] red = { 0, 42, 78, 104, 130, 152, 182, 206, 232 };
        static readonly Color32[] gold = {
            new Color32(0, 0, 0, 255), new Color32(64, 25, 3, 255), new Color32(120, 53, 5, 255), new Color32(163, 79, 7, 255),
            new Color32(208, 111, 12, 255), new Color32(229, 131, 18, 255), new Color32(247, 160, 34, 255),
            new Color32(255, 178, 54, 255), new Color32(255, 208, 104, 255) };
        internal static Color32 Amber(Color32 c)
        {
            if (c.a == 0 || c.g > 140) return c;      // düz beyaz köşe kendi rengini damladan alır
            int i = 1;
            while (i < red.Length - 1 && c.r > red[i]) i++;
            var t = Color32.Lerp(gold[i - 1], gold[i], Mathf.InverseLerp(red[i - 1], red[i], c.r));
            t.a = c.a;
            return t;
        }
        internal static Material AmberMat {
            get {
                if(!amberMat){
                    amberMat=new Material(Mat);
                    amberMat.mainTexture=Sheet(true);
                }
                return amberMat;
            }
        }

        public static Material Mat
        {
            get
            {
                if (mat) return mat;
                mat = new Material(Resources.Load<Material>("Port/PortSprite"));
                mat.mainTexture = Sheet();
                mat.color = Color.white;
                return mat;
            }
        }

        public static Rect Frame(int size, int kind, int frame)
        {
            int c = Cell[size];
            return new Rect((float)(frame * c) / W, (float)(top[size] + kind * c) / H, (float)c / W, (float)c / H);
        }
        // Damlalar için düz beyaz köşe; rengi köşe rengi verir.
        public static readonly Vector2 White = new Vector2(508f / W, 508f / H);

        // Açılışta çizilir ki ilk vuruşta takılma olmasın.
        public static void Warm() { var m = Mat; }

        static Texture2D Sheet(bool amber=false)
        {
            if (!amber && tex) return tex;
            var px = new Color32[W * H];
            for (int j = 504; j < 512; j++) for (int i = 504; i < 512; i++) px[j * W + i] = new Color32(255, 255, 255, 255);
            for (int s = 0; s < 3; s++) for (int k = 0; k < Kinds; k++) Draw(px, s, k);
            if(amber)for(int i=0;i<px.Length;i++)px[i]=Amber(px[i]);
            var sheet = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = amber?"Öz":"KanPatlama", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            sheet.SetPixels32(px);
            sheet.Apply(false, true);
            if(!amber)tex=sheet;
            return sheet;
        }

        static void Draw(Color32[] px, int size, int kind)
        {
            int c = Cell[size];
            float half = c * .5f;
            var rng = new System.Random(911 + size * 37 + kind * 101);
            float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }
            int n = 14 + size * 9;
            var ang = new float[n]; var speed = new float[n]; var fat = new float[n]; var die = new float[n];
            for (int i = 0; i < n; i++)
            {
                // Kollar eşit dağılmaz: birkaç uzun fışkırma, arada kısa saçak.
                ang[i] = i * 6.2832f / n + R(-.32f, .32f);
                bool jet = i % 4 == kind % 4;
                speed[i] = half * (jet ? R(.78f, .98f) : R(.34f, .72f));
                fat[i] = jet ? R(1.1f, 1.8f) + size * .4f : R(.5f, 1.1f) + size * .2f;
                die[i] = jet ? R(.75f, 1f) : R(.5f, .85f);
            }
            var lump = new float[10];   // çekirdek yuvarlak değil, üst üste topaklar
            for (int i = 0; i < lump.Length; i++) lump[i] = R(-1.15f, 1.15f);
            var solid = new bool[c * c]; var hot = new bool[c * c];
            for (int f = 0; f < Frames; f++)
            {
                System.Array.Clear(solid, 0, solid.Length); System.Array.Clear(hot, 0, hot.Length);
                float t = (f + .6f) / Frames, open = 1f - Mathf.Pow(1f - t, 3.6f), drop = t * t * half * .55f;
                void Dab(float x, float y, float r, bool light)
                {
                    int lo = Mathf.FloorToInt(-r), hi = Mathf.CeilToInt(r);
                    for (int j = lo; j <= hi; j++) for (int i = lo; i <= hi; i++)
                    {
                        if (i * i + j * j > r * r + .3f) continue;
                        int a = Mathf.RoundToInt(half + x) + i, b = Mathf.RoundToInt(half + y) + j;
                        if (a < 1 || b < 1 || a >= c - 1 || b >= c - 1) continue;
                        solid[b * c + a] = true;
                        if (light) hot[b * c + a] = true;
                    }
                }
                // Çekirdek: ilk karelerde dolu, sonra delinip dağılır.
                float core = half * (f == 0 ? .13f : f == 1 ? .17f : Mathf.Max(0, .17f - f * .03f));
                if (core > .6f)
                    for (int i = 0; i < 5; i++)
                        Dab(core * lump[i * 2], core * lump[i * 2 + 1] - drop * .4f, core * (.5f + .12f * i), i == 1 && f < 3);
                for (int i = 0; i < n; i++)
                {
                    if (t > die[i]) continue;
                    float cos = Mathf.Cos(ang[i]), sin = Mathf.Sin(ang[i]);
                    float head = speed[i] * open, tail = head * Mathf.Clamp01(f < 2 ? .08f : t * 1.1f);
                    float w = fat[i] * (1f - .55f * t / die[i]);
                    int steps = Mathf.Max(1, Mathf.CeilToInt(head - tail));
                    for (int s = 0; s <= steps; s++)
                    {
                        float k = (float)s / steps, d = Mathf.Lerp(tail, head, k);
                        // Geç karelerde kol kopuk damlalara ayrılır.
                        if (f >= 4 && ((s + i) % 4 == 1 || (s + i) % 4 == 2)) continue;
                        Dab(cos * d, sin * d - drop * (d / half), w * (f < 3 ? 1.1f - .85f * k : .45f + .55f * k), f < 3 && k > .3f && i % 3 == 0);
                    }
                }
                int ox = f * c, oy = top[size] + kind * c;
                for (int j = 0; j < c; j++) for (int i = 0; i < c; i++)
                {
                    int q = j * c + i;
                    if (!solid[q]) continue;
                    bool under = j == 0 || !solid[q - c], over = j == c - 1 || !solid[q + c];
                    bool side = i == c - 1 || !solid[q + 1];
                    Color32 col = under || (side && f > 2) ? Dark : hot[q] ? Bright : over ? Mid : Base;
                    px[(oy + j) * W + ox + i] = col;
                }
            }
        }
    }

    public class PortSplash : MonoBehaviour
    {
        struct Drop
        {
            public Vector3 speed, end, normal;
            public float life, start, size, mark;
            public Color32 tint;
            public bool done, leaks;
            public Vector3 below;
        }
        struct Burst { public Vector3 at; public int size, kind; public float start, rate; public bool flip; }

        const float Gravity = 11.5f;
        Drop[] drops;
        Burst[] bursts;
        float age;
        Transform body;          // patlama koşan düşmanla birlikte gider
        Vector3 bodyStart;
        Sprite3DView skin;       // duvar dibinde öne alınan resmin arkasında kalmasın
        Mesh mesh;
        static readonly List<Vector3> verts = new List<Vector3>();
        static readonly List<Vector2> uvs = new List<Vector2>();
        static readonly List<Color32> tints = new List<Color32>();
        static readonly List<int> tris = new List<int>();

        // power: 1 = tabanca gövde vuruşu. wound: vuruştan sonra kaybedilmiş can oranı (0..1).
        bool amber;
        public void Init(bool lethal, int shells, float power, float wound, Transform who = null,bool essence=false)
        {
            amber=essence;
            body = who;
            if (who) { bodyStart = who.position; skin = who.GetComponentInChildren<Sprite3DView>(); }
            Vector3 origin = transform.position;
            var cam = PortPlayer.Instance ? PortPlayer.Instance.cam.transform : null;
            Vector3 shot = cam ? origin - cam.position : Vector3.forward;
            shot = shot.sqrMagnitude > .01f ? shot.normalized : Vector3.forward;
            Vector3 flat = new Vector3(shot.x, 0, shot.z);
            flat = flat.sqrMagnitude > .001f ? flat.normalized : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, flat);
            float much = Mathf.Max(.2f, Balance.Now.blood);
            float force = power * (1f + .8f * wound);

            // --- patlama kareleri
            int size = force < .85f ? 0 : force < 3f ? 1 : 2;
            if (lethal && size < 2) size++;
            int count = 1 + (force >= 1.55f ? 1 : 0) + (force >= 4f || lethal ? 1 : 0) + (shells >= 2 ? shells - 1 : 0);
            bursts = new Burst[count];
            Vector3 front = origin - flat * .2f;
            for (int i = 0; i < count; i++)
            {
                float reach = .1f + .13f * size;
                bursts[i] = new Burst
                {
                    at = i == 0 ? front : front + right * Random.Range(-reach, reach) * 1.6f + Vector3.up * Random.Range(-reach, reach) - flat * .01f * i,
                    size = i == 0 ? size : Mathf.Max(0, size - 1), kind = Random.Range(0, BloodSheet.Kinds),
                    start = i * .045f, rate = size == 2 ? 17f : 20f, flip = Random.value < .5f
                };
            }

            // --- damlalar
            int n = Mathf.Min(140, Mathf.RoundToInt((10f + 18f * Mathf.Sqrt(force) + (lethal ? 26 : 0)) * much));
            int marks = Mathf.Min(n, Mathf.RoundToInt(Mathf.Clamp(3f + 2.2f * force + (lethal ? 4 : 0), 4f, 16f) * Mathf.Max(.2f, Balance.Now.bloodMarks)));
            int side = shells > 0 ? 2 * (1 + shells + (lethal ? 1 : 0)) : lethal ? 4 : 2;
            int roof = shells >= 2 ? 2 * shells : lethal ? 2 : shells == 1 ? 1 : 0;
            drops = new Drop[n + side + roof + 1];
            float floor = PortSurfaces.Find(origin, Vector3.down, 6f, out var under) ? under.point.y : origin.y - 1.4f;
            float push = Mathf.Lerp(1f, 1.75f, Mathf.InverseLerp(.7f, 6f, force));
            int q = 0;
            for (int i = 0; i < n; i++)
            {
                // Yarısı atışın geldiği yöne ve yanlara, kalanı arkaya fışkırır.
                bool exit = i % 5 < 2;
                Vector3 v = right * Random.Range(-2.7f, 2.7f) + Vector3.up * Random.Range(.4f, 4.1f)
                    + flat * (exit ? Random.Range(1.5f, 5f) : Random.Range(-1.9f, .3f));
                v *= push * Random.Range(.7f, 1.1f);
                var d = new Drop
                {
                    speed = v, size = BloodSheet.Pixel * (i % 9 == 0 ? 3 : i % 3 == 0 ? 2 : 1.4f) * (force > 3f ? 1.25f : 1f),
                    tint = i % 6 == 0 ? BloodSheet.Bright : i % 3 == 0 ? BloodSheet.Mid : BloodSheet.Base,
                    start = Random.Range(0f, .05f)
                };
                float up = v.y, h = Mathf.Max(.05f, origin.y - floor);
                d.life = Mathf.Min(1.5f, (up + Mathf.Sqrt(up * up + 2f * Gravity * h)) / Gravity);
                d.end = Path(origin, v, d.life);
                if (i < marks) Trace(origin, ref d, Random.Range(.24f, .46f) * Mathf.Lerp(.9f, 1.5f, Mathf.InverseLerp(.7f, 6f, force)));
                drops[q++] = d;
            }
            // Düşmanın arkasındaki yüzeye çıkış lekesi, yanlara ve tavana sert sıçrama.
            float scale = Mathf.Lerp(.85f, 1.6f, Mathf.InverseLerp(.7f, 6f, force));
            for (int i = 0; i < side + roof + 1; i++)
            {
                bool back = i == 0, up = i > side;
                Vector3 dir = back ? (shot + Random.insideUnitSphere * .12f).normalized
                    : up ? new Vector3(Random.Range(-.38f, .38f), 1, Random.Range(-.45f, .45f)).normalized
                    : (right * (i % 2 == 0 ? 1 : -1) + Vector3.up * Random.Range(-.19f, .34f) + flat * Random.Range(-.4f, .6f)).normalized;
                float range = back ? 4.5f : up ? 6.5f : 5.5f;
                if (!PortSurfaces.Find(origin, dir, range, out var hit)) continue;
                float speed = Random.Range(10f, 16f);
                var d = new Drop
                {
                    speed = dir * speed, end = hit.point, normal = hit.normal, life = Mathf.Max(.03f, hit.distance / speed), size = -BloodSheet.Pixel * 2f,
                    mark = Random.Range(.36f, .58f) * scale * (back ? 1.25f : 1f) * (up ? .75f : 1f), tint = BloodSheet.Mid
                };
                if (hit.normal.y <= -.4f && hit.point.y >= 2.65f && PortSurfaces.Find(hit.point + Vector3.down * .035f, Vector3.down, 8f, out var below))
                { d.leaks = true; d.below = below.point; }
                drops[q++] = d;
            }
            if (q < drops.Length) System.Array.Resize(ref drops, q);

            mesh = new Mesh { name = "Kan" };
            mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = amber?BloodSheet.AmberMat:BloodSheet.Mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        static Vector3 Path(Vector3 from, Vector3 v, float t) { return from + v * t + Vector3.down * (.5f * Gravity * t * t); }

        // Yolu üç parçada tarar; çarptığı yüzeyde iz bırakır.
        static void Trace(Vector3 from, ref Drop d, float mark)
        {
            Vector3 a = from;
            float life = d.life + .06f;
            for (int i = 1; i <= 3; i++)
            {
                Vector3 b = Path(from, d.speed, life * i / 3f), step = b - a;
                float len = step.magnitude;
                if (len > .001f && PortSurfaces.Find(a, step / len, len, out var hit))
                {
                    d.life = Mathf.Max(.03f, life * (i - 1 + hit.distance / len) / 3f);
                    d.end = hit.point; d.normal = hit.normal; d.mark = mark;
                    return;
                }
                a = b;
            }
        }

        void Quad(Vector3 center, Vector3 x, Vector3 y, Rect uv, Color32 tint)
        {
            int k = verts.Count;
            verts.Add(center - x - y); verts.Add(center - x + y); verts.Add(center + x + y); verts.Add(center + x - y);
            uvs.Add(new Vector2(uv.xMin, uv.yMin)); uvs.Add(new Vector2(uv.xMin, uv.yMax));
            uvs.Add(new Vector2(uv.xMax, uv.yMax)); uvs.Add(new Vector2(uv.xMax, uv.yMin));
            if(amber)tint=BloodSheet.Amber(tint);
            for (int i = 0; i < 4; i++) tints.Add(tint);
            tris.Add(k); tris.Add(k + 1); tris.Add(k + 2); tris.Add(k); tris.Add(k + 2); tris.Add(k + 3);
        }

        void LateUpdate()
        {
            if (drops == null) return;
            age += Time.deltaTime;
            bool active = false;
            verts.Clear(); uvs.Clear(); tints.Clear(); tris.Clear();
            Vector3 origin = transform.position, right = Vector3.right, up = Vector3.up;
            if (PortPlayer.Instance) { var c = PortPlayer.Instance.cam.transform; right = c.right; up = c.up; }
            Vector3 eye = PortPlayer.Instance ? PortPlayer.Instance.cam.transform.position : origin + Vector3.up * 99;
            Vector3 moved = body ? body.position - bodyStart : Vector3.zero;
            var white = new Rect(BloodSheet.White.x, BloodSheet.White.y, 0, 0);
            var plain = new Color32(255, 255, 255, 255);
            foreach (var b in bursts)
            {
                int f = Mathf.FloorToInt((age - b.start) * b.rate);
                if (f >= BloodSheet.Frames) continue;
                active = true;
                if (f < 0) continue;
                float half = BloodSheet.Cell[b.size] * BloodSheet.Pixel * .5f;
                Vector3 at = b.at + moved;
                half *= Mathf.Clamp((at - eye).magnitude / 3.2f, .3f, 1f);   // dibindeyken ekranı kapatmasın
                if (skin && skin.Near < 1f) { at = skin.Bring(at, eye); half *= skin.Near; }
                Quad(at - origin, right * (b.flip ? -half : half), up * half, BloodSheet.Frame(b.size, b.kind, f), plain);
            }
            for (int i = 0; i < drops.Length; i++)
            {
                ref Drop d = ref drops[i];
                if (d.done) continue;
                active = true;
                float t = age - d.start;
                if (t < 0) continue;
                if (t >= d.life)
                {
                    // Tavandan yalnız lekesi görünen yer damlar.
                    if (d.mark > 0 && PortFX.Spot(d.end, d.normal, d.mark,amber) && d.leaks)
                        PortFX.CeilingLeak(d.end + Vector3.down * .035f, d.below, 0f, amber);
                    d.done = true;
                    continue;
                }
                // Kuyruk da kare piksellerden: aynı yolun az önceki noktaları. Eksi boy = düz giden sert sıçrama.
                bool straight = d.size < 0;
                float s = Mathf.Abs(d.size) * .5f;
                for (int k = 0; k < 3; k++)
                {
                    float past = t - k * (straight ? .009f : .017f);
                    if (past < 0) break;
                    Vector3 at = straight ? d.speed * past : Path(Vector3.zero, d.speed, past);
                    float gap = (origin + at - eye).magnitude;
                    if (gap < .7f) continue;
                    float r = s * (1f - .27f * k) * Mathf.Clamp(gap / 2.6f, .35f, 1f);
                    Quad(at, right * r, up * r, white, k == 0 ? d.tint : k == 1 ? BloodSheet.Base : BloodSheet.Dark);
                }
            }
            mesh.Clear();
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetColors(tints); mesh.SetTriangles(tris, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 24f);
            if (!active) Destroy(gameObject);
        }

        void OnDestroy() { if (mesh) Destroy(mesh); }
    }

    // Canının yarısından azı kalan düşman kısa süre yere kan damlatır, geçtiği yerde iz kalır.
    public class PortBleed : MonoBehaviour
    {
        struct Fall { public Vector3 from, to, normal; public float start, life; public bool wet; }
        readonly List<Fall> falls = new List<Fall>();
        float height, until, next, rate;
        bool amber;

        public static void Set(Transform who, Vector3 hit, float wound, bool dead, bool essence = false)
        {
            var b = who.GetComponent<PortBleed>();
            if (dead || wound < .5f) { if (b) b.until = 0; return; }
            if (!b) b = who.gameObject.AddComponent<PortBleed>();
            b.amber = essence;
            b.height = hit.y - who.position.y;
            b.until = Time.time + 9f;
            b.rate = Mathf.Lerp(.5f, .17f, Mathf.InverseLerp(.5f, .9f, wound));
        }

        void LateUpdate()
        {
            float now = Time.time;
            if (now < until && now >= next)
            {
                next = now + rate * Random.Range(.7f, 1.3f);
                Vector3 at = transform.position + new Vector3(Random.Range(-.2f, .2f), height, Random.Range(-.2f, .2f));
                if (falls.Count < 12 && PortSurfaces.Find(at, Vector3.down, 6f, out var hit))
                    falls.Add(new Fall { from = at, to = hit.point, normal = hit.normal, start = now, life = Mathf.Sqrt(2f * hit.distance / 11.5f) });
            }
            for (int i = falls.Count - 1; i >= 0; i--)
            {
                var f = falls[i];
                float u = (now - f.start) / Mathf.Max(.03f, f.life);
                if (u >= 1f)
                {
                    PortFX.Spot(f.to, f.normal, Random.Range(.2f, .34f), amber);
                    falls.RemoveAt(i);
                    continue;
                }
                Graphics.DrawMesh(PortFX.SplashCube, Matrix4x4.TRS(Vector3.Lerp(f.from, f.to, u * u), Quaternion.identity,
                    new Vector3(.04f, .05f + .07f * u, .04f)), PortFX.DropMaterial(amber), 0);
            }
        }
    }
}
