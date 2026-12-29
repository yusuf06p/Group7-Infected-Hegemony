using System.Collections;
using UnityEngine;
using System.IO;
using Hegemony.Port;

public partial class GroundWalk : MonoBehaviour {
    public Camera eye,plan;
    public SecurityLobby lobby;
    public Dormitory dorm;
    public Renderer[] roofs;
    public BoxCollider[] doors;
    public Transform bridge,seal;
    public Transform[] markers,rooms;
    public PortPlayer player;
    public bool MapOpen {get;private set;}
    AudioSource mapSound;
    float openedAt;
    public float MapReveal => MapOpen ? Mathf.Clamp01((Time.unscaledTime-openedAt)/.26f) : 1f;
    void ShowPlan(bool open){
        MapOpen=open;
        if(!open){
            if(mapSound)mapSound.Stop();
            return;
        }
        openedAt=Time.unscaledTime;
        if(!mapSound){
            mapSound=gameObject.AddComponent<AudioSource>();
            mapSound.playOnAwake=false;
            mapSound.spatialBlend=0;
            mapSound.volume=.54f;
            mapSound.clip=Resources.Load<AudioClip>("Port/snd/VisorMapOpen");
        }
        if(mapSound.clip)mapSound.Play();
    }
    public bool CombatBlocked => liftMoving || page!=Page.Closed || InPod || GuardLog || DeckNote!=null || overhead || MapOpen || testing || player.IsDead ||
        Cursor.lockState!=CursorLockMode.Locked || (dorm && dorm.reading!=0) || (lobby && lobby.reading);
    PortGame encounter;

