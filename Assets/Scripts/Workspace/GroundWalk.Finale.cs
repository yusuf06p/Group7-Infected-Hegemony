using UnityEngine;
using Hegemony.Port;
using System.Collections.Generic;

public partial class GroundWalk
{
    internal Transform launcherPickup,launcherAmmo;
    internal void BindLauncher(){
        player.launcherShake=Kick;
        player.PrepareLauncher();
    }
    internal Renderer infestation;
    readonly List<IPortDamageable> wave=new List<IPortDamageable>();
    PortCreature spitter;
    int bossRage=1;
    BossScore score;
    bool depotDirected,finalStarted,finalCleared,bossReported,floorEnded;
    internal bool HasLauncher => player.Owns(4);
    bool DepotDoor(Transform t)=>t.position.x < -25;
    string YellowHint(Transform door){
        if(!yellowTaken)return "Seviye 2 sarı kart gerekli";
        if(!shutterPowered)return "Yedek hatta güç ver";
        if(DepotDoor(door))return "[ E ]   Patlayıcı deposunu aç";
        if(!HasLauncher)return "Sadakat salonundaki depodan bomba atarı al";
        return finalCleared?"[ E ]   Kat geçişini aç":"Ana haldeki istilayı temizle";
    }
    bool UseYellow(Transform door){
        if(!yellowTaken || !shutterPowered || (!DepotDoor(door) && !finalCleared)){
            HelmetHud.Notice(YellowHint(door));
            return true;
        }
        door.gameObject.SetActive(false);
        Cue(steelHit,door.position,.54f);
        HelmetHud.Notice("ERİŞİM   /   SARI");
        if(DepotDoor(door))HelmetHud.SetObjectiveSilent("Depoya gir ve bomba atarı al");
        else HelmetHud.SetObjectiveSilent("Geçiş platformuna gir");
        return true;
    }

    // Gözcü'nün çağrısı. Sayıyı boss belirler, yer ve tür rastgele, salonda en çok callCap düşman olur.
    // Tür karılmış desteden çekilir: on kartta 4 yaratık, 2 yerli, 2 asker, 2 pompalı. Aynı tür uzun süre üst üste gelmez.
    bool callTold;
    readonly List<int> callDeck=new List<int>();
    int CallKind(bool armed){
        int guns=0;
        foreach(var t in wave)if(t is PortSoldier)guns++;
        if(callDeck.Count==0)callDeck.AddRange(new[]{0,0,0,0,1,1,2,2,3,3});
        int k=Random.Range(0,callDeck.Count);
        // Salonda silahlı kalmadıysa destede duran silahlılardan biri öne alınır.
        if(armed && guns==0 && callDeck.Exists(c=>c>1))while(callDeck[k]<2)k=Random.Range(0,callDeck.Count);
        int kind=callDeck[k];
        // Aynı anda en çok üç silahlı: boss dövüşü siper savaşına dönmesin.
        if(kind>1 && guns>=3)return 0;
        callDeck.RemoveAt(k);
        return kind;
    }
    void Reinforce(int count){
        if(!callTold){callTold=true;HelmetHud.Notice("KÂHYA AI   /   Enfekte olan herkes onun emirlerine uyuyor.",3f);}
        wave.RemoveAll(t=>!(t as Component) || t.IsCorpse);
        count=Mathf.Min(count,Balance.Now.boss.callCap-wave.Count);
        var look=eye.transform.forward;
        for(int i=0,tries=0;i<count && tries<90;tries++){
            var p=new Vector3(Random.Range(-12f,12f),.12f,Random.Range(42.6f,65.4f));
            var d=p-transform.position;d.y=0;
            float edge=HallKitShaft.Half+.8f;
            if(d.magnitude<7 || (Mathf.Abs(p.x)<edge && Mathf.Abs(p.z-56)<edge))continue;
            // Mümkünse görüş alanının dışında doğar.
            if(tries<60 && Vector3.Dot(look,d.normalized)>.55f)continue;
            if(Physics.CheckCapsule(p+Vector3.up*.55f,p+Vector3.up*1.7f,.5f,~0,QueryTriggerInteraction.Ignore))continue;
            i++;
            int kind=CallKind(i==1);
            var go=new GameObject(kind==0?"E12 • Çağrılan yaratık":kind==1?"E12 • Çağrılan yerli":kind==2?"E12 • Çağrılan asker":"E12 • Çağrılan pompalı");
            if(kind>1){
                var cap=PortData.Root.soldier.cap;
                p.y=-cap.y+cap.height*.5f;
                go.transform.position=p;
                var soldier=go.AddComponent<PortSoldier>();
                if(kind==3)soldier.ArmShotgun();
                soldier.AlertFinal();
                wave.Add(soldier);
            }else{
                go.transform.position=p;
                var c=go.AddComponent<PortCreature>();
                c.spawnOnStart=false;
                c.SpawnAtPosition(p);
                if(kind==1)c.MakeWorker();
                wave.Add(c);
            }
            if(i==1)Cue(ventBreak,p+Vector3.up*3,.7f);
        }
    }

