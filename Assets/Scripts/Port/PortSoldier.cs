// infected_soldier.gd karşılığı (+ kit/plasma/settle.gd kafa vuruşu çöküşü).
// Durumlar: bekle (görünce uyan), yürü, ateş et, öl (normal / kafa patlaması / gövde kopması).
using System.Collections;
using UnityEngine;

namespace Hegemony.Port
{
    public partial class PortSoldier : MonoBehaviour, IPortDamageable
    {
        public enum State { IDLE, WALK, ATTACK, DEAD }
        public State currentState = State.IDLE;

        float SPEED, WAKE_DISTANCE, HEAD_HITBOX_HEIGHT;
        int MAX_HEALTH;
        public int currentHealth;
        public bool isDead, isAwakened;
        const float GRAVITY = 20f;
        Vector3 velocity;

        int pistolTotalHits, pistolHeadHits, rifleTotalHits, rifleHeadHits;

        public Sprite3DView sprite;
        Sprite3DView legs;
        SpriteHitbox hb;
        CharacterController cc;
        EnemyData data;
        EnemySteps steps;
        PortSound shootSound, deathSound, painSound, headshotSound, bloodSplashSound, screamSound;
        SoldierSettle settle;
        bool deathFinished;

        public bool IsCorpse => isDead;
        public SpriteHitbox Hitbox { get { return hb; } }
        public Collider BodyCollider { get { return cc; } }
        public float CapsuleCenterY { get { return cc != null ? cc.center.y : 3.25f; } }

        void Awake()
        {
            data = PortData.Root.soldier;
            gameObject.layer = PortPlayer.ENEMY_LAYER;
            stats = Balance.Now.soldier;
            SPEED = stats.speed;
            WAKE_DISTANCE = stats.wakeDistance;
            MAX_HEALTH = stats.health;
            HEAD_HITBOX_HEIGHT = data.Prop("HEAD_HITBOX_HEIGHT", 1.3f);
            currentHealth = MAX_HEALTH;

            cc = gameObject.AddComponent<CharacterController>();
            cc.radius = data.cap.radius;
            cc.height = data.cap.height;
            cc.center = new Vector3(data.cap.x, data.cap.y, data.cap.z);
            cc.skinWidth = 0.02f;

            var s = data.sprite;
            sprite = Sprite3DView.Create(transform, "AnimatedSprite3D", s, PortData.Tex(s.sheet), null);
            sprite.transform.localPosition = new Vector3(s.px, s.py, s.pz);
            sprite.anim.Play("idle_front");
            sprite.anim.SetFrame(0);
            hb = new SpriteHitbox(transform, sprite, data.cap.y - data.cap.height / 2f);

            var g = gameObject;
            steps = new EnemySteps(g);
            shootSound = PortSound.Create(g, "Soldier_ShootSound");
            deathSound = PortSound.Create(g, "Soldier_ScreamV2");
            deathSound.volumeDb = 0f;
            painSound = PortSound.Create(g, "Soldier_PainSound");
            headshotSound = PortSound.Create(g, "Soldier_HeadShot");
            bloodSplashSound = PortSound.Create(g, "Soldier_BloodSplash");
            screamSound = PortSound.Create(g, "Soldier_ScreamV2");
            var wail = Resources.Load<AudioClip>("Port/snd/Soldier_SplitWail");
            if (wail) screamSound.clip = wail;
            screamSound.volumeDb = 0f;
            settle = new SoldierSettle(this, sprite, hb, PortSound.Create(g, "Soldier_Snap"));
            sprite.anim.AnimationFinished += () => deathFinished = true;
        }

        void OnEnable() { PortPlayer.Targets.Add(this); }
        void OnDisable() { PortPlayer.Targets.Remove(this); guns.Release(this); }

