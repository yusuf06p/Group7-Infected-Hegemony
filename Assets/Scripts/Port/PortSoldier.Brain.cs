// Asker yapay zekâsı: nişan al, kısa seri at, yer değiştir. Vurulunca sipere çekilir.
// Aynı anda en fazla maxShooters asker ateş eder (Half-Life askerlerindeki takım sırası gibi).
using UnityEngine;

namespace Hegemony.Port
{
    public partial class PortSoldier
    {
        public enum Mode { Hunt, Aim, Burst, Shift, Cover }
        public Mode mode = Mode.Hunt;
        static readonly AttackSlots guns = new AttackSlots();
        readonly Walker walker = new Walker();
        SoldierStats stats;
        bool shotgunner;
        public void ArmShotgun()
        {
            ShotgunnerArt.Bind(sprite);
            shotgunner=true;
            hb.AlignNow();
            stats=JsonUtility.FromJson<SoldierStats>(JsonUtility.ToJson(stats));
            stats.range=9f;
            stats.burst=1;
            stats.aimTime=.52f;
            stats.rest=1.55f;
        }

        System.Collections.IEnumerator ShotEffects(PortPlayer player)
        {
            var flash=new GameObject("SG • Flash").AddComponent<Light>();
            flash.transform.SetParent(transform,false);
            flash.transform.position=transform.position+Vector3.up*(hb.groundY+1.55f)+hb.toward*.22f;
            flash.color=ShotgunnerArt.PlasmaRed;
            flash.range=4f;
            flash.intensity=3f;
            Destroy(flash.gameObject,.075f);
            yield return new WaitForSeconds(.25f);
            if(!isDead && player && player.pumpSound.clip)
                AudioSource.PlayClipAtPoint(player.pumpSound.clip,transform.position,.6f);
        }
        float nextPress, modeEnd, nextSight, flinchUntil, nextFlinch, nextCover, recentHurt, nextShot, readyAt, lostSince;
        int shotsLeft;
        bool sees, arrived;
        Vector3 lastSeen, spot;

        float Floor { get { return transform.position.y + cc.center.y - cc.height * .5f; } }
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y; return Vector3.Distance(a, b); }

        void Wake(bool alertOthers)
        {
            if (isAwakened) return;
            isAwakened = true;
            // İlk ateşten önce kısa ve herkeste farklı bir tepki süresi.
            readyAt = Time.time + G.RandRange(.15f, .55f);
            if (PortPlayer.Instance) lastSeen = PortPlayer.Instance.transform.position;
            if (!alertOthers) return;
            foreach (var t in PortPlayer.Targets)
            {
                var mate = t as PortSoldier;
                if (!mate || mate == this || mate.isDead || mate.emergeX > 0 || Flat(mate.transform.position, transform.position) > 10f) continue;
                if (!Physics.Linecast(Chest(transform.position), Chest(mate.transform.position), PortPlayer.WorldMask, QueryTriggerInteraction.Ignore))
                    mate.Wake(false);
            }
        }
        // Kapı ağzında duran asker arkadakilerin yolunu keser, o zaman içeri ilerler.
        bool Blocking()
        {
            foreach (var t in PortPlayer.Targets)
            {
                var mate = t as PortSoldier;
                if (mate && mate != this && !mate.isDead && mate.isAwakened && !mate.sees && Flat(mate.transform.position, transform.position) < 3.2f) return true;
            }
            return false;
        }
        Vector3 Chest(Vector3 p) { p.y = Floor + 1.35f; return p; }

        bool SeenFrom(Vector3 from, PortPlayer player)
        {
            RaycastHit hit;
            var to = player.transform.position + Vector3.up * .35f;
            return !Physics.Linecast(Chest(from), to, out hit, PortPlayer.WorldMask, QueryTriggerInteraction.Ignore) || hit.collider == player.body;
        }

        void SetMode(Mode next, float seconds)
        {
            if (next != Mode.Aim && next != Mode.Burst) guns.Release(this);
            mode = next; modeEnd = Time.time + seconds; arrived = false;
            if (next == Mode.Shift || next == Mode.Cover) walker.Forget();
        }