    void TickFloorEnd(Vector3 pos){
        if(floorEnded || !yellowTaken || !shutterPowered || StewardLine!=null)return;
        bool atrium=Mathf.Abs(pos.x)<13.64f && pos.z>40.3f && pos.z<67.7f && pos.y>-.3f;
        if(!HasLauncher){
            if(!depotDirected && (atrium || (pos.x< -16 && pos.z>66 && pos.z<84))){
                depotDirected=true;
                HelmetHud.SetObjectiveSilent(atrium?"Batıdaki yemekhaneden Sadakat Salonu’na geç, depodan bomba atarı al":"Batıdaki sarı kapıdan depoya gir ve bomba atarı al");
            }
            // Full-width pickup across the inner threshold, including a dash along either jamb.
            if(launcherPickup && pos.x< -30.55f && pos.x> -36 && pos.z>72 && pos.z<78){
                launcherPickup.gameObject.SetActive(false);
                player.GiveWeapon(PortPlayer.State.LAUNCHER,Balance.Now.launcher.ammo);
                Cue(receiveSignal,pos,.31f);
                HelmetHud.SetObjectiveSilent("Yemekhaneden ana hale dön");
            }
            return;
        }
        if(launcherAmmo && launcherAmmo.gameObject.activeSelf && player.Ammo(4)<player.MaxAmmo(4)
           && (pos-launcherAmmo.position).sqrMagnitude<2.25f){
            int count=Mathf.Min(3,player.MaxAmmo(4)-player.Ammo(4));
            player.AddAmmo(PortPlayer.State.LAUNCHER,count);
            launcherAmmo.gameObject.SetActive(false);
            Cue(receiveSignal,pos,.31f);
            HelmetHud.Notice("Bomba atar  +"+count);
        }
        if(!score)score=gameObject.AddComponent<BossScore>();     // müzik önceden yüklenir, boss çıkarken takılma olmaz
        if(!finalStarted){
            if(!atrium || Mathf.Abs(pos.x)>=11.8f || pos.z<=42.6f || pos.z>=65.6f)return;
            finalStarted=true;
            if(infestation)infestation.enabled=true;
            if(PortGame.Instance)PortGame.Instance.StartCombat();
            var body=new GameObject("E12 • Gözcü");
            body.transform.position=new Vector3(0,-4,56);
            spitter=body.AddComponent<PortCreature>();
            spitter.spawnOnStart=false;
            spitter.BeginWatcher(player,Kick,Reinforce);
            score.Begin(spitter,player);
            HelmetHud.SetObjectiveSilent("Gözcü’yü ve çağırdığı yaratıkları durdur");
        }
        if(finalCleared){
            if(Mathf.Abs(pos.x)<3.75f && pos.z>70.9f && pos.z<76){
                BeginResearch();
            }
            return;
        }
        if(spitter && !spitter.IsCorpse){
            spitter.TickWatcher(player,Time.deltaTime);
            // Kapılar kilitliyken erzak da biter: her öfke evresinde yeniden iner.
            if(spitter.Rage!=bossRage){bossRage=spitter.Rage;ArenaSupplies();}
            return;
        }
        if(spitter && !spitter.WatcherDown)return;
        if(!bossReported){
            bossReported=true;
            HelmetHud.Leader("Bekleneni yaptın.");
            HelmetHud.SetObjectiveSilent("Kalan yaratıkları temizle");
        }
        wave.RemoveAll(t=>!(t as Component) || t.IsCorpse);
        if(wave.Count>0)return;
        finalCleared=true;
        HelmetHud.SetObjectiveSilent("Kuzeydeki sarı kapıdan kat geçişine gir");
    }
}

namespace Hegemony.Port
{
    public partial class PortSoldier
    {
        internal void AlertFinal(){Wake(false);}
    }

