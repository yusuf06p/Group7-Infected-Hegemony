// sprite_hitbox.gd karşılığı: sprite'a göre kendini ayarlayan vuruş kutusu + ayak hizalama + kan şeridi.
// Her karenin görünür piksel analizi Godot'tan hazır gelir (FrameData: rect/top/hl/hr/bb).
//  1) Vuruş kutusu o karedeki görünür bölgeye oturur (mermi görsele isabet eder).
//  2) Karenin en alttaki görünür pikseli zemine hizalanır (ceset ve ayaklar havada kalmaz).
//  3) Ölüm karelerinde gövdenin altına taşan kan şeridi yere yatırılır (fold).
using UnityEngine;

namespace Hegemony.Port
{
    public class SpriteHitbox
    {
        public const float DEPTH = 0.7f;

        public Transform body;
        public Sprite3DView sprite;
        public float groundY;            // gövdenin yerel ekseninde zemin yüksekliği
        public bool alignFeet = true;
        public float headRatio = 1f;
        public float basePosY;
        public bool torsoLanded;
        public bool disabled;

        // kutu (hitbox düzleminde, gövde orijinine göre)
        public Vector3 center;           // x: sağ eksen boyunca, y: gövde yerel y
        public Vector3 size;
        public float headLineY = float.PositiveInfinity;
        public float headX0, headX1;
        public Vector3 right = Vector3.right;     // kameraya dönük düzlemin sağ ekseni
        public Vector3 toward = Vector3.back;     // kameraya doğru

        string last = "";
        Sprite3DView fold;
        float foldH;

        public SpriteHitbox(Transform body, Sprite3DView sprite, float groundY, bool feet = true)
        {
            this.body = body;
            this.sprite = sprite;
            this.groundY = groundY;
            alignFeet = feet;
            basePosY = sprite.transform.localPosition.y;
        }

        public bool IsDeathAnim
        {
            get
            {
                var a = sprite.anim != null ? sprite.anim.animation : "";
                return a.StartsWith("death") || a == "head_shot";
            }
        }

        public void Sync(Camera cam, bool dead)
        {
            disabled = dead || !sprite.visible;
            var f = sprite.Frame;
            if (f == null) return;
            string key = sprite.anim.animation + ":" + sprite.anim.frame + ":" + sprite.flipH + ":" +
                         sprite.transform.localPosition.y.ToString("F3") + ":" + sprite.pixelSize.ToString("F5");
            if (key != last)
            {
                last = key;
                Apply(f);
            }
            // Kutu, Y-billboard sprite gibi kameranın bakış yönüne göre döner;
            // billboard'suz sprite (canlı uzaylı) kendi düzlemini izler.
            Vector3 r;
            if (!sprite.fixedY) r = sprite.transform.right;
            else r = cam != null ? cam.transform.right : Vector3.right;
            r.y = 0f;
            if (r.sqrMagnitude > 1e-6f) right = r.normalized;
            toward = Vector3.Cross(Vector3.up, right).normalized;   // kameraya doğru (Godot +Z)
            PlaceFold();
        }

        public void AlignNow()
        {
            var f = sprite.Frame;
            if (f != null) { last = ""; Apply(f); }
        }

        float Px(FrameData f, float x) { return (x - f.w / 2f) * sprite.pixelSize * (sprite.flipH ? -1f : 1f); }
        float Py(FrameData f, float y) { return (f.h / 2f - y) * sprite.pixelSize; }

        // Gövde kopması: son "body" karesi bacak hizasındayken zeminin ne kadar altına düşer?
        public float TorsoLandLift()
        {
            var set = sprite.set;
            var body_ = set.Anim("body");
            var legs = set.Anim("legs");
            if (body_ == null || legs == null) return 0f;
            float ps = sprite.pixelSize;
            var lt = legs.frames[0];
            var bt = body_.frames[body_.frames.Length - 1];
            float legsBottom = (lt.h / 2f - (lt.ry + lt.rh)) * ps;
            float bodyBottom = (bt.h / 2f - (bt.ry + bt.rh)) * ps;
            return legsBottom - bodyBottom;
        }

        void Apply(FrameData f)
        {
            float ps = sprite.pixelSize;
            float bottom = Py(f, f.ry + f.rh);
            float top = Py(f, f.top);
            if (alignFeet)
            {
                float ab = bottom;
                float target = groundY;
                int foldRows = 0;
                if (IsDeathAnim && f.bb < f.ry + f.rh - 1)
                {
                    ab = Py(f, f.bb + 1);
                    foldRows = f.ry + f.rh - (f.bb + 1);
                }
                string a = sprite.anim.animation;
                if ((a == "body" || a == "legs") && sprite.set.Has("legs") && !(a == "body" && torsoLanded))
                {
                    var lt = sprite.set.Anim("legs").frames[0];
                    ab = (lt.h / 2f - (lt.ry + lt.rh)) * ps;
                    target = groundY + (sprite.transform.localPosition.y - basePosY);
                }
                float currentBottom = sprite.transform.localPosition.y + sprite.offset.y * ps + ab;
                sprite.offset.y += (target - currentBottom) / ps;
                SetFold(f, foldRows);
            }
            float oy = sprite.transform.localPosition.y + sprite.offset.y * ps;
            float ox = sprite.offset.x * ps * (sprite.flipH ? -1f : 1f);
            float xa = Px(f, f.rx), xb = Px(f, f.rx + f.rw);
            float cx = (xa + xb) / 2f;
            size = new Vector3(Mathf.Max(Mathf.Abs(xb - xa), 0.3f), Mathf.Max(top - bottom, 0.3f), DEPTH);
            center = new Vector3(cx + ox, oy + (bottom + top) / 2f, 0f);
            // kafa yüksekliği = kafa genişliği x head_ratio (asker ~1, uzaylı ~1.7)
            float hw = f.hr - f.hl;
            float hbot = f.top + Mathf.Min(0.35f * (f.ry + f.rh - f.top), headRatio * hw);
            headLineY = oy + Py(f, hbot);
            float ha = Px(f, f.hl) - cx;
            float hb = Px(f, f.hr + 1) - cx;
            headX0 = Mathf.Min(ha, hb) - 0.04f;
            headX1 = Mathf.Max(ha, hb) + 0.04f;
        }