        float shockUntil;
        public void Shock(float seconds)
        {
            if (isDead) return;
            Wake(true);
            SetMode(Mode.Hunt, 0);
            shockUntil = Time.time + seconds;
            if (PortGame.Instance != null) PortGame.Instance.StartCombat();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (!isDead && Time.time < shockUntil)
            {
                if (cc.enabled && !cc.isGrounded)
                {
                    velocity.y = Mathf.Min(0f, velocity.y) - GRAVITY * dt;
                    cc.Move(Vector3.up * (velocity.y * dt));
                }
                return;
            }
            sprite.Tick(dt);
            if (legs != null) legs.Tick(dt);
            settle.Process(dt);
            if (!isDead && PortGame.Combat) PhysicsProcess(dt);
        }

        void LateUpdate()
        {
            var cam = PortPlayer.Instance != null ? PortPlayer.Instance.cam : Camera.main;
            hb.Sync(cam, isDead);
            if (!isDead && cc.enabled) steps.Track(shotgunner ? EnemySteps.Form.Heavy : EnemySteps.Form.Soldier, sprite.anim, transform.position, cc.isGrounded);
            Color tint = sprite.modulate;
            if (!isDead && Time.time < shockUntil)
                sprite.modulate = ((int)(Time.time * 20) % 2 == 0) ? new Color(.22f,.72f,2f) : new Color(1f,2f,3f);
            sprite.Render(cam);
            sprite.modulate = tint;
            if (legs != null) legs.Render(cam);
            settle.Late(cam);
        }

        float emergeX;
        public void EmergeFromCover(float aisleX){emergeX=aisleX;}
        void PhysicsProcess(float dt)
        {
            if (!cc.isGrounded) velocity.y -= GRAVITY * dt;
            else if (velocity.y < 0f) velocity.y = -0.5f;
            var player = PortPlayer.Instance;
            if (player == null) return;
            float dist = Flat(transform.position, player.transform.position);
            if(emergeX>0 && transform.position.x<emergeX && !CanSeePlayer(player)){
                currentState=State.WALK;
                sprite.anim.Play("walk");
                float dx=Mathf.Min(emergeX-transform.position.x,SPEED*dt);
                cc.Move(new Vector3(dx,velocity.y*dt,0));
                return;
            }
            emergeX=0;
            if (!isAwakened)
            {
                if (dist < WAKE_DISTANCE && CanSeePlayer(player)) Wake(true);
                else
                {
                    bool rear=shotgunner && Vector3.Dot(transform.forward,player.transform.position-transform.position)<0;
                    sprite.anim.Play(rear?"idle_back":"idle_front");
                    velocity = Vector3.zero;
                    cc.Move(velocity * dt);
                    return;
                }
            }
            Think(player, dt);
            cc.Move(velocity * dt);
        }

        bool CanSeePlayer(PortPlayer player)
        {
            Vector3 start = sprite.transform.position;
            Vector3 end = player.transform.position + Vector3.up;
            RaycastHit hit;
            if (!Physics.Linecast(start, end, out hit, PortPlayer.WorldMask, QueryTriggerInteraction.Ignore)) return true;
            return hit.collider == player.body;
        }

        void SmoothLookAt(Vector3 target, float dt)
        {
            target.y = transform.position.y;
            Vector3 d = target - transform.position;
            if (d.magnitude > 0.2f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), dt * 10f);
        }

        // -------------------------------------------------------------- hasar
        public bool IsHeadshotPoint(Vector3 hit)
        {
            if (hb != null) return hb.IsHead(hit);
            return hit.y >= transform.position.y + HEAD_HITBOX_HEIGHT;
        }