    public partial class PortCreature
    {
        int phase=1;
        bool anchored; // Boss movement is driven by the encounter, not the regular creature AI.
        int fullHealth;
        Vector3 Rim(){
            var p=transform.position;
            p.y=.12f;
            return p;
        }
        // Tek vuruş evre atlatamaz: can önce eşikte durur, böylece üç evre de görülür.
        int Gate(int amount){
            var b=Balance.Now.boss;
            float next=phase==1?b.phase2:phase==2?b.phase3:0;
            int floor=Mathf.CeilToInt(fullHealth*next);
            if(next<=0 || health-amount>floor)return amount;
            amount=health-floor;
            phase++;
            Enrage();
            phaseEnd=true;
            HelmetHud.Notice("GÖZCÜ   /   ÖFKE  "+phase+"  –  3",2.4f);
            return amount;
        }
        int dropStep,watcherDrops;
        bool phaseEnd,fed;      // fed: bu evrede eşya düştü mü
        // Aldığı hasar biriktikçe zar atılır: her adım ayrı bir Bernoulli denemesi, toplam sayı binom dağılır.
        // Ne düşeceğini ganimet tablosu ve oyuncunun eksikleri belirler. Boş geçen evre sonunda bir eşya kesin düşer.
        void Shed(){
            var b=Balance.Now.boss;
            int now=b.dropSteps>0?(int)((long)(fullHealth-health)*b.dropSteps/fullHealth):0;
            for(;dropStep<now;dropStep++)
                if(Random.value<b.dropChance){fed=true;Spill();}
            if(!phaseEnd)return;
            if(!fed)Spill();
            phaseEnd=fed=false;
        }
        void Spill(){
            if(watcherDrops>=4)return;
            watcherDrops++;
            var side=Random.insideUnitCircle*.35f;
            Loot.Drop(LootFoe.Boss,Rim()+new Vector3(side.x,0,side.y));
        }
        // İlk balçık durduğun yere, sonrakiler bir koştuğun yöne bir ters yana, giderek açılarak.
        void Spit(PortPlayer hero,Vector3 mouth,int shot){
            Hawk();
            var goal=hero.transform.position;
            var run=new Vector3(hero.velocity.x,0,hero.velocity.z);
            if(shot>0){
                var away=goal-transform.position;away.y=0;
                var side=run.sqrMagnitude>4?run.normalized:Vector3.Cross(Vector3.up,away).normalized;
                goal+=side*((shot%2==1?1:-1)*(1.9f+1.25f*((shot+1)/2)));
            }
            goal.y=Mathf.Max(.05f,goal.y-.6f);
            hero.SpitAt(mouth,goal,Hard(Balance.Now.boss.spitDamage),.92f);
        }
    }
}

// Gözcü dövüşünün müziği: aynı anda çalan üç katman. Her öfke evresinde üstüne biri daha biner.
public sealed class BossScore : MonoBehaviour
{
    readonly AudioSource[] layers=new AudioSource[3];
    PortCreature boss;
    PortPlayer hero;
    bool wanted,playing;
    System.Collections.IEnumerator Start(){
        for(int i=0;i<3;i++){
            var load=Resources.LoadAsync<AudioClip>("Port/snd/BossScore"+(i+1));
            yield return load;
            var clip=load.asset as AudioClip;
            if(!clip)yield break;
            clip.LoadAudioData();
            while(clip.loadState==AudioDataLoadState.Loading)yield return null;
            var a=layers[i]=gameObject.AddComponent<AudioSource>();
            a.clip=clip;a.loop=true;a.playOnAwake=false;a.spatialBlend=0;a.volume=0;a.priority=10;
        }
    }
    internal void Begin(PortCreature target,PortPlayer player){boss=target;hero=player;wanted=true;}
    void Update(){
        if(!wanted || !layers[2])return;
        bool fight=boss && !boss.IsCorpse && hero && !hero.IsDead;
        if(!playing){
            if(!fight)return;
            // Katmanlar aynı örnekte başlar, sonradan açılan da vuruşa oturur.
            double at=AudioSettings.dspTime+.12;
            foreach(var a in layers)a.PlayScheduled(at);
            playing=true;
        }
        int rage=fight?boss.Rage:0;
        float full=rage>=3?.40f:rage==2?.44f:.50f;
        bool silent=true;
        for(int i=0;i<3;i++){
            float goal=i<rage?full:0;
            float speed=fight?(goal>layers[i].volume?.55f:.3f):.2f;
            layers[i].volume=Mathf.MoveTowards(layers[i].volume,goal,speed*Time.unscaledDeltaTime);
            if(layers[i].volume>.001f)silent=false;
        }
        if(!fight && silent){
            foreach(var a in layers)a.Stop();
            wanted=playing=false;
        }
    }
}

