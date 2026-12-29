// Oyun dengesi: hasar, zırh, düşman ve ganimet sayıları tek dosyada durur.
// Değiştirmek için: Assets/Resources/Port/balance.json. Dosya yoksa buradaki değerler geçerli.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hegemony.Port
{
    [Serializable] public class SoldierStats
    {
        public int health = 100;
        public float speed = 5.6f, wakeDistance = 16f, range = 15f, tooClose = 3.2f;
        public float aimTime = .42f; public int burst = 3; public float shotGap = .13f;
        public int shotDamage = 5; public float rest = .95f, hitNear = .8f, hitFar = .32f;
        public int maxShooters = 2; public float painChance = .45f; public int coverDamage = 40;
    }
    [Serializable] public class CreatureStats
    {
        public int health = 80;
        public float speed = 7.6f, biteRange = 2f, biteWindup = .24f; public int biteDamage = 10; public float biteRest = .85f;
        public float leapMin = 3.8f, leapMax = 8.5f, leapWindup = .38f; public int leapDamage = 16; public float leapRest = 3.2f;
        public int maxAttackers = 2; public float painChance = .3f;
    }
    [Serializable] public class LauncherStats { public int near = 150, far = 30, ammo = 8; public float radius = 4.25f, interval = .82f; }
    // Boss canı azaldıkça sıklaşır: dinlenme spitRest'ten spitFast'a düz iner, eşik geçilince bir balçık fazla atar.
    [Serializable] public class BossStats
    {
        public int health = 1600, spitDamage = 18; public float spitRest = 1.35f, spitFast = .55f;
        // Can azaldıkça hasar rage katına, topak sayısı ikinci değere çıkar.
        public float rage = 1.35f, walk = 4.2f, walkPhase = 1.1f, rush = 19f;
        public int swipeDamage = 45, rushDamage = 42, leapDamage = 38, ringDamage = 20;
        public int rowMin = 8, rowMax = 12, scatterMin = 6, scatterMax = 14;
        // Çağrılan düşman sayısı Poisson dağılır: ortalama can doluyken callMin, biterken callMax.
        public float callMin = 3.4f, callMax = 5.4f, callEvery = 17f; public int callCap = 8;
        public float phase2 = .66f, phase3 = .33f, volleyGap = .32f, phasePause = 1.25f;
        // Canının her 1/dropSteps kadarı gidince dropChance ihtimalle eşya bırakır.
        public int dropSteps = 10; public float dropChance = .25f;
    }
    // Ne düşeceğinin ağırlıkları. Boş çıkma ihtimali ayrı bir destedir: cards kartın blanks tanesi boş.
    [Serializable] public class LootTable { public float oz, armor, shotgun, rifle; public int cards = 4, blanks = 1; }
    // Miktar = add + count adet sides yüzlü zarın toplamı. İki zar ortaya yığılır, uçlar nadirdir.
    [Serializable] public class LootDice
    {
        public int add, count, sides;
        public float Mean { get { return add + count * (sides + 1) * .5f; } }
        public int Roll() { int n = add; for (int i = 0; i < count; i++) n += UnityEngine.Random.Range(1, sides + 1); return n; }
    }
    [Serializable] public class LootStats
    {
        public LootDice ozDice = new LootDice { add = 13, count = 2, sides = 6 }, armorDice = new LootDice { add = 15, count = 2, sides = 6 },
            shotgunDice = new LootDice { add = 0, count = 2, sides = 3 }, rifleDice = new LootDice { add = 13, count = 2, sides = 6 },
            gunDice = new LootDice { add = 0, count = 1, sides = 3 };   // pompalı askerin tüfeğindeki ya da üstündeki fişek
        public int pityKills = 2; public float pityHealth = 65, criticalHealth = 30, pityShare = .75f;
        public LootTable soldier = new LootTable { rifle = 40, armor = 60, cards = 5 };
        public LootTable shotgunner = new LootTable { armor = 60, cards = 2 };
        public LootTable creature = new LootTable { oz = 100 };
        public LootTable worker = new LootTable { oz = 100, blanks = 0 };
        public LootTable boss = new LootTable { oz = 40, armor = 25, shotgun = 20, rifle = 15, blanks = 0 };
    }
    [Serializable] public class Balance
    {
        public float playerArmorShare = .6667f, playerStartArmor = 75;
        public int pistolDamage = 18; public float pistolInterval = .26f;
        public int rifleDamage = 20; public float headMultiplier = 2f;
        // Tek fişek: 7 m'ye kadar yakın, 15 m orta, 35 m uzak hasarı.
        public float shellNear = 105, shellMid = 60, shellFar = 35, shellHead = 1.3f;
        public int pumpCutFrame = 5;   // tek atıştan sonra pompanın kaçıncı karesinden itibaren yeni atış kesebilir (0-8, 9 = kesemez)
        public float blood = 1f, bloodMarks = 1f;   // kan damlası ve yüzey izi miktarı çarpanı
        public SoldierStats soldier = new SoldierStats();
        public CreatureStats creature = new CreatureStats();
        public LauncherStats launcher = new LauncherStats();
        public BossStats boss = new BossStats();
        public LootStats loot = new LootStats();

        static Balance current;
        public static Balance Now
        {
            get
            {
                if (current != null) return current;
                var file = Resources.Load<TextAsset>("Port/balance");
                if (file)
                    try { current = JsonUtility.FromJson<Balance>(file.text); }
                    catch (Exception e) { Debug.LogWarning("balance.json okunamadı: " + e.Message); }
                return current ?? (current = new Balance());
            }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clear() { current = null; }
    }

    public enum LootKind { None = -1, Oz = 0, Armor = 1, Shotgun = 2, Rifle = 3 }

    public enum LootFoe { Soldier, Shotgunner, Creature, Worker, Boss }

    // Düşmana özel ağırlıklı dağılım + ihtiyaç çarpanı + boş kart destesi + acil Öz (05_OYUN_TASARIMI §8).
    public static class Loot
    {
        public static event Action<LootKind, int, Vector3> Dropped;
        public static event Action<int, Vector3> GunLeft;
        static readonly List<bool> guns = new List<bool>();
        public static readonly int[] Count = new int[5];        // Oz, Armor, Shotgun, Rifle, None
        static int dry;
        static readonly List<bool>[] decks = new List<bool>[5];
        public static void Reset() { dry = 0; guns.Clear(); Array.Clear(decks, 0, decks.Length); Array.Clear(Count, 0, Count.Length); }

        // Eksik olan daha sık düşer: dolu kaynakta 0,35 kat, boş kaynakta 1,65 kat.
        static float Need(float have, float max) { return max <= 0 ? 0 : .35f + 1.3f * (1f - Mathf.Clamp01(have / max)); }

        static LootTable Table(LootFoe foe)
        {
            var s = Balance.Now.loot;
            return foe == LootFoe.Soldier ? s.soldier : foe == LootFoe.Shotgunner ? s.shotgunner : foe == LootFoe.Creature ? s.creature : foe == LootFoe.Worker ? s.worker : s.boss;
        }
        // Karılmış deste: bitmeden yeniden karılmaz. Dört yaratıkta tam bir boş çıkar, uzun şanssızlık olmaz.
        static bool Blank(LootFoe foe)
        {
            var t = Table(foe);
            if (t.blanks <= 0 || t.cards <= 0) return false;
            var deck = decks[(int)foe] ?? (decks[(int)foe] = new List<bool>());
            if (deck.Count == 0) for (int i = 0; i < t.cards; i++) deck.Add(i < t.blanks);
            int k = UnityEngine.Random.Range(0, deck.Count);
            bool blank = deck[k];
            deck.RemoveAt(k);
            return blank;
        }
        // Ağırlık x ihtiyaç. Taşımadığın silahın cephanesi hiç düşmez.
        public static LootKind Roll(LootTable w, PortPlayer p, float random)
        {
            float a = w.oz * Need(p.currentHealth, PortPlayer.MAX_HEALTH);
            float b = w.armor * Need(p.currentArmor, PortPlayer.MAX_ARMOR);
            float c = p.Owns(2) ? w.shotgun * Need(p.Ammo(2), p.MaxAmmo(2)) : 0;
            float d = p.Owns(3) ? w.rifle * Need(p.Ammo(3), p.MaxAmmo(3)) : 0;
            float sum = a + b + c + d;
            if (sum <= 0) return LootKind.None;
            float at = random * sum;
            if ((at -= a) < 0) return LootKind.Oz;
            if ((at -= b) < 0) return LootKind.Armor;
            if ((at -= c) < 0) return LootKind.Shotgun;
            return d > 0 ? LootKind.Rifle : LootKind.Armor;
        }
        static LootDice Dice(LootKind k)
        {
            var s = Balance.Now.loot;
            return k == LootKind.Oz ? s.ozDice : k == LootKind.Armor ? s.armorDice : k == LootKind.Shotgun ? s.shotgunDice : s.rifleDice;
        }
        public static int Amount(LootKind k) { return k == LootKind.None ? 0 : Mathf.RoundToInt(Dice(k).Mean); }
        // Ölen pompalı asker: dört kişiden ikisi tüfeğini, ikisi fişek kutusunu bırakır.
        public static void LeaveGun(Vector3 at)
        {
            var p = PortPlayer.Instance;
            if (!p || p.IsDead) return;
            if (guns.Count == 0) for (int i = 0; i < 4; i++) guns.Add(i < 2);
            int k = UnityEngine.Random.Range(0, guns.Count);
            bool gun = guns[k];
            guns.RemoveAt(k);
            int shells = Mathf.Max(1, Balance.Now.loot.gunDice.Roll());
            Count[2]++;
            if (gun) { if (GunLeft != null) GunLeft(shells, at); }
            else if (Dropped != null) Dropped(LootKind.Shotgun, shells, at);
        }
        // Zar atmadan bırakır (arena dalgaları arasında).
        public static void Give(LootKind kind, Vector3 at) { if (Dropped != null) Dropped(kind, Amount(kind), at); }
        public static void Drop(LootFoe foe, Vector3 at)
        {
            var p = PortPlayer.Instance;
            if (!p || p.IsDead) return;
            var s = Balance.Now.loot; var table = Table(foe);
            // Can kritikse ya da Öz uzun süredir çıkmadıysa Öz taşımayan asker de küçük bir doz bırakır.
            bool urgent = p.currentHealth <= s.criticalHealth || (dry >= s.pityKills && p.currentHealth < s.pityHealth);
            var kind = urgent ? LootKind.Oz : Blank(foe) ? LootKind.None : Roll(table, p, UnityEngine.Random.value);
            int amount = kind == LootKind.None ? 0 : Dice(kind).Roll();
            if (urgent && table.oz <= 0) amount = Mathf.RoundToInt(amount * s.pityShare);
            dry = kind == LootKind.Oz ? 0 : dry + 1;
            Count[kind == LootKind.None ? 4 : (int)kind]++;
            if (kind != LootKind.None && Dropped != null) Dropped(kind, amount, at);
        }
    }

    // Aynı anda saldıran düşman sayısını sınırlar. Sırası gelmeyen yer değiştirir.
    public sealed class AttackSlots
    {
        readonly List<UnityEngine.Object> holders = new List<UnityEngine.Object>();
        public bool Take(UnityEngine.Object who, int max)
        {
            holders.RemoveAll(h => !h);
            if (holders.Contains(who)) return true;
            if (holders.Count >= max) return false;
            holders.Add(who);
            return true;
        }
        public void Release(UnityEngine.Object who) { holders.Remove(who); }
    }

    // Küçük ızgara üstünde A*. NavMesh pişirmek gerekmez, açılan kapılar 1,5 sn içinde görülür.
    public static class Nav
    {
        const float Cell = .6f, Refresh = 1.5f, Clearance = .46f;
        const int Limit = 1500;
        struct Seen { public bool free; public float at; }
        static readonly Dictionary<long, Seen> cells = new Dictionary<long, Seen>();
        static readonly Collider[] touch = new Collider[12];
        static readonly Dictionary<long, float> cost = new Dictionary<long, float>();
        static readonly Dictionary<long, long> from = new Dictionary<long, long>();
        static readonly List<KeyValuePair<float, long>> heap = new List<KeyValuePair<float, long>>();
        static int lastFrame = -1;

        public static void Reset() { cells.Clear(); lastFrame = -1; }
        static long Key(int x, int z) { return ((long)x << 32) ^ (uint)z; }
        static int X(long k) { return (int)(k >> 32); }
        static int Z(long k) { return (int)(uint)k; }
        static Vector3 Pos(long k, float y) { return new Vector3(X(k) * Cell, y, Z(k) * Cell); }
        static long At(Vector3 p) { return Key(Mathf.RoundToInt(p.x / Cell), Mathf.RoundToInt(p.z / Cell)); }

        static bool Free(long k, float floor)
        {
            Seen s;
            if (cells.TryGetValue(k, out s) && Time.time - s.at < Refresh) return s.free;
            var p = Pos(k, floor);
            bool free = Physics.Raycast(p + Vector3.up * .9f, Vector3.down, 1.35f, PortPlayer.WorldMask, QueryTriggerInteraction.Ignore);
            if (free)
            {
                int n = Physics.OverlapCapsuleNonAlloc(p + Vector3.up * (Clearance + .35f), p + Vector3.up * 1.7f, Clearance, touch, PortPlayer.WorldMask, QueryTriggerInteraction.Ignore);
                var player = PortPlayer.Instance ? PortPlayer.Instance.body : null;
                for (int i = 0; i < n && free; i++) if (touch[i] != player) free = false;
            }
            cells[k] = new Seen { free = free, at = Time.time };
            return free;
        }
        public static bool Standable(Vector3 p, float floor) { return Free(At(p), floor); }

        // Gövde genişliğinde düz yol açık mı?
        public static bool Clear(Vector3 a, Vector3 b, float floor)
        {
            Vector3 d = b - a; d.y = 0;
            float len = d.magnitude;
            int steps = Mathf.CeilToInt(len / (Cell * .5f));
            for (int i = 1; i < steps; i++) if (!Free(At(a + d * ((float)i / steps)), floor)) return false;
            return true;
        }

        static void Push(float f, long k)
        {
            heap.Add(new KeyValuePair<float, long>(f, k));
            int i = heap.Count - 1;
            while (i > 0)
            {
                int up = (i - 1) / 2;
                if (heap[up].Key <= heap[i].Key) break;
                var t = heap[up]; heap[up] = heap[i]; heap[i] = t; i = up;
            }
        }
        static long Pop()
        {
            var top = heap[0].Value; int last = heap.Count - 1;
            heap[0] = heap[last]; heap.RemoveAt(last);
            for (int i = 0; ;)
            {
                int l = i * 2 + 1, m = i;
                if (l < last && heap[l].Key < heap[m].Key) m = l;
                if (l + 1 < last && heap[l + 1].Key < heap[m].Key) m = l + 1;
                if (m == i) break;
                var t = heap[m]; heap[m] = heap[i]; heap[i] = t; i = m;
            }
            return top;
        }

        // Karede tek arama yapılır. false: bu kare sıra gelmedi ya da yol yok.
        public static bool Find(Vector3 a, Vector3 b, float floor, List<Vector3> path)
        {
            if (lastFrame == Time.frameCount) return false;
            lastFrame = Time.frameCount;
            cost.Clear(); from.Clear(); heap.Clear();
            long start = At(a), goal = At(b), best = start;
            float bestH = float.MaxValue;
            cost[start] = 0; Push(0, start);
            int gx = X(goal), gz = Z(goal), looked = 0;
            while (heap.Count > 0 && looked++ < Limit)
            {
                long k = Pop();
                int x = X(k), z = Z(k);
                float h = Mathf.Sqrt((x - gx) * (float)(x - gx) + (z - gz) * (float)(z - gz));
                if (h < bestH) { bestH = h; best = k; }
                if (h < 1.6f) break;
                float g = cost[k];
                for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++)
                {
                    if (dx == 0 && dz == 0) continue;
                    long n = Key(x + dx, z + dz);
                    if (!Free(n, floor)) continue;
                    if (dx != 0 && dz != 0 && (!Free(Key(x + dx, z), floor) || !Free(Key(x, z + dz), floor))) continue;
                    float next = g + (dx != 0 && dz != 0 ? 1.414f : 1f), old;
                    if (cost.TryGetValue(n, out old) && old <= next) continue;
                    cost[n] = next; from[n] = k;
                    Push(next + Mathf.Sqrt((x + dx - gx) * (float)(x + dx - gx) + (z + dz - gz) * (float)(z + dz - gz)), n);
                }
            }
            path.Clear();
            if (best == start) return false;
            for (long k = best; k != start; k = from[k]) path.Add(Pos(k, floor));
            path.Reverse();
            // Gereksiz ara noktaları at.
            for (int i = 0; i + 2 < path.Count;) if (Clear(path[i], path[i + 2], floor)) path.RemoveAt(i + 1); else i++;
            return bestH < 1.6f;
        }
    }

    // Bir düşmanın yol takibi.
    public sealed class Walker
    {
        readonly List<Vector3> path = new List<Vector3>();
        float nextLook;
        Vector3 lastPos, dodge; float still, stuck, dodgeEnd;
        // Hedefe giden yatay yön. Yol yoksa sıfır.
        public Vector3 Toward(Vector3 pos, Vector3 goal, float floor, float dt)
        {
            Vector3 straight = goal - pos; straight.y = 0;
            if (straight.magnitude < .35f) { path.Clear(); return Vector3.zero; }
            still = (pos - lastPos).sqrMagnitude < 1e-5f ? still + dt : 0;
            stuck = (pos - lastPos).sqrMagnitude < 1e-5f ? stuck + dt : 0;
            lastPos = pos;
            // Yine de sıkıştıysa kısa süre yana kay.
            if (Time.time < dodgeEnd) return dodge;
            if (stuck > .9f)
            {
                stuck = 0; path.Clear(); nextLook = 0; dodgeEnd = Time.time + .45f;
                dodge = Quaternion.AngleAxis((UnityEngine.Random.value < .5f ? -1 : 1) * UnityEngine.Random.Range(70f, 130f), Vector3.up) * straight.normalized;
                return dodge;
            }
            if (Time.time >= nextLook)
            {
                bool open = still < .3f && Nav.Clear(pos, goal, floor);
                if (open) { path.Clear(); nextLook = Time.time + .25f; }
                else if (Nav.Find(pos, goal, floor, path) || path.Count > 0) { nextLook = Time.time + .55f; still = 0; }
                else nextLook = Time.time + .1f;
            }
            while (path.Count > 0)
            {
                Vector3 d = path[0] - pos; d.y = 0;
                if (d.magnitude > .45f) return d.normalized;
                path.RemoveAt(0);
            }
            return straight.normalized;
        }
        public void Forget() { path.Clear(); nextLook = 0; }
    }
}
