// Kask HUD'u (hud_maket_v2/v3 birebir): HUD önce 1080 piksel yüksekliğinde ayrı bir dokuya çizilir,
// sonra tek gölgelendiricide kask camı eğriliği, renk sapması, ışıma, tarama çizgisi, kask kenarı,
// cam yansıması ve hasar paraziti ile ekranın üstüne bindirilir.
//
// Renk kuralı: kehribar = Öz (can), mavi = zırh, kırmızı = rejim/tehlike, HUD = nane fosfor yeşili.
// Bütün yazılar Loc tablosundan gelir (Resources/Port/lang/en.txt, tr.txt).
//
// Dışarıdan kullanım:
//   HelmetHud.Leader("LEADER_01")        Lider iletimi (en yüksek öncelik, kuyruk)
//   HelmetHud.Objective("OBJ_CLEAR")     yeni hedef (kuyruk, hedef satırında yazılır)
//   HelmetHud.SystemMsg("MSG_...")          sistem mesajı (kuyruk) / HelmetHud.Alert(...) kırmızı
//   HelmetHud.Notice("HUD_LOG_ADDED")    sağ alt kısa bildirim (kuyruğa girmez)
//   HelmetHud.WeaponAcquired(slot)       yeni silah yuvası büyür, "WEAPON ACQUIRED"
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hegemony.Port
{
    // ------------------------------------------------------------------ metin tablosu
    public static class Loc
    {
        static Dictionary<string, string> map, fallback;
        static string language = "en";
        public static string Language
        {
            get { return language; }
            set { language = value; map = null; }
        }

        static Dictionary<string, string> Load(string lang)
        {
            var d = new Dictionary<string, string>();
            var ta = Resources.Load<TextAsset>("Port/lang/" + lang);
            if (ta == null) return d;
            foreach (var raw in ta.text.Split('\n'))
            {
                var line = raw.TrimEnd('\r');
                if (line.Length == 0 || line[0] == '#') continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                d[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim().Replace("\\n", "\n");
            }
            return d;
        }

        // Anahtar tabloda yoksa metnin kendisi döner (ham metin de verilebilir).
        public static string T(string key)
        {
            if (string.IsNullOrEmpty(key)) return "";
            if (map == null) { map = Load(language); fallback = language == "en" ? map : Load("en"); }
            string v;
            if (map.TryGetValue(key, out v)) return v;
            if (fallback.TryGetValue(key, out v)) return v;
            return key;
        }
    }

    // ------------------------------------------------------------------ GL çizim yardımcısı
    public class HudPainter
    {
        readonly Material mat;
        Texture current;
        float currentAlphaOnly = -1f;
        bool open;
        bool linear;
        public float alpha = 1f;

        public HudPainter(Material m)
        {
            mat = m;
            linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
        }

        void Use(Texture t, float alphaOnly)
        {
            if (open && t == current && alphaOnly == currentAlphaOnly) return;
            if (open) GL.End();
            mat.mainTexture = t;
            mat.SetFloat("_AlphaOnly", alphaOnly);
            mat.SetPass(0);
            GL.Begin(GL.TRIANGLES);
            open = true; current = t; currentAlphaOnly = alphaOnly;
        }

        public void End() { if (open) GL.End(); open = false; current = null; }

        void C(Color c)
        {
            c.a *= alpha;
            if (linear) { float a = c.a; c = c.linear; c.a = a; }
            GL.Color(c);
        }

        void V(float x, float y, float u, float v) { GL.TexCoord2(u, v); GL.Vertex3(x, y, 0f); }

        public void Tri(Vector2 a, Vector2 b, Vector2 c, Color col)
        {
            Use(Texture2D.whiteTexture, 0f); C(col);
            V(a.x, a.y, .5f, .5f); V(b.x, b.y, .5f, .5f); V(c.x, c.y, .5f, .5f);
        }

        public void Poly(IList<Vector2> p, Color col)
        {
            for (int i = 1; i + 1 < p.Count; i++) Tri(p[0], p[i], p[i + 1], col);
        }

        public void Rect(float x, float y, float w, float h, Color col)
        {
            Use(Texture2D.whiteTexture, 0f); C(col);
            V(x, y, 0, 0); V(x + w, y, 0, 0); V(x + w, y + h, 0, 0);
            V(x, y, 0, 0); V(x + w, y + h, 0, 0); V(x, y + h, 0, 0);
        }

        public void Line(Vector2 a, Vector2 b, float w, Color col)
        {
            Vector2 d = b - a;
            if (d.sqrMagnitude < 1e-6f) return;
            Vector2 n = new Vector2(-d.y, d.x).normalized * (w * 0.5f);
            Use(Texture2D.whiteTexture, 0f); C(col);
            V(a.x + n.x, a.y + n.y, 0, 0); V(b.x + n.x, b.y + n.y, 0, 0); V(b.x - n.x, b.y - n.y, 0, 0);
            V(a.x + n.x, a.y + n.y, 0, 0); V(b.x - n.x, b.y - n.y, 0, 0); V(a.x - n.x, a.y - n.y, 0, 0);
        }

        public void Outline(IList<Vector2> p, float w, Color col)
        {
            for (int i = 0; i < p.Count; i++)
            {
                Vector2 a = p[i], b = p[(i + 1) % p.Count];
                Vector2 d = (b - a).normalized * (w * 0.5f);
                Line(a - d, b + d, w, col);
            }
        }

        // Halka parçası (derece; ekran y aşağı)
        public void Band(float cx, float cy, float r1, float r2, float a0, float a1, Color col, int steps = 6)
        {
            for (int i = 0; i < steps; i++)
            {
                float t0 = Mathf.Deg2Rad * Mathf.Lerp(a0, a1, i / (float)steps);
                float t1 = Mathf.Deg2Rad * Mathf.Lerp(a0, a1, (i + 1) / (float)steps);
                var p0 = new Vector2(cx + r1 * Mathf.Cos(t0), cy + r1 * Mathf.Sin(t0));
                var p1 = new Vector2(cx + r2 * Mathf.Cos(t0), cy + r2 * Mathf.Sin(t0));
                var p2 = new Vector2(cx + r2 * Mathf.Cos(t1), cy + r2 * Mathf.Sin(t1));
                var p3 = new Vector2(cx + r1 * Mathf.Cos(t1), cy + r1 * Mathf.Sin(t1));
                Tri(p0, p1, p2, col); Tri(p0, p2, p3, col);
            }
        }

        public void Disc(float cx, float cy, float r, Color col)
        {
            for (int i = 0; i < 12; i++)
            {
                float t0 = i * Mathf.PI / 6f, t1 = (i + 1) * Mathf.PI / 6f;
                Tri(new Vector2(cx, cy), new Vector2(cx + r * Mathf.Cos(t0), cy + r * Mathf.Sin(t0)),
                    new Vector2(cx + r * Mathf.Cos(t1), cy + r * Mathf.Sin(t1)), col);
            }
        }

        public void Image(Texture t, float x, float y, float w, float h, Color col)
        {
            Use(t, 0f); C(col);
            V(x, y, 0, 1); V(x + w, y, 1, 1); V(x + w, y + h, 1, 0);
            V(x, y, 0, 1); V(x + w, y + h, 1, 0); V(x, y + h, 0, 0);
        }

        static float Ascent(Font f, int size)
        {
            if (f.ascent > 0 && f.fontSize > 0) return f.ascent * size / (float)f.fontSize;
            return size * 0.8f;
        }

        public float Width(Font f, string s, int size)
        {
            End();
            f.RequestCharactersInTexture(s, size);
            float w = 0f;
            CharacterInfo ci;
            foreach (char ch in s) if (f.GetCharacterInfo(ch, out ci, size)) w += ci.advance;
            return w;
        }

        // Harfin gerçek çizilen sol ve sağ kenarı. Rakamların, özellikle 1'in, yanındaki boşluğu saymaz.
        public void Ink(Font f, string s, int size, out float left, out float right)
        {
            End();
            f.RequestCharactersInTexture(s, size);
            left = right = 0f;
            float pen = 0f;
            bool first = true;
            CharacterInfo ci;
            foreach (char ch in s)
            {
                if (!f.GetCharacterInfo(ch, out ci, size)) continue;
                if (ci.maxX > ci.minX)
                {
                    if (first) left = pen + ci.minX;
                    right = pen + ci.maxX;
                    first = false;
                }
                pen += ci.advance;
            }
        }

        // Çizilen kenarı x'e oturtur: right=false sol kenar, true sağ kenar. room'a sığana dek küçülür.
        // Dönen değer, yazının karşı kenarıdır.
        public float InkText(Font f, string s, float x, float y, int size, Color col, bool right, float room, int min = 11)
        {
            float a, b;
            Ink(f, s, size, out a, out b);
            int fit = size;
            while (fit > min && b - a > room) Ink(f, s, --fit, out a, out b);
            // Küçülen yazı aynı orta çizgide kalır.
            Text(f, s, right ? x - b : x - a, y + (size - fit) * .5f, fit, col);
            return right ? x - (b - a) : x + (b - a);
        }

        // y = satırın üstü (PIL 'la' tutturması). align: 0 sol, 1 orta, 2 sağ. Satır sonu desteklenir.
        public void Text(Font f, string s, float x, float y, int size, Color col, int align = 0, float lineGap = 1.1f)
        {
            if (string.IsNullOrEmpty(s)) return;
            var lines = s.Split('\n');
            float asc = Ascent(f, size);
            for (int li = 0; li < lines.Length; li++)
            {
                string line = lines[li];
                float w = Width(f, line, size);
                float pen = align == 0 ? x : align == 1 ? x - w * 0.5f : x - w;
                float baseY = y + asc + li * size * lineGap;
                Use(f.material.mainTexture, 1f); C(col);
                CharacterInfo ci;
                foreach (char ch in line)
                {
                    if (!f.GetCharacterInfo(ch, out ci, size)) continue;
                    float x0 = pen + ci.minX, x1 = pen + ci.maxX;
                    float yT = baseY - ci.maxY, yB = baseY - ci.minY;
                    GL.TexCoord2(ci.uvTopLeft.x, ci.uvTopLeft.y); GL.Vertex3(x0, yT, 0);
                    GL.TexCoord2(ci.uvTopRight.x, ci.uvTopRight.y); GL.Vertex3(x1, yT, 0);
                    GL.TexCoord2(ci.uvBottomRight.x, ci.uvBottomRight.y); GL.Vertex3(x1, yB, 0);
                    GL.TexCoord2(ci.uvTopLeft.x, ci.uvTopLeft.y); GL.Vertex3(x0, yT, 0);
                    GL.TexCoord2(ci.uvBottomRight.x, ci.uvBottomRight.y); GL.Vertex3(x1, yB, 0);
                    GL.TexCoord2(ci.uvBottomLeft.x, ci.uvBottomLeft.y); GL.Vertex3(x0, yB, 0);
                    pen += ci.advance;
                }
            }
        }

        // Kelime kaydırma (genişliğe göre satırlara böler)
        public string Wrap(Font f, string s, int size, float maxW)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var para in s.Split('\n'))
            {
                if (sb.Length > 0) sb.Append('\n');
                string line = "";
                foreach (var word in para.Split(' '))
                {
                    string test = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && Width(f, test, size) > maxW) { sb.Append(line).Append('\n'); line = word; }
                    else line = test;
                }
                sb.Append(line);
            }
            return sb.ToString();
        }
    }

    // ------------------------------------------------------------------ HUD
    [DefaultExecutionOrder(100)]
    public class HelmetHud : MonoBehaviour
    {
        public static HelmetHud Instance;
        public static bool Active { get { return Instance != null && Instance.isActiveAndEnabled; } }

        // --- renkler (maket) ---
        static readonly Color G = C255(126, 255, 178), GD = C255(52, 140, 100), GF = C255(20, 60, 44);
        static readonly Color AMBER = C255(255, 176, 46), BLUE = C255(80, 170, 255), RED = C255(205, 35, 28), WH = C255(238, 234, 226);
        static Color C255(int r, int g, int b, int a = 255) { return new Color(r / 255f, g / 255f, b / 255f, a / 255f); }
        static Color A(Color c, float a) { c.a *= a; return c; }

        [Header("Kask camı")]
        public float curvature = 0.045f;
        [Range(0f,.25f)] public float cornerBend = .16f;   // göstergelerin iç bükey ekrandaki kavisi
        [Range(0f,60f)] public float visorLip = 24f;        // vizörün üst ve alt dudağı (1080p piksel)
        public bool flipComposite;            // HUD ters çıkarsa işaretle (grafik API farkı)
        public bool helmetOverlay = true;
        public float lowOzThreshold = 25f;

        const float H = 1080f;
        float W = 1920f;
        RenderTexture rt;
        Material drawMat, compMat;
        HudPainter p;
        Font hudFont, digits, vt, term;
        Texture2D[] icons = new Texture2D[5];
        PortPlayer player;

        // --- durum ---
        int lastSerial = -1;
        float barTimer, barAlpha;
        float[] slotW = { 0, 78, 78, 78, 78 }, slotH = { 0, 60, 60, 60, 60 };
        int acquiredSlot; float acquiredTimer;
        float shownOz = 100f, shownArmor = 100f;
        float glitch, noticeTimer; string noticeText = "";
        float objectiveY;
        const float DashRowHeight=39f;
        GroundWalk walk;
        float electricHighlight;
        float surge, surgeAlpha;      // sağ göstergede mevcut şeridin üstüne binen şarj
        int surgeSlot;
        string objective = "";

        enum Kind { Leader = 0, Objective = 1, System = 2, Alert = 3 }
        class Msg { public Kind kind; public string text, reply, footer; public string[] rows; public float hold; public int order; }
        readonly List<Msg> queue = new List<Msg>();
        Msg cur; float curT, curDur; int orderCounter;
        string leaderWrapped;

        // ---------------------------------------------------------------- statik API
        public static void Leader(string keyOrText) { Push(Kind.Leader, keyOrText); }
        public static void Objective(string keyOrText) { Push(Kind.Objective, keyOrText); }
        public static void SystemMsg(string keyOrText, float seconds = -1f) { Push(Kind.System, keyOrText, seconds); }
        public static void Alert(string keyOrText, float seconds = -1f) { Push(Kind.Alert, keyOrText, seconds); }
        public static void SetObjectiveSilent(string keyOrText) { var h = Ensure(); if (h != null) h.objective = Loc.T(keyOrText); }
        public static void Notice(string keyOrText, float seconds = 2.3f)
        {
            var h = Ensure(); if (h == null) return;
            h.noticeText = Loc.T(keyOrText); h.noticeTimer = seconds; h.noticeAt=Time.unscaledTime;
        }
        public static void WeaponAcquired(int slot)
        {
            var h = Ensure(); if (h == null) return;
            h.acquiredSlot = slot; h.acquiredTimer = 2.6f; h.barTimer = 3.2f;
        }
        public static void Hit(float strength = 1f) { var h = Ensure(); if (h != null) h.glitch = Mathf.Max(h.glitch, strength); }

        public static void Report(string text,string reply) => Push(Kind.System,text,-1f,reply);
        // Ortadaki bulgu kartı. Satır "ETİKET|DEĞER" biçiminde, değerin başındaki ! kırmızı yazar.
        // reply verilirse kart Lider'e gönderilir, çubuk dolunca Lider yanıtlar.
        // Küçük kayıt yazısı. Ortadaki kartların yerini almaz.
        string savedText;float savedAt=-9;
        public static void Saved(string text){var h=Ensure();if(h==null)return;h.savedText=text;h.savedAt=Time.unscaledTime;}
        static bool IsCard(Msg m)=>m!=null && m.kind==Kind.System && (m.rows!=null || m.text.Contains("\n") || m.text.Contains("  /  "));
        // Üst katta yakında uyanık düşman varken bilgi kartı açılmaz, dövüş bitince gelir.
        float nextFight;bool fight;
        bool Fight(){
            if(!walk || !walk.OnDeck)return false;
            if(walk.Sealed)return true;
            if(Time.unscaledTime<nextFight)return fight;
            nextFight=Time.unscaledTime+.2f;fight=false;
            foreach(var t in PortPlayer.Targets){
                var c=t as Component;
                if(!c || t.IsCorpse || (t is PortSoldier s && !s.isAwakened))continue;
                if((c.transform.position-player.transform.position).sqrMagnitude<256){fight=true;break;}
            }
            return fight;
        }
        // Kart ekranda ya da sırada: pusular bekler.
        internal static bool CardUp{get{
            var h=Instance;
            return h!=null && (IsCard(h.cur) || (!h.Fight() && h.queue.Exists(IsCard)));
        }}
        public static void Finding(string title,string[] rows,string footer=null,string reply=null)
        {
            var h = Ensure(); if (h == null) return;
            h.queue.Add(new Msg { kind=Kind.System, text=title, rows=rows, footer=footer, reply=reply, hold=-1f, order=h.orderCounter++ });
        }
        static void Push(Kind k, string keyOrText, float seconds = -1f,string reply=null)
        {
            var h = Ensure(); if (h == null) return;
            var m = new Msg { kind = k, text = Loc.T(keyOrText), hold = seconds, order = h.orderCounter++, reply=reply };
            // kısa süreli sistem mesajı (ör. yavaş çekim) ekrandaki sistem mesajının yerine geçer, kuyruğu tıkamaz
            if (seconds > 0f && (k == Kind.System || k == Kind.Alert))
            {
                h.queue.RemoveAll(q => q.hold > 0f && (q.kind == Kind.System || q.kind == Kind.Alert));
                if (h.cur != null && (h.cur.kind == Kind.System || h.cur.kind == Kind.Alert)) h.cur = null;
            }
            h.queue.Add(m);
        }

        static HelmetHud Ensure()
        {
            if (Instance != null) return Instance;
            var pl = PortPlayer.Instance;
            if (pl == null) return null;
            return pl.gameObject.AddComponent<HelmetHud>();
        }

        // ---------------------------------------------------------------- kurulum
        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            player = GetComponent<PortPlayer>();
            if (player == null) player = PortPlayer.Instance;
            drawMat = LoadMat("Port/HudDraw", "Hegemony/HudDraw");
            compMat = LoadMat("Port/HudHelmet", "Hegemony/HudHelmet");
            p = new HudPainter(drawMat);
            hudFont = Resources.Load<Font>("Port/fonts/Audiowide");
            digits = Resources.Load<Font>("Port/fonts/DSEG7Classic");
            vt = Resources.Load<Font>("Port/fonts/VT323");
            if (hudFont == null) hudFont = Font.CreateDynamicFontFromOSFont("Consolas", 32);
            term = ConsoleFont();
            if (digits == null) digits = hudFont;
            if (vt == null) vt = hudFont;
            if (term == null) term = vt;
            for(int i=1;i<=3;i++)icons[i]=WeaponSymbol(i);
            icons[4]=Icon("grenade_launcher");
            LoadCracks();
            leaderFeed=LoadLeaderFeed();
            walk = GetComponent<GroundWalk>();
            objectiveY = 74f + DashRowHeight;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach(var icon in icons)if(icon)Destroy(icon);
            if(stain)Destroy(stain);
            if(leaderFeed)Destroy(leaderFeed);
            if(cracks)Destroy(cracks);
            if (rt != null) { rt.Release(); Destroy(rt); }
        }

        // Windows komut isteminin kendi yazı tipi. Bilgisayarda yoksa VT323 kalır.
        static Font ConsoleFont()
        {
            var installed = Font.GetOSInstalledFontNames();
            if (installed == null) return null;
            foreach (var name in new[] { "Consolas", "Lucida Console" })
                if (Array.IndexOf(installed, name) >= 0) return Font.CreateDynamicFontFromOSFont(name, 32);
            return null;
        }

        static Material LoadMat(string res, string shader)
        {
            var m = Resources.Load<Material>(res);
            if (m != null) return new Material(m);
            var sh = Shader.Find(shader);
            if (sh == null) { Debug.LogError("HUD gölgelendiricisi yok: " + shader + " (Hegemony menüsünden sahneyi bir kez kur)"); sh = Shader.Find("Hidden/Internal-Colored"); }
            return new Material(sh);
        }

        // Side profiles on a 24-row pixel grid. Keep the brightest edges and
        // the characteristic power cells visible even in the collapsed slots.
        public static Texture2D WeaponSymbol(int slot)
        {
            int w=slot==1?40:slot==2?64:68;
            var pixels=new Color32[w*24];
            Color32 shadow=new Color32(17,53,53,255),steel=new Color32(57,135,119,255),
                rim=new Color32(143,242,195,255),shine=new Color32(211,255,230,255);
            void Box(int x,int y,int width,int height,Color32 c){
                for(int j=y;j<y+height;j++)
                for(int i=x;i<x+width;i++)pixels[(23-j)*w+i]=c;
            }
            void Grip(int x,int y,int length){
                Box(x-9,y,13,1,rim);
                Box(x-9,y,1,5,steel);
                Box(x-9,y+4,10,1,rim);
                Box(x-4,y,1,3,rim);
                Box(x-5,y+2,1,1,rim);
                for(int j=0;j<length;j++){
                    int u=x+j/3;
                    Box(u,y+j,8,1,shadow);
                    Box(u,y+j,1,1,rim);
                    Box(u+2,y+j,5,1,j%3==0?steel:shadow);
                    Box(u+7,y+j,1,1,steel);
                }
                Box(x+(length-1)/3-1,y+length-1,10,2,rim);
            }
            if(slot==1){
                var coil=new Color32(56,206,255,255);
                Grip(24,11,11);
                Box(3,4,33,7,steel); Box(5,3,29,1,shine);
                Box(4,2,3,2,rim); Box(30,2,4,2,rim);
                Box(2,5,4,5,shadow); Box(2,5,1,5,rim);
                Box(6,10,17,3,shadow); Box(7,12,14,1,rim);
                for(int i=8;i<19;i+=3)Box(i,10,1,2,steel);
                Box(7,4,17,6,shadow); Box(8,5,15,4,coil);
                for(int i=9;i<23;i+=3){
                    Box(i,4,1,5,shine); Box(i+1,5,1,5,new Color32(14,117,177,255));
                }
                Box(24,4,11,1,rim); Box(25,9,11,2,shadow);
                for(int i=27;i<=33;i+=3)Box(i,5,1,4,shadow);
                Box(35,5,2,4,rim); Box(27,14,2,5,coil);
            }else if(slot==2){
                var red=new Color32(255,59,55,255);
                var hot=new Color32(255,171,113,255);
                Grip(46,13,9);
                Box(2,4,39,6,steel); Box(2,4,36,1,shine);
                Box(1,4,2,6,rim); Box(5,2,2,2,shine);
                for(int i=5;i<=11;i+=3)Box(i,6,1,3,shadow);
                Box(3,11,35,3,steel); Box(4,11,32,1,rim);
                Box(14,10,19,6,shadow); Box(15,15,17,1,rim);
                for(int i=16;i<=31;i+=3)Box(i,12,1,3,steel);
                Box(14,4,23,7,shadow); Box(15,5,21,5,red);
                for(int i=0;i<21;i++){
                    int j=Mathf.Abs(i%6-3);
                    Box(15+i,5+j,1,1,hot); Box(15+i,9-j,1,1,shadow);
                }
                Box(37,4,22,10,steel); Box(39,3,17,1,shine);
                Box(39,5,15,8,shadow); Box(40,6,10,5,red);
                Box(41,7,7,1,hot); Box(42,9,4,1,hot);
                Box(55,1,2,4,rim); Box(59,5,3,7,rim);
                Box(55,7,6,4,shadow);
                for(int i=55;i<=59;i+=2)Box(i,8,1,2,red);
                Box(53,13,6,2,rim);
            }else{
                var violet=new Color32(225,126,255,255);
                Grip(41,12,10);
                Box(1,6,16,3,steel); Box(1,5,6,5,rim); Box(2,6,4,3,shadow);
                Box(8,3,3,4,rim); Box(12,4,38,8,steel);
                Box(12,4,37,1,shine); Box(13,6,34,5,shadow);
                Box(14,7,30,1,violet); Box(14,8,13,4,steel);
                for(int i=15;i<27;i+=3)Box(i,8,1,3,violet);
                for(int i=29;i<45;i+=3)Box(i,3,2,1,rim);
                Box(43,1,3,3,rim); Box(27,5,2,8,rim);
                Box(30,9,14,1,violet); Box(45,8,2,2,violet);
                Box(28,12,8,10,shadow); Box(28,12,1,10,rim);
                Box(29,21,8,2,steel); Box(34,12,1,9,steel);
                for(int j=13;j<21;j+=2)Box(30,j,3,1,steel);
                Box(49,6,15,4,steel); Box(50,6,13,1,rim);
                Box(56,8,9,6,shadow); Box(62,5,4,12,rim);
                for(int i=0;i<9;i++)Box(54+i,10+i/2,1,2,steel);
            }
            var t=new Texture2D(w,24,TextureFormat.RGBA32,false);
            t.filterMode=FilterMode.Point;
            t.wrapMode=TextureWrapMode.Clamp;
            t.SetPixels32(pixels);t.Apply(false,true);
            return t;
        }

        // Simgeler .bytes olarak saklanır: Unity sıkıştırması 4 tonlu piksel çizimi bozmasın diye.
        static Texture2D Icon(string name)
        {
            var ta = Resources.Load<TextAsset>("Port/hud/" + name);
            if (ta == null) return null;
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.LoadImage(ta.bytes);
            t.filterMode = FilterMode.Point; t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }

        void EnsureRT()
        {
            W = Mathf.Round(H * Screen.width / Mathf.Max(1f, Screen.height));
            int w = (int)W;
            if (rt != null && rt.width == w) return;
            if (rt != null) { rt.Release(); Destroy(rt); }
            rt = new RenderTexture(w, (int)H, 0, RenderTextureFormat.ARGB32);
            rt.useMipMap = true; rt.autoGenerateMips = true;
            rt.filterMode = FilterMode.Trilinear; rt.wrapMode = TextureWrapMode.Clamp;
            rt.Create();
        }

        // ---------------------------------------------------------------- güncelleme
        // Read only the 8x4 mip of the world, before any weapon or GUI draws.
        // The corridor uses emissive materials rather than Unity Light objects.
        CommandBuffer lightProbePass;
        RenderTexture lightProbeRT;
        Camera sampledEye;
        float nextSample;
        bool readingLight;
        Vector4 lightTarget=new Vector4(.62f,.86f,1,.45f), glassLight=new Vector4(.62f,.86f,1,.45f);
        Vector2 biasTarget,glassBias;

        void DetachProbe()
        {
            if(sampledEye)sampledEye.RemoveCommandBuffer(CameraEvent.AfterEverything,lightProbePass);
            sampledEye=null;
        }

        void OnDisable()
        {
            DetachProbe();
            lightProbePass?.Release();
            lightProbePass=null;
            if(lightProbeRT)Destroy(lightProbeRT);
            lightProbeRT=null;
            readingLight=false;
        }

        void LateUpdate()
        {
            DetachProbe();
            if(!player || player.IsPaused || !helmetOverlay)return;
            var eye=walk?walk.eye:player.cam;
            if(!eye || !eye.isActiveAndEnabled)return;
            var f=eye.transform.forward;
            float smooth=1-Mathf.Exp(-4.6f*Time.deltaTime);
            glassLight=Vector4.Lerp(glassLight,lightTarget,smooth);
            glassBias=Vector2.Lerp(glassBias,biasTarget+new Vector2(f.x*.055f+f.z*.035f,f.y*.13f),smooth);
            if(!SystemInfo.supportsAsyncGPUReadback || Time.time<nextSample || readingLight)return;
            if(lightProbePass==null){
                lightProbeRT=new RenderTexture(128,64,0,RenderTextureFormat.ARGB32){
                    useMipMap=true,autoGenerateMips=false,filterMode=FilterMode.Bilinear
                };
                lightProbeRT.Create();
                lightProbePass=new CommandBuffer{name="Visor / scene light"};
                lightProbePass.Blit(BuiltinRenderTextureType.CameraTarget,lightProbeRT);
                lightProbePass.GenerateMips(lightProbeRT);
                lightProbePass.RequestAsyncReadback(lightProbeRT,4,TextureFormat.RGBA32,ReadGlassLight);
                lightProbePass.SetRenderTarget(BuiltinRenderTextureType.CameraTarget);
            }
            nextSample=Time.time+.12f;
            readingLight=true;
            sampledEye=eye;
            eye.AddCommandBuffer(CameraEvent.AfterEverything,lightProbePass);
        }

        void ReadGlassLight(AsyncGPUReadbackRequest request)
        {
            if(!this || !isActiveAndEnabled)return;
            readingLight=false;
            if(request.hasError)return;
            var cells=request.GetData<Color32>();
            float sum=0;
            Vector2 centroid=Vector2.zero;
            Vector3 tint=Vector3.zero;
            for(int i=0;i<cells.Length;i++){
                Color c=cells[i];
                float value=Mathf.Max(c.r,Mathf.Max(c.g,c.b));
                float w=value*value;
                sum+=w;
                centroid+=new Vector2(i%8-3.5f,i/8-1.5f)*w;
                tint+=new Vector3(c.r,c.g,c.b)*w;
            }
            biasTarget=centroid/(sum+.08f)*.075f;
            tint/=Mathf.Max(.01f,Mathf.Max(tint.x,Mathf.Max(tint.y,tint.z)));
            tint=Vector3.Lerp(new Vector3(.62f,.86f,1),tint,.66f);
            lightTarget=new Vector4(tint.x,tint.y,tint.z,Mathf.SmoothStep(0,1,(sum/32-.006f)/.115f));
        }

        // ---- iletişim sesleri: açılış, harflerle yürüyen yumuşak bipler, kapanış
        const float CommOpen=.34f, CommVoice=.15f;
        AudioSource comm;
        AudioClip stewardOn,stewardOff,leaderOn,leaderOff,cardOn,cardRow,cardSend;
        readonly AudioClip[] stewardBlips=new AudioClip[3],leaderBlips=new AudioClip[3];
        string commLine;
        int commKind,commStep;            // 0 sessiz, 1 KÂHYA, 2 Lider, 3 bulgu kartı
        bool commSent;
        void LoadComm()
        {
            AudioClip Clip(string n)=>Resources.Load<AudioClip>("Port/snd/Comm"+n);
            comm=gameObject.AddComponent<AudioSource>();
            comm.playOnAwake=false;comm.spatialBlend=0;comm.priority=30;
            stewardOn=Clip("Steward");stewardOff=Clip("StewardEnd");leaderOn=Clip("Leader");leaderOff=Clip("LeaderEnd");
            cardOn=Clip("Card");cardRow=Clip("Row");cardSend=Clip("Send");
            for(int i=0;i<3;i++){stewardBlips[i]=Clip("StewardBlip"+i);leaderBlips[i]=Clip("LeaderBlip"+i);}
        }
        void Chirp(AudioClip clip,float volume){if(clip)comm.PlayOneShot(clip,volume);}
        void TickComm()
        {
            if(Time.timeScale<=0 || player.IsDead)return;
            if(!comm)LoadComm();
            string line=null;int kind=0;float age=0;
            if(walk && walk.StewardLine!=null){line=walk.StewardLine;kind=1;age=walk.StewardAge;}
            else if(cur!=null && cur.kind==Kind.Leader){line=cur.text;kind=2;age=curT;}
            else if(cur!=null && cur.kind==Kind.System && cur.rows!=null){line=cur.text;kind=3;age=curT;}
            if(kind!=commKind || line!=commLine){
                if(commKind==1 && kind!=1)Chirp(stewardOff,CommOpen*.7f);
                else if(commKind==2 && kind!=2)Chirp(leaderOff,CommOpen*.7f);
                // KÂHYA'nın ardışık cümleleri aynı hatta sürer, açılış bir kez çalar.
                if(kind==1 && commKind!=1)Chirp(stewardOn,CommOpen);
                if(kind==2)Chirp(leaderOn,CommOpen);
                if(kind==3)Chirp(line.StartsWith("KÂHYA")?stewardOn:cardOn,CommOpen*.85f);
                commKind=kind;commLine=line;commStep=kind==3?0:6;commSent=false;
            }
            if(kind==0)return;
            if(kind==3){
                int row=age<CardRowsAt?0:Mathf.Min(cur.rows.Length,1+(int)((age-CardRowsAt)/CardRowGap));
                if(row>commStep){commStep=row;Chirp(cardRow,CommVoice);}
                if(!commSent && cur.reply!=null && age>CardRowsAt+CardRowGap*cur.rows.Length+.2f){commSent=true;Chirp(cardSend,CommOpen*.8f);}
                return;
            }
            int shown=Mathf.Min(line.Length,(int)(age/LeaderRate));
            if(shown<commStep+3)return;
            commStep=shown-shown%3;
            char c=line[Mathf.Clamp(commStep-1,0,line.Length-1)];
            if(!char.IsLetterOrDigit(c))return;        // nokta ve kopukluklarda susar
            var set=kind==1?stewardBlips:leaderBlips;
            Chirp(set[(commStep*7+c)%3],CommVoice);
        }

        void Update()
        {
            if (player == null) { player = PortPlayer.Instance; if (player == null) return; }
            float dt = Time.unscaledDeltaTime;
            electricHighlight = Mathf.MoveTowards(electricHighlight, player.ElectricInput ? 1 : 0, dt * 7);
            TickSurge(dt);

            if (player.selectSerial != lastSerial)
            {
                barTimer = Mathf.Max(barTimer, 2.0f);
                lastSerial = player.selectSerial;
            }
            barTimer -= dt;
            barAlpha = Mathf.MoveTowards(barAlpha, barTimer > 0f ? 1f : 0f, dt / (barTimer > 0f ? 0.12f : 0.4f));
            int sel = BootSlot();
            if(walk && walk.Starting && walk.BootTime>=14.05f){barAlpha=1;barTimer=1;}
            for (int i = 1; i <= 4; i++)
            {
                bool big = i == sel;
                slotW[i] = Mathf.Lerp(slotW[i], big ? 300f : 78f, 1f - Mathf.Exp(-dt * 14f));
                slotH[i] = Mathf.Lerp(slotH[i], big ? 132f : 60f, 1f - Mathf.Exp(-dt * 14f));
            }
            acquiredTimer -= dt;
            noticeTimer -= dt;
            readAge=walk && (walk.GuardLog || walk.DeckNote!=null)?readAge+dt:0;
            glitch = Mathf.MoveTowards(glitch, 0f, dt / 0.4f);
            shownOz = Mathf.Lerp(shownOz, player.currentHealth, 1f - Mathf.Exp(-dt * 10f));
            shownArmor = Mathf.Lerp(shownArmor, player.currentArmor, 1f - Mathf.Exp(-dt * 10f));
            float bottom = 0;
            for(int i=1;i<=4;i++) bottom = Mathf.Max(bottom,slotH[i]);
            float row = (barAlpha > .001f ? 74 + bottom + 25 : 74) + DashRowHeight;
            objectiveY = Mathf.Max(row, Mathf.Lerp(objectiveY,row,1-Mathf.Exp(-dt*13)));

            // mesaj kuyruğu: aynı anda tek mesaj, öncelik Lider > hedef > sistem
            if(IsCard(cur) && Fight())curT=Mathf.Max(curT,curDur-.25f);      // saldırı başlarsa kart hemen kapanır
            if (cur != null)
            {
                if(!walk || (walk.StewardLine==null && walk.DeckNote==null))curT += dt;     // belge okunurken mesaj bekler
                if (curT >= curDur) {
                    if(cur.reply!=null)Leader(cur.reply);
                    cur = null;
                }
            }
            bool hold=queue.Count>0 && Fight();
            if (cur == null && queue.Count > 0 && (!walk || walk.StewardLine==null) && !(hold && queue.TrueForAll(IsCard)))
            {
                queue.Sort((a, b) => a.kind != b.kind ? ((int)Prio(a.kind)).CompareTo((int)Prio(b.kind)) : a.order.CompareTo(b.order));
                int first=hold?queue.FindIndex(m=>!IsCard(m)):0;
                cur = queue[first]; queue.RemoveAt(first); curT = 0f;
                int words = cur.text.Split(new[] { ' ', '\n' }, StringSplitOptions.RemoveEmptyEntries).Length;
                curDur = cur.hold > 0f ? cur.text.Length * TypeRate + cur.hold
                                       : cur.text.Length * TypeRate + Mathf.Max(2.5f, 0.3f * words) + 0.5f;
                if(cur.kind==Kind.Leader)curDur=cur.text.Length*LeaderRate+Mathf.Max(4f,.37f*words);
                if(cur.rows!=null)curDur=CardRowsAt+CardRowGap*cur.rows.Length+(cur.reply!=null?3.2f:2.9f);
                if (cur.kind == Kind.Objective) objective = cur.text;
                if (cur.kind == Kind.Leader) leaderWrapped = p.Wrap(vt, cur.text, 34, 418f);
            }
            TickComm();
        }

        const float LeaderRate=.055f;
        const float TypeRate = 0.028f;   // saniye / harf
        static int Prio(Kind k) { return k == Kind.Leader ? 0 : k == Kind.Objective ? 1 : 2; }
        static int Slot(PortPlayer.State s)
        {
            switch (s) { case PortPlayer.State.PISTOL: return 1; case PortPlayer.State.SHOTGUN: return 2; case PortPlayer.State.RIFLE: return 3; case PortPlayer.State.LAUNCHER: return 4; }
            return 0;
        }

        // ---------------------------------------------------------------- çizim
        // Composite in the weapon's repaint pass, after all foreground sprites.
        public static void DocumentBackdrop(){
            var oldMatrix=GUI.matrix;
            var oldColor=GUI.color;
            GUI.matrix=Matrix4x4.identity;
            GUI.color=new Color(.003f,.009f,.016f,.82f);
            GUI.DrawTexture(new Rect(-1,-1,Screen.width+2,Screen.height+2),Texture2D.whiteTexture,ScaleMode.StretchToFill);
            GUI.color=oldColor;
            GUI.matrix=oldMatrix;
        }

        public void DrawVisor()
        {
            if (Event.current.type != EventType.Repaint || player == null) return;
            if (player.IsPaused || player.IsDead) return;
            if(walk && (!walk.eye.enabled || (walk.lobby && walk.lobby.reading) ||
                (walk.dorm && walk.dorm.reading != 0))) return;
            EnsureRT();
            DrawHudTexture();
            UpdateGlassStains();
            SetCompositeParams(Screen.height);
            Graphics.DrawTexture(new UnityEngine.Rect(0, 0, Screen.width, Screen.height), rt, compMat);
        }

        // Low resolution glass pass. Each run is reconstructed from the same
        // path, so its wet trail remains even when the heavy tip has faded.
        const int GlassW=480, GlassH=270;
        struct Fleck {
            public int x,y,r,length,phase;
            public bool fragment,amber;
            public float start,delay,duration;
        }
        readonly List<Fleck> flecks=new List<Fleck>(256);
        readonly System.Random spray=new System.Random();
        Texture2D stain;
        Color32[] glassPixels;
        float nextGlassFrame;

        public void SplashGlass(Vector3 hit,int shells,bool amber=false)
        {
            if(!player || !player.cam || player.IsDead)return;
            Vector3 delta=hit-player.cam.transform.position;
            float distance=delta.magnitude;
            if(distance>=3.5f || Vector3.Dot(delta,player.cam.transform.forward)<=0)return;
            float strength=Mathf.Clamp01((3.5f-distance)/2.6f+.09f*shells);
            float side=player.cam.WorldToViewportPoint(hit).x-.5f;
            int sign=Mathf.Abs(side)<.045f?(spray.Next(2)==0?-1:1):(side>0?1:-1);
            int clusters=2+Mathf.RoundToInt(4*strength);
            for(int i=0;i<clusters;i++){
                int x=240+sign*spray.Next(74,216), y=spray.Next(56,246);
                if(i==1)sign=-sign;
                for(int j=0;j<17;j++){
                    bool piece=j==2 && (i==0 || i==clusters-1 || (i==2 && clusters>=5));
                    int spread=j<4?12:54;
                    int radius=j==0?4+Mathf.RoundToInt(6*strength):j<4?spray.Next(2,6):spray.Next(1,3);
                    flecks.Add(new Fleck{
                        x=x+spray.Next(-spread,spread+1),y=y+spray.Next(-spread,spread+1),
                        r=piece?4:radius,phase=spray.Next(256),start=Time.time,fragment=piece,amber=amber,
                        delay=(piece?.85f:.12f)+.0018f*spray.Next(300),
                        duration=(piece?3.1f:1.65f)+.01f*spray.Next(160),
                        length=j==0?spray.Next(48,114):j==2?spray.Next(18,44):0
                    });
                }
            }
            if(flecks.Count>255)flecks.RemoveRange(0,flecks.Count-255);
            nextGlassFrame=0;
        }

        // Bedene giren kurşun camın iç kenarına birkaç damla bırakır.
        public void Bleed(float u,float v)
        {
            for(int i=0;i<4;i++)
                flecks.Add(new Fleck{x=(int)(u*GlassW)+spray.Next(-26,27),y=(int)(v*GlassH)+spray.Next(-20,21),
                    r=spray.Next(1,i==0?5:3),phase=spray.Next(256),start=Time.time-3f,
                    delay=.1f,duration=1.7f,length=i==0?spray.Next(10,30):0});
            if(flecks.Count>255)flecks.RemoveRange(0,flecks.Count-255);
            nextGlassFrame=0;
        }

        bool amberGlass;     // o an çizilen lekenin rengi
        void GlassDot(int x,int y,int rx,int ry,Color32 color)
        {
            if(amberGlass)color=BloodSheet.Amber(color);
            for(int v=-ry;v<=ry;v++)for(int u=-rx;u<=rx;u++){
                int px=x+u,py=y+v;
                if(px<0 || px>=GlassW || py<0 || py>=GlassH)continue;
                if(u*u*ry*ry+v*v*rx*rx>rx*rx*ry*ry)continue;
                if((px-240)*(px-240)+(py-135)*(py-135)<33*33)continue;
                int index=py*GlassW+px;
                if(glassPixels[index].a<=color.a)glassPixels[index]=color;
            }
        }

        // Uneven silhouettes, dark folds and a small wet highlight.
        static readonly string[][] chipMasks={
            new[]{"...11......","..13421..1.",".1343321121","12332533221",".122343321.","..1222211..","..1311.....","...1......."},
            new[]{"....11..","...1321.","..14331.","..125321",".132321.","134321..","12321...",".121....",".11.....","..1....."},
            new[]{"..11...1....",".14311121...","13234433211.","123325221321",".112321..11.","...131......","...11......."}
        };
        static readonly Color32[] chipTones={
            default,new Color32(40,1,6,255),new Color32(83,3,9,255),
            new Color32(137,13,17,255),new Color32(183,45,38,255),new Color32(230,108,82,255)
        };
        void GlassChip(int x,int y,int phase,float opacity)
        {
            var rows=chipMasks[phase%chipMasks.Length];
            int dx=(phase&1)==0?1:-1;
            for(int v=0;v<rows.Length;v++)
            for(int u=0;u<rows[v].Length;u++){
                if(rows[v][u]=='.')continue;
                var tone=chipTones[rows[v][u]-'0'];
                tone.a=(byte)(255*opacity);
                GlassDot(x+dx*(u-rows[v].Length/2),y+rows.Length/2-v,0,0,tone);
            }
        }

        void UpdateGlassStains()
        {
            if(flecks.Count==0)return;
            float now=Time.time;
            if(!stain){
                stain=new Texture2D(GlassW,GlassH,TextureFormat.RGBA32,false);
                stain.filterMode=FilterMode.Point;
                stain.wrapMode=TextureWrapMode.Clamp;
                compMat.SetTexture("_GlassStains",stain);
                glassPixels=new Color32[GlassW*GlassH];
            }
            if(now>=nextGlassFrame){
                nextGlassFrame=now+1f/15;
                Array.Clear(glassPixels,0,glassPixels.Length);
                for(int i=flecks.Count-1;i>=0;i--){
                    var a=flecks[i];
                    float age=now-a.start;
                    if(age>=8){flecks.RemoveAt(i);continue;}
                    float opacity=1-Mathf.SmoothStep(0,1,(age-4.8f)/3.2f);
                    int r=a.r;
                    amberGlass=a.amber;
                    Color32 red=PortFX.Blood;
                    red.a=(byte)((125+a.phase%50)*opacity);
                    GlassDot(a.x,a.y,r,r+(a.phase%3),red);
                    if(a.length==0)continue;
                    float t=Mathf.Clamp01((age-a.delay)/a.duration);
                    int end=Mathf.RoundToInt(a.length*t*(.4f+.6f*t)),x=a.x;
                    for(int k=0;k<=end;k++){
                        x=a.x+Mathf.RoundToInt(Mathf.Sin(k*.114f+a.phase)*1.5f+k*((a.phase%9)-4)*.014f);
                        int width=Mathf.Max(1,r/3+((k+a.phase)/9)%2);
                        GlassDot(x,a.y-k,width,1,new Color32(113,3,7,(byte)(128*opacity)));
                        GlassDot(x-width+1,a.y-k,1,1,new Color32(81,1,5,(byte)(155*opacity)));
                    }
                    float thick=1-Mathf.SmoothStep(0,1,(age-a.delay-a.duration)/1.15f);
                    int y=a.y-end;
                    if(a.fragment){
                        GlassChip(x,y,a.phase,thick*opacity);
                        continue;
                    }
                    GlassDot(x,y,r-1,r+2,new Color32(68,1,5,(byte)(232*thick)));
                    GlassDot(x-r/2,y+2,r/2,r/2,new Color32(101,5,8,(byte)(240*thick)));
                    GlassDot(x+r/3,y-r/2,r/2,r/3,new Color32(42,0,4,(byte)(248*thick)));
                    GlassDot(x-r/2,y+3,1,1,new Color32(205,43,39,(byte)(252*thick)));
                }
                stain.SetPixels32(glassPixels);stain.Apply(false);
            }

        }

        void SetCompositeParams(float screenH)
        {
            compMat.SetVector("_GlassShift", new Vector4(0,0,flecks.Count>0?1f:0f,walk && walk.NightVision?1f:0f));
            compMat.SetVector("_LightTint",glassLight);
            compMat.SetVector("_LightBias",new Vector4(glassBias.x,glassBias.y,0,0));
            compMat.SetFloat("_BootAge",walk && walk.Starting ? walk.BootTime : -1f);
            compMat.SetFloat("_MapOpening",walk && walk.MapOpen ? 1f-walk.MapReveal : 0f);
            bool reading=walk && (walk.GuardLog || walk.DeckNote!=null);
            compMat.SetFloat("_Reading",reading?1f:0f);
            compMat.SetFloat("_K",walk && walk.MapOpen ? 0 : curvature);
            compMat.SetFloat("_CornerBend",walk && walk.MapOpen ? 0f : cornerBend);
            compMat.SetFloat("_Lip", visorLip);
            compMat.SetFloat("_Aspect", W / H);
            var suit=player.Suit;
            bool worn=suit && !(walk && walk.Starting);
            float fault=worn && !(walk && walk.MapOpen)?suit.Fault:0f;
            compMat.SetFloat("_Glitch", Mathf.Max(glitch,fault*.42f));
            compMat.SetFloat("_Fault",fault);
            compMat.SetVector("_Suit",worn?new Vector4(suit.Shown,suit.Target,suit.Renewing,suit.Danger):new Vector4(0,0,-1,0));
            compMat.SetVector("_Impact",worn?suit.Impact:Vector4.zero);
            compMat.SetFloat("_CrackSide",worn?suit.Side:1f);
            compMat.SetFloat("_FlipY", flipComposite ? 1f : 0f);
            compMat.SetFloat("_Overlay", helmetOverlay ? 1f : 0f);
            compMat.SetFloat("_ScreenH", screenH);
            compMat.SetFloat("_T", Time.unscaledTime);
        }

        void DrawHudTexture()
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            GL.Viewport(new UnityEngine.Rect(0, 0, rt.width, rt.height));
            GL.Clear(true, true, new Color(0, 0, 0, 0));
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, W, H, 0);
            p.alpha = 1f;
            if(walk && walk.Starting)DrawBoot(walk.BootTime);
            else if(walk && walk.GuardLog)DrawGuardLog();
            else if(walk && walk.DeckNote!=null)DrawRecord(walk.DeckNote.title,walk.DeckNote.body);
            else if(walk && walk.MapOpen)DrawFloorPlan();
            else {
                DrawNormalHud();
                if(walk && walk.LandingTitleAge<5.6f){
                    float age=walk.LandingTitleAge;
                    float fade=Mathf.SmoothStep(0,1,age/1.45f)*Mathf.SmoothStep(1,0,(age-3.05f)/2.55f);
                    p.Text(hudFont,"03   /   V E Y R A",W*.5f,H*.335f,50,A(WH,.74f*fade),1);
                }
            }
            p.End();
            GL.PopMatrix();
            RenderTexture.active = prev;
            GL.Viewport(new UnityEngine.Rect(0, 0, Screen.width, Screen.height));
        }

        // Açılış konsolu: yazılan komut, bastığı satır ve sonuç.
        sealed class BootStep
        {
            public readonly string command, label, result;
            public readonly bool error;
            public BootStep(string command, string label, string result, bool error = false)
            { this.command = command; this.label = label; this.result = result; this.error = error; }
        }
        const string BootPrompt = "C:\\ZIRH>";
        static readonly BootStep[] bootSteps={
            new BootStep("sys3161 /boot","Çekirdek yükleniyor",null),
            new BootStep("cekirdek /test","Çekirdek","HAZIR"),
            new BootStep("sinir /bagla","Sinir bağı","AKTİF"),
            new BootStep("yasam /durum","Yaşam desteği","AKTİF"),
            new BootStep("optik /ac","Optik sistem","AKTİF"),
            new BootStep("oz /olc","Öz [#####-----]","%50"),
            new BootStep("zirh /tara","Zırh","SAĞLAM"),
            new BootStep("silah /tara","Yuvalar taranıyor",null),
            new BootStep("yuva 01","Yuva 01","TABANCA"),
            new BootStep("enerji /durum","Enerji","AKTİF"),
            new BootStep("konum","VEYRA / ÖZ HASAT TESİSİ",null),
            new BootStep("ping fener","Fener ağı","YANIT YOK",true),
            new BootStep("role /yedek","Yedek röle","AKTİF"),
            new BootStep("kalibrasyon /bitir","Kalibrasyon tamamlandı.",null)
        };
        static readonly float[] bootMarks={4.52f,5.86f,7.02f,8.12f,9.23f,10.32f,11.68f,13.05f,14.63f,16.1f,17.55f,18.83f,20.18f,21.7f};
        int BootSlot(){
            if(!walk || !walk.Starting)return Slot(player.currentState);
            int i=(int)((walk.BootTime-14.05f)/.49f);
            return i>=0 && i<4?i+1:1;
        }
        static float Sweep(float age,float target){
            if(age<.47f)return Mathf.SmoothStep(0,1,age/.47f);
            if(age<.77f)return Mathf.SmoothStep(1,0,(age-.47f)/.30f);
            return Mathf.SmoothStep(0,target,(age-.77f)/.44f);
        }
        // Komut harf harf yazılır, çıktı hemen ardından basılır.
        static float BootTyping(int row){
            float span=(row+1<bootMarks.Length?bootMarks[row+1]:22.65f)-bootMarks[row];
            return Mathf.Min(span*.58f,bootSteps[row].command.Length*.052f);
        }
        static int BootCharacters(int row,float t){
            int length=bootSteps[row].command.Length;
            return Mathf.Clamp((int)((t-bootMarks[row])*length/BootTyping(row)),0,length);
        }
        public static int BootKey(float previous,float now){
            // One sound at most per rendered frame, even when several glyphs appear together.
            for(int row=bootSteps.Length-1;row>=0;row--){
                if(now<bootMarks[row])continue;
                int before=BootCharacters(row,previous);
                for(int n=BootCharacters(row,now)-1;n>=before;n--){
                    char c=bootSteps[row].command[n];
                    if(!char.IsWhiteSpace(c))return row+n;
                }
                break;
            }
            return -1;
        }
        struct ConsoleLine { public string text,result; public bool error; }
        readonly List<ConsoleLine> console=new List<ConsoleLine>(40);
        const int ConsoleRows=15;

        void DrawConsole(float t){
            // Çerçeve yok: yeşil satırlar doğrudan camın üstünde.
            float x=90;
            float y=80+162*Mathf.SmoothStep(0,1,(t-13.42f)/.61f);
            const int size=26, row=31;
            float cell=p.Width(term,"0",size);

            console.Clear();
            void Add(string text,string result=null,bool error=false)=>
                console.Add(new ConsoleLine{text=text,result=result,error=error});
            Add("SYS 3161 [Sürüm 3.16.1]");
            Add("Zırh komut satırı hazır.");
            Add("");
            bool idle=true;
            for(int j=0;j<bootSteps.Length && t>=bootMarks[j];j++){
                var step=bootSteps[j];
                int count=BootCharacters(j,t);
                Add(BootPrompt+step.command.Substring(0,count));
                idle=count<step.command.Length;
                if(idle)break;
                // Çıktı satırı soldan sağa hızla dolar, sonuç en son gelir.
                float since=t-bootMarks[j]-BootTyping(j)-.05f;
                if(since<0)break;
                string line=step.label;
                if(step.result!=null)line=line.PadRight(24,'.').Replace(step.label+".",step.label+" ");
                int shown=(int)(since*130);
                Add(shown<line.Length?line.Substring(0,shown):line,shown<line.Length+4?null:step.result,step.error);
                idle=since>.34f;
                if(idle && (j+1==bootSteps.Length || t<bootMarks[j+1]))Add(BootPrompt);
            }
            if(t<bootMarks[0])Add(BootPrompt);

            // Dolunca eski satırlar yukarı kayar.
            int first=Mathf.Max(0,console.Count-ConsoleRows);
            for(int i=first;i<console.Count;i++){
                var line=console[i];
                float ly=y+(i-first)*row;
                bool last=i==console.Count-1;
                Color hue=line.error?C255(255,56,64):last?G:A(G,.81f);
                p.Text(term,line.text,x,ly,size,hue);
                if(line.result!=null)p.Text(term,"[ "+line.result+" ]",x+cell*25,ly,size,hue);
                if(last && idle && (Mathf.Repeat(t,.66f)<.39f || !line.text.EndsWith(">")))
                    p.Text(term,"_",x+cell*line.text.Length,ly,size,G);
            }
        }

        void DrawBoot(float t){
            float skipFade=Mathf.SmoothStep(0,1,(t-1.6f)/.65f)*Mathf.Clamp01(GroundWalk.BootDuration-t);
            if(skipFade>0)p.Text(hudFont,"[ ENTER ]   KALİBRASYONU ATLA",W*.5f,H-99,21,A(G,.75f*skipFade),1);
            if(t<3.4f)return;
            p.alpha=Mathf.SmoothStep(0,1,(t-3.4f)/.35f)*Mathf.Clamp01((GroundWalk.BootDuration-t)*1.65f);
            DrawConsole(t);
            p.alpha=1;
            if(t>=10.28f)DrawVitals();
            if(t>=14.05f)DrawWeaponBar();
            if(t>=16.57f)DrawAmmo();
            if(t>=19.75f){
                float gap=12+76*(1-Mathf.SmoothStep(0,1,(t-19.75f)/1.45f));
                for(int j=0;j<4;j++){
                    Vector2 axis=j==0?Vector2.up:j==1?Vector2.down:j==2?Vector2.left:Vector2.right;
                    var center=new Vector2(W/2,H/2);
                    p.Line(center+axis*gap,center+axis*(gap+13),2,G);
                }
            }
        }
        string lastHint,previousGoal,lastGuideAction;
        float hintAt,noticeAt,goalAt,readAge,guideAt,actionAt,guideOpacity;
        GroundWalk.Guide activeGuide;
        Vector3 guideTarget;

        static string Typed(string text,float seconds,float speed){
            if(seconds<=0 || string.IsNullOrEmpty(text))return "";
            int count=(int)(seconds*speed);
            return count>=text.Length?text:Reveal(text,count)+"_";
        }
        // Measure complete rows so the left edge stays fixed while the cursor advances.
        void TypeRows(string text,float x,float y,int size,Color color,float age,float cps){
            int budget=Mathf.FloorToInt(age*cps);
            if(budget<0)return;
            foreach(var row in text.Split('\n')){
                float left=x-p.Width(hudFont,row,size)*.5f;
                p.Text(hudFont,budget>=row.Length?row:row.Substring(0,budget)+"_",left,y,size,color);
                if(budget<row.Length)break;
                budget-=row.Length;y+=size*1.13f;
            }
        }
        void DrawTurretScan(float age){
            float end=GroundWalk.ScanDuration, fade=Mathf.Clamp01(Mathf.Min(age*5,(end-age)*4));
            const float width=860,height=430;
            float x=(W-width)*.5f,y=(H-height)*.5f;
            p.alpha=fade;
            p.Poly(Para(x,y,width,height,10),C255(1,13,17,232));
            p.Line(new Vector2(x+10,y),new Vector2(x+width+10,y),4,G);
            TypeRows("TARET HATTI   /   TANI SONUCU",W*.5f,y+20,36,G,age-.1f,60);
            var rows=new[]{("TARET","3 / 3 BULUNDU",G),("HASAR","YOK",G),("GÜÇ","VAR",G),("KAPATAN","YETKİLİ KOD",C255(255,100,72))};
            for(int i=0;i<rows.Length;i++){
                float t=age-.7f-.55f*i;
                if(t<0)break;
                float ry=y+92+i*57;
                var (label,value,hue)=rows[i];
                p.Rect(x+60,ry+45,width-120,1.6f,A(G,.25f));
                p.Text(hudFont,Typed(label,t,60),x+70,ry,34,A(WH,.86f));
                p.Text(hudFont,Typed(value,t-.16f,60),x+width-70,ry,34,hue,2);
            }
            // Rapor kendiliğinden gider, çubuk ne zaman gideceğini gösterir.
            float send=age-3.4f;
            if(send>0){
                TypeRows("DURUM RAPORU MERKEZE GÖNDERİLİYOR",W*.5f,y+height-92,28,WH,send,70);
                p.Rect(x+70,y+height-42,width-140,10,A(G,.2f));
                p.Rect(x+70,y+height-42,(width-140)*Mathf.Clamp01(send/(end-3.8f)),10,G);
            }
            p.alpha=1;
        }
        // Okunan belgelerin ortak ekranı: kule raporu ve araştırma katının notları.
        void DrawRecord(string title,string body){
            float x=W*.5f-430;

            p.Rect(x,272,860,536,C255(3,19,25,248));
            p.Rect(x,272,860,4,G);
            p.Text(hudFont,Typed(title,readAge,84),x+38,310,27,G);
            p.Text(hudFont,Typed(p.Wrap(hudFont,body,22,790),readAge-.32f,152),x+38,374,22,WH,0,1.24f);
            p.Text(hudFont,"[ E ]   KAPAT",x+38,746,20,G);
        }
        void DrawGuardLog(){
            string body="04:12   Fener bağlantısı koptu. Merkeze ulaşamıyoruz.\nTaret hattı tepki vermiyor. Hasar yok, güç var, ama\nhiçbiri hedef almıyor. Kapılar, kalkanlar, dronlar…\nHer sistemde aynı arıza.\n\n04:40   Onlar her yerde. Pist düştü. İçeri giremesinler\ndiye kapıyı acil kilide aldık. Destek gelene kadar buradayım.\n\nÇok yaşa insanoğlu. Var olsun Lider.";
            DrawRecord("DIŞ SAHA   /   KULE 03       NÖBET RAPORU",body);
        }

        // Gözcü'nün canı. Beyaz iz son alınan hasarı gösterir, iki çentik öfke eşikleridir.
        float bossShown,bossTrail,bossIn;
        void DrawBossBar(){
            var boss=PortCreature.Boss;
            bool live=boss && boss.Risen && !boss.WatcherDown;
            float dt=Time.unscaledDeltaTime;
            bossIn=Mathf.MoveTowards(bossIn,live?1:0,dt*(live?1.6f:2.4f));
            if(bossIn<=0){bossShown=0;bossTrail=0;return;}
            float life=live?boss.Life:0;
            // İlk göründüğünde boştan dolar.
            bossShown=bossShown<life?Mathf.MoveTowards(bossShown,life,dt*1.1f):life;
            bossTrail=bossTrail<bossShown?bossShown:Mathf.MoveTowards(bossTrail,bossShown,dt*.22f);
            const float width=720,height=24;
            float x=(W-width)*.5f,y=190;
            Color hue=boss && boss.Rage==3?C255(255,62,120):C255(190,84,255);
            p.alpha=bossIn;
            p.Text(hudFont,"GÖZCÜ",W*.5f,y-45,34,WH,1);
            p.Poly(Para(x-8,y-6,width+16,height+12,7),C255(8,4,14,226));
            p.Poly(Para(x,y,width,height,5),C255(52,22,72,220));
            if(bossTrail>.002f)p.Poly(Para(x,y,width*bossTrail,height,5),C255(244,226,255,215));
            if(bossShown>.002f){
                p.Poly(Para(x,y,width*bossShown,height,5),hue);
                p.Poly(Para(x+3,y+3,Mathf.Max(0,width*bossShown-6),6,1.5f),C255(255,255,255,70));
            }
            if(boss)for(int i=0;i<2;i++){
                float at=x+width*boss.PhaseMark(i);
                p.Line(new Vector2(at+6,y-5),new Vector2(at,y+height+5),4,C255(8,4,14));
            }
            p.Outline(Para(x-8,y-6,width+16,height+12,7),2.2f,A(hue,.85f));
            p.alpha=1;
        }
        void DrawNormalHud()
        {
            DrawWeaponBar();
            DrawBossBar();
            DrawDashCells();
            // Ortada kart açıkken hedef yazısı, nişan ve ipucu çekilir, kart hepsinin önünde durur.
            bool card=IsCard(cur) && (!walk || walk.StewardLine==null);
            bool archive=walk && walk.ArchiveOpen && (cur==null || cur.kind!=Kind.System);
            if(!card && !archive)DrawObjective();
            if(walk && walk.RadarActive)DrawMotionRadar();
            else if(walk && walk.MapTaken && cur==null) DrawLocalMap();
            if(walk && walk.NightVision)
                p.Text(hudFont,"NV   /   N",W-117,322,18,G,2);
            if(walk && walk.StewardLine!=null)DrawSteward();
            else if(!card)DrawMessage();
            DrawVitals();
            DrawAmmo();
            DrawSaved();
            if(archive){DrawArchive(walk.ArchiveShift);return;}
            if(card){DrawMessage();return;}
            DrawDeckGuide();
            bool tutorial=DrawOutsideGuide();
            string hint=walk && !tutorial ? walk.VisorHint():null;
            if(hint!=lastHint){lastHint=hint;hintAt=Time.unscaledTime;}
            if(!string.IsNullOrEmpty(hint)){
                float age=Time.unscaledTime-hintAt;
                p.alpha=Mathf.SmoothStep(0,1,age/.18f);
                int size=Fit(hint,32,Mathf.Max(340,Mathf.Min(W*.60f,W-650)));
                float width=p.Width(hudFont,hint,size)+58;
                float left=(W-width)*.5f;
                p.Poly(Para(left,873,width,65,8),C255(3,18,18,194));
                p.Line(new Vector2(left,938),new Vector2(left+width,938),2,A(G,.64f));
                TypeRows(hint,W*.5f,884,size,G,age,72);
                p.alpha=1;
            }
            if(walk && walk.VisionPrompt){
                if(walk.VisionPrompt){
                    float x=W*.5f;
                    p.Poly(Para(x-225,627,446,68,8),C255(1,14,18,227));
                    p.Outline(Para(x-208,639,48,43,4),2.5f,G);
                    p.Text(hudFont,"N",x-182,643,28,WH,1);
                    p.Text(hudFont,"GECE GÖRÜŞÜNÜ AÇ",x+25,645,26,G,1);
                    p.Rect(x-225,695,446,2,A(G,.77f));
                }
                return;
            }
            if(walk && walk.TurretScan>=0){DrawTurretScan(walk.TurretScan);return;}
            if(!tutorial)DrawSupply();
            DrawCrosshair();
        }

        // ---- sol üst: silah çubuğu (eğik hücreler, kask kenarına bağlı)
        static Vector2[] Para(float x, float y, float w, float h, float skew)
        {
            return new[] { new Vector2(x + skew, y), new Vector2(x + w + skew, y), new Vector2(x + w, y + h), new Vector2(x, y + h) };
        }

        static readonly string[] SlotNames = { "", "WPN_PISTOL", "WPN_SHOTGUN", "WPN_RIFLE", "WPN_LAUNCHER" };

        void DrawDashCells()
        {
            float y = objectiveY - DashRowHeight;
            // Two matching angled cells. Spend from the right, recharge from the left.
            for (int i=0; i<2; i++)
            {
                float x=117+i*132;
                float fill=player.DashFill(i);
                bool ready=fill>=1f;
                Color ink=ready?G:C255(93,201,229);
                var cell=Para(x,y,121,16,6);
                p.Poly(cell,C255(3,19,24,220));
                p.Outline(cell,1.5f,ready?G:A(ink,.55f));
                if(fill>.005f)p.Poly(Para(x+4,y+3,113*fill,10,4),A(ink,ready?.92f:.77f));
            }
            for(int i=0;i<2;i++){
                float x=92+i*9;
                p.Line(new Vector2(x,y+1),new Vector2(x+6,y+8),2.5f,G);
                p.Line(new Vector2(x+6,y+8),new Vector2(x,y+15),2.5f,G);
            }
        }

        void DrawWeaponBar()
        {
            if (barAlpha <= 0.001f) return;
            p.alpha = barAlpha;
            float x0 = 96f, y0 = 74f;
            float x = x0;
            for (int i = 1; i <= 4; i++)
            {
                bool owned = player.Owns(i);
                float w = slotW[i], h = slotH[i];
                float k = Mathf.InverseLerp(78f, 300f, w);       // 0 küçük, 1 seçili
                bool acquiring = i == acquiredSlot && acquiredTimer > 0f;
                float skew = Mathf.Lerp(8f, 14f, k);
                var cell = Para(x, y0, w, h, skew);
                if (k > 0.79f)
                {
                    float pulse = acquiring ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 18f) : 0f;
                    p.Poly(cell, A(C255(24, 80, 56, 140), 1f + pulse * 0.5f));
                    p.Outline(cell, acquiring ? 3f : 2f, Color.Lerp(G, WH, pulse * 0.6f));
                    p.Text(hudFont, (i).ToString(), x + 22, y0 + 8, 26, G);
                    if(owned)DrawIcon(i, x + 21 + w / 2f, y0 + 10, w >= 286 ? 3 : 2, 1f);
                    string name = !owned ? "BOŞ" : acquiring && acquiredTimer > 1.0f ? Loc.T("HUD_WEAPON_ACQUIRED") : Loc.T(SlotNames[i]);
                    bool blink = acquiring && acquiredTimer > 1.0f && Mathf.Repeat(Time.unscaledTime, 0.5f) > 0.38f;
                    if (!blink) p.Text(hudFont, name, x + 7 + w / 2f, y0 + h - 33, Fit(name,24,w-24), acquiring && acquiredTimer > 1.0f ? WH : G, 1);
                    p.Line(new Vector2(x + 14, y0 + h + 6), new Vector2(x + w - 4, y0 + h + 6), 3f, G);
                }
                else
                {
                    if (owned) p.Poly(cell, C255(10, 30, 22, 90));
                    p.Outline(cell, 2f, owned ? GD : GF);
                    p.Text(hudFont, i.ToString(), x + 14, y0 + 4, 20, owned ? GD : GF);
                    if (owned) DrawIcon(i, x + 4 + w / 2f, y0 + 26, 1, 0.83f);
                }
                x += w + 12f;
            }
            p.alpha = 1f;
        }

        void DrawIcon(int slot, float cx, float top, int scale, float a)
        {
            var t = icons[slot];
            if (t == null) return;
            float w = t.width * scale, h = t.height * scale;
            p.Image(t, Mathf.Round(cx - w / 2f), Mathf.Round(top), w, h, new Color(1, 1, 1, a));
        }

        int Fit(string text,int size,float limit)
        {
            float width=p.Width(hudFont,text,size);
            return width<=limit ? size : Mathf.Max(14,Mathf.FloorToInt(size*limit/width));
        }

        void DrawFloorPlan()
        {
            float w=Mathf.Min(1160,W*.87f),left=(W-w)/2,right=left+w;
            float split=right-Mathf.Min(340,w*.34f),cx=(left+split)*.5f;
            var pane=Para(left-8,108,w,864,16);
            p.Poly(pane,C255(2,16,23,212));
            p.Outline(pane,2,A(G,.66f));
            p.Text(hudFont,"FENER   /   ZEMİN KAT",left+34,130,32,G);
            p.Text(hudFont,"N  /  KUZEY",split-24,141,19,WH,2);
            p.Text(hudFont,"BÖLÜMLER",split+26,140,22,G);
            p.Rect(left+24,182,w-48,2,GD);
            p.Rect(split,200,2,690,A(G,.34f));
            for(float x=left+30;x<split-12;x+=34)p.Rect(x,197,1,693,A(G,.065f));
            for(float y=200;y<890;y+=34)p.Rect(left+23,y,split-left-41,1,A(G,.065f));
            var here=walk.transform.position;
            Bounds bounds=new Bounds(new Vector3(here.x,0,here.z),Vector3.one);
            foreach(var room in walk.floorPlan){
                bounds.Encapsulate(new Vector3(room.xMin,0,room.yMin));
                bounds.Encapsulate(new Vector3(room.xMax,0,room.yMax));
            }
            float scale=Mathf.Min((split-left-84)/bounds.size.x,648/bounds.size.z);
            float X(float x)=>cx+(x-bounds.center.x)*scale;
            float Y(float z)=>544-(z-bounds.center.z)*scale;
            foreach(var room in walk.floorPlan){
                float x=X(room.xMin),y=Y(room.yMax),rw=room.width*scale,rh=room.height*scale;
                bool occupied=room.Contains(new Vector2(here.x,here.z));
                p.Rect(x,y,rw,rh,occupied?C255(27,138,96,205):C255(20,90,118,175));
                p.Outline(Para(x,y,rw,rh,0),1.6f,occupied?G:C255(91,199,217,216));
            }
            var marker=new Vector2(X(here.x),Y(here.z));
            int count=walk.rooms.Length;
            float step=686f/Mathf.Max(1,count);
            for(int i=0;i<count;i++){
                var room=walk.rooms[i];
                string label=room.name;
                int space=label.IndexOf(' ');
                string code=space>0?label.Substring(0,space):label;
                string title=space>0?label.Substring(space).Trim():label;
                var loc=new Vector2(X(room.position.x),Y(room.position.z));
                float y=201+i*step;
                if(i%2==0)p.Rect(split+12,y-2,right-split-34,step-1,A(G,.055f));
                p.Text(hudFont,code,split+23,y,19,G);
                p.Text(hudFont,title,split+80,y,Fit(title,20,right-split-106),WH);
                if((loc-marker).sqrMagnitude<25*25)loc.x+=loc.x>marker.x?27:-27;
                p.Rect(loc.x-17,loc.y-9,34,19,C255(0,20,23,209));
                p.Text(hudFont,code,loc.x,loc.y-10,16,WH,1);
            }
            Vector3 forward=walk.transform.forward;
            var dir=new Vector2(forward.x,-forward.z);
            var side=new Vector2(dir.y,-dir.x);
            p.Disc(marker.x,marker.y,17,C255(1,22,25,232));
            p.Poly(new[]{marker+dir*15,marker-dir*10+side*10,marker-dir*6,marker-dir*10-side*10},G);
            p.Rect(left+24,902,w-48,2,GD);
            p.Text(hudFont,">   KONUMUN",left+33,922,21,G);
            p.Text(hudFont,"TAB   /   KAPAT",right-34,922,21,WH,2);
            if(walk.MapLesson){
                // İlk açılışta hangi tuş olduğu ortada, büyük yazar.
                float beat=.62f+.38f*Mathf.Sin(Time.unscaledTime*5),mid=(left+split)*.5f;
                p.Poly(Para(mid-330,792,660,92,8),C255(2,18,18,244));
                p.Line(new Vector2(mid-322,792),new Vector2(mid+338,792),3,A(G,beat));
                p.Text(hudFont,"HARİTA VİZÖRE AKTARILDI",mid,800,25,WH,1);
                p.Text(hudFont,"[ TAB ]   HARİTAYI AÇ / KAPAT",mid,836,33,A(G,beat),1);
            }
        }

        void DrawMotionRadar()
        {
            float x=W-210,y=181;
            p.alpha=Mathf.SmoothStep(0,1,walk.RadarReveal);
            bool many=walk.ManyContacts;
            float time=walk.RadarClock;
            float cycle=Mathf.Repeat(time/walk.RadarPeriod,1);
            p.Disc(x,y,93,C255(2,21,19,213));
            for(int i=1;i<=3;i++)p.Band(x,y,i*29-1,i*29,0,360,A(G,.45f),48);
            p.Line(new Vector2(x-84,y),new Vector2(x+84,y),1,GD);
            p.Line(new Vector2(x,y-84),new Vector2(x,y+84),1,GD);
            p.Band(x,y,cycle*86,cycle*86+2,0,360,A(G,1-cycle),48);
            p.Poly(new[]{new Vector2(x,y-8),new Vector2(x+5,y+5),new Vector2(x-5,y+5)},WH);
            for(int i=0;i<(many?6:1);i++){
                float angle=walk.transform.eulerAngles.y*Mathf.Deg2Rad;
                float dx=Mathf.Sin(time*1.8f+i*2.4f)*(i%2==0?19:30);
                float dz=many?-23-i*8+Mathf.Sin(time*2+i)*9:55-time*6;
                float u=x+dx*Mathf.Cos(angle)-dz*Mathf.Sin(angle);
                float v=y-dx*Mathf.Sin(angle)-dz*Mathf.Cos(angle);
                float k=Mathf.Repeat(cycle+.15f*i,1);
                p.Disc(u,v,7,A(G,.36f));p.Disc(u,v,4,WH);
                p.Band(u,v,6+10*k,8+10*k,0,360,A(G,.94f*(1-k)),18);
            }
            p.Poly(Para(x-151,y+94,300,34,5),C255(2,16,17,212));
            p.Text(hudFont,many?"ÇOKLU HAREKET":"HAREKET ALGILANDI",x,y+98,21,WH,1);
            if(time<1.65f){
                float fade=Mathf.Clamp01((1.65f-time)*2);
                p.Text(hudFont,many?"!  BİRDEN FAZLA TEMAS  !":"HAREKET TESPİT EDİLDİ",W*.5f,226,26,A(G,fade),1);
            }
            p.alpha=1;
        }

        void DrawLocalMap()
        {
            float x=W-194,y=173,r=83,scale=4.4f;
            Vector3 here=walk.transform.position;
            p.Rect(x-r-5,y-r-5,2*r+10,2*r+10,C255(1,14,23,175));
            foreach(var room in walk.floorPlan)
            {
                float a=Mathf.Max(-r,(room.xMin-here.x)*scale);
                float b=Mathf.Min(r,(room.xMax-here.x)*scale);
                float c=Mathf.Max(-r,(here.z-room.yMax)*scale);
                float d=Mathf.Min(r,(here.z-room.yMin)*scale);
                if(a>=b || c>=d)continue;
                p.Rect(x+a,y+c,b-a,d-c,C255(38,125,133,146));
                p.Rect(x+a,y+c,b-a,1.5f,G);
                p.Rect(x+a,y+c,1.5f,d-c,G);
                p.Rect(x+a,y+d-1,b-a,1,G);
                p.Rect(x+b-1,y+c,1,d-c,G);
            }
            Vector3 f=walk.transform.forward;
            p.Line(new Vector2(x,y),new Vector2(x+13*f.x,y-13*f.z),3,WH);
            p.Disc(x,y,5,G);
            p.Text(hudFont,"N",x+r-5,y-r+2,16,WH,2);
        }

        string stewardLast,stewardWrapped;
        void DrawSteward(){
            if(stewardLast!=walk.StewardLine){
                stewardLast=walk.StewardLine;
                stewardWrapped=p.Wrap(vt,stewardLast,34,418f);
            }
            DrawTransmission(stewardWrapped,walk.StewardFade,(int)(walk.StewardAge/LeaderRate),true);
        }
        void DrawObjective()
        {
            if (string.IsNullOrEmpty(objective)) return;
            bool typing=cur!=null && cur.kind==Kind.Objective;
            float y=objectiveY;
            string title=Loc.T(typing?"HUD_NEW_OBJECTIVE":"HUD_OBJECTIVE");
            float width=Mathf.Min(520,W*.43f-115);
            string body=p.Wrap(hudFont,objective,31,width);
            float height=47+body.Split('\n').Length*35;
            if(objective!=previousGoal){previousGoal=objective;goalAt=Time.unscaledTime;}
            if(typing)body=Reveal(body,(int)(curT/TypeRate));
            else body=Typed(body,Time.unscaledTime-goalAt,53);
            p.Poly(Para(92,y-7,width+28,height,7),C255(2,18,19,99));
            p.Line(new Vector2(99,y-6),new Vector2(92,y+height-8),2,A(G,.65f));
            p.Text(hudFont,title,116,y,22,typing?WH:A(G,.83f));
            p.Text(hudFont,body,114,y+29,31,G);
        }

        void DrawMessage()
        {
            if(cur==null)return;
            float a=Mathf.Clamp01(Mathf.Min(curT,curDur-curT)*4);
            int n=(int)(curT/TypeRate);
            if(cur.kind==Kind.Leader){DrawTransmission(leaderWrapped,a,(int)(curT/LeaderRate),false);return;}
            if(cur.kind==Kind.Objective)return;
            // Başlıksız kısa uyarılar köşede kalır, savaşırken nişanı kapatmaz.
            if(cur.kind==Kind.System && (cur.rows!=null || cur.text.Contains("\n") || cur.text.Contains("  /  "))){DrawCard();return;}
            Color c=cur.kind==Kind.Alert?C255(255,100,72):G;
            float w=Mathf.Min(540,W*.41f-96), right=W-112;
            string lines=p.Wrap(hudFont,cur.text,24,w);
            float height=24+lines.Split('\n').Length*29;
            p.alpha=a;
            float top=walk && walk.RadarActive?346:74;
            p.Poly(Para(right-w-16,top,w+32,height,-7),C255(2,18,19,165));
            p.Line(new Vector2(right+16,top+height),new Vector2(right+9,top),2,c);
            p.Text(hudFont,Reveal(lines,n),right-w,top+10,24,c,0,1.2f);
            p.alpha=1;
        }

        // Arşiv: aynı gemiyi iki cihaz da yazmış, birinin saati yanlış. Gemi satırı eşitlenince alttaki iki olay da yerine oturur.
        void DrawArchive(int shift)
        {
            const float width=1080,height=476;
            float x=(W-width)*.5f,y=(H-height)*.5f-10;
            bool equal=shift==-3;
            Color warn=C255(255,100,72);
            string Clock(int minute)=>(3+minute/60).ToString("00")+":"+(minute%60).ToString("00");
            p.Poly(Para(x,y,width,height,10),C255(1,13,17,232));
            p.Line(new Vector2(x+10,y),new Vector2(x+width+10,y),4,G);
            p.Text(hudFont,"FENER NEDEN SUSTU",W*.5f,y+18,36,G,1);
            p.Text(hudFont,"İki cihaz da geminin kalkışını yazmış, ama sağdakinin saati yanlış.",W*.5f,y+72,23,A(WH,.88f),1);
            p.Text(hudFont,"Gemi satırındaki iki saat aynı olana kadar sağdakini kaydır.",W*.5f,y+103,23,A(WH,.88f),1);
            float left=x+640,right=x+905;
            p.Text(hudFont,"RIHTIM",left,y+152,24,A(G,.85f),1);
            p.Text(hudFont,"ELEKTRİK ODASI",right,y+152,24,A(G,.85f),1);
            void Row(int i,string label,string one,string two,Color hue)
            {
                float ry=y+194+i*60;
                if(i==0)p.Rect(x+46,ry-7,width-92,54,A(hue,.13f));
                p.Rect(x+46,ry+49,width-92,1.6f,A(G,.25f));
                p.Text(hudFont,label,x+66,ry,32,A(WH,.92f));
                p.Text(hudFont,one,left,ry,34,i==0?hue:WH,1);
                p.Text(hudFont,two,right,ry,34,i==0?hue:WH,1);
            }
            Row(0,"GEMİ KALKTI",Clock(52),Clock(55+shift),equal?G:warn);
            Row(1,"FENER SUSTU",Clock(58),"",WH);
            Row(2,"KAPATMA EMRİ VERİLDİ","",Clock(61+shift),WH);
            if(equal)p.Text(hudFont,"SAATLER EŞİT          [ E ]   ONAYLA",W*.5f,y+height-62,30,G,1);
            else{
                float ky=y+height-47;
                p.Poly(new[]{new Vector2(x+130,ky),new Vector2(x+154,ky-14),new Vector2(x+154,ky+14)},G);
                p.Text(hudFont,"SOL OK   GERİ AL",x+170,ky-15,25,G);
                p.Poly(new[]{new Vector2(x+950,ky),new Vector2(x+926,ky-14),new Vector2(x+926,ky+14)},G);
                p.Text(hudFont,"SAĞ OK   İLERİ AL",x+910,ky-15,25,G,2);
            }
        }
        const float CardRowsAt=.6f, CardRowGap=.5f;
        // Açılıştaki tanı raporunun aynısı: önce başlık, sonra satırlar tek tek. Oyunu durdurmaz.
        void DrawCard()
        {
            const float width=860;
            string title=null,body=null;
            string[] rows=cur.rows;
            if(rows!=null)title=cur.text;
            else{
                // "BAŞLIK  /  metin" biçimindeki eski mesajlar
                int cut=cur.text.IndexOf('\n');
                int slash=cur.text.IndexOf("  /  ");
                if(cut>0){title=cur.text.Substring(0,cut);body=cur.text.Substring(cut+1);}
                else if(slash>0){title=cur.text.Substring(0,slash);body=cur.text.Substring(slash+5);}
                else body=cur.text;
                body=p.Wrap(hudFont,body,28,width-130);
            }
            bool sending=cur.reply!=null;
            float top=title==null?26:88;
            float inner=rows!=null?rows.Length*57:body.Split('\n').Length*36+18;
            float foot=sending?98:string.IsNullOrEmpty(cur.footer)?6:54;
            float height=top+inner+foot, x=(W-width)*.5f, y=(H-height)*.5f;
            p.alpha=Mathf.Clamp01(Mathf.Min(curT*5,(curDur-curT)*4));
            p.Poly(Para(x,y,width,height,10),C255(1,13,17,226));
            p.Line(new Vector2(x+10,y),new Vector2(x+width+10,y),4,G);
            if(title!=null)TypeRows(title,W*.5f,y+20,Fit(title,36,width-100),G,curT-.1f,60);
            if(rows==null)p.Text(hudFont,Typed(body,curT-(title==null?.1f:.45f),62),x+66,y+top,28,A(WH,.92f),0,1.28f);
            else for(int i=0;i<rows.Length;i++){
                float t=curT-CardRowsAt-CardRowGap*i;
                if(t<0)break;
                float ry=y+top+i*57;
                int bar=rows[i].IndexOf('|');
                string label=rows[i].Substring(0,bar),value=rows[i].Substring(bar+1);
                bool alarm=value.StartsWith("!");
                if(alarm)value=value.Substring(1);
                int size=Fit(value,32,width-170-p.Width(hudFont,label,32));
                p.Rect(x+60,ry+45,width-120,1.6f,A(G,.25f));
                p.Text(hudFont,Typed(label,t,60),x+70,ry,32,A(WH,.86f));
                p.Text(hudFont,Typed(value,t-.16f,60),x+width-70,ry+(32-size)*.6f,size,alarm?C255(255,100,72):G,2);
            }
            float after=curT-CardRowsAt-CardRowGap*(rows==null?1:rows.Length)-.2f;
            if(sending && after>0){
                TypeRows(cur.footer ?? "RAPOR LİDERE GÖNDERİLİYOR",W*.5f,y+height-88,26,WH,after,70);
                float span=Mathf.Max(.4f,curDur-curT+after-.35f);
                p.Rect(x+70,y+height-38,width-140,10,A(G,.2f));
                p.Rect(x+70,y+height-38,(width-140)*Mathf.Clamp01(after/span),10,G);
            }else if(after>0 && !string.IsNullOrEmpty(cur.footer))
                TypeRows(cur.footer,W*.5f,y+height-46,22,A(WH,.72f),after,70);
            p.alpha=1;
        }

        void DrawTransmission(string wrapped,float a,int n,bool ai)
        {
            Color accent=ai?C255(17,119,145):RED;
            float lw = 560, lh = Mathf.Max(160,60+wrapped.Split('\n').Length*36), lx = W - 664, ly = W<1330 ? 342 : 82, cut = 22;
            // açılışta panel yukarıdan kayar ve titrer
            float slide = (1f - a) * -18f;
            ly += slide;
            bool flick = a < 1f && Mathf.Repeat(Time.unscaledTime * 31f, 1f) > 0.6f;
            p.alpha = flick ? a * 0.35f : a;
            var body = new[] { new Vector2(lx + cut, ly), new Vector2(lx + lw, ly), new Vector2(lx + lw, ly + lh - cut), new Vector2(lx + lw - cut, ly + lh), new Vector2(lx, ly + lh), new Vector2(lx, ly + cut) };
            p.Poly(body, ai?C255(2,18,26,212):C255(30, 8, 8, 150));
            p.Outline(body, 2f, accent);
            p.Poly(new[] { new Vector2(lx + cut, ly), new Vector2(lx + lw, ly), new Vector2(lx + lw, ly + 34), new Vector2(lx, ly + 34), new Vector2(lx, ly + cut) }, accent);
            p.Text(hudFont, ai?"KÂHYA   /   YEDEK HAT":Loc.T("HUD_LEADER_HEADER"), lx + 30, ly + 6, 22, WH);
            // Shared transmission slot for the leader and the steward.
            p.Outline(new[] { new Vector2(lx + 16, ly + 48), new Vector2(lx + 104, ly + 48), new Vector2(lx + 104, ly + 144), new Vector2(lx + 16, ly + 144) }, 2f, accent);
            if(ai){
                for(int j=0;j<41;j++){
                    float x=lx+20+j*2, h=walk.WaveAmplitude(j)*40;
                    p.Line(new Vector2(x,ly+96-h),new Vector2(x,ly+96+h),1.6f,C255(110,232,255));
                }
            }else if(leaderFeed){
                float t=Time.unscaledTime;
                float shift=Mathf.Repeat(t,4.7f)<.065f?1:0;
                p.Image(leaderFeed,lx+18+shift,ly+50,84,92,A(WH,.70f));
                float scan=ly+50+Mathf.Repeat(t*.42f,1f)*91;
                p.Line(new Vector2(lx+18,scan),new Vector2(lx+102,scan),1,C255(255,134,126,65));
            }
            // metin: daktilo
            string shown = Reveal(wrapped, n);
            p.Text(vt, shown, lx + 122, ly + 46, 34, WH, 0, 1.05f);
            p.alpha = 1f;
        }

        Texture2D cracks;
        void LoadCracks()
        {
            var file=Resources.Load<TextAsset>("Port/hud/glass_cracks");
            if(!file || !compMat)return;
            cracks=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
            cracks.LoadImage(file.bytes);
            cracks.filterMode=FilterMode.Point;
            cracks.wrapMode=TextureWrapMode.Clamp;
            compMat.SetTexture("_Cracks",cracks);
        }
        Texture2D leaderFeed;
        static Texture2D LoadLeaderFeed()
        {
            var src=Icon("leader_feed");
            if(!src)return null;
            // Average the keyed 1280-square transmission into HUD pixels once.
            const int w=84,h=92,block=12;
            var raw=src.GetPixels32();
            var result=new Color32[w*h];
            int x0=(src.width-w*block)/2;
            for(int y=0;y<h;y++)
            for(int x=0;x<w;x++){
                int r=0,g=0,b=0,n=0;
                for(int j=0;j<block;j++)
                for(int i=0;i<block;i++){
                    var c=raw[(76+y*block+j)*src.width+x0+x*block+i];
                    if(c.b>c.g+30){
                        // Backdrop, or an outline pixel blended with it.
                        int key=Mathf.Min(c.r,c.b)-c.g;
                        if(key>90)continue;
                        if(key>0){c.r=(byte)(c.r-key);c.b=(byte)(c.b-key);}
                    }
                    r+=c.r;g+=c.g;b+=c.b;n++;
                }
                if(n>0 && n<block*block){
                    int key=Mathf.Max(0,Mathf.Min(r,b)-g);
                    r-=key;b-=key;
                }
                if(n>0)result[y*w+x]=new Color32((byte)(r/n),(byte)(g/n),(byte)(b/n),(byte)(255*n/(block*block)));
            }
            Destroy(src);
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            tex.SetPixels32(result);
            tex.Apply(false,true);
            return tex;
        }

        // satır sonlarını sayarak ilk n harfi göster
        static string Reveal(string wrapped, int n)
        {
            if (wrapped == null) return "";
            int count = 0, i = 0;
            for (; i < wrapped.Length && count < n; i++) if (wrapped[i] != '\n') count++;
            return wrapped.Substring(0, i);
        }

        // ---- yay parçaları (maketteki arc_segments)
        void Segments(float cx, float cy, float r1, float r2, float a0, float a1, int n, float val01, Color on, float gap = 1.6f)
        {
            int lit = Mathf.RoundToInt(Mathf.Clamp01(val01) * n);
            for (int i = 0; i < n; i++)
            {
                float t0 = a0 + (a1 - a0) * i / n + gap / 2f, t1 = a0 + (a1 - a0) * (i + 1) / n - gap / 2f;
                Color c = i < lit ? on : new Color(on.r * .22f, on.g * .22f, on.b * .22f, 150f / 255f);
                p.Band(cx, cy, r1, r2, t0, t1, c, 3);
            }
        }

        // Şarj, dolu şeridi silmeden üstüne biner. Tabancada tek, pompalıda x2 ve x3 olmak üzere iki yarım.
        void TickSurge(float dt)
        {
            if (player.Charging)
            {
                int slot = Slot(player.currentState);
                if (surgeSlot != slot || surgeAlpha < 1f) { surge = 0f; surgeSlot = slot; surgeAlpha = 1f; }
                float goal = slot == 1 ? player.WindupFraction
                    : player.ReadyShells < 2 ? 0f
                    : player.Ammo(2) >= 3 ? .5f + .5f * player.WindupFraction : .5f;
                surge = Mathf.MoveTowards(surge, goal, dt * 6f);
                return;
            }
            surgeAlpha = Mathf.MoveTowards(surgeAlpha, 0f, dt / .16f);
        }

        void DrawSurge(float cx, float cy, int n, float gap)
        {
            if (surgeAlpha <= 0f || surge <= 0f) return;
            bool pistol = surgeSlot == 1;
            bool full = surge >= .999f;
            float beat = full ? .5f + .5f * Mathf.Sin(Time.unscaledTime * 16f) : 0f;
            Color hot = pistol ? C255(214, 246, 255) : Color.Lerp(C255(255, 196, 92), C255(255, 238, 176), surge);
            hot = A(Color.Lerp(hot, Color.white, .55f * beat), surgeAlpha);
            const float a0 = -172f, a1 = -98f;
            for (int i = 0; i < n; i++)
            {
                float part = Mathf.Clamp01(surge * n - i);
                if (part <= 0f) break;
                float t0 = a0 + (a1 - a0) * i / n + gap / 2f, t1 = a0 + (a1 - a0) * (i + 1) / n - gap / 2f;
                p.Band(cx, cy, 202, 228, t0, Mathf.Lerp(t0, t1, part), hot, 3);
            }
            // Yükselen uç
            if (!full)
            {
                float tip = Mathf.Lerp(a0, a1, surge);
                p.Band(cx, cy, 197, 233, tip - .55f, tip + .55f, A(Color.white, surgeAlpha), 2);
            }
        }

        // Göstergenin içindeki boş yer: verilen satırda yayın iç kenarına kadar olan yatay mesafe.
        static float ArcRoom(float y)
        {
            float dy = 1035f - y;
            return Mathf.Sqrt(Mathf.Max(0f, 170f * 170f - dy * dy));
        }

        void DrawVitals()
        {
            float cx = 70, cy = 1035;
            float oz = shownOz, real = player.currentHealth, armor=shownArmor, actualArmor=player.currentArmor;
            if(walk && walk.Starting){
                oz=real=100*Sweep((walk.BootTime-10.28f)*.55f,real/100);
                armor=actualArmor=100*Sweep((walk.BootTime-10.93f)*.55f,actualArmor/100);
            }
            bool low = real < lowOzThreshold;
            float pulse = low ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7f) : 0f;
            Color ozCol = low ? Color.Lerp(C255(150, 20, 16), C255(255, 50, 36), pulse) : AMBER;
            p.Band(cx, cy, 235, 237, -84, -6, GD, 24);
            Segments(cx, cy, 204, 226, -82, -8, 22, oz / PortPlayer.MAX_HEALTH, ozCol);
            Segments(cx, cy, 184, 196, -82, -8, 22, armor / PortPlayer.MAX_ARMOR, BLUE);
            p.Band(cx, cy, 175.5f, 176.5f, -82, -8, GF, 24);
            // Dört satır da aynı düşey çizgiden başlar ve iç yayı geçmez.
            const float left = 101f;
            p.InkText(hudFont, Loc.T("HUD_OZ"), left, 882, 21, ozCol, false, cx + ArcRoom(882) - left);
            p.InkText(digits, Mathf.CeilToInt(Mathf.Max(0, real)).ToString(), left, 910, 43, ozCol, false, cx + ArcRoom(910) - left);
            p.Line(new Vector2(left, 963), new Vector2(219, 963), 1.5f, A(BLUE, .57f));
            float edge = p.InkText(digits, Mathf.CeilToInt(actualArmor).ToString(), 222, 976, 24, BLUE, true, 66);
            p.InkText(hudFont, Loc.T("HUD_ARMOR"), left, 980, 17, BLUE, false, edge - left - 9);
        }

        void DrawAmmo()
        {
            float cx=W-70, cy=1035, rx=W-100;
            if(noticeTimer>0) p.Text(hudFont,Typed(noticeText,Time.unscaledTime-noticeAt,65),rx-p.Width(hudFont,noticeText,26),712,26,A(G,Mathf.Clamp01(noticeTimer*4)));
            int slot=Slot(player.currentState);
            if(slot==0)return;
            int ammo=player.Ammo(slot), max=player.MaxAmmo(slot);
            bool pistol=slot==1, plasma=slot==2;
            p.Band(cx,cy,235,237,-174,-96,GD,24);
            Color charge=Color.Lerp(C255(255,78,60),C255(185,235,255),electricHighlight);
            if(pistol)charge=Color.Lerp(C255(92,193,241),C255(223,252,255),electricHighlight);
            if(walk && walk.Starting && walk.BootTime<18.83f){
                float test=Sweep((walk.BootTime-16.57f)*.55f,1);
                Segments(cx,cy,204,226,-172,-98,22,test,charge);
                p.Text(digits,"888",rx,920,39,A(G,.42f+.58f*test),2);
                return;
            }
            // Alttaki şerit şarj sırasında da olduğu gibi kalır.
            if(plasma)Segments(cx,cy,204,226,-172,-98,6,player.PlasmaCharge,charge,3);
            else Segments(cx,cy,204,226,-172,-98,22,pistol?1:(float)ammo/Mathf.Max(1,max),pistol?charge:G);
            if(surgeSlot==slot)DrawSurge(cx,cy,plasma?6:22,plasma?3f:1.6f);
            // Ad, yayın içinde sayının altında durur. İki kelimelik adlar iki satıra bölünür.
            string name=Loc.T(SlotNames[slot]);
            int cut=name.IndexOf(' ');
            if(cut<0)p.InkText(hudFont,name,rx,961,17,A(G,.78f),true,ArcRoom(961)-(cx-rx)-8);
            else{
                p.InkText(hudFont,name.Substring(0,cut),rx,951,14,A(G,.78f),true,ArcRoom(951)-(cx-rx)-8);
                p.InkText(hudFont,name.Substring(cut+1),rx,967,14,A(G,.78f),true,ArcRoom(967)-(cx-rx)-8);
            }
            if(pistol || plasma){
                string hint=Loc.T("HUD_RMB")+"  /  "+Loc.T(player.WindupFraction>=1?"HUD_RELEASE":pistol?"HUD_ELECTRIC":ammo<2?"HUD_NEED_TWO":"HUD_CHARGE");
                if(player.ReadyShells>0)hint="x"+player.ReadyShells+"  /  "+Loc.T("HUD_RELEASE");
                Color line=player.Charging ? pistol?C255(214,246,255):C255(255,226,150) : charge;
                p.Line(new Vector2(rx-124,992),new Vector2(rx,992),1.5f,A(line,.63f));
                p.InkText(hudFont,hint,rx,997,16,line,true,ArcRoom(1000)-(cx-rx)-6);
            }
            if(pistol){
                // Draw infinity as a curve, independent of font glyph support.
                Vector2 last=new Vector2(rx-48,928);
                for(int j=1;j<=60;j++){
                    float t=j*Mathf.PI/30;
                    Vector2 next=new Vector2(rx-48+45*Mathf.Sin(t),928+18*Mathf.Sin(2*t));
                    p.Line(last,next,5,G);last=next;
                }
                return;
            }
            Color number=ammo==0?A(RED,.68f+.31f*Mathf.Sin(Time.unscaledTime*9)):G;
            p.InkText(digits,ammo.ToString(),rx,883,40,number,true,ArcRoom(883)-(cx-rx));
            float slash=p.InkText(digits,max.ToString(),rx,926,16,A(G,.85f),true,60);
            p.InkText(hudFont,"/",slash-6,924,17,A(G,.85f),true,20);
        }

        void GuideArrow(Vector3 target, Color hue,float age){
            var view=walk.eye.WorldToViewportPoint(target);
            Vector2 center=new Vector2(W*.5f,H*.5f);
            Vector2 seen=view.z>0?VisorNight.ToScreen(view):(Vector2)view;
            Vector2 delta=new Vector2((seen.x-.5f)*W,(.5f-seen.y)*H);
            if(view.z<0)delta=-delta;
            bool off=view.z<.01f || Mathf.Abs(delta.x)>W*.44f || Mathf.Abs(delta.y)>H*.39f;
            Vector2 dir=Vector2.up,tip;
            if(off){
                dir=delta.sqrMagnitude<1?Vector2.right:delta.normalized;
                if(view.z<0 && Mathf.Abs(dir.x)<.4f)dir=Vector2.right;
                float r=Mathf.Min(W*.43f/Mathf.Max(.01f,Mathf.Abs(dir.x)),H*.33f/Mathf.Max(.01f,Mathf.Abs(dir.y)));
                tip=center+dir*r;
                if(Mathf.Abs(tip.x-center.x)<490)tip.y=Mathf.Min(tip.y,742);
            }else{
                tip=ProjectedPoint(view)-Vector2.up*42;
                if(Mathf.Abs(tip.x-center.x)<490)tip.y=Mathf.Min(tip.y,742);
                if(Mathf.Abs(tip.x-center.x)<42 && Mathf.Abs(tip.y-center.y)<36)tip.y=center.y-44;
            }
            float lockOn=Mathf.SmoothStep(0,1,age/.44f);
            if(!off && age<.72f){
                float radius=Mathf.Lerp(86,23,lockOn);
                var col=A(hue,1-Mathf.SmoothStep(0,1,(age-.4f)/.32f));
                for(int a=-1;a<=1;a+=2)for(int b=-1;b<=1;b+=2){
                    Vector2 corner=tip+new Vector2(a*radius,34+b*radius*.64f);
                    p.Line(corner,corner-new Vector2(a*15,0),3,col);
                    p.Line(corner,corner-new Vector2(0,b*12),3,col);
                }
            }
            tip+=dir*(4*Mathf.Sin(Time.unscaledTime*5)-46*(1-lockOn));
            Vector2 wing=new Vector2(-dir.y,dir.x)*31;
            float beat=.72f+.28f*Mathf.Sin(Time.unscaledTime*5);
            for(int i=-1;i<=1;i+=2){
                var tail=tip-dir*27+wing*i;
                p.Line(tip-dir*21,tail-dir*21,12,C255(2,8,11,190));
                p.Line(tip,tail,18,C255(2,8,11,232));
                p.Line(tip-dir*21,tail-dir*21,6,A(hue,.72f*beat));
                p.Line(tip,tail,10,hue);
            }
            // Kaç metre kaldığı okun arkasında yazar.
            float metres=Vector3.Distance(walk.eye.transform.position,target);
            if(metres>4){
                Vector2 label=tip-dir*(dir.y<-.5f?94:74)-new Vector2(0,dir.y>.5f?24:15);
                string away=Mathf.RoundToInt(metres)+" m";
                float w=p.Width(hudFont,away,27)+22;
                p.Poly(Para(label.x-w*.5f,label.y,w,35,4),C255(2,8,11,200));
                p.Text(hudFont,away,label.x,label.y+2,27,hue,1);
            }
        }
        bool DrawOutsideGuide(){
            if(!walk)return false;
            var next=walk.YardGuide(out var point);
            float now=Time.unscaledTime;
            if(next!=activeGuide && activeGuide!=GroundWalk.Guide.None){
                guideOpacity=Mathf.MoveTowards(guideOpacity,0,Time.unscaledDeltaTime*5);
                if(guideOpacity<=0)activeGuide=GroundWalk.Guide.None;
            }
            if(activeGuide==GroundWalk.Guide.None){
                if(next==GroundWalk.Guide.None)return false;
                activeGuide=next;guideAt=now;lastGuideAction=null;
            }
            float age=now-guideAt;
            if(activeGuide==next){
                guideTarget=point;
                guideOpacity=Mathf.SmoothStep(0,1,age/.26f);
            }
            var id=activeGuide;
            Vector3 target=guideTarget;
            bool pistol=player.currentState==PortPlayer.State.PISTOL;
            bool wired=id==GroundWalk.Guide.Power || id==GroundWalk.Guide.Switch;
            float reach=wired?GroundWalk.ElectricReach:3.2f;
            bool near=(walk.eye.transform.position-target).sqrMagnitude<reach*reach;
            string title,action;
            Color hue=G;
            switch(id){
                case GroundWalk.Guide.Essence:
                    hue=AMBER;title="ÖZ TESPİT EDİLDİ";
                    action="Sarı sızıntının üzerinden geçerek sağlığını yenile.";break;
                case GroundWalk.Guide.Jump:
                    title="ZIRH İTİCİLERİ   /   ÇİFT ZIPLAMA";
                    action=player.Airborne?"Şimdi havadayken [ SPACE ] tuşuna bir kez daha bas.":"[ SPACE ] Zıpla. Havadayken bir kez daha basarsan ikinci kez zıplarsın.";break;
                case GroundWalk.Guide.Dash:
                    title="ZIRH İTİCİLERİ   /   DASH";
                    action=player.DashesDone>0?"Bir yöne giderken tekrar dene. Sol üstteki iki hücre dolunca yeniden atılırsın.":"[ SHIFT ] Gittiğin yöne hızla atıl. Havada da çalışır.";break;
                case GroundWalk.Guide.Tower:
                    title="KULE 03";
                    action="Kulübeye git ve içine bak. Tesise girmenin bir yolu olmalı.";break;
                case GroundWalk.Guide.Weapon:
                    title="PLAZMA POMPALI";action="Üzerinden geçerek pompalıyı kuşan.";break;
                case GroundWalk.Guide.Log:
                    title="NÖBET KAYDI";action=near?"Terminale bak ve [ E ] ile raporu oku.":"Terminale yaklaş.";break;
                case GroundWalk.Guide.Map:
                    title="KAT PLANI";action=near?"Panele bak ve [ E ] ile haritayı vizöre aktar.":"Soldaki panele yaklaş. Haritayı almadan ilerleme.";break;
                case GroundWalk.Guide.Turret:
                    title="TARET HATTI";action=near?"Panele bak ve [ E ] ile tara.":"İşaretli taretin tanı paneline yaklaş.";break;
                default:
                    hue=BLUE;
                    title=id==GroundWalk.Guide.Switch?"ACİL KİLİT   /   ELEKTRİK":"TABANCA   /   ENERJİ AKTARIMI";
                    action=!pistol?"[ 1 ] Tabancayı seç. Sağ tuşla enerji verebilirsin.":
                        !near?"Mavi güç bağlantısına yaklaş ve nişan al.":
                        player.Charging && player.WindupFraction>=1?"Enerjiyi aktarmak için sağ tuşu bırak.":
                        "Mavi bağlantıya nişan al. [ RMB ] Sağ tuşu basılı tut ve bırak.";
                    break;
            }
            if(action!=lastGuideAction){
                actionAt=lastGuideAction==null?guideAt+.69f:now;
                lastGuideAction=action;
            }
            p.alpha=guideOpacity;
            // Hareket derslerinin yerde bir hedefi yok.
            if(id!=GroundWalk.Guide.Jump && id!=GroundWalk.Guide.Dash)GuideArrow(target,hue,age);
            float reveal=Mathf.SmoothStep(0,1,(age-.23f)/.36f);
            p.alpha=guideOpacity*reveal;
            float width=Mathf.Min(940,W*.72f),left=(W-width)*.5f;
            float top=762+18*(1-reveal);
            var message=p.Wrap(hudFont,action,31,width-74);
            float height=79+message.Split('\n').Length*36;
            p.Poly(Para(left,top,width,height,10),C255(1,11,16,223));
            p.Line(new Vector2(left+10,top),new Vector2(left+width+10,top),3,hue);
            TypeRows(title,W*.5f,top+11,Fit(title,34,width-56),hue,age-.28f,49);
            TypeRows(message,W*.5f,top+59,31,WH,now-actionAt,player.Charging?105:58);
            p.alpha=1;
            return true;
        }

        // 3B noktanın HUD dokusundaki yeri. Önce görüntünün kavisi, sonra HUD'un kavisi uygulanır.
        Vector2 ProjectedPoint(Vector3 view)
        {
            Vector2 q=VisorNight.ToScreen(new Vector2(view.x,view.y))*2f-Vector2.one;
            if(cornerBend>0f){
                float slope=4f*cornerBend,ray=q.x*slope;
                q=new Vector2(Mathf.Atan(ray)/Mathf.Atan(slope),
                    q.y*Mathf.Sqrt((1f+.72f*slope*slope)/(1f+ray*ray)));
            }
            return new Vector2(W*(.5f+q.x*.5f),H*(.5f-q.y*.5f));
        }

        void DrawSaved()
        {
            float age=Time.unscaledTime-savedAt;
            if(age>3.2f || string.IsNullOrEmpty(savedText))return;
            p.alpha=Mathf.Clamp01(Mathf.Min(age*5,(3.2f-age)*2));
            float w=p.Width(hudFont,savedText,24)+64,x=(W-w)*.5f;
            p.Poly(Para(x,968,w,42,6),C255(2,18,19,190));
            p.Rect(x+20,983,12,12,A(G,.45f+.55f*Mathf.Abs(Mathf.Sin(age*5))));
            p.Text(hudFont,savedText,x+44,973,24,G);
            p.alpha=1;
        }
        // Kat 02: sıradaki yerin üstünde ok ve adı. Görüş dışındaysa hangi yana dönüleceğini gösterir.
        string guideName;float guideFrom;
        void DrawDeckGuide()
        {
            if(!walk || !walk.DeckGuide(out var spot,out var name)){guideName=null;return;}
            if(name!=guideName){guideName=name;guideFrom=Time.unscaledTime;}
            var cam=walk.eye;
            var view=cam.WorldToViewportPoint(spot);
            float bob=6*Mathf.Sin(Time.unscaledTime*4.2f);
            string label=name+"   "+Mathf.Max(1,Mathf.RoundToInt(Vector3.Distance(cam.transform.position,spot)))+" m";
            p.alpha=Mathf.Clamp01((Time.unscaledTime-guideFrom)*3)*.94f;
            float w=p.Width(hudFont,label,27)+40;
            if(view.z>0 && view.x>.07f && view.x<.93f && view.y>.10f && view.y<.94f){
                var at=ProjectedPoint(view);
                float tip=Mathf.Max(170,at.y-46)+bob;
                for(int i=-1;i<=1;i+=2){
                    var tail=new Vector2(at.x+22*i,tip-18);var apex=new Vector2(at.x,tip);
                    p.Line(tail,apex,11,C255(2,10,12,205));p.Line(tail,apex,5.5f,G);
                }
                float x=Mathf.Clamp(at.x-w*.5f,90,W-90-w);
                p.Poly(Para(x,tip-68,w,40,4),C255(3,21,20,215));
                p.Text(hudFont,label,x+20,tip-64,27,G);
            }else{
                int side=cam.transform.InverseTransformPoint(spot).x>=0?1:-1;
                float edge=W*.5f+side*(W*.5f-120)+side*bob,y=H*.47f;
                for(int k=0;k<2;k++)for(int i=-1;i<=1;i+=2){
                    var tail=new Vector2(edge-side*(20+k*20),y+20*i);var apex=new Vector2(edge-side*k*20,y);
                    p.Line(tail,apex,11,C255(2,10,12,205));p.Line(tail,apex,5.5f,A(G,k==0?1:.55f));
                }
                float x=side>0?edge-w-52:edge+52;
                p.Poly(Para(x,y-20,w,40,4),C255(3,21,20,215));
                p.Text(hudFont,label,x+20,y-16,27,G);
            }
            p.alpha=1;
        }

        void DrawSupply()
        {
            var art=walk ? walk.Art : null;
            if(!art || art.Detected==null || cur!=null || player.Charging)return;
            var item=art.Detected;
            var cam=walk.eye;
            Vector3 view=cam.WorldToViewportPoint(item.icon.position);
            if(view.z<=0)return;
            Vector2 hud=ProjectedPoint(view);
            float x=hud.x,y=hud.y;
            float age=art.DetectionAge;
            float ease=1-Mathf.Pow(1-Mathf.Clamp01(age/.33f),3);
            float fade=art.Focused?1:Mathf.Clamp01((1.65f-age)/.35f);
            Color hue=A(G,fade);
            float h=H*.5f/Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f);
            float top=y-h*.182f/view.z-9;
            float tip=top-29*(1-ease);
            float wing=23+18*(1-ease);
            var apex=new Vector2(x,tip);
            for(int i=-1;i<=1;i+=2){
                var tail=new Vector2(x+wing*i,tip-wing*.75f);
                p.Line(tail,apex,12,C255(2,10,12,(int)(205*fade)));
                p.Line(tail,apex,6,hue);
                if(age<.45f){
                    float edge=h*.26f/view.z+6+(1-ease)*34;
                    var corner=new Vector2(x+i*edge,top);
                    var col=A(G,Mathf.Clamp01((.45f-age)*5));
                    p.Line(corner,corner+Vector2.up*10,2,col);
                    p.Line(corner,corner-Vector2.right*i*11,2,col);
                }
            }
            if(!art.Focused)return;
            float w=p.Width(hudFont,item.title,33)+46;
            float by=tip-76;
            p.Poly(Para(x-w*.5f,by,w,49,4),C255(3,21,20,225));
            p.Line(new Vector2(x-w*.5f,by+49),new Vector2(x+w*.5f,by+49),2.4f,hue);
            p.Text(hudFont,item.title,x,by+5,33,hue,1);
        }

        void DrawCrosshair()
        {
            float cx=Mathf.Round(W*.5f),cy=H*.5f;
            var center=new Vector2(cx,cy);
            Color ink=C255(2,15,19,205);
            void Mark(float x,float y,float endX,float endY){
                var a=center+new Vector2(x,y);
                var b=center+new Vector2(endX,endY);
                p.Line(a,b,5,ink);p.Line(a,b,2.6f,G);
            }
            void Arc(float radius,float a,float b){
                p.Band(cx,cy,radius-2.7f,radius+2.7f,a,b,ink,16);
                p.Band(cx,cy,radius-1.4f,radius+1.4f,a,b,G,16);
            }
            switch(player.currentState){
                case PortPlayer.State.PISTOL:
                    Arc(13,30,150);Arc(13,210,330);
                    Mark(-19,0,-9,0);Mark(9,0,19,0);
                    if(player.Charging){
                        float k=player.WindupFraction;
                        p.Band(cx,cy,21,26,0,360,ink,48);
                        p.Band(cx,cy,22,25,-90,-90+360*k,Color.Lerp(C255(55,180,255),WH,k),48);
                    }
                    break;
                case PortPlayer.State.SHOTGUN:
                    Arc(23,-54,54);Arc(23,126,234);
                    Mark(-29,0,-18,0);Mark(18,0,29,0);
                    Mark(0,-20,0,-14);Mark(0,14,0,20);
                    if(player.Charging){
                        int count=player.ReadyShells;
                        Color gold=C255(255,229,145),red=C255(255,82,43);
                        p.Band(cx,cy,30,36,-80,80,ink,22);
                        p.Band(cx,cy,31,35,-80,80,gold,22);
                        if(player.Ammo(2)>=3){
                            float k=player.WindupFraction;
                            p.Band(cx,cy,30,36,100,260,ink,22);
                            p.Band(cx,cy,31,35,100,100+160*k,Color.Lerp(red,gold,k),22);
                        }
                        p.Text(hudFont,"x"+count,cx,cy+31,20,gold,1);
                    }
                    break;
                case PortPlayer.State.LAUNCHER:
                    Mark(-29,-12,-29,10);Mark(29,-12,29,10);
                    Mark(-29,10,-19,10);Mark(19,10,29,10);
                    Mark(-8,17,8,17);Mark(-4,27,4,27);
                    break;
                case PortPlayer.State.RIFLE:
                    Mark(-21,0,-6,0);Mark(6,0,21,0);
                    Mark(0,-16,0,-6);Mark(0,6,0,22);
                    Mark(-4,15,4,15);
                    break;
                default:
                    Mark(-9,0,9,0);Mark(0,-9,0,9);
                    return;
            }
            p.Disc(cx,cy,3.6f,ink);
            p.Disc(cx,cy,2.1f,G);
        }

        // ---------------------------------------------------------------- deneme (--hud-prova)
        void Start()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--hud-prova") >= 0) StartCoroutine(Probe());
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Onizleme"));
            Directory.CreateDirectory(dir);
            var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new UnityEngine.Rect(0, 0, Screen.width, Screen.height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, "HUD_" + name + ".png"), tex.EncodeToPNG());
            Destroy(tex);
        }

        IEnumerator Probe()
        {
            Application.runInBackground = true;
            if (PortGame.Instance != null) PortGame.Instance.holdCombat = true;
            yield return new WaitForSecondsRealtime(1.0f);
            yield return Shot("1_acilis");
            yield return new WaitForSecondsRealtime(2.5f);
            yield return Shot("2_sade");
            player.ChangeState(PortPlayer.State.RIFLE);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Shot("3_silah_degisti");
            Leader("DEMO_LEADER");
            yield return new WaitForSecondsRealtime(4.0f);
            yield return Shot("4_lider");
            yield return new WaitForSecondsRealtime(curDur);
            player.currentHealth = 18f; player.currentArmor = 0f; Hit();
            yield return new WaitForSecondsRealtime(0.12f);
            yield return Shot("5_hasar_paraziti");
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Shot("6_dusuk_oz");
            player.GiveWeapon(PortPlayer.State.PISTOL);
            Notice("HUD_LOG_ADDED");
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot("7_silah_alindi");
            Objective("OBJ_REPORT_STATUS");
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Shot("8_yeni_hedef");
            Application.Quit(0);
        }
    }
}
