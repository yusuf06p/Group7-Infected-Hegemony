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
        void TakeDamage(int amount, Vector3 hitPoint, string weapon, bool headshot, int shells = 0);
        bool IsCorpse { get; }
        void Shock(float seconds);
        bool IsHeadshotPoint(Vector3 hitPoint);
        SpriteHitbox Hitbox { get; }
        Collider BodyCollider { get; }
    }

    public partial class PortPlayer : MonoBehaviour
    {
        public enum State { EMPTY_HANDS, PISTOL, SHOTGUN, RIFLE, LAUNCHER }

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
        const float SPEED = 14.7f, ACCEL = 80f, JUMP_VELOCITY = 7.45f;
        const float AIR_STEER = 19f, GROUND_DRAG = 10f, STOP_SPEED = 2.3f;
        const float BOB_FREQ = 2.4f, BOB_AMP = 12f, GRAVITY = 20f;
        public float mouseSensitivity = 0.003f;   // radyan / piksel
        const float PISTOL_RANGE = 30f;
        const float SHOTGUN_CLOSE_RANGE = 7f, SHOTGUN_MAX_RANGE = 35f;
        const float RIFLE_RANGE = 30f, RIFLE_FIRE_RATE = 0.12f;
        float rifleCooldown, nextPistol, pistolClick = -10;
        float shellClick = -10;          // pompa bitmeden basılan tıklama unutulmaz
        bool shellHeld; float shellTick; // basılı tutma: yalnız oyun içinde başlayan tıklama sayılır
        bool chargeWaiting;              // pompa sırasında basılı tutulan sağ tık
        const float ShellBuffer = .55f;
        // Tek atışta kundak yerine oturduysa (kovan çoktan fırladı) yeni atış pompanın son karelerini keser.
        bool PumpCut => FiredShells == 1 && shotgun.animation == "shotgun_pump" && shotgun.frame >= Balance.Now.pumpCutFrame;

        // ---- silahın "tutuluyor" hissi (ekran pikseli) ----
        const float IDLE_BREATH_AMP = 5f, IDLE_BREATH_FREQ = 0.45f, IDLE_DRIFT_AMP = 3f;
        const float WALK_SWAY_X = 9f, LOOK_SWAY_MAX = 28f, LAND_DIP = 26f;
        Vector2 lookInput, sway;
        SuitSteps steps;
        float idleT, land, lastFallSpeed;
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
        public bool IsPaused { get { return paused; } }
        public bool IsDead { get { return dead; } }

        // --- silah yuvaları ve cephane (HUD) ---
        // Yuva 1 tabanca, 2 plazma pompalı, 3 tüfek, 4 bomba atar. Dizin = (int)State.
        public bool[] owned = { true, true, true, true, false };
        public int[] ammo = { 0, 48, 24, 150, 0 };
        public int[] maxAmmo = { 0, 96, 48, 300, 12 };
        public int selectSerial;              // her silah seçiminde artar (HUD silah çubuğunu açar)
        public bool Owns(int slot) { return slot > 0 && slot < owned.Length && owned[slot]; }
        public int Ammo(int slot) { return slot > 0 && slot < ammo.Length ? ammo[slot] : 0; }
        public int MaxAmmo(int slot) { return slot > 0 && slot < maxAmmo.Length ? maxAmmo[slot] : 0; }
        public void AddAmmo(State s, int amount) { if (s == State.PISTOL) return; int i = (int)s; ammo[i] = Mathf.Min(ammo[i] + amount, maxAmmo[i]); }
        public void GiveWeapon(State s, int withAmmo = -1)
        {
            int i = (int)s;
            owned[i] = true;
            if (withAmmo != 0) AddAmmo(s, withAmmo < 0 ? maxAmmo[i] / 2 : withAmmo);
            ChangeState(s);
            HelmetHud.WeaponAcquired(i);
        }
        bool TakeAmmo(State s)
        {
            int i = (int)s;
            if (s == State.PISTOL) return true;
            if (ammo[i] <= 0) return false;
            ammo[i]--;
            return true;
        }
        AudioSource doubleBlast, rise, heatHold, arc, arcRise;
        AudioClip tripleBlast;
        const float TripleTime = .5f;
        const float ArcTime = .4f;
        float Windup => currentState == State.PISTOL ? ArcTime : TripleTime;
        public int ReadyShells
        {
            get
            {
                if (!Charging || currentState != State.SHOTGUN || Ammo(2) < 2) return 0;
                return Ammo(2) >= 3 && HeldSeconds >= Windup ? 3 : 2;
            }
        }
        double startedAt;
        float lastArc = -10;
        float HeldSeconds => (float)(Time.timeAsDouble - startedAt) + .00001f;
        public bool Charging { get; private set; }
        public int FiredShells { get; private set; }
        public float WindupFraction => Charging ? Mathf.Clamp01(HeldSeconds / Windup) : 0;
        public bool ElectricInput => currentState == State.PISTOL && Time.time - lastArc < .2f;
        Vector3 arcTarget;

        AudioSource LoadEffect(string key)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = Resources.Load<AudioClip>("Port/snd/" + key);
            return source;
        }

        public float BarrelHeat => ReadyShells == 0 ? 0f : Ammo(2)<3 ? .38f
            : Mathf.SmoothStep(.38f,1f,WindupFraction);

        void TickHeatSound()
        {
            float blend=Mathf.SmoothStep(0,1,(HeldSeconds-.31f)/.17f);
            rise.volume=Mathf.Sqrt(1-blend);
            heatHold.volume=.82f*Mathf.Sqrt(blend);
        }

        public void CancelWindup()
        {
            Charging = false;
            if (rise) rise.Stop();
            if (heatHold) heatHold.Stop();
            if (arcRise) arcRise.Stop();
            if (currentState == State.PISTOL) fx?.ClearPistol();
            if (currentState == State.RIFLE) fx?.ResetRifle();
        }
        void OnDisable() { CancelWindup(); fx?.ClearPistol(); fx?.ResetRifle(); }
        void OnApplicationFocus(bool focus) { if (!focus) CancelWindup(); }

        void AlternateFire(GroundWalk walk = null)
        {
            bool pistolMode = currentState == State.PISTOL;
            bool ready = !isFiring && (pistolMode || (currentState == State.SHOTGUN && Ammo(2) >= 2));
            if (Input.GetMouseButtonDown(1) && currentState == State.SHOTGUN && isFiring) chargeWaiting = true;
            if (!Input.GetMouseButton(1)) chargeWaiting = false;
            if (ready && !Charging && (Input.GetMouseButtonDown(1) || chargeWaiting))
            {
                chargeWaiting = false;
                Charging = true;
                startedAt = Time.timeAsDouble;
                if (pistolMode) arcRise.Play();
                else if (Ammo(2) >= 3)
                {
                    rise.volume=1;
                    heatHold.volume=0;
                    rise.Play();
                    heatHold.Play();
                }
                else
                {
                    heatHold.volume=.36f;
                    heatHold.Play();
                }
            }
            if (Charging && !pistolMode && Ammo(2)>=3) TickHeatSound();
            if (!Charging || (Input.GetMouseButton(1) && !Input.GetMouseButtonUp(1))) return;
            // Dolumun çoğu bittiyse erken bırakılan elektrik atışı boşa gitmez, dolunca kendiliğinden çıkar.
            if (pistolMode && ready && WindupFraction >= .35f && WindupFraction < 1f) return;
            int shells = ReadyShells;
            bool release = ready && (pistolMode ? WindupFraction >= 1f : Input.GetMouseButtonUp(1) && shells >= 2);
            CancelWindup();
            if (!release) return;
            if (pistolMode)
            {
                lastArc = Time.time;
                arcTarget = cam.transform.position + cam.transform.forward * 15f;
                bool aimed = Aim(out var target, out var hit);
                if (aimed && target != null && Vector3.Distance(cam.transform.position, hit) <= 15f)
                {
                    arcTarget = hit;
                    target.Shock(1.25f);
                }
                else if (walk){
                    if(aimed && Vector3.Distance(cam.transform.position,hit)<=GroundWalk.ElectricReach && walk.HitChain(aimedSurface,hit))arcTarget=hit;
                    else walk.PowerSocket(ref arcTarget);
                }
                fx.PistolFlash(true);
                arc.Play();
                return;
            }
            ammo[(int)State.SHOTGUN] -= shells;
            ShootShotgun(shells);
        }

        // Muzzle and winding centers in the six original 12 fps atlas frames.
        static readonly Vector2[] muzzle = { new Vector2(37,112), new Vector2(39,109), new Vector2(39,71),
            new Vector2(52,100), new Vector2(84,103), new Vector2(37,112) };
        static readonly Vector2[] coil = { new Vector2(62,126), new Vector2(55,125), new Vector2(60,101),
            new Vector2(68,118), new Vector2(100,118), new Vector2(62,126) };
        public Vector2 PistolPoint(bool winding)
        {
            int frame = pistol.animation == "pistol_shoot" ? 1 + pistol.frame : 0;
            var p = winding ? coil[frame] : muzzle[frame];
            var f = pistol.Current;
            return new Vector2(gunX + sPistol.px + (p.x - f.w * .5f + sPistol.ox) * sPistol.sx,
                               gunY + sPistol.py + (p.y - f.h * .5f + sPistol.oy) * sPistol.sy);
        }

        public void DrawPistol()
        {
            DrawWeapon(pistol, sPistol, tPistol);
            fx.DrawPistolLight();
            if (!ElectricInput) return;
            var end = cam.WorldToScreenPoint(arcTarget);
            if (end.z <= 0) return;
            // Görüntü kavisli çizildiği için ışının ucu da aynı kavise taşınır.
            Vector2 onGlass = VisorNight.ToScreen(new Vector2(end.x / Screen.width, end.y / Screen.height));
            Vector2 target = new Vector2(onGlass.x * Screen.width, (1 - onGlass.y) * Screen.height);
            var tip = PistolPoint(false);
            Vector2 start = ToScreen(tip.x, tip.y, 0, 0).position;
            Vector2 prev = start;
            float fade = 1 - (Time.time - lastArc) / .2f;
            for (int i = 1; i <= 12; ++i)
            {
                Vector2 next = Vector2.Lerp(start, target, i / 12f);
                if (i < 12) next.x += Mathf.Sin(i * 73.1f + Mathf.Floor(Time.time * 24)) * 11 * CanvasScale;
                var matrix=StartRotation(Vector2.SignedAngle(Vector2.right,next-prev),prev);
                float length = (next - prev).magnitude + 1;
                ArcStrip(new Rect(prev.x,prev.y-5*CanvasScale,length,10*CanvasScale),new Color(.05f,.5f,1,.45f*fade));
                ArcStrip(new Rect(prev.x,prev.y-1.5f*CanvasScale,length,3*CanvasScale),new Color(.78f,.98f,1,fade));
                EndRotation(matrix);
                prev = next;
            }
        }

        // Plazma dolumu: pompalının o anki pozuna göre (charge eğrisi, port.json)
        public float PlasmaCharge
        {
            get
            {
                var c = PortData.Root.plasma.charge;
                int pose = 0;
                if (shotgun.animation == "shotgun_shoot") pose = 1 + shotgun.frame;
                else if (shotgun.animation == "shotgun_pump") pose = 7 + shotgun.frame;
                else return 1f;
                return c[Mathf.Clamp(pose, 0, c.Length - 1)];
            }
        }
        float damageFlash;
        float slowScale = 1f;

        public float GunBaseX { get { return gunX; } }
        // Same six poses as the normal shot. Keep projected effects on the barrel.
        static readonly float[] TripleKick = { 12, 54, 84, 63, 30, 0 };
        public float GunBaseY => gunY - (FiredShells == 3 && shotgun.animation == "shotgun_shoot"
            ? TripleKick[Mathf.Clamp(shotgun.frame, 0, TripleKick.Length - 1)] : 0f);
        public bool IsOnFloor { get { return body.isGrounded; } }

        void Awake()
        {
            Instance = this;
            currentArmor = Balance.Now.playerStartArmor;
            Loot.Reset(); Nav.Reset();
            if (GetComponent<HelmetHud>() == null) gameObject.AddComponent<HelmetHud>();   // kask HUD'u (her sahnede)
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
            var visor = cam.GetComponent<VisorNight>();
            if (!visor) visor = cam.gameObject.AddComponent<VisorNight>();
            visor.runner = this;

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

            Suit = GetComponent<SuitVitals>();
            if (!Suit) Suit = gameObject.AddComponent<SuitVitals>();
            steps = new SuitSteps(this);
            PortFX.BindSurfaces();
            var g = gameObject;
            pistolSound = PortSound.Create(g, "player_PistolSound");
            // Eski kaydın bas kuyruğu saniyelerce sürüp öteki sesleri örtüyordu. Vuruş aynı, kuyruk kısa.
            var punch = Resources.Load<AudioClip>("Port/snd/PistolPunch");
            if (punch) { pistolSound.clip = punch; pistolSound.volumeDb = 0f; }
            doubleBlast = LoadEffect("HeavyDouble");
            tripleBlast = Resources.Load<AudioClip>("Port/snd/HeavyTriple");
            rise = LoadEffect("HotSteelFast");
            heatHold = LoadEffect("HotSteelHold");
            heatHold.loop = true;
            arcRise = LoadEffect("ArcChargeCombat");
            arc = LoadEffect("SocketArc");
            shotgunSound = PortSound.Create(g, "player_ShotgunSound");
            var heavy = Resources.Load<AudioClip>("Port/snd/HeavySingle");
            if (heavy) shotgunSound.clip = heavy;
            shotgunSound.volumeDb = 3.5f;
            pumpSound = PortSound.Create(g, "player_PumpSound");
            shellEjection = PortSound.Create(g, "player_ShellEjectionSound");
            rifleSound = PortSound.Create(g, "player_RifleSound");
            rifleSound.polyphony = 16;           // _play_overlapping_sound: üst üste biner
            rifleCasing = PortSound.Create(g, "player_RifleCasing");
            rifleCasing.polyphony = 16;
            bulletImpact = PortSound.Create(g, "player_BulletImpact");
            spark = PortSound.Create(g, "player_Spark");

            fx = new PlasmaFX(this);
            var heatShader = Resources.Load<Shader>("Port/BarrelHeat");
            if (heatShader && heatShader.isSupported) heatMat = new Material(heatShader);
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

        Material heatMat;
        void OnDestroy() { ClearLauncher(); fx?.Dispose(); if (heatMat) Destroy(heatMat); if (Instance == this) Instance = null; Time.timeScale = 1f; }

        // ---------------------------------------------------------------- girdi
        AudioSource equipment;
        readonly AudioClip[] equipClips=new AudioClip[4];
        public void PlayEquip(){
            int slot=(int)currentState;
            if(slot==4)slot=2;
            if(slot<1 || slot>3)return;
            if(!equipment){
                equipment=gameObject.AddComponent<AudioSource>();
                equipment.playOnAwake=false;equipment.spatialBlend=0;
            }
            if(!equipClips[slot])
                equipClips[slot]=Resources.Load<AudioClip>("Port/snd/Equip"+(slot==1?"Pistol":slot==2?"Shotgun":"Rifle"));
            if(!equipClips[slot])return;
            equipment.clip=equipClips[slot];
            equipment.volume=slot==2?.68f:.59f;
            equipment.pitch=Random.Range(.97f,1.03f);
            equipment.Play();
        }

        void Update() => TickCombat(null);

        // GroundWalk owns camera rotation, interaction keys and map focus in F6.
        bool controlStarted;
        public void TickCombat(GroundWalk walk)
        {
            controlStarted=true;
            float dt = Time.deltaTime;
            if (!walk && Input.GetKeyDown(KeyCode.Escape) && !dead) TogglePause();
            if (!paused && !dead && Time.timeScale > 0f)
            {
                // fare: Godot relative pikseli (eski Input "Mouse X" duyarlılığı 0,1)
                Vector2 rel = new Vector2(Input.GetAxisRaw("Mouse X"), -Input.GetAxisRaw("Mouse Y")) / 0.1f;
                lookInput += rel;
                if (!walk)
                {
                    transform.Rotate(0f, rel.x * mouseSensitivity * Mathf.Rad2Deg, 0f);
                    pitch = Mathf.Clamp(pitch + rel.y * mouseSensitivity * Mathf.Rad2Deg, -80f, 80f);
                    cam.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                }

                if (Input.GetKeyDown(KeyCode.Alpha0)) ChangeState(State.EMPTY_HANDS);
                else if (Input.GetKeyDown(KeyCode.Alpha1) && Owns(1)) ChangeState(State.PISTOL);
                else if (Input.GetKeyDown(KeyCode.Alpha2) && Owns(2)) ChangeState(State.SHOTGUN);
                else if (Input.GetKeyDown(KeyCode.Alpha3) && Owns(3)) ChangeState(State.RIFLE);
                else if (Input.GetKeyDown(KeyCode.Alpha4) && Owns(4)) ChangeState(State.LAUNCHER);
                else if (Input.mouseScrollDelta.y != 0f) CycleWeapon(Input.mouseScrollDelta.y < 0f ? 1 : -1);

                HandleMovement(dt,walk ? walk.SpeedLimit : float.PositiveInfinity);

                if (currentState != State.RIFLE)
                {
                    AlternateFire(walk);
                    if (currentState == State.SHOTGUN)
                    {
                        // Basılı tutunca seri ateş eder. Erken tıklama, pompa kesilebilir olur olmaz atılır.
                        if (Time.unscaledTime - shellTick > .25f) shellHeld = false;   // menüden dönüş
                        shellTick = Time.unscaledTime;
                        if (Input.GetMouseButtonDown(0)) { shellClick = Time.time; shellHeld = true; }
                        if (!Input.GetMouseButton(0) || Ammo(2) == 0) shellHeld = false;
                        if ((!isFiring || PumpCut) && !Charging && (shellHeld || Time.time - shellClick < ShellBuffer))
                        {
                            shellClick = -10;
                            Shoot();
                        }
                    }
                    else if (currentState == State.PISTOL)
                    {
                        // Tane tane: her tıklama bir atış. Biraz erken basılan tıklama sıradaki atışa sayılır.
                        if (Input.GetMouseButtonDown(0) && !ElectricInput) pistolClick = Time.time;
                        if (Time.time - pistolClick < .16f && Time.time >= nextPistol && !ElectricInput)
                        {
                            pistolClick = -10;
                            Shoot();
                        }
                    }
                    else if (Input.GetMouseButtonDown(0) && !ElectricInput) Shoot();
                }
                else
                {
                    if (rifleCooldown > 0f) rifleCooldown -= dt;
                    if (Input.GetMouseButton(0) && ammo[(int)State.RIFLE] > 0)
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
        void CycleWeapon(int dir)
        {
            int cur = (int)currentState;
            for (int k = 1; k <= 4; k++)
            {
                int i = ((cur - 1 + dir * k) % 4 + 4) % 4 + 1;   // 1..4 arasında döner
                if (Owns(i)) { ChangeState((State)i); return; }
            }
        }

        public void ChangeState(State s)
        {
            if (currentState == s && (Charging || (s == State.SHOTGUN && isFiring))) return;
            CancelWindup();
            fx?.ClearPistol(); fx?.ResetRifle();
            FiredShells = 0;
            shellClick = pistolClick = -10; shellHeld = chargeWaiting = false;
            lastArc = -10;
            bool equipped=currentState!=s;
            currentState = s;
            if(equipped && controlStarted)PlayEquip();
            selectSerial++;
            isFiring = false;
            if (s == State.EMPTY_HANDS) hands.Play("default");
            else if (s == State.PISTOL) { pistol.Play("pistol_idle"); SlideInWeapon(); }
            else if (s == State.SHOTGUN) { shotgun.Play("shotgun_idle"); SlideInWeapon(); }
            else if(s==State.LAUNCHER)SlideInWeapon();
            else if (s == State.RIFLE) { rifle.Play("idle"); SlideInWeapon(); }
        }

        void SlideInWeapon() { slideT = 0f; gunY = baseY + 400f; }

        // ---------------------------------------------------------------- ateş
        public void Shoot()
        {
            if (Charging || (currentState == State.SHOTGUN && isFiring && !PumpCut)) return;
            if (currentState == State.PISTOL && Time.time < nextPistol) return;
            if(currentState==State.LAUNCHER && (!Owns(4) || Time.time<nextLaunch))return;
            if (currentState != State.EMPTY_HANDS && !TakeAmmo(currentState)) return;   // boş: ateş yok (HUD sayacı yanıp söner)
            if (currentState == State.PISTOL) ShootPistol();
            else if (currentState == State.SHOTGUN) ShootShotgun();
            else if(currentState==State.LAUNCHER)Launch();
        }

        Collider aimedSurface;
        bool Aim(out IPortDamageable target, out Vector3 hitPoint)
        {
            aimedSurface=null;
            target = null; hitPoint = Vector3.zero;
            var ray = new Ray(cam.transform.position, cam.transform.forward);
            float best = 100f;
            bool any = false;
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, 100f, AimMask, QueryTriggerInteraction.Ignore))
            {
                aimedSurface=hit.collider;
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

        bool BulletAim(float range,out IPortDamageable target,out Vector3 point)
        {
            if(!Aim(out target,out point) || Vector3.Distance(transform.position,point)>range)return false;
            if(target==null && PortGame.Instance && PortGame.Instance.ground)
                PortGame.Instance.ground.HitChain(aimedSurface,point);
            return true;
        }

        void ShootPistol()
        {
            isFiring = true;
            nextPistol = Time.time + Balance.Now.pistolInterval;
            pistol.SetFrame(0);
            pistol.Play("pistol_shoot");
            fx.PistolFlash(false);
            pistolSound.Pitch = G.RandRange(0.95f, 1.05f);
            pistolSound.Play();
            if (PortGame.Instance != null) PortGame.Instance.OnPlayerFired();
            IPortDamageable t; Vector3 p;
            if (BulletAim(PISTOL_RANGE,out t,out p) && t != null)
            {
                bulletImpact.Play();
                t.TakeDamage(Balance.Now.pistolDamage, p, "pistol", t.IsHeadshotPoint(p));
            }
        }

        static int ShotgunDamage(float distance, int shells)
        {
            if (distance > SHOTGUN_MAX_RANGE) return 0;
            // The third shell adds close-range damage only. Single shots retain accuracy at range.
            // Yakın tek atış askeri de yaratığı da gövdeden bir kerede öldürür (balance.json: shellNear).
            float near = Mathf.InverseLerp(SHOTGUN_CLOSE_RANGE, 15f, distance);
            float far = Mathf.InverseLerp(15f, SHOTGUN_MAX_RANGE, distance);
            float damage = shells == 1
                ? Mathf.Lerp(Mathf.Lerp(Balance.Now.shellNear, Balance.Now.shellMid, near), Balance.Now.shellFar, far)
                : Mathf.Lerp(shells == 3 ? 225f : 150f, 100f, near) - 75f * far;
            return Mathf.RoundToInt(damage);
        }

        void ShootShotgun(int shells = 1)
        {
            FiredShells = shells;
            isFiring = true;
            shotgun.SetFrame(0);
            shotgun.Play("shotgun_shoot");
            if (shells >= 2 && doubleBlast.clip)
            {
                var clip = shells == 3 && tripleBlast ? tripleBlast : doubleBlast.clip;
                doubleBlast.Stop();
                doubleBlast.PlayOneShot(clip, G.DbToLinear(3.5f));
            }
            else shotgunSound.Play();
            if (PortGame.Instance != null) PortGame.Instance.OnPlayerFired();
            IPortDamageable t; Vector3 p;
            if (BulletAim(SHOTGUN_MAX_RANGE,out t,out p))
            {
                float dist = Vector3.Distance(transform.position, p);
                int damage = ShotgunDamage(dist, shells);
                if (damage > 0 && t != null)
                {
                    bulletImpact.Play();
                    t.TakeDamage(damage, p, "shotgun", t.IsHeadshotPoint(p), shells);
                }
            }
        }

        void ShootRifle()
        {
            if (!TakeAmmo(State.RIFLE)) return;
            isFiring = true;
            rifleCooldown = RIFLE_FIRE_RATE;
            rifle.SetFrame(0);
            rifle.Play("shot");
            rifleSound.Play();
            fx.RifleShot();
            if (PortGame.Instance != null) PortGame.Instance.OnPlayerFired();
            IPortDamageable t; Vector3 p;
            if (BulletAim(RIFLE_RANGE,out t,out p) && t != null)
            {
                bulletImpact.Play();
                t.TakeDamage(Balance.Now.rifleDamage, p, "rifle", t.IsHeadshotPoint(p));
            }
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
            else if (shotgun.animation == "shotgun_pump")
            {
                FiredShells = 0;
                isFiring = false;
                shotgun.Play("shotgun_idle");
            }
        }

        public void CasingsLanded(int count)
        {
            if (count == 1) shellEjection.Play();
            else StartCoroutine(CasingImpacts(count));
        }

        IEnumerator CasingImpacts(int count)
        {
            // Shuffle the prominent and quieter impacts without cutting off the previous ring.
            int loud = UnityEngine.Random.Range(0, count);
            for (int i = 0; i < count; i++)
            {
                if (i > 0) yield return new WaitForSeconds(UnityEngine.Random.Range(.047f, .135f));
                float gain = i == loud ? 0f : UnityEngine.Random.Range(-6f, -2f);
                if (shellEjection.clip) shellEjection.source.PlayOneShot(shellEjection.clip, G.DbToLinear(shellEjection.volumeDb + gain));
            }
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
            steps.SetPitch(k);
            doubleBlast.pitch = arcRise.pitch = arc.pitch = k;
            heatHold.pitch = rise.pitch = k;
            foreach (var s in new[] { shotgunSound, pumpSound, spark, shellEjection }) s.SetTimeScale(k);
        }

        // ---------------------------------------------------------------- hareket
        const float DashDuration = .16f, DashDistance = 3.6f, RefillTime = .8f;
        int dashCharges = 2;
        float dashLeft, refillLeft, queuedFor;
        Vector3 dashAxis, queuedAxis;
        public float DashFill(int slot) => Mathf.Clamp01(dashCharges - slot +
            (dashCharges < 2 ? 1f - refillLeft / RefillTime : 0f));

        // Bulanıklık itişten biraz uzun sürer, yoksa 0,16 sn içinde göze çarpmadan biter.
        const float DashBlurTime = .27f, JumpBlurTime = .24f, DashFov = 6f;
        float dashBlurLeft, jumpBlurLeft, fovKick;
        static float Smear(float left, float time)
        {
            if (left <= 0f) return 0f;
            float age = time - left;
            return Mathf.Clamp01(age / .035f) * Mathf.Pow(left / time, .7f);
        }
        // x yana, y ileri, z yukarı
        public Vector3 DashBlur
        {
            get
            {
                if (dead || paused) return Vector3.zero;
                Vector3 local = transform.InverseTransformDirection(dashAxis) * Smear(dashBlurLeft, DashBlurTime);
                return new Vector3(local.x, local.z, Smear(jumpBlurLeft, JumpBlurTime));
            }
        }
        void TickMotionFeel(float dt)
        {
            dashBlurLeft = Mathf.Max(0f, dashBlurLeft - dt);
            jumpBlurLeft = Mathf.Max(0f, jumpBlurLeft - dt);
            // Görüş açısı itişte hızla açılır, sonra yumuşakça kapanır.
            fovKick = dashLeft > 0f ? Mathf.MoveTowards(fovKick, DashFov, 90f * dt) : Mathf.MoveTowards(fovKick, 0f, 26f * dt);
            cam.fieldOfView = pd.fov + fovKick;
        }

        public bool Dashing => dashLeft > 0f && !dead && !paused;
        // Öğretici, oyuncunun hareketi gerçekten yaptığını bunlardan anlar.
        public int DashesDone { get; private set; }
        public int AirJumpsDone { get; private set; }
        public bool Airborne => airTime > .06f;
        const float AIR_JUMP_VELOCITY = 6.6f, Coyote = .09f;
        bool airJumpReady = true, leftByJump;
        float airTime;

        public void ResetFlight()
        {
            steps?.ResetFlight();
            dashLeft = queuedFor = refillLeft = 0;
            dashBlurLeft = jumpBlurLeft = 0;
            airJumpReady = true; airTime = 0;
            dashCharges = 2;
        }

        Vector3 Dash(float dt, Vector3 direction, float limit)
        {
            if (dt <= 0) return Vector3.zero;
            if (dashCharges < 2 && (refillLeft -= dt) <= 0)
            {
                dashCharges++;
                if (dashCharges < 2) refillLeft += RefillTime;
            }
            // Preserve the walk-only speed caps during the scripted approach.
            if (limit < SPEED)
            {
                dashLeft = queuedFor = 0;
                return Vector3.zero;
            }
            bool pressed = Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift);
            if (pressed && dashCharges > 0)
            {
                // Snapshot the horizontal view axis at the key press, including buffered dashes.
                queuedAxis = direction.sqrMagnitude > 0f ? direction : transform.forward;
                queuedFor = DashDuration + .04f;
            }
            if (dashLeft <= 0 && queuedFor > 0 && dashCharges > 0)
            {
                if (dashCharges == 2) refillLeft = RefillTime;
                dashCharges--;
                dashAxis = queuedAxis;
                queuedFor = 0;
                dashLeft = DashDuration;
                dashBlurLeft = DashBlurTime;
                DashesDone++;
                steps.FireThruster();
            }
            queuedFor = Mathf.Max(0, queuedFor - dt);
            if (dashLeft <= 0) return Vector3.zero;
            // Integrate a decaying thrust curve, with the same distance at every frame rate.
            float before = dashLeft / DashDuration;
            dashLeft = Mathf.Max(0, dashLeft - dt);
            float after = dashLeft / DashDuration;
            return dashAxis * (DashDistance * (before*before - after*after));
        }

        public void HandleMovement(float dt,float speedLimit=float.PositiveInfinity)
        {
            bool onFloor = body.isGrounded;
            if (!onFloor) velocity.y -= GRAVITY * dt;
            else if (velocity.y < 0f) velocity.y = -0.5f;
            if (onFloor) { airTime = 0f; airJumpReady = true; leftByJump = false; }
            else airTime += dt;
            bool pressed = speedLimit>0 && Input.GetKeyDown(KeyCode.Space);
            // Kenardan yeni ayrılan oyuncunun ilk zıplaması hâlâ yerden sayılır.
            bool grounded = onFloor || (!leftByJump && airTime < Coyote);
            bool jumped = pressed && grounded;
            if (jumped) { velocity.y = JUMP_VELOCITY - .5f * GRAVITY * dt; leftByJump = true; }
            else if (pressed && airJumpReady && speedLimit >= SPEED)
            {
                // İkinci zıplama düşüşü siler ve yönü anında değiştirmeye izin verir.
                airJumpReady = false; leftByJump = true; jumped = true;
                velocity.y = AIR_JUMP_VELOCITY;
                jumpBlurLeft = JumpBlurTime;
                AirJumpsDone++;
                steps.FireThruster(.5f);
            }

            Vector2 input = new Vector2(
                (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f),
                (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f));
            if (input.sqrMagnitude > 1f) input.Normalize();
            Vector3 dir = (transform.right * input.x + transform.forward * input.y);
            if (dir.sqrMagnitude > 0f) dir.Normalize();
            float speed = SPEED;
            Vector3 lateral = new Vector3(velocity.x, 0f, velocity.z);
            float limit = Mathf.Max(0f, speedLimit);
            if (onFloor && !jumped)
            {
                if (dir.sqrMagnitude > 0f)
                {
                    float accel = Vector3.Dot(lateral,dir) < 0f ? 1.5f * ACCEL : ACCEL;
                    lateral = Vector3.MoveTowards(lateral, dir * Mathf.Min(speed,limit), accel * dt);
                }
                else
                {
                    // Smooth coast with a finite stop, independent of facing and frame rate.
                    float v = lateral.magnitude;
                    float reduced = (v + STOP_SPEED) * Mathf.Exp(-GROUND_DRAG * dt) - STOP_SPEED;
                    lateral = reduced > 0f && v > 0f ? lateral * (reduced / v) : Vector3.zero;
                }
            }
            else if (dir.sqrMagnitude > 0f)
            {
                // Retain takeoff momentum while steering in the air.
                float wishSpeed = Mathf.Min(limit, Mathf.Max(speed, lateral.magnitude));
                float steer = jumped ? ACCEL : AIR_STEER;
                lateral = Vector3.MoveTowards(lateral, dir * wishSpeed, steer * dt);
            }
            lateral = Vector3.ClampMagnitude(lateral, limit);
            velocity.x = lateral.x;
            velocity.z = lateral.z;
            // Keep the impulse out of regular velocity, air momentum and footstep distance.
            Vector3 burst = Dash(dt, dir, limit);
            Vector3 carry = Vector3.zero;
            if (burst.sqrMagnitude > 0f)
            {
                bool blocked = (body.Move(burst) & CollisionFlags.Sides) != 0;
                if (blocked) dashLeft = 0;
                // Replace horizontal travel during thrust, retaining forward momentum at the exit.
                else carry = dashAxis * Mathf.Max(0f, Vector3.Dot(lateral, dashAxis));
                velocity.x = velocity.z = 0f;
            }
            Vector3 before = transform.position;
            var flags = body.Move(velocity * dt);
            Vector3 travel = transform.position - before;
            travel.y = 0;
            if (dt > 0) steps.TrackFlight(before.y, jumped, body.isGrounded);
            steps.Advance(travel, body.isGrounded, dt, BOB_FREQ, SPEED);
            if ((flags & CollisionFlags.Above) != 0 && velocity.y > 0f) velocity.y = 0f;
            // duvara çarpınca hız kesilir (move_and_slide)
            Vector3 real = body.velocity + carry;
            velocity.x = real.x; velocity.z = real.z;
            TickMotionFeel(dt);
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
                float ph = steps.Phase * Mathf.PI * 2f;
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
        public SuitVitals Suit { get; private set; }
        public void PlayerTakeDamage(int amount, bool bullet = false, bool claw = false, float boss = 0f)
        {
            if (dead) return;
            if (Suit) { Suit.Hit(currentArmor, bullet); if (boss > 0f) Suit.Blow(boss); else if (claw) Suit.Claw(currentArmor, amount); }
            if (currentArmor > 0f)
            {
                float absorbed = amount * Balance.Now.playerArmorShare;
                if (absorbed > currentArmor) absorbed = currentArmor;
                currentArmor -= absorbed;
                currentHealth -= (amount - absorbed);
            }
            else currentHealth -= amount;
            currentHealth = Mathf.Clamp(currentHealth, 0f, MAX_HEALTH);
            currentArmor = Mathf.Clamp(currentArmor, 0f, MAX_ARMOR);
            damageFlash = 0.38f;
            HelmetHud.Hit(Mathf.Clamp01(0.45f + amount / 40f));
            if (currentHealth <= 0f) Die();
        }

        public void Heal(int hp, int armor)
        {
            currentHealth = Mathf.Min(currentHealth + hp, MAX_HEALTH);
            currentArmor = Mathf.Min(currentArmor + armor, MAX_ARMOR);
        }

        void Die()
        {
            CancelWindup();
            dead = true;
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void TogglePause()
        {
            CancelWindup();
            paused = !paused;
            Time.timeScale = paused ? 0f : slowScale;
            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = paused;
        }

        void Restart(bool resume = false)
        {
            if (resume) GroundWalk.ResumeNext();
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
            if(currentState==State.LAUNCHER)DrawLauncher();
            if(currentState==State.EMPTY_HANDS) DrawWeapon(hands,sHands,tHands);
        }
        void DrawWeapon(SpriteAnimator a, SpriteSetData d, Texture2D t)
        {
            var f = a.Current;
            if (f == null || t == null) return;
            if(a==rifle && fx.DrawRifle())return;
            float gx = gunX + d.px, gy = (a == shotgun ? GunBaseY : gunY) + d.py;
            float rx = d.centered ? -f.w / 2f + d.ox : d.ox;
            float ry = d.centered ? -f.h / 2f + d.oy : d.oy;
            var r = ToScreen(gx + rx * d.sx, gy + ry * d.sy, f.w * d.sx, f.h * d.sy);
            if (d.flipH) { r.x += r.width; r.width = -r.width; }
            var uv = PortData.UV(t, f.sx, f.sy, f.sw, f.sh);
            if (Charging && a == shotgun && heatMat)
            {
                heatMat.SetFloat("_Heat", BarrelHeat);
                heatMat.SetVector("_Hand", HandTint);
                heatMat.SetVector("_Frame", new Vector4(uv.x, uv.yMax, uv.width, uv.height));
                Graphics.DrawTexture(r, t, uv, 0, 0, 0, 0, heatMat);
            }
            else Graphics.DrawTexture(r, t, uv, 0, 0, 0, 0, HandPaint);
        }
        // Eldeki silah bulunduğu yerin ışığını ve rengini alır. Zemin katta hep beyaz.
        internal Color HandTint=Color.white;
        internal Color HandPaint=>new Color(.5f*HandTint.r,.5f*HandTint.g,.5f*HandTint.b,.5f);      // .5 nötr

        int weaponFrame=-1;
        bool cameraPass;
        void DrawForeground()
        {
                if(PortGame.Instance && PortGame.Instance.ground && (PortGame.Instance.ground.InPod || PortGame.Instance.ground.LeavingPod))return;
                fx.DrawBehind();
                if (currentState == State.PISTOL) DrawPistol();
                if (currentState == State.EMPTY_HANDS) DrawWeapon(hands, sHands, tHands);
                if (currentState == State.SHOTGUN) DrawWeapon(shotgun, sShotgun, tShotgun);
                if (currentState == State.RIFLE) DrawWeapon(rifle, sRifle, tRifle);
                if (currentState == State.LAUNCHER) DrawLauncher();
                fx.DrawFront();
        }

        // The camera pass runs outside IMGUI. Rotate casings and arcs in pixel space.
        internal Matrix4x4 StartRotation(float degrees,Vector2 pivot)
        {
            if(cameraPass){
                GL.PushMatrix();
                var p=new Vector3(pivot.x,pivot.y,0);
                GL.MultMatrix(Matrix4x4.Translate(p)*Matrix4x4.Rotate(Quaternion.Euler(0,0,degrees))*Matrix4x4.Translate(-p));
                return Matrix4x4.identity;
            }
            var previous=GUI.matrix;
            GUIUtility.RotateAroundPivot(degrees,pivot);
            return previous;
        }
        internal void EndRotation(Matrix4x4 previous)
        {
            if(cameraPass)GL.PopMatrix();
            else GUI.matrix=previous;
        }
        void ArcStrip(Rect rect,Color color)
        {
            if(cameraPass)Graphics.DrawTexture(rect,Texture2D.whiteTexture,new Rect(0,0,1,1),0,0,0,0,color);
            else Fill(rect,color);
        }
        public void RenderForeground(RenderTexture frame)
        {
            var previous=RenderTexture.active;
            RenderTexture.active=frame;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0,Screen.width,Screen.height,0);
            cameraPass=true;
            try{
                DrawForeground();
                weaponFrame=Time.frameCount;
            }finally{
                cameraPass=false;
                GL.PopMatrix();
                RenderTexture.active=previous;
            }
        }

        GUIStyle label, big;
        void OnGUI() => DrawCombat();

        public void DrawCombat()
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
                if (!HelmetHud.Active) Box(new Rect(20 * s + CanvasLeft, 975 * s, 175 * s, 107 * s), new Color(0.2833841f, 0.70454514f, 0.28316227f), "HP: " + (int)currentHealth);
                if (!HelmetHud.Active) Box(new Rect(208 * s + CanvasLeft, 975 * s, 177 * s, 107 * s), new Color(0f, 0.63832706f, 0.94489855f), "ARMOR: " + (int)currentArmor);
                if (PortGame.Instance != null && !HelmetHud.Active) PortGame.Instance.DrawMessages(s);
                if(weaponFrame!=Time.frameCount)DrawForeground();
                // artı işareti
                float cx = Screen.width * 0.5f, cy = Screen.height * 0.5f;
                if (!HelmetHud.Active) Fill(new Rect(cx - 1 * s, cy - 6 * s, 2 * s, 12 * s), Color.red);
                if (!HelmetHud.Active) Fill(new Rect(cx - 6 * s, cy - 1 * s, 12 * s, 2 * s), Color.red);
                if (damageFlash > 0f) Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(1, 0, 0, damageFlash));
            }
            if (HelmetHud.Active) HelmetHud.Instance.DrawVisor();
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
            float y = cy - 10 * s;
            if (GroundWalk.HasSave)
            {
                if (GUI.Button(new Rect(cx - w / 2, y, w, h), "KAYITTAN DEVAM ET", bs) || Input.GetKey(KeyCode.Return)) { Restart(true); return; }
                y += h + 12 * s;
            }
            if (GUI.Button(new Rect(cx - w / 2, y, w, h), GroundWalk.HasSave ? "ANA MENÜ" : "YENİDEN BAŞLA", bs)) Restart();
            y += h + 12 * s;
            if (GUI.Button(new Rect(cx - w / 2, y, w, h), "ÇIKIŞ", bs)) Application.Quit();
        }
    }
}

