// Kanın yapıştığı yüzeyler: çarpışma kutuları değil, oyuncunun gerçekten gördüğü modeller.
// Görünmez kutular ve gizli işaret blokları iz tutmaz. İzler yüzeyin bittiği yerde kesilir,
// kapı ya da kepenk hareket ederse onunla gider.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hegemony.Port
{
    public sealed class PortSurfaces : MonoBehaviour
    {
        const int Layer = PortPlayer.CORPSE_LAYER;      // oyun ışınları bu katmanı zaten görmez
        const float Budget = .0025f;                    // karede en çok 2,5 ms hazırlık
        static PortSurfaces instance;
        static readonly RaycastHit[] hits = new RaycastHit[48];

        readonly Dictionary<Collider, Renderer> seen = new Dictionary<Collider, Renderer>();
        // İki yüzü de çizilen modeller. Üçgeni ters duran parça oyunda görünür, kan da ona tutunmalı.
        readonly HashSet<Collider> thin = new HashSet<Collider>();
        static readonly HashSet<string> bothSides = new HashSet<string> { "HallKit", "AtriumSurface", "RouteSteel", "YardRelief", "R2", "Dorm", "Security", "StandardCloth" };
        static string Kind(Renderer r) { var n = r.sharedMaterial.shader.name; return n.Substring(n.LastIndexOf('/') + 1); }
        readonly Queue<MeshFilter> waiting = new Queue<MeshFilter>();
        int delay = 4;                                  // odaların modelleri kurulsun
        bool ready;

        struct Mark { public Transform mark, on; public Renderer skin; public Vector3 place; public Quaternion turn; }
        readonly List<Mark> marks = new List<Mark>();

        public static void Begin()
        {
            if (instance) return;
            instance = new GameObject("Kan yüzeyleri").AddComponent<PortSurfaces>();
        }

        static bool Shown(Renderer r) { return r && r.enabled && !r.forceRenderingOff && r.gameObject.activeInHierarchy; }

        void Gather()
        {
            bool yard = GameObject.Find("Karantina • Mimari");
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mesh = filter.sharedMesh;
                    var skin = filter.GetComponent<MeshRenderer>();
                    if (!mesh || !skin || !skin.sharedMaterial || mesh.vertexCount < 3) continue;
                    // Saydam ekranlar, ışık hüzmeleri ve 2B resimler yüzey değildir.
                    if (skin.sharedMaterial.renderQueue >= 2450 || skin.isPartOfStaticBatch || !mesh.isReadable) continue;
                    // Dış sahada düşman yok, oranın ağır modelleri hazırlanmaz.
                    if (yard && skin.bounds.max.z < -8.5f) continue;
                    if (filter.GetComponentInParent<IPortDamageable>(true) != null || filter.GetComponentInParent<PortPlayer>(true)) continue;
                    waiting.Enqueue(filter);
                }
        }

        void Bake(MeshFilter filter)
        {
            if (!filter || !filter.sharedMesh) return;
            var skin = filter.GetComponent<MeshRenderer>();
            var old = filter.transform.Find("FX_Surface");
            MeshCollider c = old ? old.GetComponent<MeshCollider>() : null;
            if (!c)
            {
                var child = new GameObject("FX_Surface") { layer = Layer };
                child.transform.SetParent(filter.transform, false);
                c = child.AddComponent<MeshCollider>();
                c.excludeLayers = ~0;
                c.cookingOptions = MeshColliderCookingOptions.UseFastMidphase | MeshColliderCookingOptions.EnableMeshCleaning;
                c.sharedMesh = filter.sharedMesh;
            }
            seen[c] = skin;
            if (skin.sharedMaterial && bothSides.Contains(Kind(skin))) thin.Add(c);
        }

        void Update()
        {
            if (ready || delay-- > 0) return;
            if (delay == -1) { Gather(); return; }
            float stop = Time.realtimeSinceStartup + Budget;
            while (waiting.Count > 0)
            {
                Bake(waiting.Dequeue());
                if (Time.realtimeSinceStartup >= stop) return;
            }
            ready = true;
        }

        static bool Seen(Vector3 at, Vector3 dir, float length, out RaycastHit best)
        {
            best = default;
            bool found = false;
            int n = Physics.RaycastNonAlloc(at, dir, hits, length, 1 << Layer, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (hits[i].distance >= length || !instance.seen.TryGetValue(hits[i].collider, out var skin) || !Shown(skin)) continue;
                length = hits[i].distance; best = hits[i]; found = true;
            }
            // İkinci bakış: yalnız iki yüzlü modellerin ters duran üçgenleri.
            bool before = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            n = Physics.RaycastNonAlloc(at, dir, hits, length, 1 << Layer, QueryTriggerInteraction.Ignore);
            Physics.queriesHitBackfaces = before;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].distance >= length || !instance.thin.Contains(hits[i].collider) || !instance.seen.TryGetValue(hits[i].collider, out var skin) || !Shown(skin)) continue;
                length = hits[i].distance; best = hits[i]; found = true;
                if (Vector3.Dot(best.normal, dir) > 0f) best.normal = -best.normal;
            }
            return found;
        }

        // Görünen döşeme çarpışma zemininden bu kadar yukarıda (0-14 cm). Düşman ve ceset içine gömülmesin diye.
        public static float Rise(Vector3 ground)
        {
            const float most = .14f;
            if (!instance || !instance.ready) return 0f;
            if (!Seen(ground + Vector3.up * .4f, Vector3.down, .42f, out var hit) || hit.normal.y < .5f) return 0f;
            float up = hit.point.y - ground.y;
            return up > .004f && up <= most ? up : 0f;
        }

        // Bu noktada görünen yüzey verilen modellerden biri mi?
        public static bool On(Vector3 at, Vector3 normal, HashSet<Collider> set)
        {
            if (!instance || !instance.ready) return true;
            return !Seen(at + normal * .06f, -normal, .2f, out var hit) || set.Contains(hit.collider);
        }

        // Kan için yüzey araması. Modeller hazır olana dek eski çarpışma araması kullanılır.
        public static bool Find(Vector3 at, Vector3 dir, float length, out RaycastHit hit)
        {
            if (!instance || !instance.ready) return PortFX.Surface(at, dir, length, out hit);
            if (Seen(at, dir, length, out hit)) return true;
            // Modeli okunamayan ama görünen nesne: kendi çarpışması geçerlidir.
            return PortFX.Surface(at, dir, length, out hit) && hit.collider.TryGetComponent<Renderer>(out var own)
                && Shown(own) && own.sharedMaterial && own.sharedMaterial.renderQueue < 2450 && !hit.collider.transform.Find("FX_Surface");
        }

        const float Lift = .016f, Reach = .16f;

        // Leke karesini yüzeye oturtur. Yüzeyin tamamı düzse kare olduğu gibi kalır.
        // Köşede ya da kenarda boşluğa taşan pikseller atılır, girinti çıkıntıda iz yüzeyi izler.
        // px, py: dokunun piksel ölçüsü. Kesim hep piksel sınırından geçer.
        // false: altında tutunacak yüzey yok.
        public static bool Fit(GameObject go, int px, int py)
        {
            if (!instance || !instance.ready) return true;
            var t = go.transform;
            Vector3 normal = -t.forward, right = t.right * t.localScale.x, up = t.up * t.localScale.y, middle = t.position;
            bool Cell(float u, float v, out float depth, out RaycastHit hit)
            {
                Vector3 p = middle + right * (u - .5f) + up * (v - .5f);
                depth = 0;
                if (!Seen(p + normal * Reach, -normal, Reach * 2f, out hit) || Vector3.Dot(hit.normal, normal) < .5f) return false;
                depth = Reach + Lift - hit.distance;    // karenin yüzeyine göre ileri (+) ya da geri (-)
                return true;
            }
            // Önce kaba bakış: köşeler, kenar ortaları ve merkez
            bool flat = true, any = false;
            RaycastHit support = default;
            for (int j = 0; j < 5; j++) for (int i = 0; i < 3; i++)
            {
                bool on = Cell(.03f + .47f * i, .02f + .24f * j, out float d, out var hit);
                if (on && (!any || (i == 1 && j == 2))) { support = hit; any = true; }
                // Yüzey kareden biraz bile öndeyse leke altında kalır, o yüzden öne pay çok küçük.
                if (!on || d > .004f || d < -.02f) flat = false;
            }
            if (!flat)
            {
                int step = py > 40 ? 3 : 2;
                int nx = (px + step - 1) / step, ny = (py + step - 1) / step, kept = 0;
                var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
                for (int j = 0; j < ny; j++) for (int i = 0; i < nx; i++)
                {
                    float u0 = (float)(i * step) / px, u1 = Mathf.Min(1f, (float)((i + 1) * step) / px);
                    float v0 = (float)(j * step) / py, v1 = Mathf.Min(1f, (float)((j + 1) * step) / py);
                    if (!Cell((u0 + u1) * .5f, (v0 + v1) * .5f, out float d, out var hit)) continue;
                    if (!any) { support = hit; any = true; }
                    kept++;
                    int k = verts.Count;
                    // Kare -forward yönüne bakar, bu yüzden ileri çıkış eksi z'dir.
                    verts.Add(new Vector3(u0 - .5f, v0 - .5f, -d)); verts.Add(new Vector3(u0 - .5f, v1 - .5f, -d));
                    verts.Add(new Vector3(u1 - .5f, v1 - .5f, -d)); verts.Add(new Vector3(u1 - .5f, v0 - .5f, -d));
                    uvs.Add(new Vector2(u0, v0)); uvs.Add(new Vector2(u0, v1)); uvs.Add(new Vector2(u1, v1)); uvs.Add(new Vector2(u1, v0));
                    tris.Add(k); tris.Add(k + 1); tris.Add(k + 2); tris.Add(k); tris.Add(k + 2); tris.Add(k + 3);
                }
                if (kept == 0) return false;
                var mesh = new Mesh { name = "Kesik leke" };
                mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
                mesh.RecalculateNormals();
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<OwnMesh>().mesh = mesh;
            }
            // Kapı kanadı ya da kepenk yer değiştirirse iz havada kalmasın.
            var on2 = support.collider.transform;
            if (instance.seen.TryGetValue(support.collider, out var skin2))
                instance.marks.Add(new Mark { mark = t, on = on2, skin = skin2, place = on2.position, turn = on2.rotation });
            return true;
        }

        sealed class OwnMesh : MonoBehaviour
        {
            public Mesh mesh;
            void OnDestroy() { if (mesh) Destroy(mesh); }
        }

        void LateUpdate()
        {
            for (int i = marks.Count - 1; i >= 0; i--)
            {
                var m = marks[i];
                if (!m.mark) { marks.RemoveAt(i); continue; }
                if (!m.on) { Destroy(m.mark.gameObject); marks.RemoveAt(i); continue; }
                bool show = Shown(m.skin);
                if (m.mark.gameObject.activeSelf != show) m.mark.gameObject.SetActive(show);
                Vector3 p = m.on.position; Quaternion r = m.on.rotation;
                if (p == m.place && r == m.turn) continue;
                var by = r * Quaternion.Inverse(m.turn);
                m.mark.position = p + by * (m.mark.position - m.place);
                m.mark.rotation = by * m.mark.rotation;
                m.place = p; m.turn = r;
                marks[i] = m;
            }
        }

        void OnDestroy() { if (instance == this) instance = null; }
    }
}
