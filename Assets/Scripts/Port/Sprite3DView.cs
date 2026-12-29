// Godot AnimatedSprite3D / Sprite3D karşılığı.
// Ölçüler Godot ile aynı: pixel_size (m/piksel), offset (piksel, y yukarı), centered, flip_h,
// billboard (Y sabit) ya da gövdeyle dönen düz düzlem. Gölgesiz (unshaded), alfa kesmeli.
using UnityEngine;

namespace Hegemony.Port
{
    public class Sprite3DView : MonoBehaviour
    {
        public SpriteSetData set;
        public SpriteAnimator anim;
        public Texture2D sheet;
        public float pixelSize = 0.015625f;
        public Vector2 offset;           // Godot offset (doku pikseli)
        public bool flipH;
        public bool fixedY = true;       // BILLBOARD_FIXED_Y
        public float roll;               // Godot rotation.z (radyan)
        public Color modulate = Color.white;
        public bool visible = true;
        public bool paused;              // Godot PROCESS_MODE_DISABLED: animasyon durur

        // Elle verilen kare (ör. kan şeridi, parça): anim yerine bu çizilir.
        public FrameData fixedFrame;
        public Rect fixedSrc;            // fixedFrame için sayfa bölgesi (piksel)

        // Oyuncu yukarıdayken resim arkaya yatıp ona bakar (+), aşağıdayken öne eğilir (-). Radyan.
        public float Tilt { get; private set; }
        // 1 = yerinde. Küçüldükçe resim kameraya yaklaşır, ama ekrandaki yeri ve boyu değişmez.
        public float Near { get; private set; } = 1f;
        const float TiltShare = .65f, TiltDown = 32f, TiltUp = 16f;   // eğimin gücü ve iki yöndeki sınırı (derece)
        const float Clad = .14f, MaxPull = 1.15f;                     // duvar kaplaması payı, en çok öne alma (m)
        static readonly RaycastHit[] walls = new RaycastHit[8];
        float pull, pullGoal, nextLook;
        float raise, raiseGoal, nextFloor;      // görünen döşeme çarpışma zemininden yüksekse resim o kadar kalkar

        MeshFilter mf;
        MeshRenderer mr;
        Mesh mesh;
        MaterialPropertyBlock block;
        readonly Vector3[] verts = new Vector3[4];
        readonly Vector2[] uvs = new Vector2[4];

        public static Sprite3DView Create(Transform parent, string name, SpriteSetData set, Texture2D sheet, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.layer = parent.gameObject.layer;
            var v = go.AddComponent<Sprite3DView>();
            v.set = set;
            v.sheet = sheet;
            if (set != null)
            {
                v.anim = new SpriteAnimator(set);
                v.pixelSize = set.pixelSize;
                v.offset = new Vector2(set.ox, set.oy);
                v.flipH = set.flipH;
                v.fixedY = set.billboard != 0;
                if (set.modulate != null && set.modulate.Length == 4)
                    v.modulate = new Color(set.modulate[0], set.modulate[1], set.modulate[2], set.modulate[3]);
            }
            v.Init(mat);
            return v;
        }

        void Init(Material mat)
        {
            mf = gameObject.AddComponent<MeshFilter>();
            mr = gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat != null ? mat : PortData.CutoutMaterial;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mesh = new Mesh { name = "Sprite3D" };
            mesh.MarkDynamic();
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mf.sharedMesh = mesh;
            block = new MaterialPropertyBlock();
        }

        public FrameData Frame { get { return fixedFrame != null ? fixedFrame : (anim != null ? anim.Current : null); } }

        public void Tick(float dt)
        {
            if (!paused && anim != null) anim.Tick(dt);
        }

