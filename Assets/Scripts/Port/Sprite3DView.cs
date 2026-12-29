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
            Rect src = fixedFrame != null ? fixedSrc : new Rect(f.sx, f.sy, f.sw, f.sh);
            Rect uv = PortData.UV(sheet, src.x, src.y, src.width, src.height);
            uvs[0] = new Vector2(uv.xMin, uv.yMin); uvs[1] = new Vector2(uv.xMin, uv.yMax);
            uvs[2] = new Vector2(uv.xMax, uv.yMax); uvs[3] = new Vector2(uv.xMax, uv.yMin);
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.RecalculateBounds();
            block.SetTexture("_MainTex", sheet);
            block.SetColor("_Color", modulate);
            mr.SetPropertyBlock(block);
        }

        public void SetMaterial(Material m) { mr.sharedMaterial = m; }
        public MeshRenderer Renderer { get { return mr; } }
    }
}
