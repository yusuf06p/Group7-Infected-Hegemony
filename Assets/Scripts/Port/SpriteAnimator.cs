// Godot 4 AnimatedSprite2D/3D oynatma mantığının birebir karşılığı:
// play(), frame, speed_scale, frame_changed / animation_changed / animation_finished sinyalleri.
using System;
using UnityEngine;

namespace Hegemony.Port
{
    public class SpriteAnimator
    {
        public SpriteSetData set;
        public string animation = "";
        public AnimData anim;
        public int frame;
        public float progress;
        public bool playing;
        public float speedScale = 1f;

        public event Action FrameChanged;
        public event Action AnimationChanged;
        public event Action AnimationFinished;

        public SpriteAnimator(SpriteSetData s) { set = s; }

        public FrameData Current
        {
            get { return anim != null && anim.frames.Length > 0 ? anim.frames[Mathf.Clamp(frame, 0, anim.frames.Length - 1)] : null; }
        }

        public bool Has(string n) { return set.Has(n); }

        public void Play(string name)
        {
            var a = set.Anim(name);
            if (a == null) return;
            int end = Mathf.Max(0, a.frames.Length - 1);
            if (name != animation)
            {
                animation = name;
                anim = a;
                frame = 0;
                progress = 0f;
                if (AnimationChanged != null) AnimationChanged();
                if (FrameChanged != null) FrameChanged();
            }
            else if (frame == end && progress >= 1f)
            {
                frame = 0;
                progress = 0f;
                if (FrameChanged != null) FrameChanged();
            }
            playing = true;
        }

        public void Stop() { playing = false; frame = 0; progress = 0f; }

        public void SetFrame(int f)
        {
            frame = f;
            progress = 0f;
            if (FrameChanged != null) FrameChanged();
        }

        // Godot AnimatedSprite _process: süre = kare süresi / hız
        public void Tick(float delta)
        {
            if (!playing || anim == null || anim.frames.Length == 0) return;
            float speed = anim.speed * Mathf.Abs(speedScale);
            if (speed <= 0f) return;
            float remaining = delta;
            int guard = 0;
            while (remaining > 0f && guard++ < 64)
            {
                float duration = anim.frames[frame].d;
                if (duration <= 0f) duration = 1f;
                float step = speed / duration;           // ilerleme / saniye
                float need = (1f - progress) / step;
                if (remaining < need)
                {
                    progress += remaining * step;
                    return;
                }
                remaining -= need;
                progress = 1f;
                int last = anim.frames.Length - 1;
                if (frame >= last)
                {
                    if (anim.loop)
                    {
                        frame = 0;
                        progress = 0f;
                        if (FrameChanged != null) FrameChanged();
                    }
                    else
                    {
                        playing = false;
                        if (AnimationFinished != null) AnimationFinished();
                        return;
                    }
                }
                else
                {
                    frame++;
                    progress = 0f;
                    if (FrameChanged != null) FrameChanged();
                }
            }
        }
    }
}
