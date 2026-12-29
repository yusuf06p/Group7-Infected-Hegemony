// Zırhın ve bedenin durumu: isabet sesi, camdaki çatlaklar, HUD arızası, düşük Öz nefesi ve kırmızı nabız.
// Görünen her şey zırhın ve Öz'ün o anki değerinden hesaplanır, ayrıca kaydedilmez.
using UnityEngine;

namespace Hegemony.Port
{
    public sealed class SuitVitals : MonoBehaviour
    {
        public const float LowOz = 25f;
        // Çatlak dokusundaki isabet izlerinin belirdiği hasar düzeyleri.
        static readonly float[] marks = { .09f, .21f, .31f, .42f, .52f, .62f, .70f, .77f, .83f, .89f };

        PortPlayer player;
        GroundWalk walk;
        AudioSource voice, breath;
        AudioClip[] metal, flesh, crack, fault, thud, crush;
        float lastArmor, shown, from, renew = -1f, low, phase, nextFault, faultEnd, faultPower;
        Vector4 impact;
        float impactAt = -9f;
        bool ready;

        public float Shown { get { return renew >= 0f ? from : shown; } }
        public float Target { get { return Wear(player.currentArmor); } }
        public float Renewing { get { return renew; } }
        public float Fault { get; private set; }
        // Kırmızı nabız: saniyede en çok 1,6 kez, sert yanıp sönme yok.
        public float Danger { get { return low * (.22f + .78f * (.5f - .5f * Mathf.Cos(phase * 2f * Mathf.PI))); } }
        public float Side { get; private set; }

        // 35'te temiz, 30'da ilk hafif iz, 25'ten sonra hızlanır, 15'in altı ağır hasar.
        public static float Wear(float armor)
        {
            if (armor >= 35f) return 0f;
            if (armor >= 25f) return Mathf.Lerp(.28f, 0f, (armor - 25f) / 10f);
            if (armor >= 15f) return Mathf.Lerp(.74f, .28f, (armor - 15f) / 10f);
            return Mathf.Lerp(1f, .74f, armor / 15f);
        }

        void Awake()
        {
            player = GetComponent<PortPlayer>();
            walk = GetComponent<GroundWalk>();
            voice = Source(false); breath = Source(true);
            breath.clip = Resources.Load<AudioClip>("Port/snd/HurtBreath");
            metal = Clips("HitMetal"); flesh = Clips("HitFlesh"); crack = Clips("GlassCrack"); fault = Clips("SuitFault");
            thud = Clips("BodyHit"); crush = Clips("BossHit");
            Side = 1f;
        }
        AudioSource Source(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false; s.spatialBlend = 0f; s.loop = loop;
            return s;
        }
        static AudioClip[] Clips(string name)
        {
            var list = new AudioClip[3];
            for (int i = 0; i < 3; i++) list[i] = Resources.Load<AudioClip>("Port/snd/" + name + i);
            return list;
        }
        void Play(AudioClip[] set, float volume)
        {
            var clip = set[Random.Range(0, set.Length)];
            if (clip && volume > .01f) voice.PlayOneShot(clip, volume);
        }

