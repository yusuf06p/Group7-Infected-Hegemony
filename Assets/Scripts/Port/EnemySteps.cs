// Düşman adım sesleri. Ses, yürüme karesinde ayağın yere değdiği anda çalar.
// Her formun sesi ayrı: asker, pompalı, yaratık, enfekte işçi, Gözcü.
using UnityEngine;

namespace Hegemony.Port
{
    public sealed class EnemySteps
    {
        public enum Form { Soldier, Heavy, Claw, Worker, Watcher }
        const float Range = 26f;
        static readonly AudioClip[][] soles = new AudioClip[5][];
        static AudioClip[] drag;
        readonly AudioSource source;
        readonly float tone;
        Vector3 last;
        string clip = "";
        int frame = -1, variant;
        float nextStep, ground, moved;

        static AudioClip[] Load(string name, int n)
        {
            var list = new AudioClip[n];
            for (int i = 0; i < n; i++) list[i] = Resources.Load<AudioClip>("Port/snd/" + name + i);
            return list;
        }

        public EnemySteps(GameObject host)
        {
            if (soles[0] == null || !soles[0][0])
            {
                soles[0] = Load("StepSoldier", 4);
                soles[1] = Load("StepHeavy", 4);
                soles[2] = Load("StepClaw", 4);
                soles[3] = Load("StepWorker", 3);
                soles[4] = soles[1];        // Gözcü: aynı ağır basış, daha kalın perdeden
                drag = Load("DragWorker", 3);
            }
            source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.maxDistance = 40;
            source.dopplerLevel = 0;
            source.priority = 190;      // kalabalıkta silah sesini kesmesin
            tone = Random.Range(.95f, 1.05f);
            last = host.transform.position;
        }

        public void Track(Form form, SpriteAnimator anim, Vector3 pos, bool grounded)
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            var d = pos - last; last = pos; d.y = 0;
            // Duvara yaslanıp yerinde sayan ya da ışınlanan karakter adım atmış sayılmaz.
            float speed = d.magnitude / dt;
            moved = speed > 40f ? 0 : Mathf.Lerp(moved, speed, 1 - Mathf.Exp(-dt * 14f));
            if (grounded) ground = Time.time + .12f;
            bool fresh = anim.frame != frame || anim.animation != clip;
            frame = anim.frame; clip = anim.animation;
            if (!fresh || clip != (form == Form.Claw ? "run" : "walk")) return;
            // Dört karelik yürüyüşte ayak 0 ve 2'de basar. Yaratık her sıçrayışta iki ayağını birden vurur.
            if (form == Form.Claw ? frame != 0 : anim.anim.frames.Length > 2 && frame % 2 != 0) return;
            if (moved < .7f || Time.time > ground || Time.time < nextStep) return;
            nextStep = Time.time + .16f;
            Play(form, pos);
        }

        void Play(Form form, Vector3 pos)
        {
            var hero = PortPlayer.Instance;
            if (!hero) return;
            var ear = hero.cam.transform.position;
            float dist = Vector3.Distance(ear, pos);
            if (dist > Range) return;
            var set = form == Form.Worker && frame == 2 ? drag : soles[(int)form];
            variant = (variant + Random.Range(1, set.Length)) % set.Length;
            if (!set[variant]) return;
            float gain = form == Form.Watcher ? 1f : form == Form.Heavy ? .9f : form == Form.Soldier ? .72f : form == Form.Claw ? .62f : .66f;
            gain *= Mathf.InverseLerp(Range, Range * .6f, dist);
            if (Physics.Linecast(ear, pos + Vector3.up * .8f, PortPlayer.WorldMask, QueryTriggerInteraction.Ignore)) gain *= .5f;
            source.minDistance = form == Form.Watcher ? 7f : form == Form.Heavy ? 4f : 3f;
            source.pitch = tone * Random.Range(.95f, 1.05f) * (form == Form.Watcher ? .74f : 1f);
            source.PlayOneShot(set[variant], gain * Random.Range(.88f, 1f));
        }
    }
}
