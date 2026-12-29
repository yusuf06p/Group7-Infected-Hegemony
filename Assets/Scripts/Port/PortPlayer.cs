// player.gd karşılığı: hareket, bakış, silahlar (boş el, tabanca, plazma pompalı, tüfek),
// silah sallanması, hasar/zırh, HUD, durdurma menüsü, ölüm ekranı, hasar flaşı.
// Silahlar Godot'taki gibi 1920x1080 tuval koordinatlarında çizilir (ekran yüksekliğine ölçeklenir).
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hegemony.Port
{
    public interface IPortDamageable
    {
        void TakeDamage(int amount, Vector3 hitPoint, string weapon, bool headshot);
        bool IsHeadshotPoint(Vector3 hitPoint);
        SpriteHitbox Hitbox { get; }
        Collider BodyCollider { get; }
    }

    public class PortPlayer : MonoBehaviour
    {
        public enum State { EMPTY_HANDS, PISTOL, SHOTGUN, RIFLE }

        public static PortPlayer Instance;
        public static readonly List<IPortDamageable> Targets = new List<IPortDamageable>();
        public const int ENEMY_LAYER = 9;        // düşman gövdeleri (dünya ışınlarına görünmez)
        public const int CORPSE_LAYER = 2;       // ölü gövdeler (Godot collision_layer = 0)
        public static int WorldMask { get { return ~((1 << ENEMY_LAYER) | (1 << CORPSE_LAYER)); } }
        public static int AimMask { get { return ~(1 << CORPSE_LAYER); } }

        // --- OYUNCU AYARLARI ---
        public const int MAX_HEALTH = 100, MAX_ARMOR = 100;
        public float currentHealth = MAX_HEALTH, currentArmor = MAX_ARMOR;
        public State currentState = State.EMPTY_HANDS;
        public bool isFiring;

        // --- HAREKET AYARLARI ---
        const float SPEED = 12f, SPRINT_SPEED = 24f, ACCEL = 80f, FRICTION = 250f, JUMP_VELOCITY = 6.5f;
        const float BOB_FREQ = 2.4f, BOB_AMP = 12f, GRAVITY = 20f;
        public float mouseSensitivity = 0.003f;   // radyan / piksel
        const float PISTOL_RANGE = 30f;
        const float SHOTGUN_CLOSE_RANGE = 7f, SHOTGUN_MAX_RANGE = 25f;
        const int SHOTGUN_CLOSE_DAMAGE = 150, SHOTGUN_LONG_DAMAGE = 10;
        const float RIFLE_RANGE = 30f, RIFLE_FIRE_RATE = 0.12f;
        const int RIFLE_DAMAGE = 20;
        float rifleCooldown;

        // ---- silahın "tutuluyor" hissi (ekran pikseli) ----
        const float IDLE_BREATH_AMP = 5f, IDLE_BREATH_FREQ = 0.45f, IDLE_DRIFT_AMP = 3f;
        const float WALK_SWAY_X = 9f, LOOK_SWAY_MAX = 28f, LAND_DIP = 26f;
        Vector2 lookInput, sway;
        float idleT, land, bobTimer, lastFallSpeed;
        bool wasOnFloor = true;

        public CharacterController body;
        public Camera cam;
        public Vector3 velocity;
        float pitch;

        // silahlar
        PlayerData pd;
        public SpriteAnimator hands, pistol, shotgun, rifle;
        SpriteSetData sHands, sPistol, sShotgun, sRifle;
        Texture2D tHands, tPistol, tShotgun, tRifle;
        float baseX, baseY, gunX, gunY;
        float slideT = 1f;
        public PlasmaFX fx;

        // sesler
        public PortSound pistolSound, shotgunSound, pumpSound, shellEjection, rifleSound, rifleCasing, bulletImpact, spark;

        // arayüz
        bool paused, dead;
        float damageFlash;
        float slowScale = 1f;

        public float GunBaseX { get { return gunX; } }
        public float GunBaseY { get { return gunY; } }
        public bool IsOnFloor { get { return body.isGrounded; } }

        void Awake()
        {
            Instance = this;
            pd = PortData.Root.player;
            body = GetComponent<CharacterController>();
            if (body == null) body = gameObject.AddComponent<CharacterController>();
            body.radius = pd.capRadius;
            body.height = pd.capHeight;
            body.center = new Vector3(0, pd.capY, 0);
            body.skinWidth = 0.02f;
            body.stepOffset = 0.3f;
            if (cam == null) cam = GetComponentInChildren<Camera>();
            cam.transform.localPosition = new Vector3(0, pd.camY, 0);
            cam.fieldOfView = pd.fov;
            cam.nearClipPlane = pd.near;

            sHands = pd.Weapon("Hands"); sPistol = pd.Weapon("Pistol"); sShotgun = pd.Weapon("Shotgun"); sRifle = pd.Weapon("Rifle");
            tHands = PortData.Tex(sHands.sheet); tPistol = PortData.Tex(sPistol.sheet);
            tShotgun = PortData.Tex(sShotgun.sheet); tRifle = PortData.Tex(sRifle.sheet);
            hands = new SpriteAnimator(sHands); pistol = new SpriteAnimator(sPistol);
            shotgun = new SpriteAnimator(sShotgun); rifle = new SpriteAnimator(sRifle);
            pistol.AnimationFinished += OnPistolFinished;
            shotgun.AnimationFinished += OnShotgunFinished;
            rifle.AnimationFinished += OnRifleFinished;

            baseX = gunX = pd.gunBaseX;
            baseY = gunY = pd.gunBaseY;

            var g = gameObject;
            pistolSound = PortSound.Create(g, "player_PistolSound");
            shotgunSound = PortSound.Create(g, "player_ShotgunSound");
            pumpSound = PortSound.Create(g, "player_PumpSound");
            shellEjection = PortSound.Create(g, "player_ShellEjectionSound");
            rifleSound = PortSound.Create(g, "player_RifleSound");
            rifleSound.polyphony = 16;           // _play_overlapping_sound: üst üste biner
            rifleCasing = PortSound.Create(g, "player_RifleCasing");
            rifleCasing.polyphony = 16;
            bulletImpact = PortSound.Create(g, "player_BulletImpact");
            spark = PortSound.Create(g, "player_Spark");

            fx = new PlasmaFX(this);
            shotgun.AnimationChanged += fx.StartCycle;
            shotgun.AnimationChanged += StopChargeOnShot;
            shotgun.FrameChanged += SyncCharge;
        }

        void Start()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            // Deneme sahnesi (trial.gd) pompalıyla başlar
            ChangeState(PortGame.Instance != null ? State.SHOTGUN : State.EMPTY_HANDS);
        }

        void OnDestroy() { if (Instance == this) Instance = null; Time.timeScale = 1f; }

        // ---------------------------------------------------------------- girdi
        void Update()
        {
            float dt = Time.deltaTime;
            if (Input.GetKeyDown(KeyCode.Escape) && !dead) TogglePause();
            if (!paused && !dead && Time.timeScale > 0f)
            {
                // fare: Godot relative pikseli (eski Input "Mouse X" duyarlılığı 0,1)
                Vector2 rel = new Vector2(Input.GetAxisRaw("Mouse X"), -Input.GetAxisRaw("Mouse Y")) / 0.1f;
                lookInput += rel;
                transform.Rotate(0f, rel.x * mouseSensitivity * Mathf.Rad2Deg, 0f);
                pitch = Mathf.Clamp(pitch + rel.y * mouseSensitivity * Mathf.Rad2Deg, -80f, 80f);
                cam.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);

                if (Input.GetKeyDown(KeyCode.Alpha0)) ChangeState(State.EMPTY_HANDS);
                else if (Input.GetKeyDown(KeyCode.Alpha1)) ChangeState(State.PISTOL);
                else if (Input.GetKeyDown(KeyCode.Alpha2)) ChangeState(State.SHOTGUN);
                else if (Input.GetKeyDown(KeyCode.Alpha3)) ChangeState(State.RIFLE);

                HandleMovement(dt);

                if (currentState != State.RIFLE)
                {
                    if (Input.GetMouseButtonDown(0)) Shoot();
                }
                else
                {
                    if (rifleCooldown > 0f) rifleCooldown -= dt;
                    if (Input.GetMouseButton(0))
                    {
                        if (rifleCooldown <= 0f) ShootRifle();
                    }
                    else
                    {
                        isFiring = false;
                        if (rifle.animation == "shot")
                            rifle.Play(rifle.Has("post_fire") ? "post_fire" : "idle");
                    }
                }
                HandleViewBobbing(dt);
            }
            hands.Tick(dt); pistol.Tick(dt); shotgun.Tick(dt); rifle.Tick(dt);
            fx.Tick(dt);
            damageFlash = Mathf.Max(0f, damageFlash - Time.unscaledDeltaTime * (0.38f / 0.45f));
        }

        // ---------------------------------------------------------------- durumlar
        public void ChangeState(State s)
        {
            currentState = s;
            isFiring = false;
            if (s == State.EMPTY_HANDS) hands.Play("default");
            else if (s == State.PISTOL) { pistol.Play("pistol_idle"); SlideInWeapon(); }
            else if (s == State.SHOTGUN) { shotgun.Play("shotgun_idle"); SlideInWeapon(); }
            else if (s == State.RIFLE) { rifle.Play("idle"); SlideInWeapon(); }
        }

        void SlideInWeapon() { slideT = 0f; gunY = baseY + 400f; }

        // ---------------------------------------------------------------- ateş
        public void Shoot()
        {
            if (currentState == State.SHOTGUN && isFiring) return;
            if (currentState == State.PISTOL) ShootPistol();
            else if (currentState == State.SHOTGUN) ShootShotgun();
        }

        bool Aim(out IPortDamageable target, out Vector3 hitPoint)
        {
            target = null; hitPoint = Vector3.zero;
            var ray = new Ray(cam.transform.position, cam.transform.forward);
            float best = 100f;
            bool any = false;
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, 100f, AimMask, QueryTriggerInteraction.Ignore))
            {
                best = hit.distance; hitPoint = hit.point; any = true;
                foreach (var t in Targets)
                    if (t.BodyCollider == hit.collider) { target = t; break; }
            }
            foreach (var t in Targets)
            {
                float d; Vector3 p;
                if (t.Hitbox != null && t.Hitbox.Raycast(ray, best, out d, out p) && d < best)
                {
                    best = d; hitPoint = p; target = t; any = true;
                }
            }
            return any;
        }

        void ShootPistol()
        {
            isFiring = true;
            pistol.SetFrame(0);
            pistol.Play("pistol_shoot");
            pistolSound.Pitch = G.RandRange(0.95f, 1.05f);
            pistolSound.Play();
            if (PortGame.Instance != null) PortGame.Instance.OnPlayerFired();
            IPortDamageable t; Vector3 p;
            if (Aim(out t, out p) && Vector3.Distance(transform.position, p) <= PISTOL_RANGE && t != null)
            {
                bulletImpact.Play();
                t.TakeDamage(25, p, "pistol", t.IsHeadshotPoint(p));
            }
        }

        void ShootShotgun()
        {
            isFiring = true;
            shotgun.SetFrame(0);
            shotgun.Play("shotgun_shoot");
            shotgunSound.Play();
            if (PortGame.Instance != null) PortGame.Instance.OnPlayerFired();
            IPortDamageable t; Vector3 p;
            if (Aim(out t, out p))
            {
                float dist = Vector3.Distance(transform.position, p);
                if (dist <= SHOTGUN_MAX_RANGE && t != null)
                {
                    bulletImpact.Play();
                    int damage;
                    if (dist <= SHOTGUN_CLOSE_RANGE) damage = SHOTGUN_CLOSE_DAMAGE;
                    else
                    {
                        float k = (dist - SHOTGUN_CLOSE_RANGE) / (SHOTGUN_MAX_RANGE - SHOTGUN_CLOSE_RANGE);
                        damage = (int)Mathf.Lerp(SHOTGUN_CLOSE_DAMAGE, SHOTGUN_LONG_DAMAGE, k);
                    }
                    t.TakeDamage(damage, p, "shotgun", t.IsHeadshotPoint(p));
                }
            }
        }

        void ShootRifle()
        {
            isFiring = true;
            rifleCooldown = RIFLE_FIRE_RATE;
            rifle.SetFrame(0);
            rifle.Play("shot");
            rifleSound.Play();
            StartCoroutine(CasingLater());
            if (PortGame.Instance != null) PortGame.Instance.OnPlayerFired();
            IPortDamageable t; Vector3 p;
            if (Aim(out t, out p) && Vector3.Distance(transform.position, p) <= RIFLE_RANGE && t != null)
            {
                bulletImpact.Play();
                t.TakeDamage(RIFLE_DAMAGE, p, "rifle", t.IsHeadshotPoint(p));
            }
        }

        IEnumerator CasingLater()
        {
            yield return new WaitForSeconds(0.12f);
            if (currentState == State.RIFLE) rifleCasing.Play();
        }

        void OnPistolFinished()
        {
            if (currentState != State.PISTOL) return;
            if (pistol.animation == "pistol_shoot") { isFiring = false; pistol.Play("pistol_idle"); }
        }

        void OnShotgunFinished()
        {
            if (currentState != State.SHOTGUN) return;
            if (shotgun.animation == "shotgun_shoot") { shotgun.Play("shotgun_pump"); pumpSound.Play(); }
            else if (shotgun.animation == "shotgun_pump") { shellEjection.Play(); isFiring = false; shotgun.Play("shotgun_idle"); }
        }

        void OnRifleFinished()
        {
            if (currentState != State.RIFLE) return;
            if (rifle.animation == "post_fire") rifle.Play("idle");
        }

        // plazma: dolum şeridinin ilk karesinde kıvılcım sesi (kit/plasma/trial.gd)
        void StopChargeOnShot() { if (shotgun.animation == "shotgun_shoot") spark.Stop(); }
        void SyncCharge()
        {
            if (shotgun.animation != "shotgun_pump") return;
            var c = PortData.Root.plasma.charge;
            int pose = 7 + shotgun.frame;
            if (pose >= 1 && pose < c.Length && c[pose - 1] == 0f && c[pose] > 0f) spark.Play();
        }

        public void SetSlowMotion(float k)
        {
            slowScale = k;
            foreach (var s in new[] { shotgunSound, pumpSound, spark, shellEjection }) s.SetTimeScale(k);
        }

        // ---------------------------------------------------------------- hareket
        public void HandleMovement(float dt)
        {
            bool onFloor = body.isGrounded;
            if (!onFloor) velocity.y -= GRAVITY * dt;
            else if (velocity.y < 0f) velocity.y = -0.5f;
            if (Input.GetKeyDown(KeyCode.Space) && onFloor) velocity.y = JUMP_VELOCITY;

            Vector2 input = new Vector2(
                (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f),
                (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f));
            if (input.sqrMagnitude > 1f) input.Normalize();
            Vector3 dir = (transform.right * input.x + transform.forward * input.y);
            if (dir.sqrMagnitude > 0f) dir.Normalize();
            float speed = (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) ? SPRINT_SPEED : SPEED;
            Vector3 target = dir * speed;
            if (dir != Vector3.zero)
            {
                velocity.x = G.MoveToward(velocity.x, target.x, ACCEL * dt);
                velocity.z = G.MoveToward(velocity.z, target.z, ACCEL * dt);
            }
            else
            {
                velocity.x = G.MoveToward(velocity.x, 0f, FRICTION * dt);
                velocity.z = G.MoveToward(velocity.z, 0f, FRICTION * dt);
            }
            var flags = body.Move(velocity * dt);
            if ((flags & CollisionFlags.Above) != 0 && velocity.y > 0f) velocity.y = 0f;
            // duvara çarpınca hız kesilir (move_and_slide)
            Vector3 real = body.velocity;
            velocity.x = real.x; velocity.z = real.z;
        }

        void HandleViewBobbing(float dt)
        {
            // silah yerine kayarak gelir: TRANS_QUART + EASE_OUT, 0,3 sn
            if (slideT < 1f)
            {
                slideT = Mathf.Min(1f, slideT + dt / 0.3f);
                gunY = Mathf.Lerp(baseY + 400f, baseY, G.QuartOut(slideT));
            }
            idleT += dt;
            bool onFloor = body.isGrounded;
            bool moving = onFloor && new Vector2(velocity.x, velocity.z).magnitude > 0.1f;
            if (onFloor && !wasOnFloor) land = LAND_DIP * Mathf.Clamp(-lastFallSpeed / 8f, 0.4f, 1f);
            wasOnFloor = onFloor;
            lastFallSpeed = velocity.y;
            land = Mathf.Lerp(land, 0f, Mathf.Clamp01(dt * 7f));

            Vector2 target = Vector2.ClampMagnitude(-lookInput * 0.9f, LOOK_SWAY_MAX);
            lookInput = Vector2.zero;
            sway = Vector2.Lerp(sway, target, Mathf.Clamp01(dt * 9f));

            Vector2 off = Vector2.zero;
            if (moving)
            {
                bobTimer += dt;
                float ph = bobTimer * BOB_FREQ * Mathf.PI * 2f;
                off.y = (1f - Mathf.Cos(ph)) * 0.5f * BOB_AMP * 1.4f;
                off.x = Mathf.Sin(ph * 0.5f) * WALK_SWAY_X;
            }
            float breath = (1f - Mathf.Cos(idleT * IDLE_BREATH_FREQ * Mathf.PI * 2f)) * 0.5f;
            off.y += breath * IDLE_BREATH_AMP * (moving ? 0.5f : 1f);
            off.x += Mathf.Sin(idleT * IDLE_BREATH_FREQ * Mathf.PI) * IDLE_DRIFT_AMP;
            off.y += land + Mathf.Max(sway.y, 0f) + Mathf.Abs(sway.x) * 0.15f;
            off.x += sway.x;
            if (isFiring) off *= 0.35f;
            float k = Mathf.Clamp01(dt * 14f);
            gunX = Mathf.Lerp(gunX, baseX + off.x, k);
            gunY = Mathf.Lerp(gunY, baseY + off.y, k);
        }

        // ---------------------------------------------------------------- hasar
        public void PlayerTakeDamage(int amount)
        {
            if (dead) return;
            if (currentArmor > 0f)
            {
                float absorbed = amount * 0.6f;
                if (absorbed > currentArmor) absorbed = currentArmor;
                currentArmor -= absorbed;
                currentHealth -= (amount - absorbed);
            }
            else currentHealth -= amount;
            currentHealth = Mathf.Clamp(currentHealth, 0f, MAX_HEALTH);
            currentArmor = Mathf.Clamp(currentArmor, 0f, MAX_ARMOR);
            damageFlash = 0.38f;
            if (currentHealth <= 0f) Die();
        }

        public void Heal(int hp, int armor)
        {
            currentHealth = Mathf.Min(currentHealth + hp, MAX_HEALTH);
            currentArmor = Mathf.Min(currentArmor + armor, MAX_ARMOR);
        }

        void Die()
        {
            dead = true;
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void TogglePause()
        {
            paused = !paused;
            Time.timeScale = paused ? 0f : slowScale;
            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = paused;
        }

        void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        // ---------------------------------------------------------------- çizim (Godot tuvali 1920x1080)
        public float CanvasScale { get { return Screen.height / 1080f; } }
        public float CanvasLeft { get { return (Screen.width - 1920f * CanvasScale) * 0.5f; } }
        public Rect ToScreen(float x, float y, float w, float h)
        {
            float s = CanvasScale;
            return new Rect(CanvasLeft + x * s, y * s, w * s, h * s);
        }

        public void DrawReviewWeapon(){
            fx.DrawBehind();
            if(currentState==State.SHOTGUN) DrawWeapon(shotgun,sShotgun,tShotgun);
            if(currentState==State.PISTOL) DrawWeapon(pistol,sPistol,tPistol);
            if(currentState==State.RIFLE) DrawWeapon(rifle,sRifle,tRifle);
            if(currentState==State.EMPTY_HANDS) DrawWeapon(hands,sHands,tHands);
        }
        void DrawWeapon(SpriteAnimator a, SpriteSetData d, Texture2D t)
        {
            var f = a.Current;
            if (f == null || t == null) return;
            float gx = gunX + d.px, gy = gunY + d.py;
            float rx = d.centered ? -f.w / 2f + d.ox : d.ox;
            float ry = d.centered ? -f.h / 2f + d.oy : d.oy;
            var r = ToScreen(gx + rx * d.sx, gy + ry * d.sy, f.w * d.sx, f.h * d.sy);
            if (d.flipH) { r.x += r.width; r.width = -r.width; }
            Graphics.DrawTexture(r, t, PortData.UV(t, f.sx, f.sy, f.sw, f.sh), 0, 0, 0, 0);
        }

        GUIStyle label, big;
        void OnGUI()
        {
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                label.normal.textColor = Color.white;
                big = new GUIStyle(label);
            }
            float s = CanvasScale;
            if (Event.current.type == EventType.Repaint)
            {
                // HUD (Godot Hud katmanı)
                label.fontSize = Mathf.Max(10, (int)(20 * s));
                Box(new Rect(20 * s + CanvasLeft, 975 * s, 175 * s, 107 * s), new Color(0.2833841f, 0.70454514f, 0.28316227f), "HP: " + (int)currentHealth);
                Box(new Rect(208 * s + CanvasLeft, 975 * s, 177 * s, 107 * s), new Color(0f, 0.63832706f, 0.94489855f), "ARMOR: " + (int)currentArmor);
                if (PortGame.Instance != null) PortGame.Instance.DrawMessages(s);
                // silahlar (CanvasLayer 10)
                fx.DrawBehind();
                if (currentState == State.PISTOL) DrawWeapon(pistol, sPistol, tPistol);
                if (currentState == State.EMPTY_HANDS) DrawWeapon(hands, sHands, tHands);
                if (currentState == State.SHOTGUN) DrawWeapon(shotgun, sShotgun, tShotgun);
                if (currentState == State.RIFLE) DrawWeapon(rifle, sRifle, tRifle);
                fx.DrawFront();
                // artı işareti
                float cx = Screen.width * 0.5f, cy = Screen.height * 0.5f;
                Fill(new Rect(cx - 1 * s, cy - 6 * s, 2 * s, 12 * s), Color.red);
                Fill(new Rect(cx - 6 * s, cy - 1 * s, 12 * s, 2 * s), Color.red);
                if (damageFlash > 0f) Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(1, 0, 0, damageFlash));
            }
            if (paused) PauseMenu(s);
            if (dead) DeathScreen(s);
        }

        void Box(Rect r, Color c, string text)
        {
            Fill(r, c);
            GUI.Label(r, text, label);
        }

        static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        void PauseMenu(float s)
        {
            var r = new Rect(Screen.width / 2f - 210 * s, Screen.height / 2f - 240 * s, 420 * s, 480 * s);
            GUI.Box(r, GUIContent.none);
            GUI.Box(r, GUIContent.none);
            var st = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(10, (int)(16 * s)), alignment = TextAnchor.UpperLeft };
            var center = new GUIStyle(st) { alignment = TextAnchor.UpperCenter };
            var bs = new GUIStyle(GUI.skin.button) { fontSize = Mathf.Max(10, (int)(16 * s)) };
            GUILayout.BeginArea(new Rect(r.x + 20 * s, r.y + 20 * s, r.width - 40 * s, r.height - 40 * s));
            GUILayout.Label("─── OYUN DURDURULDU ───", center);
            GUILayout.Space(8 * s);
            GUILayout.Label("WASD           → Hareket\nShift          → Koşma\nBoşluk         → Zıpla\nFare           → Bakış / Nişan Al\n" +
                            "Sol Tık        → Ateş Et\nSilah Tuşu 1   → Tabanca\nSilah Tuşu 2   → Av Tüfeği\nSilah Tuşu 3   → Tüfek\nESC            → Bu Menü", st);
            GUILayout.Space(8 * s);
            GUILayout.Label("Fare Hassasiyeti:", st);
            mouseSensitivity = Mathf.Round(GUILayout.HorizontalSlider(mouseSensitivity, 0.001f, 0.010f) / 0.0005f) * 0.0005f;
            GUILayout.Space(12 * s);
            if (GUILayout.Button("DEVAM ET  (ESC)", bs, GUILayout.Height(34 * s))) TogglePause();
            GUILayout.Space(6 * s);
            if (GUILayout.Button("YENİDEN BAŞLA", bs, GUILayout.Height(34 * s))) Restart();
            GUILayout.Space(6 * s);
            if (GUILayout.Button("ÇIKIŞ", bs, GUILayout.Height(34 * s))) Application.Quit();
            GUILayout.EndArea();
        }

        void DeathScreen(float s)
        {
            if (Event.current.type == EventType.Repaint) Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, 0.78f));
            var title = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(20, (int)(88 * s)), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            title.normal.textColor = new Color(0.9f, 0.05f, 0.05f);
            var bs = new GUIStyle(GUI.skin.button) { fontSize = Mathf.Max(10, (int)(18 * s)) };
            float w = 260 * s, h = 52 * s, cx = Screen.width / 2f, cy = Screen.height / 2f;
            GUI.Label(new Rect(cx - 300 * s, cy - 150 * s, 600 * s, 110 * s), "ÖLDÜN", title);
            if (GUI.Button(new Rect(cx - w / 2, cy - 10 * s, w, h), "YENİDEN BAŞLA", bs)) Restart();
            if (GUI.Button(new Rect(cx - w / 2, cy + h + 12 * s, w, h), "ÇIKIŞ", bs)) Application.Quit();
        }
    }
}