public partial class RouteArt
{
    void FinalRoute(){
        // Rack mount faces east. Keep pickup independent of camera rotation.
        walk.BindLauncher();
        var gun=PortPlayer.LauncherTile(new ShotgunnerArt.Sheet("BA05","BA"),80,172,1000,560,128,72);
        var ammo=PortPlayer.LauncherTile(new ShotgunnerArt.Sheet("BA06","BA"),184,53,768,768,72,72);
        assets.Add(gun);assets.Add(ammo);
        walk.launcherPickup=Plane("R18 • Bomba atar",gun,new Vector3(-34.881f,1.322f,75),-90,1.08f,.608f,-1);
        walk.launcherAmmo=Plane("R18 • Kehribar mühimmat",ammo,new Vector3(-33.9f,.264f,76.45f),-90,.53f,.53f,-1);
        Sign("KAT GEÇİŞİ",new Vector3(0,2.326f,75.512f),0,2.68f,cyan);
    }
}

internal sealed partial class HallKit
{
    void TransitionBay(GroundWalk walk,Transform art){
        var room=GameObject.Find("/R15  Kat geçişi");
        if(!room)return;
        foreach(Transform t in room.transform)
            if(t.TryGetComponent<Renderer>(out var surface))surface.sharedMaterial=material;
        for(int j=0;j<4;j++){
            At(new Vector3(0,0,72),90*j);
            for(int k=0;k<4;k++){
                if(j==2 && (k==1 || k==2))continue;
                float x=-3+2*k;
                Part(x,2,-3.664f,1.986f,4,.179f,Navy);
                Part(x,1.95f,-3.533f,1.817f,2.887f,.126f,Edge,.124f);
                Part(x,1.95f,-3.451f,1.674f,2.73f,.064f,Steel,.121f);
                Part(x,.283f,-3.508f,1.91f,.351f,.22f,Ink);
                Part(x,3.651f,-3.558f,1.844f,.062f,.096f,Ice,glow:true);
                Part(x+.691f,1.95f,-3.408f,.041f,2.09f,.028f,Ice,glow:true);
            }
            if(j==2)Part(0,3.51f,-3.639f,4,1,.207f,Navy);
            Part(0,.013f,2.334f,4.76f,.024f,.108f,Ochre);
            Part(0,.014f,2.148f,4.381f,.027f,.046f,Edge);
            for(int i=-2;i<=2;i++)Part(i*.806f,.024f,2.63f,.647f,.035f,.109f,Ice,glow:true);
        }
        At(new Vector3(0,0,72),0);
        Part(0,2.324f,-3.375f,3.146f,.844f,.213f,Ink,.104f);
        for(int i=-2;i<=2;i++){
            Part(i*1.32f,3.926f,0,1.239f,.18f,7.25f,Navy);
            Part(i*1.32f,3.806f,0,.159f,.064f,5.02f,0xafdbeb,glow:true);
        }
        At(new Vector3(0,0,72),0,90);
        Part(0,0,.016f,4.139f,4.139f,.034f,Ink,.28f);
        for(int i=-5;i<=5;i++)Part(i*.365f,0,.039f,.35f,3.804f,.019f,Steel);
        LiftTrim(new Vector3(0,0,72));
        Flush("R15 • Transfer platformu",art);
        for(int j=0;j<4;j++){
            At(new Vector3(0,0,56),j*90);
            for(int i=0;i<6;i++){
                float x=-3.65f+i*1.276f;
                float y=.22f+.63f*Mathf.Abs(Mathf.Sin(i*17+j));
                Beam(x,-2.6f,x+.372f,y,3.871f,.224f,.144f,0x4c2157);
                Beam(x+.064f,-2.61f,x+.433f,y,3.791f,.029f,.022f,0xa752bd,true);
                Beam(x+.301f,-.56f,x-.336f,y*.61f,3.896f,.071f,.096f,0x78377f);
            }
        }
        Pinch(new Vector3(0,0,56),HallKitShaft.Half/4);
        walk.infestation=Flush("E12 • Şaft istilası",art);
        walk.infestation.enabled=false;
    }
}
