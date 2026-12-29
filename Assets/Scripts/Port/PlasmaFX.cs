// kit/plasma/effects.gd karşılığı: namlu parlaması, duman ve buhar bulutları, fırlayan fişek,
// kameraya bağlı kırmızı ışık. Konumlar pompalı pozlarının Transform2D'lerinden hesaplanır.
using System.Collections.Generic;
using UnityEngine;

namespace Hegemony.Port
{
    public class PlasmaFX
    {
        readonly PortPlayer player;
        readonly PlasmaData P;
        readonly Texture2D flashTex, cloudTex, shellTex;
        float time = 10f, nextCloud, nextSteam;
        bool fired;
        Vector2 shellStart;
        readonly System.Random rng = new System.Random(3261);

        class Puff { public Vector2 origin, speed, pos; public float age, life, phase; public int index; }
        readonly List<Puff> particles = new List<Puff>();

        // çizim durumu
        bool flareVisible; int flareIndex; Vector2 flarePos;
        bool casingVisible; int casingIndex; Vector2 casingPos; float casingRot;

        public PlasmaFX(PortPlayer p)
        {
            player = p;
            P = PortData.Root.plasma;
            flashTex = PortData.Tex("p_flash");
            cloudTex = PortData.Tex("p_clouds");
            shellTex = PortData.Tex("p_shells");
        }

        float Rand(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }

        public void StartCycle()
        {
            if (player.shotgun.animation == "shotgun_shoot")
            {
                time = 0f;
                nextCloud = 0.045f;
                nextSteam = 0.075f;
                fired = false;
                casingVisible = false;
            }
        }

        int PoseIndex()
        {
            var g = player.shotgun;
            if (g.animation == "shotgun_shoot") return 1 + g.frame;
            if (g.animation == "shotgun_pump") return 7 + g.frame;
            return 0;
        }

        // gun.global_transform * (P.transform_at(idx) * Vector2(x,y) - P.GRIP)
        Vector2 Point(float x, float y)
        {
            var d = PortData.Root.player.Weapon("Shotgun");
            int i = PoseIndex() * 6;
            var t = P.transforms;
            float lx = t[i] * x + t[i + 2] * y + t[i + 4] - P.gripX;
            float ly = t[i + 1] * x + t[i + 3] * y + t[i + 5] - P.gripY;
            return new Vector2(player.GunBaseX + d.px + lx * d.sx, player.GunBaseY + d.py + ly * d.sy);
        }

        static Vector2 Snap(Vector2 v, float s) { return new Vector2(Mathf.Round(v.x / s) * s, Mathf.Round(v.y / s) * s); }

        void EmitPuff(Vector2 src, bool steam)
        {
            int index = (steam ? 30 : 0) + 10 * rng.Next(0, 3);
            var speed = steam ? new Vector2(Rand(-28, 14), Rand(-127, -91)) : new Vector2(Rand(-130, -78), Rand(-188, -150));
            particles.Add(new Puff { origin = src, speed = speed, pos = src, age = 0f, life = steam ? 0.44f : 0.79f, index = index, phase = Rand(0, 6.28f) });
        }

        public void Tick(float dt)
        {
            time += dt;
            bool live = player.currentState == PortPlayer.State.SHOTGUN;
            flareVisible = live && time < 0.135f;
            if (flareVisible)
            {
                flareIndex = Mathf.Min(3, (int)(time / 0.033f));
                flarePos = Point(168, 87);
            }
            // kameraya bağlı kırmızı ışık: servis koridoru gölgelendiricisi _FlashPoint ile okur
            float energy = 6.5f * Mathf.Pow(Mathf.Max(0f, 1f - time / 0.155f), 2f);
            var cam = player.cam.transform;
            Vector3 lp = cam.TransformPoint(new Vector3(P.lightPos[0], P.lightPos[1], -P.lightPos[2]));
            Shader.SetGlobalVector("_FlashPoint", new Vector4(lp.x, lp.y, lp.z, energy * (4f / 6.5f)));

            if (live && time >= nextCloud && time < 0.235f)
            {
                EmitPuff(Point(170, 90), false);
                nextCloud += 0.083f;
            }
            if (live && time >= nextSteam && time < 0.84f)
            {
                int k = (int)(nextSteam * 10f) % 3;
                EmitPuff(Point(186 + k * 13, 98 + k * 7), true);
                nextSteam += 0.112f;
            }
            var g = player.shotgun;
            bool pumping = g.animation == "shotgun_pump";
            if (live && !fired && pumping && g.frame >= 2)
            {
                fired = true;
                shellStart = Point(555, 205);
            }
            if (fired)
            {
                float t = 0f;
                int end = pumping ? 7 + g.frame : 16;
                for (int i = 9; i < end; i++) t += P.span[i];
                casingVisible = live && time < 0.96f;
                casingPos = Snap(shellStart + new Vector2(1380f * t, -1370f * t + 4520f * t * t), 3f);
                casingIndex = t < 0.073f ? 0 : (t < 0.154f ? 1 : 2);
                float[] back = { 0f, 0.76f, 1.32f };
                casingRot = Mathf.Round((5.2f * t - back[casingIndex]) / 0.09f) * 0.09f;
            }
            for (int j = particles.Count - 1; j >= 0; j--)
            {
                var p = particles[j];
                p.age += dt;
                float a = p.age / p.life;
                if (a >= 1f) { particles.RemoveAt(j); continue; }
                p.pos = Snap(p.origin + p.speed * p.age + new Vector2(Mathf.Sin(p.phase + a * 5f) * a * 23f, -30f * a * a), 3f);
            }
        }

        void Cell(Texture2D tex, int[] rects, int i, Vector2 center, float scale, Vector2 offset)
        {
            int k = i * 4;
            float w = rects[k + 2], h = rects[k + 3];
            var r = player.ToScreen(center.x + offset.x * scale - w * scale / 2f, center.y + offset.y * scale - h * scale / 2f, w * scale, h * scale);
            Graphics.DrawTexture(r, tex, PortData.UV(tex, rects[k], rects[k + 1], w, h), 0, 0, 0, 0);
        }

        // z_index -1: parlama silahın arkasında
        public void DrawBehind()
        {
            if (player.currentState != PortPlayer.State.SHOTGUN) return;
            if (flareVisible) Cell(flashTex, P.flash, flareIndex, flarePos, 3f, Vector2.zero);
        }

        // fişek ve bulutlar silahın önünde
        public void DrawFront()
        {
            if (casingVisible && player.currentState == PortPlayer.State.SHOTGUN)
            {
                var m = GUI.matrix;
                var c = player.ToScreen(casingPos.x, casingPos.y, 0, 0).position;
                GUIUtility.RotateAroundPivot(casingRot * Mathf.Rad2Deg, c);
                Cell(shellTex, P.shells, casingIndex, casingPos, 3f, Vector2.zero);
                GUI.matrix = m;
            }
            foreach (var p in particles)
            {
                int idx = p.index + Mathf.Min(9, (int)(p.age / p.life * 10f));
                Cell(cloudTex, P.clouds, idx, p.pos, 3f, new Vector2(0, -16));
            }
        }
    }
}
