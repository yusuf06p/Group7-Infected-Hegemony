// creature.gd karşılığı: tavanda bekleme, atlama, koşarak kovalama, pusu (dormant),
// engel çevresinden yana kaçma, ısırma, duvara göre sprite kaydırma, ölüm.
using UnityEngine;

namespace Hegemony.Port
{
    public class PortCreature : MonoBehaviour, IPortDamageable
    {
        public enum State { CEILING, JUMPING, GROUND_RUN }
        public State currentState = State.CEILING;
        public bool active, waitingForSight, dormant;
        float attackCooldown;
        Vector3 initialMoveTarget;
        bool hasInitialTarget;

        const float DORMANT_WAKE_DISTANCE = 14f;
        const float CORRIDOR_END_Z = -30f;      // ana oyun koridoru (Godot z); denemede kullanılmaz
        float stuckTime, sidestepTime, sidestepDir = 1f;

        float jumpSpeed, runSpeed, ceilingY, floorY, pxBase, pxDeath;
        public int health, attackDamage;
        float gravity;
        Vector3 velocity;
        bool ignoringPlayer, corpseGrounded;
        float corpseFloorY;

        static readonly float[] JUMP_FRAME_SHIFT = { 32.9f, -73.2f, -49.1f, -4.7f };   // 96 px/m dokusunda piksel

        Transform basis;                 // Godot gövde yönelimi (tavanda ters durur)
        public Sprite3DView sprite;
        SpriteHitbox hb;
        CharacterController cc;
        EnemyData data;
        PortSound hitSound, deathSound, bloodSplashSound, giggle, jumpscare;

        public bool IsCorpse => Dead;
        public SpriteHitbox Hitbox { get { return hb; } }
        public Collider BodyCollider { get { return cc; } }
        bool Dead { get { return health <= 0; } }

        void Awake()
        {
            data = PortData.Root.creature;
            gameObject.layer = PortPlayer.ENEMY_LAYER;
            jumpSpeed = data.Prop("jump_speed", 15f);
            runSpeed = data.Prop("run_speed", 5.5f);
            health = (int)data.Prop("health", 100f);
            attackDamage = (int)data.Prop("attack_damage", 15f);
            ceilingY = data.Prop("ceiling_y", 4f);
            floorY = data.Prop("floor_y", 1.5f);
            pxBase = data.Prop("px_base", 0.015625f);
            pxDeath = data.Prop("px_death", 0.015625f);
            gravity = PortData.Root.gravity;

            cc = gameObject.AddComponent<CharacterController>();
            cc.radius = data.cap.radius;
            cc.height = Mathf.Max(data.cap.height, data.cap.radius * 2f);
            cc.center = new Vector3(data.cap.x, data.cap.y, data.cap.z);
            cc.skinWidth = 0.02f;

            basis = new GameObject("Basis").transform;
            basis.SetParent(transform, false);
            basis.gameObject.layer = gameObject.layer;
            var s = data.sprite;
            sprite = Sprite3DView.Create(basis, "AnimatedSprite3D", s, PortData.Tex(s.sheet), null);
            sprite.transform.localPosition = new Vector3(s.px, s.py, s.pz);
            sprite.pixelSize = pxBase;
            sprite.fixedY = false;      // canlıyken gövdesiyle oyuncuya döner
            sprite.anim.AnimationFinished += OnAnimationFinished;
            hb = new SpriteHitbox(transform, sprite, data.cap.y - data.cap.height / 2f);
            hb.headRatio = 1.7f;         // uzaylının kafası uzun: kubbe + gözler + ağız

            var g = gameObject;
            hitSound = PortSound.Create(g, "Creature_hit");
            deathSound = PortSound.Create(g, "Creature_Death");
            bloodSplashSound = PortSound.Create(g, "Creature_BloodSplash");
            giggle = PortSound.Create(g, "Creature_creature_giggle");
            var shortCall=Resources.Load<AudioClip>("Port/snd/QRattle1");
            if(shortCall){giggle.clip=shortCall;giggle.volumeDb=-1;}
            jumpscare = PortSound.Create(g, "Creature_Jumpscare");
            // The imported Godot data carries +80 dB for this recording.
            jumpscare.volumeDb=0f;
            jumpscare.source.minDistance=Mathf.Max(4.8f,jumpscare.source.minDistance);

            sprite.visible = false;
            active = false;
        }

