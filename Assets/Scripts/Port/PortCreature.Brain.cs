// Yaratık yapay zekâsı: zikzak yaklaş, hazırlanıp atıl, ısır, sonra yana kaç.
// Hazırlık anı (kısa duraklama ve kızarma) oyuncuya kaçma payı verir.
using UnityEngine;

namespace Hegemony.Port
{
    public partial class PortCreature
    {
        public enum Mode { Run, BiteWind, LeapWind, Leap, Recover }
        public Mode mode = Mode.Run;
        static readonly AttackSlots jaws = new AttackSlots();
        readonly Walker walker = new Walker();
        CreatureStats stats;
        float modeEnd, leapReady, weave, nextSight, flinchUntil, nextFlinch, leapStart, leapTime;
        int side = 1;
        bool sees, leapHit;

        float Floor { get { return transform.position.y + cc.center.y - cc.height * .5f; } }
        void SetMode(Mode next, float seconds)
        {
            if (next == Mode.Run || next == Mode.Recover) jaws.Release(this);
            mode = next; modeEnd = Time.time + seconds;
        }
        void ResetBrain()
        {
            SetMode(Mode.Run, 0);
            side = Random.value < .5f ? 1 : -1;
            weave = G.RandRange(0f, 6f);
            leapReady = Time.time + G.RandRange(.5f, 1.6f);
            flinchUntil = 0; walker.Forget();
        }

        void Hunt(PortPlayer player, float dt)
        {
            float now = Time.time;
            var pos = transform.position; var target = player.transform.position;
            Vector3 flat = target - pos; flat.y = 0;
            float dist = flat.magnitude;
            Vector3 dir = dist > .01f ? flat / dist : Vector3.forward;
            Vector3 across = Vector3.Cross(Vector3.up, dir);
            if (now >= nextSight) { sees = CanSee(player); nextSight = now + .1f; }
            if (mode != Mode.Leap) velocity.y -= gravity * dt;
            Vector3 move = Vector3.zero; float speed = stats.speed;

            if (now < flinchUntil && mode != Mode.Leap) { Drive(Vector3.zero, speed, dt); return; }
            switch (mode)
            {
                case Mode.Run:
                    bool turn = attackCooldown <= 0 && sees && Mathf.Abs(target.y - pos.y) < 1.8f;
                    if (turn && dist <= stats.biteRange && jaws.Take(this, stats.maxAttackers))
                    { SetMode(Mode.BiteWind, stats.biteWindup); PlayAttack(); break; }
                    if (turn && now >= leapReady && dist >= stats.leapMin && dist <= stats.leapMax && Nav.Clear(pos, target, Floor) && jaws.Take(this, stats.maxAttackers))
                    { SetMode(Mode.LeapWind, stats.leapWindup); PlayAttack(); giggle.Play(); break; }
                    move = walker.Toward(pos, target, Floor, dt);
                    if (sees && dist > 3f)
                    {
                        weave += dt * 5.2f;
                        move = (move + across * (side * Mathf.Sin(weave) * .55f)).normalized;
                    }
                    // Uzaktayken depar atar. Isırma sırası başkasındaysa dibinde beklemez, çevrende döner.
                    if (sees && dist > 5f) speed *= 1.1f;
                    if (sees && dist < 2.6f)
                    {
                        move = (across * side + dir * (dist > 1.9f ? .35f : -.35f)).normalized;
                        if (!Nav.Standable(pos + move * .9f, Floor)) { side = -side; move = across * side; }
                    }
                    else if (dist < 1.25f) move = Vector3.zero;
                    PlayRun();
                    break;
                case Mode.BiteWind:
                    move = dir; speed *= dist > 1.3f ? .5f : 0;
                    if (now < modeEnd) break;
                    if (sees && dist <= stats.biteRange + .4f) { player.PlayerTakeDamage(stats.biteDamage, claw: true); giggle.Play(); }
                    attackCooldown = stats.biteRest;
                    side = -side;
                    SetMode(Mode.Recover, stats.biteRest * .55f);
                    break;
                case Mode.LeapWind:
                    if (now < modeEnd) break;
                    leapTime = Mathf.Clamp(dist / 13f, .36f, .62f);
                    // Oyuncunun gittiği yere kısmen önden atılır, keskin dönüş onu boşa düşürür.
                    var lead = new Vector3(player.velocity.x, 0, player.velocity.z) * (leapTime * .45f);
                    var hop = flat + Vector3.ClampMagnitude(lead, 2.6f);
                    hop = hop.normalized * Mathf.Max(.5f, hop.magnitude - .7f);
                    velocity = hop / leapTime; velocity.y = .5f * gravity * leapTime + .6f;
                    leapStart = now; leapHit = false;
                    SetMode(Mode.Leap, leapTime + .5f);
                    break;
                case Mode.Leap:
                    velocity.y -= gravity * dt;
                    if (!leapHit && dist < 1.55f && Mathf.Abs(target.y - pos.y) < 1.9f && CanSee(player))
                    { leapHit = true; player.PlayerTakeDamage(stats.leapDamage, claw: true); }
                    if (now >= modeEnd || (now - leapStart > leapTime * .55f && cc.isGrounded))
                    {
                        leapReady = now + stats.leapRest * G.RandRange(.8f, 1.25f);
                        attackCooldown = .45f; side = -side;
                        SetMode(Mode.Recover, .5f);
                    }
                    Move(dt);
                    AlignOrientation(1f);
                    return;
                case Mode.Recover:
                    // Isırdıktan sonra yana ve geriye açılır.
                    move = (across * side - dir * (dist < 3.2f ? .75f : 0f)).normalized;
                    if (!Nav.Standable(pos + move * .9f, Floor)) { side = -side; move = across * side; }
                    PlayRun();
                    if (now >= modeEnd) SetMode(Mode.Run, 0);
                    break;
            }
            Drive(move, speed, dt);
        }

        void Drive(Vector3 dir, float speed, float dt)
        {
            foreach (var t in PortPlayer.Targets)
            {
                var other = t as PortCreature;
                if (dir == Vector3.zero || !other || other == this || other.Dead) continue;
                var away = transform.position - other.transform.position; away.y = 0;
                float d = away.magnitude;
                if (d > .01f && d < 1.8f) dir += away / d * (1.8f - d) * .7f;
            }
            if (dir != Vector3.zero) dir = dir.normalized;
            velocity.x = Mathf.MoveTowards(velocity.x, dir.x * speed, 45f * dt);
            velocity.z = Mathf.MoveTowards(velocity.z, dir.z * speed, 45f * dt);
            Move(dt);
            AlignOrientation(1f);
        }
        void PlayAttack() { sprite.anim.Play(sprite.anim.Has("attack") ? "attack" : "jump"); sprite.anim.SetFrame(0); }
        void PlayRun() { if (sprite.anim.Has("run")) sprite.anim.Play("run"); }
        bool Winding { get { return mode == Mode.LeapWind || mode == Mode.BiteWind; } }
        void Hurt()
        {
            if (mode == Mode.Leap || currentState != State.GROUND_RUN || Time.time < nextFlinch || Random.value >= stats.painChance) return;
            flinchUntil = Time.time + .2f; nextFlinch = Time.time + 1.1f;
            if (Winding) SetMode(Mode.Run, 0);
        }
    }
}
