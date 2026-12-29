// Godot AudioStreamPlayer / AudioStreamPlayer2D / AudioStreamPlayer3D karşılığı.
// volume_db, pitch_scale, max_polyphony ve 3B uzaklık ayarları port.json'dan gelir.
using UnityEngine;

namespace Hegemony.Port
{
    public class PortSound
    {
        public AudioSource source;
        public AudioClip clip;
        public float volumeDb;
        public int polyphony = 1;
        float pitch = 1f;
        public float timeScalePitch = 1f;   // F2 yavaş çekimde silah sesleri

        public static PortSound Create(GameObject host, string key)
        {
            var d = PortData.Sound(key);
            if (d == null) { Debug.LogWarning("Ses yok: " + key); return null; }
            var s = new PortSound();
            s.clip = Resources.Load<AudioClip>("Port/snd/" + d.file);
            if (s.clip == null) Debug.LogWarning("Ses dosyası yok: " + d.file);
            s.source = host.AddComponent<AudioSource>();
            s.source.playOnAwake = false;
            s.volumeDb = d.volumeDb;
            s.polyphony = Mathf.Max(1, d.polyphony);
            s.pitch = d.pitch;
            s.source.pitch = d.pitch;
            if (d.is3d)
            {
                // Godot: ters uzaklık zayıflaması, unit_size mesafesinde tam ses.
                s.source.spatialBlend = 1f;
                s.source.rolloffMode = AudioRolloffMode.Logarithmic;
                s.source.minDistance = d.unitSize;
                s.source.maxDistance = d.maxDistance > 0f ? d.maxDistance : 500f;
                s.source.dopplerLevel = 0f;
            }
            else s.source.spatialBlend = 0f;
            return s;
        }

        public float Pitch
        {
            get { return pitch; }
            set { pitch = value; source.pitch = pitch * timeScalePitch; }
        }

        public void SetTimeScale(float k) { timeScalePitch = k; source.pitch = pitch * k; }

        // Godot play(): tek sesli oynatıcı öncekini keser, çok seslide üst üste biner.
        public void Play()
        {
            if (clip == null) return;
            if (polyphony <= 1) source.Stop();
            source.PlayOneShot(clip, G.DbToLinear(volumeDb));
        }

        public void Stop() { source.Stop(); }
        public bool Playing { get { return source.isPlaying; } }
    }
}