        void Think(PortPlayer player, float dt)
        {
            if(shotgunner && sprite.anim.playing &&
                (sprite.anim.animation=="shoot_front" || sprite.anim.animation=="hurt")){
                velocity.x=velocity.z=0;
                return;
            }
            float now = Time.time;
            var pos = transform.position;
            var target = player.transform.position;
            float dist = Flat(pos, target);
            if (now >= nextSight) { sees = SeenFrom(pos, player); nextSight = now + .1f; }
            if (sees) { lastSeen = target; lostSince = now; }
            recentHurt = Mathf.Max(0, recentHurt - dt * 30f);
            Vector3 move = Vector3.zero;
            bool face = true;

            if (now < flinchUntil) { Steer(Vector3.zero, dt); return; }

            switch (mode)
            {
                case Mode.Hunt:
                    if (sees && dist <= stats.range && now >= readyAt)
                    {
                        if (guns.Take(this, stats.maxShooters)) { SetMode(Mode.Aim, stats.aimTime * G.RandRange(.85f, 1.25f)); break; }
                        // Ateş sırası dolu: beklemek yerine yandan dolan.
                        if (PickSpot(player, false)) { SetMode(Mode.Shift, 1.5f); break; }
                    }
                    // Atışlar arasında durup beklemez, yandan sokulur.
                    if (sees && dist <= stats.range && readyAt - now > .3f && now >= nextPress)
                    {
                        nextPress = now + G.RandRange(.45f, .8f);
                        if (PickSpot(player, false)) { SetMode(Mode.Shift, Mathf.Min(1.1f, readyAt - now + .15f)); break; }
                    }
                    // Görüş kaybolunca son görülen yere, orada da yoksa oyuncuya git.
                    bool stale = !sees && (now - lostSince > 2.2f || Flat(pos, lastSeen) < 1.2f);
                    move = sees && dist < (Blocking() ? stats.tooClose + .4f : stats.range * .48f) ? Vector3.zero : walker.Toward(pos, stale ? target : lastSeen, Floor, dt);
                    break;
                case Mode.Aim:
                    if (!sees && now - lostSince > .35f) { SetMode(Mode.Hunt, 0); break; }
                    if (now >= modeEnd) { shotsLeft = stats.burst; nextShot = now; SetMode(Mode.Burst, 3f); }
                    break;
                case Mode.Burst:
                    if (now >= nextShot && shotsLeft > 0) { Fire(player, dist); shotsLeft--; nextShot = now + stats.shotGap; }
                    if (shotsLeft > 0) break;
                    readyAt = now + stats.rest * G.RandRange(.8f, 1.25f);
                    if (dist < stats.tooClose * 1.6f || Random.value < .85f)
                    {
                        if (PickSpot(player, false)) { SetMode(Mode.Shift, 1.6f); break; }
                    }
                    SetMode(Mode.Hunt, 0);
                    break;
                case Mode.Shift:
                    move = arrived ? Vector3.zero : walker.Toward(pos, spot, Floor, dt);
                    if (move == Vector3.zero) arrived = true;
                    if (now >= modeEnd || arrived) SetMode(Mode.Hunt, 0);
                    break;
                case Mode.Cover:
                    if (!arrived)
                    {
                        move = walker.Toward(pos, spot, Floor, dt);
                        face = false;
                        if (move == Vector3.zero) { arrived = true; modeEnd = now + G.RandRange(.6f, 1.1f); }
                    }
                    if (now >= modeEnd) { readyAt = now + .1f; SetMode(Mode.Hunt, 0); }
                    break;
            }
            // Oyuncu dibine girdiyse ateş etmediği anlarda geri çekil.
            if (dist < stats.tooClose && mode == Mode.Hunt && sees)
            {
                var back = (pos - target); back.y = 0; back = back.sqrMagnitude > .01f ? back.normalized : -transform.forward;
                if (Nav.Standable(pos + back * .8f, Floor)) move = back;
            }
            Steer(move, dt);
            SmoothLookAt(face || move == Vector3.zero ? target : pos + move, dt);
        }

        void Steer(Vector3 dir, float dt)
        {
            if (dir != Vector3.zero)
            {
                // Askerler üst üste yığılmasın.
                foreach (var t in PortPlayer.Targets)
                {
                    var mate = t as PortSoldier;
                    if (!mate || mate == this || mate.isDead) continue;
                    var away = transform.position - mate.transform.position; away.y = 0;
                    float d = away.magnitude;
                    if (d > .01f && d < 1.7f) dir += away / d * (1.7f - d) * (sees ? .8f : .25f);
                }
                dir = dir.normalized;
            }
            float speed = mode == Mode.Cover ? stats.speed * 1.18f : mode == Mode.Shift ? stats.speed * 1.12f : stats.speed;
            velocity.x = Mathf.MoveTowards(velocity.x, dir.x * speed, 34f * dt);
            velocity.z = Mathf.MoveTowards(velocity.z, dir.z * speed, 34f * dt);
            if (mode == Mode.Burst) { currentState = State.ATTACK; return; }
            bool moving = dir != Vector3.zero;
            currentState = moving ? State.WALK : mode == Mode.Aim ? State.ATTACK : State.IDLE;
            if(shotgunner && sprite.anim.animation=="shoot_front" && sprite.anim.playing){
                velocity.x=velocity.z=0;
                return;
            }
            if(shotgunner && mode==Mode.Aim){
                if(sprite.anim.animation!="aim")sprite.anim.Play("aim");
                return;
            }
            sprite.anim.Play(moving ? "walk" : "idle_front");
        }