        // Kurşun: zırh sağlamken metale çarpar, azaldıkça bedene girer.
        public void Hit(float armorBefore, bool bullet)
        {
            if (!bullet) return;
            float plate = Mathf.InverseLerp(6f, 28f, armorBefore);
            Play(metal, .7f * plate);
            Play(flesh, .85f * (1f - plate));
            float side = Random.value < .5f ? -1f : 1f;
            impact = new Vector4(.5f + side * Random.Range(.24f, .4f), Random.Range(.24f, .8f), 1f, plate >= .5f ? 0f : 1f);
            impactAt = Time.time;
            if (plate < .5f && HelmetHud.Active) HelmetHud.Instance.Bleed(impact.x, impact.y);
        }
        // Yakın darbe: tok bir vuruş, zırh bitince altından et sesi gelir. Ağır vuruş daha gür.
        public void Claw(float armorBefore, int amount)
        {
            float plate = Mathf.InverseLerp(6f, 28f, armorBefore), force = Mathf.Lerp(.82f, 1f, Mathf.InverseLerp(9f, 16f, amount));
            Play(thud, .95f * force);
            Play(flesh, .55f * (1f - plate) * force);
            if (plate < .5f && HelmetHud.Active) HelmetHud.Instance.Bleed(.5f + (Random.value < .5f ? -1f : 1f) * Random.Range(.24f, .4f), Random.Range(.24f, .8f));
        }
        // Gözcü'nün darbesi: çok daha ağır ve sert. power 1 = pençe, balçık ve şok dalgası daha düşük.
        public void Blow(float power)
        {
            Play(crush, Mathf.Lerp(.45f, 1f, power));
            if (power > .8f) Play(thud, .7f);
            impact = new Vector4(.5f + (Random.value < .5f ? -1f : 1f) * Random.Range(.24f, .4f), Random.Range(.24f, .8f), 1f, 0f);
            impactAt = Time.time;
        }
        public Vector4 Impact
        {
            get
            {
                var v = impact;
                float life = v.w < .5f ? .13f : .34f;
                v.z = Mathf.Clamp01(1f - (Time.time - impactAt) / life);
                return v;
            }
        }

        void Update()
        {
            bool still = player.IsPaused || player.IsDead || (walk && walk.Starting);
            if (!ready || (walk && walk.Starting)) { ready = true; lastArmor = player.currentArmor; shown = Target; renew = -1f; }
            float dt = still ? 0f : Time.deltaTime;

            // Zırh
            float target = Target, armor = player.currentArmor;
            if (armor > lastArmor + .5f) { from = Shown; renew = 0f; Fault = 0f; faultEnd = 0f; nextFault = Time.time + 1.6f; }
            else if (armor < lastArmor)
            {
                float before = Wear(lastArmor);
                if (before <= 0f && target > 0f) Side = Random.value < .5f ? 1f : -1f;
                int passed = 0;
                foreach (float m in marks) if (before < m && target >= m) passed++;
                if (passed > 0) Play(crack, Mathf.Min(.75f, .34f + .4f * target));
            }
            lastArmor = armor;
            if (renew >= 0f)
            {
                renew += dt / .95f;
                if (renew >= 1f) { renew = -1f; shown = target; }
            }
            else shown = Mathf.MoveTowards(shown, target, dt * 3f);

            // Arıza: tek tük başlar, hasar arttıkça sıklaşır. Aralarda gösterge okunur kalır.
            if (target > .2f && renew < 0f && !still)
            {
                if (Time.time >= nextFault)
                {
                    float length = Random.Range(.09f, .16f + .3f * target);
                    faultEnd = Time.time + length;
                    faultPower = Mathf.Lerp(.3f, 1f, target) * Random.Range(.7f, 1f);
                    nextFault = faultEnd + Mathf.Lerp(5.2f, 1.7f, target) * Random.Range(.55f, 1.5f);
                    Play(fault, Mathf.Lerp(.1f, .34f, target));
                }
                Fault = Time.time < faultEnd ? faultPower * (Mathf.PerlinNoise(Time.time * 31f, 2f) > .36f ? 1f : .15f) : 0f;
            }
            else Fault = 0f;

            // Öz
            float hp = player.currentHealth;
            bool hurt = hp > 0f && hp < LowOz && !still;
            low = still ? 0f : Mathf.MoveTowards(low, hurt ? Mathf.Lerp(1f, .5f, hp / LowOz) : 0f, dt * 1.7f);
            phase += dt * Mathf.Lerp(1.6f, 1.05f, hp / LowOz);
            if (low <= 0f) phase = 0f;
            breath.volume = low * .72f;
            breath.pitch = Mathf.Lerp(1.1f, 1f, hp / LowOz);
            if (low > 0f && !breath.isPlaying && breath.clip) breath.Play();
            else if (low <= 0f && breath.isPlaying) breath.Stop();
        }
        void OnDisable() { if (breath) breath.Stop(); }
    }
}