        // Deneme sahnesi: kit/combat_test.gd gibi kolonun arkasında pusuda doğar
        public bool spawnOnStart = true, dormantOnStart = true;
        public Vector3 spawnPosition = new Vector3(1.4f, 1.5f, 20.5f);
        void Start()
        {
            if (!spawnOnStart) return;
            var pos = spawnPosition;
            // Karantina denemesinde ilk atışa kadar fizik bekler. Ayakları zemine oturt.
            if (dormantOnStart && Physics.Raycast(pos,Vector3.down,out var floorHit,5f,PortPlayer.WorldMask,QueryTriggerInteraction.Ignore))
                pos.y = floorHit.point.y - cc.center.y + cc.height * .5f;
            SpawnAtPosition(pos);
            dormant = dormantOnStart;
            AdjustSpritePositionToWalls();
        }

        void OnEnable() { PortPlayer.Targets.Add(this); }
        void OnDisable() { PortPlayer.Targets.Remove(this); }

        // ---------------------------------------------------------------- doğma
        public void SpawnAtPosition(Vector3 pos, State startState = State.GROUND_RUN)
        {
            cc.enabled = false; transform.position = pos; cc.enabled = true;
            sprite.visible = true;
            active = true;
            waitingForSight = false;
            currentState = startState;
            sprite.pixelSize = pxBase;
            sprite.transform.localPosition = new Vector3(0f, 1f, 0f);
            if (startState == State.GROUND_RUN) sprite.anim.Play(sprite.anim.Has("run") ? "run" : "idle");
            else if (startState == State.CEILING) sprite.anim.Play("idle");
            else sprite.anim.Play(sprite.anim.Has("jump") ? "jump" : "idle");
            shockUntil = 0;
            health = 100;
            corpseGrounded = false;
            SetIgnorePlayer(PortPlayer.Instance, false);
            hasInitialTarget = false;   // Godot: nişten çıkış yalnız ana koridorun gerisinde
            if (startState == State.GROUND_RUN) AlignOrientation(1f);
        }

        public void SpawnOnCeiling(Vector3 pos)
        {
            cc.enabled = false; transform.position = pos; cc.enabled = true;
            AlignOrientation(0f);
            sprite.visible = true;
            active = true;
            waitingForSight = true;
            currentState = State.CEILING;
            shockUntil = 0;
            health = 100;
            sprite.anim.Play("idle");
            giggle.Play();
        }

        // ---------------------------------------------------------------- süreç
        float shockUntil;
        public void Shock(float seconds)
        {
            if (Dead) return;
            dormant = false;
            shockUntil = Time.time + seconds;
            if (PortGame.Instance != null) PortGame.Instance.StartCombat();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (!Dead && Time.time < shockUntil)
            {
                if (currentState != State.CEILING && cc.enabled && !cc.isGrounded)
                {
                    velocity.y = Mathf.Min(0f, velocity.y) - gravity * dt;
                    cc.Move(Vector3.up * (velocity.y * dt));
                }
                return;
            }
            bool running = PortGame.Combat;
            sprite.paused = !running && !Dead;
            sprite.Tick(dt);
            if (Dead) UpdateCorpseFall(dt);
            else if (running) PhysicsProcess(dt);
        }

        void LateUpdate()
        {
            var cam = PortPlayer.Instance != null ? PortPlayer.Instance.cam : Camera.main;
            // Shock suspends movement, but the sprite and hitbox still face the camera.
            if (!Dead && Time.time < shockUntil)
            {
                AlignOrientation(currentState == State.CEILING ? 0f :
                    currentState == State.JUMPING ? Mathf.Clamp01((ceilingY-transform.position.y)/Mathf.Max(.1f,ceilingY-floorY)) : 1f);
                AdjustSpritePositionToWalls();
            }
            hb.Sync(cam, Dead);
            Color tint = sprite.modulate;
            if (!Dead && Time.time < shockUntil)
                sprite.modulate = ((int)(Time.time * 20) % 2 == 0) ? new Color(.22f,.72f,2f) : new Color(1f,2f,3f);
            sprite.Render(cam);
            sprite.modulate = tint;
        }