        public void TakeDamage(int amount, Vector3 hitPoint, string weapon, bool headshot, int shells = 0)
        {
            if (isDead) return;
            if (headshot && (weapon != "shotgun" || shells == 1)) amount = Mathf.RoundToInt(amount * (weapon == "shotgun" ? Balance.Now.shellHead : Balance.Now.headMultiplier));
            currentHealth -= amount;
            float wound = 1f - Mathf.Max(0, currentHealth) / (float)Mathf.Max(1, Balance.Now.soldier.health);
            bool closeHead=shotgunner && currentHealth<=0 && headshot && weapon=="shotgun"
                && PortPlayer.Instance && Vector3.Distance(PortPlayer.Instance.cam.transform.position,hitPoint)<=4f;
            PortFX.BloodSplash(hitPoint,currentHealth<=0,closeHead?3:weapon=="shotgun"?shells:0,
                closeHead?Mathf.Max(160,amount):amount,wound,transform);
            PortBleed.Set(transform, hitPoint, wound, currentHealth <= 0);
            Wake(true);
            if (PortGame.Instance != null) PortGame.Instance.StartCombat();
            if (weapon == "pistol") { pistolTotalHits++; if (headshot) pistolHeadHits++; }
            if (weapon == "rifle") { rifleTotalHits++; if (headshot) rifleHeadHits++; }
            if (currentHealth <= 0)
            {
                bool killHeadshot = (weapon == "shotgun" && headshot) ||
                                    (weapon == "pistol" && pistolTotalHits > 0 && pistolHeadHits == pistolTotalHits) ||
                                    (weapon == "rifle" && rifleTotalHits > 0 && rifleHeadHits == rifleTotalHits);
                bool torsoSplit = false;
                if (weapon == "shotgun" && !headshot)
                {
                    var p = PortPlayer.Instance;
                    float d = p != null ? Vector3.Distance(transform.position, p.transform.position) : 999f;
                    if (d <= 9f && hitPoint.y - transform.position.y >= 0.7f) torsoSplit = true;
                }
                StartCoroutine(Die(killHeadshot, torsoSplit,weapon,shells,closeHead));
            }
            else
            {
                painSound.Pitch = G.RandRange(0.9f, 1.1f);
                painSound.Play();
                Hurt(amount);
            }
        }

        bool HasBackSupport(Vector3 away){
            var feet=transform.position+Vector3.up*hb.groundY;
            // Check both hip and shoulder to exclude steps, rails and floor trim.
            for(int i=-1;i<=1;i++){
                var dir=Quaternion.AngleAxis(i*40f,Vector3.up)*away;
                if(!PortFX.Surface(feet+Vector3.up*.85f,dir,cc.radius+.32f,out var high)
                    || Mathf.Abs(high.normal.y)>.28f || Vector3.Dot(high.normal,away)>-.42f)continue;
                if(PortFX.Surface(feet+Vector3.up*.37f,dir,cc.radius+.32f,out var low)
                    && Vector3.Dot(low.normal,high.normal)>.85f && Mathf.Abs(low.distance-high.distance)<.22f)return true;
            }
            return false;
        }