        // Yakında görüşü koruyan yan nokta ya da görüşü kesen siper noktası.
        bool PickSpot(PortPlayer player, bool cover)
        {
            var pos = transform.position; var target = player.transform.position;
            var toPlayer = target - pos; toPlayer.y = 0;
            float dist = toPlayer.magnitude; toPlayer = dist > .01f ? toPlayer / dist : transform.forward;
            float best = float.MinValue; bool found = false;
            int side = Random.value < .5f ? 1 : -1;
            for (int i = 0; i < 12; i++)
            {
                float a = side * (cover ? i * 30f : (i % 2 == 0 ? 1 : -1) * G.RandRange(42f, 112f)) + G.RandRange(-9f, 9f);
                float r = cover ? 1.8f + (i % 4) * 1.5f : G.RandRange(1.8f, 4.2f);
                var p = pos + Quaternion.AngleAxis(a, Vector3.up) * toPlayer * r;
                float toTarget = Flat(p, target);
                if (toTarget < Mathf.Min(stats.tooClose, dist + .3f) || toTarget > stats.range + 2f) continue;
                if (!Nav.Standable(p, Floor) || SeenFrom(p, player) == cover) continue;
                if (!Nav.Clear(pos, p, Floor)) continue;
                float score = -Mathf.Abs(toTarget - Mathf.Min(7f, stats.range * .6f)) * .35f - (cover ? r * .3f : 0) + Random.value;
                if (score <= best) continue;
                best = score; spot = p; found = true;
            }
            return found;
        }

        // Uzaklık, oyuncunun hızı ve atılma isabeti düşürür.
        public float HitChance(float dist, float playerSpeed, bool dashing)
        {
            float c = Mathf.Lerp(stats.hitNear, stats.hitFar, Mathf.InverseLerp(4f, stats.range + 2f, dist));
            c *= Mathf.Lerp(1f, .62f, Mathf.InverseLerp(3f, 13f, playerSpeed));
            return dashing ? c * .3f : c;
        }

        void Fire(PortPlayer player, float dist)
        {
            currentState = State.ATTACK;
            sprite.anim.Play("shoot_front");
            sprite.anim.SetFrame(0);
            if(shotgunner){
                shootSound.clip=player.shotgunSound.clip;
                shootSound.Play();
                StartCoroutine(ShotEffects(player));
                if(dist<=stats.range+1 && SeenFrom(transform.position,player)){
                    float damage=Mathf.Lerp(18f,5f,dist/stats.range);
                    player.PlayerTakeDamage(Mathf.RoundToInt(damage*(player.Dashing?.25f:1f)),true);
                }
                return;
            }
            shootSound.Pitch = G.RandRange(.96f, 1.06f);
            shootSound.Play();
            if (!SeenFrom(transform.position, player)) return;
            float speed = new Vector2(player.velocity.x, player.velocity.z).magnitude;
            if (Random.value < HitChance(dist, speed, player.Dashing)) player.PlayerTakeDamage(stats.shotDamage, true);
        }

        void Hurt(int amount)
        {
            recentHurt += amount;
            float now = Time.time;
            if (now >= nextFlinch && (shotgunner || Random.value < stats.painChance))
            {
                flinchUntil = now + .26f; nextFlinch = now + 1.4f;
                if(shotgunner)sprite.anim.Play("hurt");
                if (mode == Mode.Aim || mode == Mode.Burst) SetMode(Mode.Hunt, 0);
                readyAt = Mathf.Max(readyAt, now + .3f);
            }
            var player = PortPlayer.Instance;
            if (player && recentHurt >= stats.coverDamage && now >= nextCover && mode != Mode.Cover && cc.enabled && PickSpot(player, true))
            {
                nextCover = now + 5f; recentHurt = 0;
                SetMode(Mode.Cover, 2.6f);
            }
        }
    }
}