        void CenterJumpFrame()
        {
            var a = sprite.anim;
            if (a.animation == "jump" && a.frame < JUMP_FRAME_SHIFT.Length)
                sprite.offset.x = -JUMP_FRAME_SHIFT[a.frame] * (0.0104167f / pxBase);
            else sprite.offset.x = 0f;
        }

        void Move(float dt)
        {
            if (cc.enabled) cc.Move(velocity * dt);
            if (cc.isGrounded && velocity.y < 0f) velocity.y = -0.5f;
        }

        void SetIgnorePlayer(PortPlayer player, bool ignore)
        {
            if (player == null || player.body == null || cc == null || ignoringPlayer == ignore) return;
            Physics.IgnoreCollision(cc, player.body, ignore);
            ignoringPlayer = ignore;
        }

        float FindFloorY(float maxDist = 30f)
        {
            var player = PortPlayer.Instance;
            var playerCol = player != null ? player.body : null;
            var origin = transform.position + Vector3.up * 0.25f;
            var hits = Physics.RaycastAll(origin, Vector3.down, maxDist, PortPlayer.WorldMask, QueryTriggerInteraction.Ignore);
            float bestDist = float.PositiveInfinity;
            float bestY = float.NegativeInfinity;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider == playerCol) continue;
                if (hits[i].distance < bestDist)
                {
                    bestDist = hits[i].distance;
                    bestY = hits[i].point.y;
                }
            }
            if (bestDist < float.PositiveInfinity)
                return bestY - cc.center.y + cc.height * 0.5f;
            return -cc.center.y + cc.height * 0.5f;
        }

        void UpdateCorpseFall(float dt)
        {
            if (corpseGrounded) return;
            velocity.y = Mathf.Min(0f, velocity.y) - gravity * dt;
            var pos = transform.position;
            pos.y += velocity.y * dt;
            if (pos.y <= corpseFloorY + 0.002f)
            {
                pos.y = corpseFloorY;
                velocity = Vector3.zero;
                corpseGrounded = true;
            }
            transform.position = pos;
            AdjustSpritePositionToWalls();
            if (corpseGrounded && hb != null) hb.AlignNow();
        }

        void PreventStandingOnPlayer(PortPlayer player)
        {
            if (player == null || player.body == null) return;
            float creatureBottom = transform.position.y + cc.center.y - cc.height * 0.5f;
            float playerCenterY = player.transform.position.y + player.body.center.y;
            Vector3 flat = transform.position - player.transform.position;
            flat.y = 0f;
            float horizDist = flat.magnitude;
            float minSep = cc.radius + player.body.radius + 0.15f;
            bool abovePlayer = currentState == State.JUMPING || creatureBottom > playerCenterY - 0.1f;

            if (abovePlayer)
            {
                SetIgnorePlayer(player, true);
                if (horizDist < minSep)
                {
                    Vector3 pushDir = horizDist > 0.01f ? flat / horizDist : player.transform.forward;
                    float horizSpeed = Mathf.Max(runSpeed * 0.7f, new Vector2(velocity.x, velocity.z).magnitude);
                    velocity.x = pushDir.x * horizSpeed;
                    velocity.z = pushDir.z * horizSpeed;
                }
            }
            else if (ignoringPlayer && horizDist > minSep + 0.05f)
            {
                SetIgnorePlayer(player, false);
            }
        }

        void PhysicsProcess(float dt)
        {
            if (Dead) return;
            if (!active) return;
            CenterJumpFrame();
            var player = PortPlayer.Instance;
            if (player == null) return;
            if (attackCooldown > 0f) attackCooldown -= dt;

            if (waitingForSight)
            {
                var cam = player.cam.transform;
                var flat = new Vector3(transform.position.x, cam.position.y, transform.position.z);
                if (Vector3.Dot(cam.forward, (flat - cam.position).normalized) > 0.7f)
                {
                    waitingForSight = false;
                    TriggerJumpscare(player);
                }
                AlignOrientation(0f);
                AdjustSpritePositionToWalls();
                return;
            }

            if (dormant)
            {
                velocity = new Vector3(0f, velocity.y - gravity * dt, 0f);
                Move(dt);
                AlignOrientation(1f);
                if (Vector3.Distance(transform.position, player.transform.position) < DORMANT_WAKE_DISTANCE && CanSee(player))
                {
                    dormant = false;
                    giggle.Play();
                }
                return;
            }

            PreventStandingOnPlayer(player);

            if (currentState == State.JUMPING)
            {
                velocity.y -= gravity * dt;
                Move(dt);
                float t = Mathf.Clamp01((ceilingY - transform.position.y) / Mathf.Max(0.1f, ceilingY - floorY));
                AlignOrientation(t);
                if (cc.isGrounded)
                {
                    currentState = State.GROUND_RUN;
                    var p = sprite.transform.localPosition; p.y = 1f; sprite.transform.localPosition = p;
                    sprite.anim.Play(sprite.anim.Has("run") ? "run" : "idle");
                }
            }
            else if (currentState == State.GROUND_RUN)
            {
                velocity.y -= gravity * dt;
                Vector3 target = player.transform.position;
                if (hasInitialTarget)
                {
                    target = initialMoveTarget;
                    if (Mathf.Abs(transform.position.x - initialMoveTarget.x) < 0.5f)
                    {
                        hasInitialTarget = false;
                        target = player.transform.position;
                    }
                }
                Vector3 dir = target - transform.position;
                float dist = dir.magnitude;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f)
                {
                    dir = AvoidObstacle(dir.normalized, dist, dt);
                    velocity.x = dir.x * runSpeed;
                    velocity.z = dir.z * runSpeed;
                }
                else { velocity.x = 0f; velocity.z = 0f; }
                Move(dt);
                AlignOrientation(1f);
                if (dist < 2.2f) MeleeAttack(player);
                else if (sprite.anim.animation != "attack" && sprite.anim.Has("run")) sprite.anim.Play("run");
            }
            AdjustSpritePositionToWalls();
        }

        bool CanSee(PortPlayer player)
        {
            RaycastHit hit;
            Vector3 from = transform.position + Vector3.up, to = player.transform.position + Vector3.up * 0.5f;
            if (!Physics.Linecast(from, to, out hit, PortPlayer.WorldMask, QueryTriggerInteraction.Ignore)) return true;
            return hit.collider == player.body;
        }

        // Düz koşarken bir engele dayanıp kaldıysa kısa süre yana kayar
        Vector3 AvoidObstacle(Vector3 dir, float dist, float dt)
        {
            if (sidestepTime > 0f)
            {
                sidestepTime -= dt;
                // Godot: dir.cross(UP) (sağ el) — Unity'de aynı yön için UP x dir
                return (dir * 0.3f + Vector3.Cross(Vector3.up, dir) * sidestepDir).normalized;
            }
            Vector3 rv = cc.velocity;
            float realSpeed = new Vector2(rv.x, rv.z).magnitude;
            if (dist > 2.5f && realSpeed < runSpeed * 0.3f)
            {
                stuckTime += dt;
                if (stuckTime > 0.35f)
                {
                    stuckTime = 0f;
                    sidestepTime = 0.6f;
                    sidestepDir = -sidestepDir;
                }
            }
            else stuckTime = 0f;
            return dir;
        }

        public void WaitAbove(Vector3 perch){
            SpawnAtPosition(perch,State.CEILING);
            AlignOrientation(0);
        }
        public void DropAtPlayer(PortPlayer player,bool close=false)
        {
            ceilingY=transform.position.y;
            floorY=0;
            dormant=false;
            waitingForSight=false;
            AlignOrientation(0);
            TriggerJumpscare(player);
            velocity=Vector3.ClampMagnitude(velocity,7f);
            velocity.y=Mathf.Min(-3.6f,velocity.y);
            if(close){
                const float flight=.64f;
                var flat=player.transform.position-transform.position;
                flat.y=0;
                velocity=flat.normalized*Mathf.Max(0,flat.magnitude-1.14f)/flight;
                velocity.y=-ceilingY/flight+.5f*gravity*flight;
                attackCooldown=flight+.34f;
            }
        }

        void TriggerJumpscare(PortPlayer player)
        {
            jumpscare.Play();
            currentState = State.JUMPING;
            if (sprite.anim.Has("jump")) sprite.anim.Play("jump");
            Vector3 d = (player.transform.position - transform.position).normalized;
            d.y = Mathf.Min(d.y, -0.2f);
            velocity = d.normalized * jumpSpeed;
        }

        void MeleeAttack(PortPlayer player)
        {
            if (attackCooldown > 0f) return;
            attackCooldown = 1f;
            player.PlayerTakeDamage(attackDamage);
            if (sprite.anim.Has("attack")) sprite.anim.Play("attack");
            else if (sprite.anim.Has("jump")) sprite.anim.Play("jump");
            giggle.Play();
        }

        // ---------------------------------------------------------------- hasar
        public bool IsHeadshotPoint(Vector3 hit) { return hb != null && hb.IsHead(hit); }

        public void TakeDamage(int amount, Vector3 hitPoint, string weapon, bool headshot, int shells = 0)
        {
            if (Dead) return;
            dormant = false;
            if (PortGame.Instance != null) PortGame.Instance.StartCombat();
            if (weapon == "shotgun") headshot = false;
            if (headshot) amount *= 2;
            health -= amount;
            PortFX.BloodSplash(hitPoint, health <= 0, weapon == "shotgun" ? shells : 0);
            if (health <= 0) Die(weapon);
            else hitSound.Play();
        }

        void Die(string weapon)
        {
            sprite.offset.x = 0f;
            active = false;
            if (!PortGame.FirstKillShown)
            {
                PortGame.FirstKillShown = true;
                if (PortGame.Instance != null)
                    PortGame.Instance.ShowMessage("MSG_FIND_HIDDEN", 9f);
            }
            var player = PortPlayer.Instance;
            if (player != null) { player.Heal(20, 5); SetIgnorePlayer(player, true); }
            gameObject.layer = PortPlayer.CORPSE_LAYER;
            corpseFloorY = FindFloorY();
            corpseGrounded = transform.position.y <= corpseFloorY + 0.002f;
            if (corpseGrounded)
            {
                var pos = transform.position;
                pos.y = corpseFloorY;
                transform.position = pos;
                velocity = Vector3.zero;
            }
            else
            {
                velocity = new Vector3(0f, Mathf.Min(0f, velocity.y), 0f);
            }
            cc.enabled = false;
            AlignOrientation(1f);
            var lp = sprite.transform.localPosition;
            lp.y = 1f;
            sprite.transform.localPosition = lp;
            sprite.pixelSize = pxDeath;
            deathSound.Play();
            bloodSplashSound.Play();
            sprite.fixedY = true;       // ceset diğer düşmanlar gibi kameraya döner
            if (sprite.anim.Has("death")) sprite.anim.Play("death");
            if (hb != null) hb.AlignNow();
        }

        void AlignOrientation(float t)
        {
            var player = PortPlayer.Instance;
            if (player == null) return;
            Vector3 up = Vector3.Lerp(Vector3.down, Vector3.up, t);
            up = up.sqrMagnitude > 1e-6f ? up.normalized : Vector3.up;
            Vector3 dir = player.transform.position - transform.position;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.forward;
            // Godot: gövdenin +Z ekseni oyuncuya bakar, sprite yüzü oyuncuya döner.
            basis.rotation = Quaternion.LookRotation(-dir, up);
        }

        void AdjustSpritePositionToWalls()
        {
            Vector3 right = basis.right.normalized;
            float half = (236f * 0.0104167f) / 2f;   // metre (doku yoğunluğundan bağımsız)
            int mask = PortPlayer.WorldMask;
            Vector3 offset = Vector3.zero;
            RaycastHit hit;
            if (Physics.Raycast(transform.position, -right, out hit, half, mask, QueryTriggerInteraction.Ignore))
                offset += right * (half - hit.distance);
            if (Physics.Raycast(transform.position, right, out hit, half, mask, QueryTriggerInteraction.Ignore))
                offset -= right * (half - hit.distance);
            Vector3 local = basis.InverseTransformDirection(offset);
            var p = sprite.transform.localPosition;
            p.x = local.x; p.z = local.z;
            sprite.transform.localPosition = p;
        }

        Collider PlayerCollider { get { return PortPlayer.Instance != null ? PortPlayer.Instance.body : null; } }

        void OnAnimationFinished()
        {
            if (sprite.anim.animation.StartsWith("death")) return;
            if (sprite.anim.animation == "attack") sprite.anim.Play(sprite.anim.Has("run") ? "run" : "idle");
        }
    }
}

