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
        float ventDelay;
        // Keep flying after the pump ends, including during the next shot.
        sealed class Ejection
        {
            public Vector2 start;
            public int count, step, pattern;
            public float elapsed, pose, previousPose;
        }
        // Columns are ejection order. Each entry selects one of the original arcs.
        static readonly int[,] paths = { {0,1,2}, {2,1,0}, {1,0,2}, {0,2,1} };
        static readonly int[,] releaseSteps = { {0,1,2}, {0,1,3}, {0,2,3}, {0,2,3} };
        readonly System.Random patternRandom = new System.Random();
        int lastPattern = -1;

        int PickPattern(int count)
        {
            if (count == 1) return 0;
            int n = paths.GetLength(0);
            int pick = patternRandom.Next(lastPattern < 0 ? n : n - 1);
            if (lastPattern >= 0 && pick >= lastPattern) pick++;
            lastPattern = pick;
            return pick;
        }

        readonly List<Ejection> flights = new List<Ejection>();
        readonly System.Random rng = new System.Random(3261);

        class Puff { public bool rifle, blue; public Vector2 origin, speed, pos; public float age, life, phase; public int index; }
        readonly List<Puff> particles = new List<Puff>();

        // çizim durumu
        bool flareVisible; int flareIndex; Vector2 flarePos;
        readonly Material arcGlow, blueSteam, rifleSteam, rifleGlow, rifleBody;
        readonly Texture2D original;
        static readonly int RiflePoint=Shader.PropertyToID("_RiflePoint");
        static readonly int RifleCore=Shader.PropertyToID("_RifleCore");
        float shotAge=10, vaporDelay;
        bool newShot;
        sealed class CaseFlight { public Vector2 start; public float age,vx,vy,spin; }
        readonly List<CaseFlight> cases=new List<CaseFlight>(6);
        int lastArc=-1;
        float flashAge = 10, nextVapor, coilPower, burst;
        bool electric;
        static readonly int CoilPoint = Shader.PropertyToID("_CoilPoint");

        public PlasmaFX(PortPlayer p)
        {
            player = p;
            var shader = Resources.Load<Shader>("Port/CoilGlow");
            if (shader && shader.isSupported) arcGlow = new Material(shader);
            var steamShader = Resources.Load<Shader>("Port/BlueSteam");
            if (steamShader && steamShader.isSupported) blueSteam = new Material(steamShader);
            Material LoadFX(string name){
                var sh=Resources.Load<Shader>("Port/"+name);
                return sh && sh.isSupported ? new Material(sh) : null;
            }
            original=PortData.Tex("w_rifle_original");
            rifleSteam=LoadFX("RifleSteam");
            rifleGlow=LoadFX("RifleGlow");
            rifleBody=LoadFX("RifleBody");
            if(rifleBody)rifleBody.SetTexture("_Tail",PortData.Tex("w_rifle"));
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
                if (player.FiredShells >= 2) EmitPuff(Point(263, 121), true);
                if (player.FiredShells == 3) EmitPuff(Point(320, 146), true);
                fired = false;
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

        void EmitPuff(Vector2 src, bool steam, bool blue = false)
        {
            int index = (steam ? 30 : 0) + 10 * rng.Next(0, 3);
            var speed = steam ? new Vector2(Rand(-28, 14), Rand(-127, -91)) : new Vector2(Rand(-130, -78), Rand(-188, -150));
            particles.Add(new Puff { blue = blue, origin = src, speed = speed, pos = src, age = 0f, life = steam ? 0.44f : 0.79f, index = index, phase = Rand(0, 6.28f) });
        }

        public void Dispose()
        {
            ResetRifle();
            if(rifleBody)Object.Destroy(rifleBody);
            if(rifleSteam)Object.Destroy(rifleSteam);
            if(rifleGlow)Object.Destroy(rifleGlow);
            if (arcGlow) Object.Destroy(arcGlow);
            if (blueSteam) Object.Destroy(blueSteam);
            Shader.SetGlobalVector(CoilPoint, Vector4.zero);
        }

        public void ClearPistol()
        {
            flashAge = 10;
            burst = coilPower = nextVapor = 0;
            Shader.SetGlobalVector(CoilPoint, Vector4.zero);
        }

        public void PistolFlash(bool charged)
        {
            electric = charged;
            flashAge = nextVapor = 0;
        }

        void TickPistol(float dt)
        {
            if (player.currentState != PortPlayer.State.PISTOL) return;
            flashAge += dt;
            float k = player.WindupFraction;
            float tail = Mathf.Clamp01(1f - flashAge / (electric ? .20f : .145f));
            burst = tail * (electric ? 1.35f : 1f);
            coilPower = Mathf.Max(burst, k * (.96f + .04f * Mathf.Sin(Time.time * 25)));
            if (player.Charging || flashAge < (electric ? .43f : .32f))
            {
                nextVapor -= dt;
                if (nextVapor <= 0)
                {
                    EmitPuff(player.PistolPoint(true) + new Vector2(Rand(-28,28),-12), true, true);
                    nextVapor = player.Charging ? .13f : .098f;
                }
            }
            Vector3 pos = player.cam.transform.TransformPoint(.26f,-.16f,.57f);
            Shader.SetGlobalVector(CoilPoint,new Vector4(pos.x,pos.y,pos.z,coilPower * 2.7f + burst * 3f));
        }

        void Glow(Vector2 pos,float size,float power,float flare)
        {
            if (!arcGlow || power <= 0) return;
            arcGlow.SetFloat("_Power",power);
            arcGlow.SetFloat("_Flare",flare);
            var r = player.ToScreen(pos.x-size*.5f,pos.y-size*.5f,size,size);
            Graphics.DrawTexture(r,Texture2D.whiteTexture,arcGlow);
        }

        public void DrawPistolLight()
        {
            Glow(player.PistolPoint(true),302,coilPower,0);
            Glow(player.PistolPoint(false),electric ? 430 : 340,burst,1);
        }

        public void ResetRifle(){
            shotAge=10;
            newShot=false;
            vaporDelay=0;
            Shader.SetGlobalVector(RiflePoint,Vector4.zero);
            Shader.SetGlobalVector(RifleCore,Vector4.zero);
        }

        Vector2 RiflePoint2D(float x,float y){
            var d=PortData.Root.player.Weapon("Rifle");
            float kick=shotAge<.058f?1f:shotAge<.106f?.43f:0;
            return new Vector2(player.GunBaseX+d.px+(d.ox-99+x*198/344)*d.sx+kick*7,
                player.GunBaseY+d.py+(d.oy-114+y*228/396)*d.sy-kick*10);
        }

        public void RifleShot(){
            newShot=true;
            shotAge=0;
            if(!original || !rifleBody){player.rifleCasing.Play();return;}
            int arc=(lastArc+1+rng.Next(3))%4;
            lastArc=arc;
            cases.Add(new CaseFlight{start=RiflePoint2D(218,158),vx=Rand(352,435)+arc*61,
                vy=Rand(285,359)+(arc%2)*139,spin=Rand(432,765)*(arc<2?1:-1)});
        }

        void TickRifle(float dt){
            if(!newShot)shotAge+=dt;
            newShot=false;
            if(player.currentState==PortPlayer.State.RIFLE){
                float t=Mathf.Clamp01(1-shotAge/.136f);
                var cam=player.cam.transform;
                var a=cam.TransformPoint(.14f,-.085f,.82f);
                var b=cam.TransformPoint(.32f,-.19f,.42f);
                Shader.SetGlobalVector(RiflePoint,new Vector4(a.x,a.y,a.z,5.2f*t*t));
                Shader.SetGlobalVector(RifleCore,new Vector4(b.x,b.y,b.z,2.7f*t));
                vaporDelay-=dt;
                if(shotAge>.046f && shotAge<.32f && vaporDelay<=0){
                    bool vent=shotAge>.145f;
                    var pos=vent?RiflePoint2D(151,124):RiflePoint2D(89,98);
                    particles.Add(new Puff{rifle=true,origin=pos,pos=pos,
                        speed=new Vector2(Rand(-86,-19),Rand(-163,-95)),life=vent?.48f:.65f,
                        phase=Rand(0,6.28f),index=(vent?30:0)+10*rng.Next(3)});
                    vaporDelay=vent?.105f:.082f;
                }
            }
            for(int i=cases.Count-1;i>=0;i--){
                var c=cases[i];
                c.age+=dt;
                if(CasePos(c,CaseTime(c)-1f/16f).y<1080)continue;
                player.rifleCasing.Play();
                cases.RemoveAt(i);
            }
        }
        static float CaseTime(CaseFlight c){return Mathf.Floor(c.age*16)/16;}
        static Vector2 CasePos(CaseFlight c,float t){
            return Snap(c.start+new Vector2(c.vx*t,1540*t*t-c.vy*t),3);
        }

        public bool DrawRifle(){
            if(!original || !rifleBody)return false;
            var start=RiflePoint2D(0,0);
            var end=RiflePoint2D(344,396);
            rifleBody.SetFloat("_ShotAge",shotAge);
            rifleBody.SetVector("_Hand",player.HandTint);
            Graphics.DrawTexture(player.ToScreen(start.x,start.y,end.x-start.x,end.y-start.y),original,rifleBody);
            if(rifleGlow && shotAge<.143f){
                var muzzle=RiflePoint2D(90,98);
                rifleGlow.SetFloat("_Power",Mathf.Clamp01(1-shotAge/.143f));
                rifleGlow.SetFloat("_Flare",1);
                Graphics.DrawTexture(player.ToScreen(muzzle.x-183,muzzle.y-183,366,366),Texture2D.whiteTexture,rifleGlow);
            }
            return true;
        }

        void DrawCases(){
            foreach(var c in cases){
                float t=CaseTime(c);
                var pos=CasePos(c,t);
                pos.y=Mathf.Min(pos.y,1088);
                var m=player.StartRotation(t*c.spin,player.ToScreen(pos.x,pos.y,0,0).position);
                Graphics.DrawTexture(player.ToScreen(pos.x-31,pos.y-23,62,46),original,
                    PortData.UV(original,575,119,40,29),0,0,0,0,player.HandPaint);
                player.EndRotation(m);
            }
        }

        public void Tick(float dt)
        {
            time += dt;
            TickPistol(dt);
            TickRifle(dt);
            bool live = player.currentState == PortPlayer.State.SHOTGUN;
            bool triple = player.FiredShells == 3;
            float flashDuration = triple ? .175f : .135f;
            flareVisible = live && time < flashDuration;
            if (flareVisible)
            {
                flareIndex = Mathf.Min(3, (int)(4f * time / flashDuration));
                flarePos = Point(168, 87);
            }
            // kameraya bağlı kırmızı ışık: servis koridoru gölgelendiricisi _FlashPoint ile okur
            float energy = (triple ? 16f : player.FiredShells == 2 ? 10f : 6.5f) * Mathf.Pow(Mathf.Max(0f, 1f - time / (triple ? .2f : .155f)), 2f);
            if (live && player.Charging)
            {
                float heat = player.BarrelHeat;
                energy += heat * heat * (3.6f + .25f * Mathf.Sin(Time.time * 23f));
                ventDelay -= dt;
                if (heat > .2f && ventDelay <= 0)
                {
                    float rib = Rand(0, 1);
                    EmitPuff(Point(245 + 82 * rib, 113 + 35 * rib), true);
                    ventDelay = Mathf.Lerp(.16f, .065f, heat);
                }
            }
            else ventDelay = 0;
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
                EmitPuff(Point(245 + k * 40, 113 + k * 17), true);
                nextSteam += 0.112f;
            }
            var g = player.shotgun;
            bool pumping = g.animation == "shotgun_pump";
            for (int j = flights.Count - 1; j >= 0; j--)
            {
                var flight = flights[j];
                flight.elapsed += dt;
                // Original pump cadence, then repeat the final pose duration.
                while (true)
                {
                    float span = P.span[Mathf.Min(9 + flight.step, 15)];
                    if (flight.elapsed < span) break;
                    flight.elapsed -= span;
                    flight.previousPose = flight.pose;
                    flight.pose += span;
                    flight.step++;
                }
                // A low arc may land before a higher one that was ejected earlier.
                bool landed = true;
                for (int i = 0; i < flight.count; ++i)
                    if (ShellPosition(flight, i, flight.previousPose).y < 1080f) { landed = false; break; }
                if (landed)
                {
                    player.CasingsLanded(flight.count);
                    flights.RemoveAt(j);
                }
            }
            if (live && !fired && pumping && g.frame >= 2 && player.FiredShells > 0)
            {
                fired = true;
                flights.Add(new Ejection { start = Point(555,205), count = player.FiredShells, pattern = PickPattern(player.FiredShells) });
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

        void Cell(Texture2D tex, int[] rects, int i, Vector2 center, float scale, Vector2 offset, Material tint = null)
        {
            int k = i * 4;
            float w = rects[k + 2], h = rects[k + 3];
            var r = player.ToScreen(center.x + offset.x * scale - w * scale / 2f, center.y + offset.y * scale - h * scale / 2f, w * scale, h * scale);
            var uv = PortData.UV(tex, rects[k], rects[k + 1], w, h);
            if (tint) Graphics.DrawTexture(r, tex, uv, 0, 0, 0, 0, tint);
            else Graphics.DrawTexture(r, tex, uv, 0, 0, 0, 0);
        }

        // z_index -1: parlama silahın arkasında
        public void DrawBehind()
        {
            if (player.currentState != PortPlayer.State.SHOTGUN) return;
            if (flareVisible) Cell(flashTex, P.flash, flareIndex, flarePos, player.FiredShells == 3 ? 9f : player.FiredShells == 2 ? 6.5f : 3f, Vector2.zero);
        }

        float ShellDelay(Ejection flight, int i)
        {
            int step = releaseSteps[flight.pattern,i];
            float delay = 0;
            for (int j = 0; j < step; j++) delay += P.span[9+j];
            return delay;
        }

        Vector2 ShellPosition(Ejection flight, int i, float pose)
        {
            float t = Mathf.Max(0, pose - ShellDelay(flight,i));
            int path = paths[flight.pattern,i];
            float vx = path == 0 ? 1380 : path == 1 ? 1210 : 1020;
            float vy = path == 0 ? -1370 : path == 1 ? -980 : -1620;
            float dx = vx*t;
            // Leave room for the rotated shell at the right edge.
            float room = Mathf.Max(0, 960f + 540f*Screen.width/Screen.height - 72f - flight.start.x);
            float bend = room * .68f;
            if (room > 0 && dx > bend)
                dx = room - (room-bend)*Mathf.Exp(-(dx-bend)/(room-bend));
            return Snap(flight.start + new Vector2(dx,vy*t+4520f*t*t),3f);
        }

        public void DrawFront()
        {
            DrawCases();
            foreach (var flight in flights)
            for (int i = 0; i < flight.count; i++)
            {
                float t = flight.pose - ShellDelay(flight,i);
                if (t < 0) continue;
                if (ShellPosition(flight,i,flight.previousPose).y >= 1080f) continue;
                Vector2 pos = ShellPosition(flight,i,flight.pose);
                // Keep the last visible pose straddling the bottom at the original cadence.
                if (pos.y > 1080f) pos.y = 1092f;
                int index = t < .073f ? 0 : t < .154f ? 1 : 2;
                float back = index == 0 ? 0 : index == 1 ? .76f : 1.32f;
                int path = paths[flight.pattern,i];
                float rotation = Mathf.Round(((5.2f+path)*t-back+path*.28f)/.09f)*.09f;
                var m=player.StartRotation(rotation*Mathf.Rad2Deg,player.ToScreen(pos.x,pos.y,0,0).position);
                Cell(shellTex,P.shells,index,pos,3f,Vector2.zero);
                player.EndRotation(m);
            }
            foreach (var p in particles)
            {
                if(p.rifle && !rifleSteam)continue;
                if (p.blue && !blueSteam) continue;
                if(!p.blue && !p.rifle && player.currentState!=PortPlayer.State.SHOTGUN)continue;
                int idx = p.index + Mathf.Min(9, (int)(p.age / p.life * 10f));
                Cell(cloudTex, P.clouds, idx, p.pos, p.rifle?1.95f:3f, new Vector2(0, -16), p.rifle?rifleSteam:p.blue?blueSteam:null);
            }
        }
    }
}