        // Kamera yönüne göre döndür ve kare geometrisini kur.
        public void Render(Camera cam)
        {
            var f = Frame;
            bool show = visible && f != null && sheet != null;
            mr.enabled = show;
            if (!show) return;
            if (fixedY && cam != null)
            {
                Vector3 fw = cam.transform.forward; fw.y = 0f;
                if (fw.sqrMagnitude < 1e-6f) fw = cam.transform.up;
                transform.rotation = Quaternion.LookRotation(fw.normalized, Vector3.up) * Quaternion.Euler(0, 0, roll * Mathf.Rad2Deg);
            }
            else transform.localRotation = Quaternion.Euler(0, 0, roll * Mathf.Rad2Deg);

            float ps = pixelSize;
            float sgn = flipH ? -1f : 1f;
            float x0 = (offset.x - f.w * 0.5f) * ps * sgn, x1 = (offset.x + f.w * 0.5f) * ps * sgn;
            float y0 = (offset.y - f.h * 0.5f) * ps, y1 = (offset.y + f.h * 0.5f) * ps;
            verts[0] = new Vector3(x0, y0, 0); verts[1] = new Vector3(x0, y1, 0);
            verts[2] = new Vector3(x1, y1, 0); verts[3] = new Vector3(x1, y0, 0);
            float cut = Stand(cam, f, ps, sgn, y0);
            Vector3 lift = OnFloor(f, ps);
            for (int i = 0; i < 4; i++) verts[i] += lift;
            Rect src = fixedFrame != null ? fixedSrc : new Rect(f.sx, f.sy, f.sw, f.sh);
            Rect uv = PortData.UV(sheet, src.x, src.y, src.width, src.height);
            uvs[0] = new Vector2(uv.xMin, uv.yMin); uvs[1] = new Vector2(uv.xMin, uv.yMax);
            uvs[2] = new Vector2(uv.xMax, uv.yMax); uvs[3] = new Vector2(uv.xMax, uv.yMin);
            if (cut > 0f) uvs[0].y = uvs[3].y = Mathf.Lerp(uv.yMin, uv.yMax, cut);
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.RecalculateBounds();
            block.SetTexture("_MainTex", sheet);
            block.SetColor("_Color", modulate);
            mr.SetPropertyBlock(block);
        }

        Vector3 OnFloor(FrameData f, float ps)
        {
            if (fixedFrame != null || anim == null || transform.parent == null || Mathf.Abs(roll) > .001f || transform.up.y < .95f) { raise = 0f; return Vector3.zero; }
            if (Time.time >= nextFloor)
            {
                nextFloor = Time.time + .1f;
                bool lying = anim.animation.StartsWith("death") || anim.animation == "head_shot";
                int last = lying && f.bb > 0 && f.bb < f.ry + f.rh - 1 ? f.bb + 1 : f.ry + f.rh;
                raiseGoal = PortSurfaces.Rise(transform.TransformPoint(new Vector3(0, (offset.y + f.h * .5f - last) * ps, 0)));
            }
            raise = Mathf.MoveTowards(raise, raiseGoal, .7f * Time.deltaTime);
            return new Vector3(0, raise / Mathf.Max(.01f, transform.lossyScale.y), 0);
        }