    bool overhead,locked,testing;
    public bool ShowMarkers=>overhead;
    Vector3 closed;
    float pitch;
    readonly System.Collections.Generic.List<Transform> sockets = new System.Collections.Generic.List<Transform>();
    RouteArt routeArt;
    public RouteArt Art => routeArt;
    public readonly System.Collections.Generic.List<Rect> floorPlan = new System.Collections.Generic.List<Rect>();
    public bool MapTaken => routeArt && routeArt.MapTaken && !floorEnded;     // zemin planı üst katta gösterilmez
    void Start(){
        ExpandQuarantine();
        routeArt=gameObject.AddComponent<RouteArt>();
        routeArt.Setup(this);
        foreach(var t in FindObjectsByType<Transform>(FindObjectsSortMode.None)){
            if(t.name!="Zemin" || t.localScale.y>.35f || t.position.y<-.5f)continue;
            var scale=t.lossyScale;
            floorPlan.Add(new Rect(t.position.x-scale.x*.5f,t.position.z-scale.z*.5f,scale.x,scale.z));
        }
        foreach (var root in gameObject.scene.GetRootGameObjects())
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == "Priz") RegisterLegacySocket(child);
        player.body.height=1.8f;player.body.center=Vector3.zero;
        eye.transform.localPosition=Vector3.up*.77f;
        closed=seal.position;
        seal.position+=Vector3.up*4.65f;
        Focus(true);
        SetupCombat();
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--zemin-prova")<0)StartYard();
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--zemin-prova")>=0) StartCoroutine(Test());
    }
    // Extend south so the office, maintenance doorway and atrium keep their coordinates.
    void ExpandQuarantine(){
        var zone=FindAnyObjectByType<DeconZone>();
        if(!zone)return;
        var south=Vector3.back*8;
        foreach(var root in gameObject.scene.GetRootGameObjects()){
            if(root.name.StartsWith("R00 ") || root.name.StartsWith("R01 ")){
                root.transform.position+=south;
                continue;
            }
            if(root.name=="R02  Karantina"){
                foreach(Transform t in root.transform){
                    t.position=new Vector3(-2,t.name=="Tavan"?6.1f:-.125f,20);
                    t.localScale=new Vector3(8,t.localScale.y,40);
                }
            }
            if(root.name!="Duvarlar" && root.name!="Donanım")continue;
            foreach(Transform t in root.transform){
                var p=t.position;var s=t.localScale;
                if(p.z<=0 || (p.z==4 && Mathf.Abs(p.x)<=6) || (p.z==8 && p.x<=4)){
                    t.position+=south;
                    if(p.z==8 && p.x< -3){
                        t.position=new Vector3(-5.99f,3,0);
                        t.localScale=new Vector3(.02f,6,.5f);
                    }
                    if(p.z==8 && t.name=="Tavan"){
                        t.position=new Vector3(-2,5.25f,0);t.localScale=new Vector3(8,1.5f,.5f);
                    }
                    continue;
                }
                if(p.z==40 && p.x< -8 && s.x>10 && s.y==14){
                    t.position=new Vector3(-10,7,40);t.localScale=new Vector3(8,14,.5f);
                }else if(p.z==40 && t.name=="Tavan" && p.x<0){
                    t.position=new Vector3(-2,9.25f,40);t.localScale=new Vector3(8,9.5f,.5f);
                }else if(Mathf.Abs(p.x+3.4f)<.01f && p.z==24){
                    t.position=new Vector3(-6,3,20);t.localScale=new Vector3(.5f,6,40);
                }else if(p.x==2 && p.z==15 && s.z==14){
                    t.position=new Vector3(2,3,11);t.localScale=new Vector3(.5f,6,22);
                }else if(p.x==2 && p.z==32 && s.z==16){
                    t.position=new Vector3(2,3,32);t.localScale=new Vector3(.5f,6,16);
                }else if(p.x==2 && p.z==23 && t.name=="Tavan"){
                    t.position=new Vector3(2,4.5f,23);t.localScale=new Vector3(.5f,3,2);
                }else if(p.z>=8 && p.z<40 && p.x<2 && p.x>-3.4f){
                    t.position=new Vector3(-2+(p.x+.7f)*8/5.4f,p.y*1.5f,p.z);
                    t.localScale=Vector3.Scale(s,new Vector3(8/5.4f,1.5f,1));
                }
            }
        }
        foreach(var door in doors){
            if(door.name=="Giriş")door.transform.position+=south;
            if(door.name=="Mühür" || door.name=="Yeşil"){
                door.transform.position=new Vector3(-2,2.25f,door.name=="Yeşil"?40:0);
                door.transform.localScale=new Vector3(8,4.5f,.5f);
            }
        }
        foreach(var r in rooms){
            if(r.name.StartsWith("R0 ") || r.name.StartsWith("R1 "))r.position+=south;
            if(r.name.StartsWith("R2 "))r.position=new Vector3(-2,r.position.y,20);
        }
        zone.transform.position=new Vector3(-2,0,0);
        zone.transform.localScale=new Vector3(2,1.5f,1);
        foreach(Transform part in zone.structure){
            if(part.name=="Sektör 1" || part.name=="Sektör 2"){
                var copy=Instantiate(part,zone.structure,false);
                copy.name=part.name+" • Giriş";
                copy.localPosition+=south;
            }else if(part.name=="Module0" || part.name=="Module1" || part.name=="Module2"){
                // Continuous floor strips span z=8..40 in the source mesh.
                part.localScale=new Vector3(1,1,1.25f);
                part.localPosition=Vector3.back*10;
            }else if(part.name=="Dezenfeksiyon 10" || part==zone.arches[0].transform){
                part.localPosition+=south;
            }
        }
        Warp(transform.position+south);
        Physics.SyncTransforms();
        PortFX.BindSurfaces();
    }
    float SealThreshold=>closed.z+4f;
    enum Stage { Approach, Sealed, Blackout, Warning, Leap, Contact, Listen, Vision, Return, Wave, Breach, Lobby, Dorm, Archive, Service, Office, Card, Hall }
    Stage phase;
    float elapsed, radarLeft, radarAge, dormDelay=-1, breachTime=-1;
    bool atArchive,entryPassed,secondPing, guardPosted, cardTaken, powerRestored;
    public bool NightVision {get;private set;}
    public bool Blackout => phase>=Stage.Blackout && phase<Stage.Hall;
    public bool CardTaken => cardTaken;
    public bool RadarActive => radarLeft>0;
    public bool ManyContacts => secondPing;
    public float RadarClock => radarAge;
    public bool PowerRestored => powerRestored;
    Transform maintenance,greenGate;
    AudioClip ventBreak,doorBash,doorBreak,chainSnap,chainDrop,steelHit, scrape, ping, outage,nightOn,nightOff;
    AudioSource radarTone;
    int passedVents,ambushIndex;
    float nextAmbush,launchAt=-1;
    bool doorStruck;
    public float CorridorDim => phase==Stage.Sealed ? .31f*Mathf.SmoothStep(0,1,(elapsed-1.55f)/2.6f) : 0;
    public float RadarReveal => Mathf.SmoothStep(0,1,Mathf.Min(radarAge/.43f,radarLeft/.32f));
    public bool WaitForVision => phase==Stage.Vision;
    public bool VisionPrompt => WaitForVision && elapsed>.95f;
    public float RadarPeriod => secondPing?.72f:1.65f;
    public float SpeedLimit {
        get {
            if(phase==Stage.Approach && transform.position.z>-8)return 3.15f;
            if(phase==Stage.Sealed)return Mathf.Lerp(2.05f,3.15f,Mathf.SmoothStep(0,1,(elapsed-3.4f)/2));
            if(phase==Stage.Blackout || phase==Stage.Warning)return 3.15f;
            return float.PositiveInfinity;
        }
    }
    bool visionOff;      // koridordan çıkınca kapatmayı hatırlatır
    void ToggleVision(){
        visionOff=false;
        NightVision=!NightVision;
        Cue(NightVision?nightOn:nightOff,transform.position,.65f);
    }
    readonly System.Collections.Generic.List<PortCreature> hostiles=new System.Collections.Generic.List<PortCreature>();
    // Each ceiling duct has one warning on entry and its own shadow on the way back.
    void DuctSound(int index,bool returning){
        float z=routeArt.ventCenters[index];
        float side=(index%2==0?1:-1)*(returning?-1:1);
        float x=Mathf.Clamp(transform.position.x,-4.2f,.2f);
        Cue(scrape,new Vector3(x,4.23f,z),.72f);
        Cue(steelHit,new Vector3(-2+side*2.92f,3.6f,z),.55f,.32f);
        Cue(rattles[index%2],new Vector3(-2-side*2.8f,3.8f,z),.56f,.74f);
    }
    void ReturnAmbush(float z){
        int index=routeArt.ventCenters.Length-1-ambushIndex;
        if(index<0)return;
        float vent=routeArt.ventCenters[index];
        if(launchAt<0){
            if(elapsed<nextAmbush || z>vent+(index==0?3.6f:7.5f))return;
            routeArt.Shadow(index,index%2==0?-1:1);
            DuctSound(index,true);
            if(index==4 || index==2){
                float wall=index==4?28.6f:18.6f;
                routeArt.BreakVent(wall);
                Cue(ventBreak,new Vector3(-4.55f,2.7f,wall),.95f);
            }
            launchAt=elapsed+((index==4 || index==2)?.72f:1.1f);
            return;
        }
        if(elapsed<launchAt)return;
        if(index==4 || index==2){
            float wall=index==4?28.6f:18.6f;
            SpawnVisitor(-4.08f,2.14f,wall);
            Cue(doorBash,new Vector3(-3,.1f,wall),.6f);
        }else{
            SpawnVisitor(index==1?-3.55f:.15f,3.85f,vent+.68f);
            Cue(ventBreak,new Vector3(index==1?-3.55f:.15f,3.85f,vent+.68f),.85f);
        }
        ambushIndex++;launchAt=-1;nextAmbush=elapsed+1.42f;
    }
    AudioSource pressure;
    readonly AudioClip[] rattles=new AudioClip[3];
    AudioClip strike;
    float nextRattle;
    int rattleIndex;
    Vector3 perch;
    bool ambushReady;
    AudioSource Loop(string file){
        var track=gameObject.AddComponent<AudioSource>();
        track.clip=Resources.Load<AudioClip>("Port/snd/"+file);
        track.playOnAwake=false;track.loop=true;track.volume=0;
        track.spatialBlend=0;
        return track;
    }
    void ScoreSetup(){
        pressure=Loop("QPressure");
        strike=Resources.Load<AudioClip>("Port/snd/QStrike");
        for(int i=0;i<3;i++)rattles[i]=Resources.Load<AudioClip>("Port/snd/QRattle"+i);
    }
    void LateUpdate(){
        SyncPodAudio();
        if(!pressure)return;
        bool muted=player.IsDead || CombatBlocked;
        float tension=0;
        if(phase==Stage.Sealed){
            float progress=Mathf.InverseLerp(SealThreshold,34,transform.position.z);
            pressure.pitch=Mathf.Lerp(.95f,1.042f,progress);
            tension=Mathf.Lerp(.105f,.235f,progress)*Mathf.SmoothStep(0,1,(elapsed-1.55f)/2.6f);
        }
        if(phase==Stage.Blackout || phase==Stage.Warning || (phase==Stage.Leap && elapsed<.26f))tension=.235f;
        Mix(pressure,muted?0:tension,phase==Stage.Leap?1.4f:.23f);
    }
    static void Mix(AudioSource track,float target,float speed){
        if(target>0 && !track.isPlaying)track.Play();
        track.volume=Mathf.MoveTowards(track.volume,target,speed*Time.unscaledDeltaTime);
        if(track.volume<=0 && track.isPlaying)track.Stop();
    }
    void Behind(float distance,float lateral,float volume){
        var head=eye.transform;
        Vector3 location=head.position-transform.forward*distance+transform.right*lateral+Vector3.up*(distance*.28f);
        var sound=new GameObject("Kanal / adım").AddComponent<AudioSource>();
        sound.transform.position=location;
        sound.clip=rattles[distance<.5f?2:rattleIndex++%2];
        sound.spatialBlend=1;sound.minDistance=2.2f;sound.maxDistance=19;
        sound.rolloffMode=AudioRolloffMode.Linear;sound.dopplerLevel=0;
        sound.volume=volume;
        sound.pitch=Mathf.Lerp(.92f,1.03f,Mathf.InverseLerp(9,0,distance));
        sound.Play();Destroy(sound.gameObject,sound.clip?sound.clip.length/sound.pitch+.1f:1.65f);
    }
    Vector3 AmbushPoint(Vector3 pos){
        float z=pos.z<6?pos.z+5.1f:pos.z-5.1f;
        return new Vector3(Mathf.Lerp(pos.x,-2,.48f),3.92f,routeArt.ClearVent(z));
    }
    void SignalAmbush(){
        ambushReady=true;
        var pos=transform.position;
        perch=AmbushPoint(pos);
        Behind(.33f,.105f,.98f);
        Cue(steelHit,perch,.48f);
    }
    void TurnView(float dx,float dy){
        float gain=1.72f*sensitivity/100f;
        transform.Rotate(0,dx*gain,0);
        pitch=Mathf.Clamp(pitch-dy*gain,-85,85);
    }
    void SetupCombat(){
        Shader.SetGlobalFloat("_DeckOn",0);
        ScoreSetup();
        encounter=gameObject.AddComponent<PortGame>();
        encounter.ground=this;
        PortGame.FirstKillShown=true;
        PortGame.CorridorCenterX=-2f;
        PortGame.CorridorHalfWidth=4f;
        PortGame.CorridorMinZ=.3f;
        PortGame.CorridorMaxZ=39.7f;
        foreach(var d in doors){
            if(d.name=="Bakım")maintenance=d.transform;
            if(d.name=="Yeşil")greenGate=d.transform;
        }
        player.owned[3]=false;
        player.ammo[3]=0;
        player.ChangeState(PortPlayer.State.SHOTGUN);
        var visor=eye.GetComponent<VisorNight>();
        if(!visor)visor=eye.gameObject.AddComponent<VisorNight>();
        visor.walk=this;
        visor.runner=player;
        AudioClip Broken(string file){var c=Resources.Load<AudioClip>("Port/snd/"+file);if(!c)c=Resources.Load<AudioClip>("Port/snd/SheetBurst");if(c)c.LoadAudioData();return c;}
        ventBreak=Broken("VentBreak");doorBash=Broken("DoorBash");doorBreak=Broken("DoorBreak");
        chainSnap=Broken("ChainSnap");chainDrop=Broken("ChainDrop");
        steelHit=Resources.Load<AudioClip>("Port/snd/DuctImpact");
        scrape=Resources.Load<AudioClip>("Port/snd/DuctFlex");
        ping=Resources.Load<AudioClip>("Port/snd/DataScan");
        outage=Resources.Load<AudioClip>("Port/snd/GridCollapse");
        nightOn=Resources.Load<AudioClip>("Port/snd/NightEngage");
        nightOff=Resources.Load<AudioClip>("Port/snd/NightRelease");
        radarTone=gameObject.AddComponent<AudioSource>();
        radarTone.playOnAwake=false;radarTone.spatialBlend=0;
        radarTone.clip=Resources.Load<AudioClip>("Port/snd/player_Beep");
        radarTone.volume=.52f;
        Goal(Stage.Approach,"Tesise gir");
    }
    void Goal(Stage next,string title){
        phase=next;elapsed=0;
        HelmetHud.SetObjectiveSilent(title);
    }
    void Cue(AudioClip clip,Vector3 at,float gain=.8f,float delay=0){
        if(!clip)return;
        var a=new GameObject(clip.name).AddComponent<AudioSource>();
        a.transform.position=at;a.clip=clip;a.volume=gain;
        a.spatialBlend=(clip==sendSignal || clip==receiveSignal || clip==strike || clip==ping || clip==nightOn || clip==nightOff || clip==outage)?0:.9f;a.minDistance=4;a.maxDistance=20;
        // Kırılma sesleri koridorun öbür ucundan da duyulur, müziğin altında kalmaz.
        if(clip==ventBreak || clip==doorBreak || clip==doorBash || clip==chainSnap || clip==chainDrop){a.spatialBlend=.72f;a.minDistance=9;a.maxDistance=48;a.priority=20;}
        a.rolloffMode=AudioRolloffMode.Linear;a.dopplerLevel=0;
        a.PlayDelayed(delay);Destroy(a.gameObject,delay+clip.length+.2f);
    }
    void Radar(bool many){
        radarLeft=many?7.1f:4.95f;radarAge=0;secondPing=many;
        radarTone.Play();
    }
    void SpawnVisitor(float x,float y,float z,bool leap=true){
        var pos=new Vector3(x,y,z);
        var go=new GameObject("Pusu");
        go.transform.position=pos;
        var c=go.AddComponent<PortCreature>();
        c.spawnOnStart=false;
        c.SpawnAtPosition(pos);
        if(leap)c.DropAtPlayer(player);
        hostiles.Add(c);
    }
    // Arşiv nöbetçileri oyuncu koğuşa girerken yerleşir: oyuncu arşive vardığında zaten oradadırlar,
    // görüş hattına girince (WAKE_DISTANCE + görüş kontrolü) uyanırlar. Gözün önünde belirmezler.
    bool archiveGuardsPosted;
    void PostArchiveGuards(){
        if(archiveGuardsPosted)return;
        archiveGuardsPosted=true;
        var cap=PortData.Root.soldier.cap;
        float floor=-cap.y+cap.height*.5f;
        // One clear sightline along the main aisle and two flanking shelf aisles.
        foreach(var point in new[]{new Vector3(26.6f,floor,10),new Vector3(21.5f,floor,7.55f),new Vector3(24.5f,floor,12.55f)}){
            var guard=new GameObject("Arşiv nöbetçisi");
            guard.transform.position=point;
            var soldier=guard.AddComponent<PortSoldier>();
            if(shotgunnerPreview && point.x<25)soldier.ArmShotgun();
        }
    }
    void PostGuard(){
        guardPosted=true;
        var cap=PortData.Root.soldier.cap;
        var go=new GameObject("Servis nöbetçisi");
        go.transform.position=new Vector3(25.35f,-cap.y+cap.height*.5f,25);
        var soldier=go.AddComponent<PortSoldier>();
        if(shotgunnerPreview)soldier.ArmShotgun();
    }
    void RestorePower(){
        powerRestored=true;
        if(phase<Stage.Service)Goal(Stage.Service,"Servis yolundan amirliğe gir");
        Cue(ping,transform.position,.6f);
        HelmetHud.Notice("Güç bağlantısı kuruldu");
        if(!guardPosted)PostGuard();
    }
    void SkipCorridor(){
        if(phase>=Stage.Lobby)return;
        foreach(var c in hostiles)if(c)Destroy(c.gameObject);
        hostiles.Clear();
        locked=true;seal.position=closed;
        maintenance.gameObject.SetActive(false);
        encounter.StartCombat();
        NightVision=false;radarLeft=0;radarTone.Stop();
        Goal(Stage.Lobby,"Amirliğe ulaş ve Seviye 1 kartını bul");
    }
    // Koridor olayı harita alınmadan başlamaz. Oyuncu panelin biraz ilerisine kadar gidebilir.
    const float MapGate=8.4f;
    bool mapLearned;
    float nextMapNote;
    internal bool NeedsMap => phase==Stage.Approach && outside==Outside.Done && routeArt && !MapTaken && transform.position.z>-8;
    internal bool MapLesson => MapOpen && phase==Stage.Approach && !mapLearned;
    void TickOpening(Vector3 pos){
        float dt=Time.deltaTime,prev=elapsed;
        elapsed+=dt;
        if(phase>=Stage.Return && Input.GetKeyDown(KeyCode.N))ToggleVision();
        if(radarLeft>0){
            radarLeft-=dt;
            if(radarLeft<=0)radarTone.Stop();
            float period=RadarPeriod;
            if(radarLeft>0 && Mathf.FloorToInt(radarAge/period)!=Mathf.FloorToInt((radarAge+dt)/period))radarTone.Play();
            radarAge+=dt;
        }
        if(breachTime>=0 && breachTime<1){
            breachTime+=dt;
            routeArt.BreakPanels(Mathf.Clamp01(breachTime));
        }
        if(phase==Stage.Approach && pos.z>-8 && !entryPassed){
            entryPassed=true;
            HelmetHud.SetObjectiveSilent(NeedsMap?"Duvardaki kat planını vizöre aktar":"Karantina koridoruna gir");
        }
        if(phase==Stage.Approach && routeArt && !mapLearned){
            // Harita alınıp kapatılınca kapı kapanır ve koridor başlar.
            if(MapTaken && !MapOpen){
                mapLearned=true;
                HelmetHud.SetObjectiveSilent("Karantina koridoruna gir");
                HelmetHud.Notice("[ TAB ]   Harita her zaman burada",3.2f);
            }else if(pos.z>MapGate+6){
                mapLearned=true;      // kayıt noktasından ileride başlandı
            }else if(pos.z>MapGate){
                player.body.enabled=false;
                transform.position=new Vector3(pos.x,pos.y,MapGate-.05f);
                player.body.enabled=true;
                player.velocity=new Vector3(player.velocity.x,player.velocity.y,0);
                if(Time.time>=nextMapNote){nextMapNote=Time.time+2.5f;HelmetHud.Notice("Önce duvardaki kat planını al",2.2f);}
            }
            return;
        }
        if(phase==Stage.Approach && pos.z>SealThreshold){
            locked=true;seal.position=closed;
            encounter.StartCombat();
            Cue(steelHit,closed,.7f);
            Goal(Stage.Sealed,"Ana hal kapısına ilerle");
            nextRattle=2.75f;
            return;
        }
        if(phase==Stage.Sealed){
            if(prev<.92f && elapsed>=.92f)Radar(false);
            if(elapsed>=1.55f && passedVents<routeArt.ventCenters.Length &&
               (passedVents==0 || pos.z>=routeArt.ventCenters[passedVents]-.7f)){
                DuctSound(passedVents++,false);
            }
            if(elapsed>=nextRattle){
                float k=Mathf.InverseLerp(SealThreshold,34,pos.z);
                Behind(Mathf.Lerp(6.5f,1.8f,k),rattleIndex%2==0?-1.3f:1.1f,.42f+.4f*k);   // giggle: ilerledikçe enseye yaklaşır
                nextRattle=elapsed+Mathf.Lerp(2.1f,1.15f,k);
            }
            if(pos.z>=33.8f){
                radarLeft=0;
                radarTone.Stop();
                Goal(Stage.Blackout,"");
                Cue(outage,pos,.87f);
                HelmetHud.Hit(.13f);
            }
        }else if(phase==Stage.Blackout && elapsed>=.8f){
            Goal(Stage.Warning,"Seviye 1 giriş kartını bul");
            HelmetHud.Notice("Ana hal kilitli   /   Seviye 1",2.1f);
        }else if(phase==Stage.Warning){
            if(prev<.38f && elapsed>=.38f)Behind(5.4f,-1,.52f);
            if(prev<1.22f && elapsed>=1.22f)Behind(2.5f,.8f,.68f);
            if(prev<1.85f && elapsed>=1.85f)Behind(.96f,.29f,.83f);
            if(!ambushReady && elapsed>=2.5f)SignalAmbush();
            if(ambushReady){
                var sight=perch-eye.transform.position;
                if(sight.magnitude>9 || Mathf.Abs(sight.z)<1.8f){
                    perch=AmbushPoint(pos);
                    sight=perch-eye.transform.position;
                }
                if(Vector3.Dot(eye.transform.forward,sight.normalized)>.63f){
                    var go=new GameObject("Tavan pususu");
                    go.transform.position=perch;
                    var c=go.AddComponent<PortCreature>();
                    c.spawnOnStart=false;
                    c.WaitAbove(perch);
                    hostiles.Add(c);
                    Goal(Stage.Leap,"");
                }
            }
        }else if(phase==Stage.Leap){
            if(prev<.26f && elapsed>=.26f){
                var creature=hostiles[0];
                if(creature && !creature.IsCorpse){
                    creature.DropAtPlayer(player,true);
                    Cue(strike,pos,.64f);
                    Cue(ventBreak,creature.transform.position,.9f);
                }
            }
            if(elapsed>=.94f){
                if(hostiles[0] && !hostiles[0].IsCorpse)Cue(steelHit,hostiles[0].transform.position,.37f);
                Goal(Stage.Contact,"");
            }
        }else if(phase==Stage.Contact){
            if(!hostiles.Exists(c=>c && !c.IsCorpse))Goal(Stage.Listen,"");
        }else if(phase==Stage.Listen){
            if(elapsed>1.75f){
                Cue(scrape,new Vector3(-3,4.8f,pos.z-4),.79f);
                Radar(true);
                Goal(Stage.Vision,"");
            }
        }else if(phase==Stage.Vision){
            if(Input.GetKeyDown(KeyCode.N)){
                ToggleVision();
                radarLeft=Mathf.Max(radarLeft,5.6f);
                Goal(Stage.Return,"Başka bir çıkış bul  /  Seviye 1 kartını ara");
            }
        }else if(phase==Stage.Return){
            if(elapsed>.75f){
                Goal(Stage.Wave,"Giriş hattını kontrol et");
            }
        }else if(phase==Stage.Wave){
            ReturnAmbush(pos.z);
            if(ambushIndex==routeArt.ventCenters.Length && !hostiles.Exists(c=>c && !c.IsCorpse)){
                Goal(Stage.Breach,"Bakım kapısındaki sesi araştır");
                Cue(scrape,maintenance.position);
                Cue(doorBash,maintenance.position,.8f,.54f);
            }
        }else if(phase==Stage.Breach){
            Vector3 toDoor=maintenance.position-eye.transform.position;
            if(!doorStruck && toDoor.magnitude<9.5f &&
               (Vector3.Dot(eye.transform.forward,toDoor.normalized)>.55f || toDoor.magnitude<5 || elapsed>6)){
                doorStruck=true;elapsed=0;
                Cue(doorBash,maintenance.position,.95f);
                Cue(doorBash,maintenance.position,.9f,.52f);
            }
            if(!doorStruck || elapsed<1.1f)return;
            Cue(doorBreak,maintenance.position,1);
            maintenance.gameObject.SetActive(false);
            breachTime=0;
            routeArt.BreakPanels(0);
            SpawnVisitor(2.95f,.12f,23,false);
            Goal(Stage.Lobby,"Güvenlikten Seviye 1 kartına ulaş");
            HelmetHud.Notice("Açılan yoldan ilerle",3.2f);
        }else if(phase==Stage.Lobby && pos.x>3.3f){
            if(NightVision){visionOff=true;HelmetHud.Notice("[ N ]   GECE GÖRÜŞÜNÜ KAPAT",4.5f);}
            radarLeft=0;
            Goal(Stage.Dorm,"Amirliğin girişini kontrol et");
        }
        if(phase>=Stage.Dorm && phase<Stage.Office){
            if(!powerRestored)PostArchiveGuards();
            if(phase==Stage.Dorm && pos.z<16.3f && pos.x>4)
                Goal(Stage.Archive,"Koğuştan arşive geç");
            if(dorm && dorm.triggered && dormDelay<0)dormDelay=0;
            if(dormDelay>=0 && dormDelay<3.3f){
                float start=dormDelay;dormDelay+=dt;
                // Kapak önce kopar, yaratık açılan delikten iner. İkincisi de aynı delikten gelir.
                if(start<2.05f && dormDelay>=2.05f){
                    routeArt.BreakHatch(2);
                    Cue(ventBreak,new Vector3(10.6f,3,10),.95f);
                }
                if(start<2.17f && dormDelay>=2.17f)SpawnVisitor(10.6f,2.07f,10);
                if(start<2.8f && dormDelay>=2.8f)Cue(scrape,new Vector3(10.6f,3,10),.6f);
                if(start<3.26f && dormDelay>=3.26f){
                    SpawnVisitor(10.6f,2.04f,10);
                }
            }
            if(phase==Stage.Archive && pos.x>18 && pos.z<16 && !powerRestored && !atArchive){
                atArchive=true;
                PostArchiveGuards();
                HelmetHud.SetObjectiveSilent("Tabancayla güç kapısının prizini çalıştır");
            }
            if(phase==Stage.Service && pos.x<23.8f && pos.z<28 && pos.z>18)
                Goal(Stage.Office,"Masadan Seviye 1 kartını al");
        }
        if(phase>=Stage.Office && !player.Owns(3) && OnWeapon(routeArt.RiflePickup)){
            player.GiveWeapon(PortPlayer.State.RIFLE,150);
            routeArt.TakeRifle();
        }
        if(phase==Stage.Card && pos.z>40.4f){
            Goal(Stage.Hall,"Ana hale gir");
        }
    }
    bool ByCard => !cardTaken && phase==Stage.Office && Vector3.Distance(transform.position,new Vector3(18,1,24))<2.25f;
    bool OnWeapon(Transform pickup){
        if(!pickup || !pickup.gameObject.activeInHierarchy)return false;
        Vector3 delta=pickup.position-transform.position;
        return Mathf.Abs(delta.y)<1.4f && delta.x*delta.x+delta.z*delta.z<1.12f*1.12f;
    }
    string GateHint(Transform door){
        if(ByCard)return "[ E ]   Seviye 1 kartını al";
        if(!door)return null;
        if(door==coldDoor)return chainBroken?"":"Zincire ateş et veya elektrik ver";
        if(door==workersPanel)return "";
        if(door==greenGate)return cardTaken?"[ E ]   Ana hal kapısını aç":"Seviye 1 kartı gerekli";
        if(door==maintenance)return "Bakım geçidi kilitli";
        if(door==seal)return "Karantina mührü etkin";
        if(door.name=="Sarı")return YellowHint(door);
        if(door.name=="Tören")return HallHint();
        if(door.name=="Kepenk")return shutterPowered?"Kepenk açılıyor":"Sevkiyat müdürlüğünden güç ver";
        if(door.name=="Güç")return "[ 1 ]   Tabancayı seç ve sağ tuşla hücreye elektrik ver";
        if(lobby && door==lobby.office && transform.position.x>14)return "[ E ]   Güvenliğe geçişi aç";
        return null;
    }
    bool OpeningUse(Transform door){
        if(ByCard){
            cardTaken=true;routeArt.TakeCard();
            Cue(ping,transform.position);
            HelmetHud.Notice("ERİŞİM   /   SEVİYE 1   YEŞİL");
            Goal(Stage.Card,"Güvenlikten yeşil kapıya dön");
            return true;
        }
        if(!door)return false;
        if(door==greenGate){
            if(!cardTaken){HelmetHud.Notice("Seviye 1 kartı gerekli");return true;}
            greenGate.gameObject.SetActive(false);
            Cue(steelHit,door.position,.52f);
            HelmetHud.Notice("Erişim onaylandı");
            return true;
        }
        if(door.name=="Sarı")return UseYellow(door);
        if(door.name=="Tören")return UseHall();
        if(door==maintenance || door==seal || door.name=="Kepenk" || door.name=="Güç")return true;
        if(lobby && door==lobby.office && transform.position.x>14){
            door.gameObject.SetActive(false);
            HelmetHud.Notice("Güvenlik geçidi açıldı");
            return true;
        }
        if(lobby && door==lobby.office && transform.position.x<14 && !cardTaken)
            HelmetHud.SetObjectiveSilent("Başka bir yol bul  /  Koğuşa geç");
        return false;
    }
    void Focus(bool state){
        Cursor.lockState=state?CursorLockMode.Locked:CursorLockMode.None;
        Cursor.visible=!state;
    }
    void Map(bool state){
        ShowPlan(false);
        overhead=state;
        foreach(var r in roofs) r.enabled=!state;
        eye.enabled=!state;plan.enabled=state;
        plan.transform.position=new Vector3(4,100,38);
        plan.orthographicSize=Mathf.Max(75,46/plan.aspect);
    }
    Transform Near(){
        Vector3 pos=transform.position;
        foreach(var d in doors){
            if(!d.gameObject.activeSelf || (d.transform==seal&&!locked))continue;
            if(Vector3.Distance(d.ClosestPoint(pos),pos)<2.2f)return d.transform;
        }
        return null;
    }
    Transform TargetSocket(float reach=ElectricReach){
        foreach(var socket in sockets){
            if(powerRestored && circuits[socket]==Circuit.Archive)continue;
            if((bootStarted || shutterPowered) && circuits[socket]==Circuit.Shutter)continue;
            Vector3 delta=socket.position-eye.transform.position;
            float forward=Vector3.Dot(delta,eye.transform.forward);
            float distance=delta.magnitude;
            if(forward<=0 || distance>reach || (delta-forward*eye.transform.forward).magnitude>.42f+.05f*distance)continue;
            if(!Physics.Raycast(eye.transform.position,delta.normalized,out var hit,delta.magnitude,PortPlayer.WorldMask,QueryTriggerInteraction.Ignore) || hit.transform==socket || (hit.point-socket.position).sqrMagnitude<.2f)
                return socket;
        }
        return null;
    }
    public void PowerSocket(ref Vector3 target){
        if(floorEnded){DeckElectric(ref target);return;}
        if(YardElectric(ref target))return;
        var socket=TargetSocket();
        if(!socket){
            if(TargetSocket(20))HelmetHud.Notice("BAĞLANTI UZAKTA   /   BİRAZ YAKLAŞ",1.6f);
            return;
        }
        target=socket.position;
        var circuit=circuits[socket];
        if(circuit==Circuit.Workers){OpenWorkersPanel();return;}
        if(circuit==Circuit.Lamps || circuit==Circuit.Motor){
            SetRefineryPower(circuit);
            return;
        }
        if(circuit==Circuit.Bridge || circuit==Circuit.Brake){
            FeedHoist(circuit);
            return;
        }
        if(circuit==Circuit.Archive && !powerRestored)RestorePower();
        if(circuit==Circuit.Shutter && dockDoor){
            if(dispatchPower)NextReport(0);else StartCoroutine(RaiseShutter());
            return;
        }
        string gate=circuit==Circuit.Archive?"Güç":"Kepenk";
        foreach(var door in doors)if(door.name==gate)door.gameObject.SetActive(false);
    }
    void Interact(){
        if(DispatchUse())return;
        if(AtRelease()){OpenWorkersPanel();return;}
        int record=AtBrochure()?11:ReadingOath()?6:AtOffering()?4:AtLockerNote()?10:RefineryRecord();
        if(record!=0 && dorm){dorm.ReadFacilityRecord(record);return;}
        if(routeArt && routeArt.UsePanel()){
            if(phase==Stage.Approach && HelmetHud.Active){player.CancelWindup();ShowPlan(true);}
            return;
        }
        var obj=Near();
        if(obj && (obj==coldDoor || obj==workersPanel))return;
        if(OpeningUse(obj))return;
        if(dorm && dorm.Use())return;
        if(lobby && lobby.Use(obj))return;
        if(obj)obj.gameObject.SetActive(false);
    }
    void Warp(Vector3 p){
        player.ResetFlight();
        player.body.enabled=false; transform.position=p;player.body.enabled=true;player.velocity=Vector3.zero;
    }
    void LobbyStart(){
        SkipYard(false);Map(false);Focus(true);SkipCorridor();
        foreach(var d in doors)if(d.name=="Bakım")d.gameObject.SetActive(false);
        Warp(new Vector3(3.28f,1,23));
        transform.rotation=Quaternion.Euler(0,74.6f,0);pitch=1;
        eye.transform.localRotation=Quaternion.Euler(pitch,0,0);
        locked=true;seal.position=closed;
    }
    void DormStart(){
        LobbyStart();
        Warp(new Vector3(7,1,15.31f));transform.rotation=Quaternion.Euler(0,157,0);
        pitch=4;eye.transform.localRotation=Quaternion.Euler(pitch,0,0);
    }
    void Update(){
        if(page!=Page.Closed){MenuInput();return;}
        if(testing || player.IsDead)return;
        TickSwitches(Time.deltaTime);
        if(overhead || Cursor.lockState!=CursorLockMode.Locked || (dorm && dorm.reading!=0) || (lobby && lobby.reading))
            player.CancelWindup();
        if(dorm && dorm.reading!=0){
            if(Input.GetKeyDown(KeyCode.E)||Input.GetKeyDown(KeyCode.Escape))dorm.Use();
            return;
        }
        if(lobby && lobby.reading){
            if(Input.GetKeyDown(KeyCode.E)||Input.GetKeyDown(KeyCode.Escape))lobby.Use(null);
            return;
        }
        if(floorEnded){
            if(DeckNote==null && Input.GetKeyDown(KeyCode.Escape)){OpenMenu(false);return;}
            if(Cursor.lockState!=CursorLockMode.Locked){if(Input.GetMouseButtonDown(0))Focus(true);return;}
            TickResearch();
            return;
        }
        if(GuardLog){
            if(Input.GetKeyDown(KeyCode.E)||Input.GetKeyDown(KeyCode.Escape)){
                GuardLog=false;
                To(Outside.Turrets,"Kulenin karşısındaki taret hattını incele");
            }
            return;
        }
        if(!InPod && !LeavingPod && (outside==Outside.Done || overhead) && Input.GetKeyDown(KeyCode.Tab)){
            if(overhead || !HelmetHud.Active)Map(!overhead);
            else ShowPlan(!MapOpen);
            player.CancelWindup();
            return;
        }
        if(MapOpen){
            if(Input.GetKeyDown(KeyCode.Escape))ShowPlan(false);
            return;
        }
        if(Input.GetKeyDown(KeyCode.Escape)){OpenMenu(false);return;}
        if(Input.GetMouseButtonDown(0) && Cursor.lockState!=CursorLockMode.Locked){Focus(true);return;}

        if(overhead||Cursor.lockState!=CursorLockMode.Locked)return;
        if(Starting){TickYard();return;}
        TurnView(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"));
        eye.transform.localRotation=Quaternion.Euler(pitch,0,0);
        if(InPod){TickYard();return;}
        if(LeavingPod){
            player.HandleMovement(Time.deltaTime,3.15f);
            TickYard();
            return;
        }
        player.TickCombat(this);
        if(shotgunnerPreview && !CombatBlocked)TickShotgunnerPreview();
        if(outside!=Outside.Done){
            if(transform.position.y< -5)Warp(new Vector3(-4,-1,-67));
            TickYard();return;
        }
        var p=transform.position;
        if(p.z< -32 && p.y< -5)Warp(new Vector3(-4,-1,-67));
        else if(p.x>22 && p.x<34 && p.z>=70 && p.z<=74){
            if(p.y< -1.95f)Warp(new Vector3(26,1,68));
        }
        else if(p.z>=-32 && p.y<-.65f)Warp(p.x>16?new Vector3(25,1,67):new Vector3(0,1,49));
        TickOpening(p);
        TickRefinery(p);
        TickColdDoor(Time.deltaTime);
        TickHoist(Time.deltaTime);
        TickWorkersPanel(Time.deltaTime);
        TickDispatch(p);
        TickWest(p);
        TickLoyalty(p);
        TickFloorEnd(p);
        TickRoute(p);
        TickArena(p);
        TickSave();
        if(Input.GetKeyDown(KeyCode.E))Interact();
    }
    public string VisorHint(){
        if(floorEnded)return DeckHint();
        if(overhead || WaitForVision)return null;
        if(outside!=Outside.Done)return YardHint();
        if(AtBrochure())return "[ E ]   Uyum Programı broşürü";
        if(ReadingOath())return "[ E ]   Sadakat yemini";
        if(AtArenaGate())return "İstila temizlenene kadar kilitli";
        string dispatch=DispatchHint();
        if(dispatch!=null)return dispatch;
        if(AtLockerNote())return "[ E ]   Genç işçinin notu";
        if(AtOffering())return "[ E ]   Katlanmış not";
        if(AtRelease())return "[ E ]   İç mandalı aç";
        string hoist=HoistHint();
        if(hoist!=null)return hoist;
        string refinery=RefineryHint();
        if(refinery!=null)return refinery;
        if(routeArt && routeArt.AtPanel)return MapTaken?"[ TAB ]   Zemin kat planı":"[ E ]   Kat planını vizöre aktar";
        if(player.currentState==PortPlayer.State.PISTOL && TargetSocket())
            return Loc.T("HUD_RMB")+"  /  "+Loc.T("HUD_ELECTRIC");
        int id=dorm?dorm.Near():0;
        if(id==1 && !ByCard)return "[ E ]   Amirin defteri";
        if(id==2)return "[ E ]   Gönderilmemiş mektup";
        if(id==7)return "[ E ]   NÖRA sağlık bildirimi";
        var near=Near();
        string gate=GateHint(near);if(gate!=null)return gate;
        string hint=lobby?lobby.Hint(near):null;
        if(hint==null && near)hint="[ E ]   "+near.name+" aç";
        if(hint==null && visionOff && NightVision)hint="[ N ]   Gece görüşünü kapat";
        return hint;
    }
    void OnGUI(){
        if(page!=Page.Closed){DrawMenu();return;}
        if(floorEnded){if(!liftMoving)player.DrawCombat();ResearchHud();return;}
        if(dorm && dorm.reading!=0)return;
        if(overhead) GUI.Box(new Rect(12,10,431,29),"KUZEY ↑     TAB   Geri");
        if(lobby && lobby.reading)return;
        if(!overhead)player.DrawCombat();
        if(MapOpen)return;
        if(!overhead && !HelmetHud.Active){
            var near=Near();
            string hint=lobby?lobby.Hint(near):null;
            if(hint==null && near)hint="[ E ]   "+near.name+" aç";
            if(hint!=null)GUI.Box(new Rect(Screen.width/2-126,Screen.height-82,252,32),hint);
        }
        var style=new GUIStyle(GUI.skin.box){alignment=TextAnchor.MiddleCenter,fontSize=overhead?Mathf.Clamp(Screen.height/70,10,17):14};
        var camera=overhead?plan:eye;
        if(ShowMarkers)foreach(var t in overhead?rooms:markers){
            var point=camera.WorldToScreenPoint(t.position+(overhead?Vector3.zero:Vector3.up*.76f));
            if(point.z<0 || (!overhead&&(point.z>14||Physics.Linecast(eye.transform.position,t.position))))continue;
            string title=overhead?t.name.Split(' ')[0]:t.name;
            float w=style.CalcSize(new GUIContent(title)).x+3;
            GUI.Box(new Rect(point.x-w/2,Screen.height-point.y-10,w,style.fontSize+5),title,style);
        }
        if(overhead){
            float step=Mathf.Min(29,(Screen.height-74)/20f);
            var legend=new GUIStyle(GUI.skin.label){fontSize=(int)Mathf.Clamp(step*.68f,10,17)};
            for(int i=0;i<rooms.Length;i++)GUI.Label(new Rect(20,52+i*step,170,step),rooms[i].name,legend);
            var p=plan.WorldToScreenPoint(transform.position);
            GUI.color=Color.cyan;GUI.DrawTexture(new Rect(p.x-4,Screen.height-p.y-4,8,8),Texture2D.whiteTexture);GUI.color=Color.white;
        }
    }
    IEnumerator Test(){
        Application.runInBackground=true;
        yield return new WaitForSeconds(.4f);
        ReviewShot.Save(eye,"Meydan");
        Map(true);ReviewShot.Save(plan,"Plan"); Map(false);
        Warp(new Vector3(0,1,-41));Physics.SyncTransforms();
        var gate=Near();Interact();
        bool ok=gate && !gate.gameObject.activeSelf;
        Warp(new Vector3(0,1,-31.66f));yield return new WaitForSeconds(.62f);
        ReviewShot.Save(eye,"R2-Sis");
        Warp(new Vector3(0,1,-28.7f));yield return new WaitForSeconds(.1f);
        ReviewShot.Save(eye,"R2-Giris");
        Warp(new Vector3(0,1,14));yield return new WaitForSeconds(1.7f);
        eye.transform.localRotation=Quaternion.Euler(-14,12,0);
        ReviewShot.Save(eye,"R2-Kablo");
        eye.transform.localRotation=Quaternion.identity;
        ReviewShot.Save(eye,"Karantina");
        ok &= locked;
        testing=true;Warp(new Vector3(0,1,21));eye.transform.localRotation=Quaternion.Euler(0,44,0);
        yield return null;ReviewShot.Save(eye,"R2-Bakim");
        Warp(new Vector3(0,1,36));eye.transform.localRotation=Quaternion.identity;
        yield return new WaitForSeconds(.72f);ReviewShot.Save(eye,"R2-Cikis");
        Warp(new Vector3(1,1,23));Physics.SyncTransforms();
        Interact();Physics.SyncTransforms();
        void LobbyShot(Vector3 pos,Vector3 at,string label){
            Warp(pos);eye.transform.LookAt(at);Physics.SyncTransforms();ReviewShot.Save(eye,label);
        }
        LobbyStart();yield return null;ReviewShot.Save(eye,"R3-Giris");
        LobbyShot(new Vector3(6.81f,1,21.54f),new Vector3(8.21f,1.87f,26.9f),"R3-Konsol");
        LobbyShot(new Vector3(8.85f,1,23.66f),new Vector3(7.71f,1.41f,18.3f),"R3-Kogus");
        LobbyShot(new Vector3(9.26f,1,22.19f),new Vector3(14,1.54f,23.64f),"R3-Ofis");
        Warp(new Vector3(8.33f,1,23.56f));Interact();bool read=lobby.reading && lobby.logged;Interact();
        Warp(new Vector3(12.31f,1,20));Interact();bool blocked=lobby.failed && lobby.office.gameObject.activeSelf;
        Warp(new Vector3(15.55f,1,20));Interact();bool opened=!lobby.office.gameObject.activeSelf;
        ok &= read && blocked && opened;
        Debug.Log("R3 TEST N8="+read+" kilit="+blocked+" kisayol="+opened);
        DormStart();yield return null;
        ReviewShot.Save(eye,"R5-Giris");
        LobbyShot(new Vector3(7.76f,1,12.47f),new Vector3(6.42f,.98f,13.24f),"R5-Mektup");
        Interact();bool letter=dorm.reading==2;Interact();
        LobbyShot(new Vector3(7.43f,1,10.03f),new Vector3(15,1.61f,10),"R5-Arsiv");
        yield return null;yield return null;
        LobbyShot(new Vector3(9.3f,1,8.51f),new Vector3(12.1f,1.7f,14),"R5-Ranza");
        LobbyShot(new Vector3(8.16f,1,8.85f),new Vector3(8.57f,1.62f,4.69f),"R5-Poster");
        LobbyShot(new Vector3(13.77f,1,6.49f),new Vector3(14.18f,1.82f,4.58f),"R5-Nora");
        Interact();bool health=dorm.reading==7;Interact();
        ok &= letter && health && dorm.triggered;
        Debug.Log("R5 TEST N2="+letter+" N7="+health+" T4="+dorm.triggered);
        Warp(new Vector3(23,1,68));Interact();
        ok &= CheckHoistSequence() && rooms.Length==20 && markers.Length==15;
        foreach(var d in doors)d.gameObject.SetActive(false);
        Physics.SyncTransforms();
        int[,] paths={{0,-4,0,15},{0,23,10,23},{7,21,7,10},{13,10,25,10},{25,10,25,30},{25,30,21,30},{21,30,21,21},{21,20,11,20},{0,36,0,43},{-20,56,-6,56},{-6,56,-6,50},{-6,50,7,50},{7,50,7,56},{7,56,26,56},{27,55,27,47},{27,47,25,47},{25,47,25,42},{27,55,27,65},{26,67,26,79},{26,79,27,79},{27,79,27,83},{32,67,38,67},{30,82,30,99},{-3,87,-19,87},{-19,87,-19,83},{-26,75,-33,75},{-23,71,-23,65},{-23,65,-21,65},{-21,65,-21,59},{0,63,0,72}};
        int total=paths.GetLength(0), passed=0;
        for(int j=0;j<total;j++){
            var start=new Vector3(paths[j,0],.91f,paths[j,1]);
            var goal=new Vector3(paths[j,2],.91f,paths[j,3]);
            var dir=(goal-start).normalized;
            Warp(start);
            for(int k=0;k<500 && Vector3.Dot(goal-transform.position,dir)>.14f;k++)
                player.body.Move((dir*7+Vector3.down*1.5f)/60f);
            if(Vector3.Dot(goal-transform.position,dir)<=.14f && transform.position.y>0)passed++;
            else Debug.LogWarning("ROTA "+j+" "+start+" -> "+goal+" konum "+transform.position);
        }
        Debug.Log("ROTA TEST "+passed+"/"+total);
        ok &= passed==total; 
        Debug.Log("ZEMIN TEST "+ok+" doors="+doors.Length);
        if(ok)UnityEngine.SceneManagement.SceneManager.LoadScene("KoridorTam");
        else Application.Quit(1);
    }
}








