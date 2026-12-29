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

        // blood_splash.tscn (CPUParticles3D): 45 küçük kutu, tek patlama, 0,4 sn ömür,
        // (1,1,0) yönünde 32,6° yayılım, yerçekimi (0,-3,0), hız 3–5. Projede ParticleSystem
        // modülü açık olmadığından aynı davranış küçük bir betikle çizilir.
        public static void BloodSplash(Vector3 at)
        {
            var go = new GameObject("BloodSplash");
            go.transform.position = at;
            go.AddComponent<PortSplash>();
            Object.Destroy(go, 2f);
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
                    splash.color = new Color(0.62f, 0f, 0f, 1f);
                }
                return splash;
            }
        }
        public static Mesh SplashCube { get { return Cube; } }

        // Düz leke: zemine ya da duvara yapışık dörtgen (Godot Decal karşılığı)
        public static GameObject Stain(string name, Vector3 pos, Vector3 normal, float spin, Vector2 size, Color tint)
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
            b.SetTexture("_MainTex", PortData.Tex("blood_pool"));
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

    public class PortSplash : MonoBehaviour
    {
        const int AMOUNT = 45;
        const float LIFETIME = 0.4f, SPREAD = 32.6f, SIZE = 0.02f;
        readonly Vector3[] pos = new Vector3[AMOUNT], vel = new Vector3[AMOUNT];
        float age;
        void Start()
        {
            Vector3 axis = new Vector3(1, 1, 0).normalized;
            for (int i = 0; i < AMOUNT; i++)
            {
                // koni içinde düzgün dağılım
                float cosMax = Mathf.Cos(SPREAD * Mathf.Deg2Rad);
                float z = Random.Range(cosMax, 1f), a = Random.Range(0f, Mathf.PI * 2f), r = Mathf.Sqrt(1f - z * z);
                Vector3 local = new Vector3(r * Mathf.Cos(a), r * Mathf.Sin(a), z);
                vel[i] = Quaternion.FromToRotation(Vector3.forward, axis) * local * Random.Range(3f, 5f);
                pos[i] = transform.position;
            }
        }
        void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            if (age >= LIFETIME) { Destroy(gameObject); return; }
            var m = PortFX.SplashMaterial; var mesh = PortFX.SplashCube;
            for (int i = 0; i < AMOUNT; i++)
            {
                vel[i] += new Vector3(0, -3f, 0) * dt;
                pos[i] += vel[i] * dt;
                Graphics.DrawMesh(mesh, Matrix4x4.TRS(pos[i], Quaternion.identity, Vector3.one * SIZE), m, 0);
            }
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