        // Ayaktaki resmi oyuncunun yüksekliğine göre yatırır ve duvara giren kısmı kurtarır.
        // Yalnız köşe noktaları değişir. transform aynı kalır, çünkü vuruş kutusu ve kan gölü onu kullanır.
        // Dönen değer: alttan kesilen pay (0..1).
        float Stand(Camera cam, FrameData f, float ps, float sgn, float y0)
        {
            Tilt = 0f; Near = 1f;
            // Kopan parçalar, yere yatan kan ve tavanda ters duran yaratık eğilmez.
            if (cam == null || fixedFrame != null || anim == null || transform.parent == null) return 0f;
            if (Mathf.Abs(roll) > .001f || transform.up.y < .95f || anim.animation == "body") { pull = 0f; return 0f; }
            bool lying = anim.animation.StartsWith("death") || anim.animation == "head_shot";
            int last = lying && f.bb > 0 && f.bb < f.ry + f.rh - 1 ? f.bb + 1 : f.ry + f.rh;
            float foot = (offset.y + f.h * .5f - last) * ps, head = (offset.y + f.h * .5f - f.ry) * ps;
            Vector3 eye = cam.transform.position, feet = transform.TransformPoint(new Vector3(0, foot, 0));
            Vector3 way = eye - feet; way.y = 0f;
            float dist = Mathf.Max(.8f, way.magnitude);

            // Aynı kattayken eğim sıfırdır: ölçü, bakışın başın üstünde ya da ayağın altında kalan kısmı.
            float crown = feet.y + Mathf.Max(1.7f, head - foot), rise = 0f;
            if (eye.y > crown) rise = Mathf.Min(TiltDown, Mathf.Atan2(eye.y - crown, dist) * Mathf.Rad2Deg * TiltShare);
            else if (eye.y < feet.y) rise = -Mathf.Min(TiltUp, Mathf.Atan2(feet.y - eye.y, dist) * Mathf.Rad2Deg * TiltShare);
            Tilt = rise * Mathf.Deg2Rad;
            float cos = Mathf.Cos(Tilt), sin = Mathf.Sin(Tilt);
            Vector3 Lean(Vector3 v) { return new Vector3(v.x, foot + (v.y - foot) * cos, (v.y - foot) * sin); }

            // Duvara girme ölçüsü. Cesetler seyrek yoklanır.
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + (lying ? .12f : .03f) * Random.Range(.8f, 1.2f);
                float xa = (offset.x + f.rx - f.w * .5f) * ps * sgn, xb = (offset.x + f.rx + f.rw - f.w * .5f) * ps * sgn;
                float tall = head - foot;
                Vector3 to = way.sqrMagnitude > .01f ? way.normalized : -transform.forward;
                Vector3 core = transform.TransformPoint(Lean(new Vector3(0, foot + tall * .5f, 0)));
                pullGoal = 0f;
                for (int i = 0; i < 4; i++)
                {
                    Vector3 tip = transform.TransformPoint(Lean(new Vector3(i % 2 == 0 ? xa : xb, foot + tall * (i < 2 ? .2f : .92f), 0)));
                    if (!Wall(core, tip - core, Clad, out var hit)) continue;
                    // Yüzü bize dönük olmayan duvar resmi zaten doğru kapatır, ona dokunma.
                    float facing = Vector3.Dot(hit.normal, to);
                    if (facing < .2f) continue;
                    float deep = Vector3.Dot(hit.normal, hit.point - tip) + Clad;
                    if (deep > 0f) pullGoal = Mathf.Max(pullGoal, deep / facing);
                }
                pullGoal = Mathf.Min(pullGoal, MaxPull, dist * .5f);
                // Düşmanın önündeki siperin önüne geçme.
                if (pullGoal > 0f && Wall(transform.TransformPoint(new Vector3(0, foot + tall * .3f, 0)), to * pullGoal, .05f, out var cover))
                    pullGoal = Mathf.Max(0f, cover.distance - .08f);
            }
            pull = pull < pullGoal ? Mathf.MoveTowards(pull, pullGoal, 9f * Time.deltaTime) : Mathf.MoveTowards(pull, pullGoal, 3f * Time.deltaTime);
            Near = 1f - Mathf.Min(pull, dist * .5f) / dist;

            float cut = 0f;
            if (Near < .999f && last < f.h)
            {
                // Zeminin altında kalan satırlar öne alınınca görünmesin.
                cut = 1f - (float)last / f.h;
                verts[0].y = verts[3].y = foot;
            }
            Vector3 lens = transform.InverseTransformPoint(eye);
            for (int i = 0; i < 4; i++) verts[i] = lens + (Lean(verts[i]) - lens) * Near;
            return cut;
        }

        static bool Wall(Vector3 from, Vector3 ray, float extra, out RaycastHit best)
        {
            best = default;
            float len = ray.magnitude;
            if (len < .01f) return false;
            float near = len + extra;
            var me = PortPlayer.Instance ? PortPlayer.Instance.body : null;
            int n = Physics.RaycastNonAlloc(from, ray / len, walls, near, PortPlayer.WorldMask, QueryTriggerInteraction.Ignore);
            bool found = false;
            for (int i = 0; i < n; i++)
            {
                if (walls[i].collider == me || walls[i].distance <= 0f || walls[i].distance > near) continue;
                near = walls[i].distance; best = walls[i]; found = true;
            }
            return found;
        }

        // Kameraya yaklaştırılmış resimle aynı derinlikte durması gereken efektler için.
        public Vector3 Bring(Vector3 world, Vector3 eye) { return eye + (world - eye) * Near; }

        public void SetMaterial(Material m) { mr.sharedMaterial = m; }
        public MeshRenderer Renderer { get { return mr; } }
    }
}