        Vector3 Origin { get { return body.position; } }

        public Vector3 ToWorld(Vector3 local)
        {
            return Origin + right * local.x + Vector3.up * local.y + toward * local.z;
        }
        public Vector3 ToLocal(Vector3 world)
        {
            var d = world - Origin;
            return new Vector3(Vector3.Dot(d, right), d.y, Vector3.Dot(d, toward));
        }

        // Resim eğikken kutu da ayak çizgisinden aynı açıyla eğilir. Işın, kutunun dik durduğu eksene çevrilir.
        Vector3 Upright(Vector3 v, float pivot)
        {
            float t = sprite.Tilt;
            if (t == 0f) return v;
            float c = Mathf.Cos(t), s = Mathf.Sin(t), y = v.y - pivot;
            return new Vector3(v.x, pivot + y * c - v.z * s, y * s + v.z * c);
        }

        // Nişan ışını ile kutu kesişimi (Godot katman 8 StaticBody yerine çözümsel test)
        public bool Raycast(Ray ray, float maxDist, out float dist, out Vector3 point)
        {
            dist = 0f; point = Vector3.zero;
            if (disabled) return false;
            Vector3 o = Upright(ToLocal(ray.origin), groundY) - center;
            Vector3 dv = new Vector3(Vector3.Dot(ray.direction, right), ray.direction.y, Vector3.Dot(ray.direction, toward));
            dv = Upright(dv, 0f);
            Vector3 h = size * 0.5f;
            float tmin = 0f, tmax = maxDist;
            for (int i = 0; i < 3; i++)
            {
                float oi = o[i], di = dv[i], hi = h[i];
                if (Mathf.Abs(di) < 1e-8f)
                {
                    if (oi < -hi || oi > hi) return false;
                }
                else
                {
                    float t1 = (-hi - oi) / di, t2 = (hi - oi) / di;
                    if (t1 > t2) { float t = t1; t1 = t2; t2 = t; }
                    tmin = Mathf.Max(tmin, t1);
                    tmax = Mathf.Min(tmax, t2);
                    if (tmin > tmax) return false;
                }
            }
            dist = tmin;
            point = ray.origin + ray.direction * tmin;
            return true;
        }

        public bool IsHead(Vector3 hit)
        {
            Vector3 at = Upright(ToLocal(hit), groundY);
            if (at.y < headLineY) return false;
            float lx = at.x - center.x;
            return lx >= headX0 && lx <= headX1;
        }

        // ---- Kan gölünü yere yatırma ----
        void SetFold(FrameData f, int rows)
        {
            if (rows < 3)
            {
                if (fold != null) fold.visible = false;
                return;
            }
            if (fold == null)
            {
                fold = Sprite3DView.Create(body, "BloodFold", null, sprite.sheet, null);
                fold.fixedY = false;
            }
            int start = f.bb + 1;
            fold.fixedFrame = new FrameData { w = f.w, h = rows, sw = f.sw, sh = rows };
            fold.fixedSrc = new Rect(f.sx, f.sy + start, f.sw, rows);
            fold.sheet = sprite.sheet;
            fold.pixelSize = sprite.pixelSize;
            fold.modulate = sprite.modulate;
            fold.flipH = sprite.flipH;
            fold.offset = Vector2.zero;
            foldH = rows * sprite.pixelSize;
            fold.visible = true;
            PlaceFold();
        }

        void PlaceFold()
        {
            if (fold == null || !fold.visible) return;
            if (!sprite.visible) { fold.visible = false; fold.Render(null); return; }
            Vector3 c = ToLocal(sprite.transform.position);
            float ox = sprite.offset.x * sprite.pixelSize * (sprite.flipH ? -1f : 1f);
            fold.transform.position = ToWorld(new Vector3(c.x + ox, groundY + 0.012f, foldH / 2f));
            fold.Render(null);
            // düz yatır: dokunun üstü kameradan uzağa, altı kameraya doğru
            fold.transform.rotation = Quaternion.LookRotation(Vector3.down, -toward);
        }

        public void HideFold() { if (fold != null) { fold.visible = false; fold.Render(null); } }
    }
}