        IEnumerator Die(bool isHeadshot, bool isTorsoSplit,string weapon,int shells,bool closeHead)
        {
            if (isDead) yield break;
            isDead = true;
            currentState = State.DEAD;
            velocity = Vector3.zero;
            cc.enabled = false;

            var player = PortPlayer.Instance;
            guns.Release(this);
            var feet = new Vector3(transform.position.x, transform.position.y + cc.center.y - cc.height * .5f, transform.position.z);
            Loot.Drop(shotgunner ? LootFoe.Shotgunner : LootFoe.Soldier, feet);
            if (shotgunner) Loot.LeaveGun(feet);

            // Only the shotgunner sheet has both unarmed death sequences.
            if(sprite.anim.Has("death_fall") && sprite.anim.Has("death_launch")){
                if(closeHead){headshotSound.Play();bloodSplashSound.Play();}
                else deathSound.Play();
                bool launch=weapon=="shotgun" || weapon=="launcher";
                string variant=closeHead?"_hit":"";
                sprite.anim.Play((launch?"death_launch":"death_fall")+variant);
                Vector3 away=player ? transform.position-player.transform.position : -hb.toward;
                away=Vector3.ProjectOnPlane(away,Vector3.up).normalized;
                if(launch){
                    float speed=weapon=="launcher"?7f:4f+Mathf.Clamp(shells,1,3);
                    float vertical=3.7f;
                    cc.enabled=true;
                    for(float t=0;t<2f;t+=Time.deltaTime){
                        float dt=Time.deltaTime;
                        vertical-=15f*dt;
                        var contact=cc.Move((away*speed+Vector3.up*vertical)*dt);
                        if((contact & CollisionFlags.Sides)!=0)speed=0;
                        if(vertical<0 && (contact & CollisionFlags.Below)!=0)break;
                        yield return null;
                    }
                    cc.enabled=false;
                }
                while(sprite.anim.playing)yield return null;
                bool seated=HasBackSupport(away);
                sprite.anim.Play((seated?"death_sit":"death_flat")+variant);
                while(sprite.anim.playing && sprite.anim.frame<sprite.anim.anim.frames.Length-1)
                    yield return null;
                yield return SpreadPool(seated);
                yield break;
            }
            if (isTorsoSplit)
            {
                screamSound.Play();
                legs = Sprite3DView.Create(transform, "Legs", data.sprite, sprite.sheet, null);
                legs.transform.localPosition = sprite.transform.localPosition;
                legs.pixelSize = sprite.pixelSize;
                legs.flipH = sprite.flipH;
                legs.anim.Play("legs");
                sprite.anim.Play("body");
                hb.basePosY = sprite.transform.localPosition.y;
                hb.AlignNow();
                legs.offset = sprite.offset;
                headshotSound.Play();

                Vector3 push = Vector3.back;
                if (player != null)
                {
                    push = transform.position - player.transform.position;
                    push.y = 0f;
                    push.Normalize();
                }
                push = transform.InverseTransformDirection(push);
                Vector3 start = sprite.transform.localPosition;
                float landY = start.y + hb.TorsoLandLift();
                float roll = G.RandRange(-0.4f, 0.4f);
                deathFinished = false;
                float t = 0f;
                bool landed = false;
                while (t < 0.8f || !deathFinished)
                {
                    t += Time.deltaTime;
                    float k = Mathf.Clamp01(t / 0.8f);
                    var p = start;
                    p.x = start.x + push.x * 1.5f * k;
                    p.z = start.z + push.z * 1.5f * k;
                    if (t < 0.4f) p.y = Mathf.Lerp(start.y, start.y + 1f, G.QuadOut(t / 0.4f));
                    else p.y = Mathf.Lerp(start.y + 1f, landY, G.QuadIn(Mathf.Clamp01((t - 0.4f) / 0.4f)));
                    sprite.transform.localPosition = p;
                    sprite.roll = roll * k;
                    if (t >= 0.8f && !landed)
                    {
                        landed = true;
                        hb.torsoLanded = true;
                        hb.AlignNow();
                    }
                    yield return null;
                }
                bloodSplashSound.Play();
            }
            else if (isHeadshot)
            {
                deathFinished = false;
                sprite.anim.Play("head_shot");
                headshotSound.Play();
                while (!deathFinished) yield return null;
                bloodSplashSound.Play();
            }
            else
            {
                deathSound.Play();
                sprite.anim.Play("death");
            }
        }
        IEnumerator SpreadPool(bool seated){
            var feet=transform.position+Vector3.up*hb.groundY;
            if(!PortSurfaces.Find(feet+Vector3.up*.3f,Vector3.down,.65f,out var floor))yield break;
            var size=seated?new Vector2(1.73f,1.32f):new Vector2(2.12f,1.6f);
            var stain=PortFX.Stain("SG • Zemin gölü",floor.point,floor.normal,.19f,size,Color.white).transform;
            PortSurfaces.Fit(stain.gameObject,96,64);
            stain.position-=floor.normal*.006f;
            stain.SetParent(transform,true);
            var full=stain.localScale;
            for(int i=0;i<16;i++){
                stain.localScale=full*Mathf.Lerp(.13f,1f,G.QuadOut(i/15f));
                yield return new WaitForSeconds(.085f);
            }
        }
    }

    // kit/plasma/settle.gd: kafa vuruşu dizisinde gövde dizlerinin üstüne çöker, devrilir,
    // kafadan kopan parçalar savrulup duvara/zemine iz bırakır, altında kan gölü yayılır.
    public class SoldierSettle
    {
        const string ANIM = "head_shot";
        readonly PortSoldier soldier;
        readonly Sprite3DView sprite;
        readonly SpriteHitbox hb;
        readonly PortSound snap;
        readonly SettleData S;
        readonly Texture2D sheet;
        readonly Shader spread;
        int lastPose = -1;
        float baseX;

        static readonly float[] STEPS = { .035f, .045f, .06f, .055f, .055f, .06f, .065f, .075f, .065f, .075f, .07f, .075f, .065f, .055f, .055f, .06f };
        static readonly Vector4[] PARTS = {
            new Vector4(79,33,9,6), new Vector4(101,36,8,5), new Vector4(122,19,8,5),
            new Vector4(163,21,9,5), new Vector4(168,44,11,6), new Vector4(185,27,6,4) };
        static readonly float[] AIR = { .44f, .52f, .39f, .46f, .5f, .43f };
        static readonly Vector2[] PATHS = { new Vector2(-.78f,.46f), new Vector2(-4.6f,.82f), new Vector2(-.65f,-1.78f),
            new Vector2(1.15f,-1.16f), new Vector2(.57f,.67f), new Vector2(4.6f,.45f) };

        bool processing;
        float elapsed, nextStep;
        int stepIndex;
        Sprite3DView[] pieces;
        Vector3[] pieceLocal;            // 0 ve 4: kameraya dönen düzlemde (hitbox ekseni)
        Vector3 launchRight, launchToward, origin;
        readonly System.Collections.Generic.HashSet<int> marked = new System.Collections.Generic.HashSet<int>();

        Sprite3DView pool;
        Material poolMat;
        float poolLocalX, poolT = -1f;

        public SoldierSettle(PortSoldier s, Sprite3DView sp, SpriteHitbox h, PortSound snapSound)
        {
            soldier = s; sprite = sp; hb = h; snap = snapSound;
            S = PortData.Root.settle;
            sheet = PortData.Tex(S.sheet);
            spread = Resources.Load<Material>("Port/PortSpread").shader;
            sprite.anim.AnimationChanged += Pose;
            sprite.anim.FrameChanged += Pose;
        }

        Rect Lower { get { return new Rect(S.lower[0], S.lower[1], S.lower[2], S.lower[3]); } }

        Material Mat(int index)
        {
            var m = new Material(spread);
            m.mainTexture = sheet;
            m.SetVector("_Origin", new Vector4(Lower.x, Lower.y, 0, 0));
            m.SetVectorArray("_Parts", PARTS);
            m.SetFloat("_Piece", index);
            m.SetFloat("_Fill", 0f);
            return m;
        }

        float FloorY()
        {
            var player = PortPlayer.Instance;
            var playerCol = player != null ? player.body : null;
            // Gövde merkezinden (~1 m yükseklik) aşağı bak; ZeminKat'taki 3 m tavanlara takılmasın.
            var from = soldier.transform.position + Vector3.up * soldier.CapsuleCenterY;
            var hits = Physics.RaycastAll(from, Vector3.down, 20f, PortPlayer.WorldMask, QueryTriggerInteraction.Ignore);
            float bestDist = float.PositiveInfinity;
            float bestY = 0f;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider == playerCol) continue;
                if (hits[i].distance < bestDist)
                {
                    bestDist = hits[i].distance;
                    bestY = hits[i].point.y;
                }
            }
            if (bestDist == float.PositiveInfinity) return 0f;
            return bestY + PortSurfaces.Rise(new Vector3(from.x, bestY, from.z));
        }

        void Pose()
        {
            var a = sprite.anim;
            if (a.animation != ANIM || a.frame <= lastPose) return;
            if (lastPose < 0)
            {
                snap.Play();
                Scatter();
                baseX = sprite.offset.x;
            }
            sprite.offset.x = baseX - (a.frame >= S.landed ? 6f : (a.frame >= 11 ? 8f : 0f));
            if (lastPose < S.knees && a.frame >= S.knees)
            {
                // KoridorTam ızgarasında 2,5 piksel pay, ZeminKat düz zemininde 1,5 cm (z-fighting önlemi)
                bool flatFloor = PortGame.Instance && PortGame.Instance.ground;
                float lift = flatFloor ? 0.015f : 2.5f * sprite.pixelSize;
                hb.groundY = FloorY() - soldier.transform.position.y + lift;
                hb.AlignNow();
            }
            if (lastPose < S.landed && a.frame >= S.landed)
            {
                hb.AlignNow();
                PlacePool();
            }
            lastPose = a.frame;
        }

        // ---- yayılan kan gölü
        void PlacePool()
        {
            var low = Lower;
            pool = Sprite3DView.Create(soldier.transform, "ZeminGolu", null, sheet, null);
            pool.fixedY = false;
            pool.fixedFrame = new FrameData { w = (int)low.width, h = (int)low.height, sw = (int)low.width, sh = (int)low.height };
            pool.fixedSrc = low;
            pool.pixelSize = sprite.pixelSize;
            pool.flipH = sprite.flipH;
            poolMat = Mat(-1);
            pool.SetMaterial(poolMat);
            float ox = sprite.offset.x * sprite.pixelSize * (sprite.flipH ? -1f : 1f);
            poolLocalX = hb.ToLocal(sprite.transform.position).x + ox;
            poolT = 0f;
            Grow(0.16f);
        }

        void Grow(float amount)
        {
            poolMat.SetFloat("_Fill", Mathf.Round(amount * 64f) / 64f);
        }

        // ---- parçalar
        void Scatter()
        {
            processing = true;
            launchRight = hb.right;
            launchToward = hb.toward;
            origin = hb.ToLocal(sprite.transform.position);
            origin.y = hb.groundY + sprite.pixelSize * 126f;
            origin.x += (sprite.flipH ? 10f : -10f) * sprite.pixelSize;
            var low = Lower;
            pieces = new Sprite3DView[PARTS.Length];
            pieceLocal = new Vector3[PARTS.Length];
            for (int i = 0; i < PARTS.Length; i++)
            {
                var area = PARTS[i];
                var part = Sprite3DView.Create(soldier.transform, "Parca" + i, null, sheet, null);
                part.fixedFrame = new FrameData { w = (int)(area.z * 2), h = (int)(area.w * 2), sw = (int)(area.z * 2), sh = (int)(area.w * 2) };
                part.fixedSrc = new Rect(low.x + area.x - area.z, low.y + area.y - area.w, area.z * 2f, area.w * 2f);
                part.SetMaterial(Mat(i));
                part.pixelSize = sprite.pixelSize;
                part.flipH = sprite.flipH;
                part.fixedY = true;
                part.visible = false;
                part.transform.SetParent(null, true);
                pieces[i] = part;
            }
        }

        Vector3 Launch(Vector3 local) { return launchRight * local.x + Vector3.up * local.y + launchToward * local.z; }

        float Height(float u, float duration, float ground)
        {
            return Mathf.Lerp(origin.y, ground, u) + 8.7f * duration * duration * u * (1f - u);
        }

        void Mark(int key, Vector3 point, Vector3 normal, float radius)
        {
            if (marked.Contains(key)) return;
            marked.Add(key);
            PortFX.Spot(point,normal,radius);
        }

        void MoveParts(float atTime)
        {
            float ps = sprite.pixelSize;
            bool service=PortGame.Instance && PortGame.Instance.ground && soldier.transform.position.x>18;
            float bound=service?1.23f:PortGame.CorridorHalfWidth-.35f;
            float floor = FloorY();
            var sp = soldier.transform.position;
            for (int i = 0; i < pieces.Length; i++)
            {
                float t = atTime - 0.08f;
                if (t < 0f) continue;
                var part = pieces[i];
                part.visible = true;
                float ground = floor + (1.5f + PARTS[i].w) * ps + 0.003f - sp.y;
                float duration = AIR[i];
                float u = Mathf.Clamp01(t / duration);
                Vector2 direction = PATHS[i];
                float since = Mathf.Max(0f, t - duration);
                float b = Mathf.Clamp01(since / 0.145f);
                float c = 1f - Mathf.Clamp01(since / 0.31f);
                float travel = u + 0.09f * (1f - c * c);
                float y = Height(u, duration, ground) + 0.19f * b * (1f - b);
                if (i == 0 || i == 4)
                {
                    var local = new Vector3(direction.x, 0f, direction.y);
                    if (sprite.flipH) local.x = -local.x;
                    var near = Vector3.Lerp(origin, local, travel * 0.88f);
                    near.y = y;
                    pieceLocal[i] = near;
                    if (u >= 1f) Mark(i, hb.ToWorld(new Vector3(near.x, ground - PARTS[i].w * ps, near.z)), Vector3.up, 0.38f);
                }
                else
                {
                    Vector3 start = sp + Launch(origin);
                    Vector3 delta = Launch(new Vector3(direction.x, 0f, direction.y));
                    Vector3 pos = start + delta * travel;
                    float wall = Mathf.Sign(delta.x) * bound + (service?25.5f:PortGame.CorridorCenterX);
                    if (Mathf.Abs(delta.x) > 0.001f)
                    {
                        float hit = Mathf.Clamp((wall - start.x) / delta.x, 0f, 2f);
                        if (travel >= hit)
                        {
                            Vector3 contact = start + delta * hit;
                            contact.y = sp.y + Height(Mathf.Min(hit, 1f), duration, ground);
                            Mark(i + 10, contact, Vector3.left * Mathf.Sign(delta.x), 0.86f);
                            pos.x = wall - delta.x * (travel - hit) * 0.19f;
                        }
                    }
                    pos.y = sp.y + y;
                    if(!service)pos.z = Mathf.Clamp(pos.z, PortGame.CorridorMinZ, PortGame.CorridorMaxZ);
                    part.transform.position = pos;
                    if (u >= 1f) Mark(i, new Vector3(pos.x, floor + 0.015f, pos.z), Vector3.up, 0.68f);
                }
                part.roll = (1f - u) * Mathf.PI * 2f * (i % 2 == 0 ? 1f : -1f);
            }
        }

        public void Process(float dt)
        {
            if (poolT >= 0f && poolT < 1.6f)
            {
                poolT += dt;
                Grow(Mathf.Lerp(0.16f, 1f, G.QuadOut(Mathf.Clamp01(poolT / 1.6f))));
            }
            if (!processing) return;
            elapsed += dt;
            while (stepIndex < STEPS.Length && elapsed >= nextStep)
            {
                MoveParts(nextStep);
                nextStep += STEPS[stepIndex];
                stepIndex++;
            }
            if (stepIndex == STEPS.Length) processing = false;
        }

        public void Late(Camera cam)
        {
            if (pieces != null)
                for (int i = 0; i < pieces.Length; i++)
                {
                    if (i == 0 || i == 4) pieces[i].transform.position = hb.ToWorld(pieceLocal[i]);
                    pieces[i].Render(cam);
                }
            if (pool != null)
            {
                pool.transform.position = hb.ToWorld(new Vector3(poolLocalX, hb.groundY, Lower.height * sprite.pixelSize * 0.5f));
                pool.Render(null);
                pool.transform.rotation = Quaternion.LookRotation(Vector3.down, -hb.toward);
            }
        }
    }
}
