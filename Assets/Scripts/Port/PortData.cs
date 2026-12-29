// Godot projesinden aktarılan veriler (Resources/Port/port.json).
// Godot tarafında kit/plasma/trial.tscn test sahnesinin son hali dışa aktarıldı:
// piksel silahlar (Sprites_test), 64 px/m düşmanlar, plazma pompalı, kafa vuruşu çöküş kareleri.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hegemony.Port
{
    [Serializable] public class FrameData
    {
        public float d;                  // Godot kare süresi (animasyon hızına bölünür)
        public int w, h;                 // karenin doku boyutu (piksel)
        public int sx, sy, sw, sh;       // sayfadaki yeri (üst-sol köşe, piksel)
        public bool info;                // görünür piksel analizi var mı (sprite_hitbox._frame_info)
        public int rx, ry, rw, rh, top, hl, hr, bb;
    }

    [Serializable] public class AnimData
    {
        public string name;
        public bool loop;
        public float speed;
        public FrameData[] frames;
    }

    [Serializable] public class SpriteSetData
    {
        public string name, sheet;
        public AnimData[] anims;
        public float px, py, pz, sx, sy, ox, oy;
        public bool centered, flipH, flipV;
        public float pixelSize;
        public int billboard;            // 0 kapalı, 2 = Y sabit (Godot BILLBOARD_FIXED_Y)
        public float[] modulate;

        Dictionary<string, AnimData> map;
        public AnimData Anim(string n)
        {
            if (map == null)
            {
                map = new Dictionary<string, AnimData>();
                foreach (var a in anims) map[a.name] = a;
            }
            AnimData r;
            return map.TryGetValue(n, out r) ? r : null;
        }
        public bool Has(string n) { return Anim(n) != null; }
    }

    [Serializable] public class CapsuleData { public float radius, height, x, y, z; public bool isBox; }
    [Serializable] public class PropData { public string k; public float v; }

    [Serializable] public class EnemyData
    {
        public SpriteSetData sprite;
        public CapsuleData cap;
        public PropData[] props;
        public float Prop(string key, float fallback)
        {
            foreach (var p in props) if (p.k == key) return p.v;
            return fallback;
        }
    }

    [Serializable] public class PlayerData
    {
        public float capRadius, capHeight, capY, camY, fov, near, gunBaseX, gunBaseY;
        public SpriteSetData[] weapons;
        public SpriteSetData Weapon(string n)
        {
            foreach (var w in weapons) if (w.name == n) return w;
            return null;
        }
    }

    [Serializable] public class PlasmaData
    {
        public int[] flash, clouds, shells;  // x,y,w,h dörtlüleri
        public float[] transforms;           // poz başına Transform2D: x.x x.y y.x y.y o.x o.y
        public float gripX, gripY;
        public float[] span, charge, lightColor, lightPos;
        public float lightRange;
    }

    [Serializable] public class SettleData
    {
        public string sheet;
        public float[] lower;
        public int sheetW, sheetH, knees, landed;
    }

    [Serializable] public class SoundData
    {
        public string key, file;
        public float volumeDb, pitch, unitSize, maxDistance, maxDb;
        public int polyphony;
        public bool is3d;
    }

    [Serializable] public class PortRoot
    {
        public float gravity;
        public PlayerData player;
        public EnemyData soldier, creature;
        public PlasmaData plasma;
        public SettleData settle;
        public SoundData[] sounds;
    }

    public static class PortData
    {
        static PortRoot root;
        static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();

        public static PortRoot Root
        {
            get
            {
                if (root == null)
                    root = JsonUtility.FromJson<PortRoot>(Resources.Load<TextAsset>("Port/port").text);
                return root;
            }
        }

        public static Texture2D Tex(string name)
        {
            Texture2D t;
            if (!textures.TryGetValue(name, out t) || t == null)
            {
                t = Resources.Load<Texture2D>("Port/tex/" + name);
                if (t == null) Debug.LogError("Doku bulunamadı: " + name);
                else { t.filterMode = FilterMode.Point; t.wrapMode = TextureWrapMode.Clamp; }
                textures[name] = t;
            }
            return t;
        }

        public static SoundData Sound(string key)
        {
            foreach (var s in Root.sounds) if (s.key == key) return s;
            return null;
        }

        // Godot piksel dikdörtgeni (üst-sol) -> Unity UV dikdörtgeni (alt-sol)
        public static Rect UV(Texture2D t, float x, float y, float w, float h)
        {
            return new Rect(x / t.width, 1f - (y + h) / t.height, w / t.width, h / t.height);
        }

        static Material cutout;
        public static Material CutoutMaterial
        {
            get
            {
                if (cutout == null) cutout = Resources.Load<Material>("Port/PortSprite");
                return cutout;
            }
        }
    }

    // Godot yardımcıları
    public static class G
    {
        public static float MoveToward(float from, float to, float delta)
        {
            return Mathf.Abs(to - from) <= delta ? to : from + Mathf.Sign(to - from) * delta;
        }
        public static float DbToLinear(float db) { return Mathf.Pow(10f, db / 20f); }
        public static float RandRange(float a, float b) { return UnityEngine.Random.Range(a, b); }
        // Godot Tween geçişleri (t 0..1)
        public static float QuartOut(float t) { t = 1f - t; return 1f - t * t * t * t; }
        public static float QuadOut(float t) { return 1f - (1f - t) * (1f - t); }
        public static float QuadIn(float t) { return t * t; }
        public static float CubicOut(float t) { t = 1f - t; return 1f - t * t * t; }
        public static float SmoothStep(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }
    }
}
