using System.Collections.Generic;
using UnityEngine;
using Hegemony.Port;

public partial class GroundWalk
{
    internal const float Deck=24;
    internal static readonly string[] Labs={"","Steril giriş","Dağıtım","Öz laboratuvarı","Soğutma","Test avlusu","Sentez","Arşiv","KÂHYA","Fener kumanda","Derin asansör"};
    internal static readonly Vector2[] Grid={Vector2.zero,new Vector2(0,60),new Vector2(0,44),new Vector2(-16,44),
        new Vector2(-16,28),new Vector2(0,28),new Vector2(16,28),new Vector2(16,44),new Vector2(32,44),new Vector2(32,60),new Vector2(16,60)};
    internal static Vector3 Lab(int i)=>new Vector3(Grid[i].x,Deck,Grid[i].y);
    internal readonly GameObject[] labDoors=new GameObject[11];
    internal readonly Transform[] leaves=new Transform[2];
    internal readonly Renderer[] deckLines=new Renderer[4],deepLock=new Renderer[2];
    // Dört hattın ışığı, hologram ve derin asansörün kilidi tek yerden yenilenir.
    void RefreshPower(){
        deckLines[0].enabled=labPower;deckLines[2].enabled=!labPower;
        deckLines[1].enabled=pumpPower;deckLines[3].enabled=!pumpPower;
        deepLock[0].enabled=!restarted;deepLock[1].enabled=restarted;
        routeArt.RefreshDeck(labPower,pumpPower,NextLab(),Clue(),new[]{localPump,redPass,identified});
    }
    // Katın tek amacı Fener kumandasını açmak. Üç eksik var: soğutma, Seviye 3 kart, KÂHYA onayı.
    // Planın altındaki satır sıradaki işi ve nedenini söyler.
    string Clue(){
        if(restarted)return "FENER CEVAP VERMİYOR. DERİN ASANSÖRE GİT.";
        if(reported)return labPower?"ÜÇÜ DE TAMAM. ELEKTRİĞİ FENERE ÇEVİR.":"HER ŞEY HAZIR. FENERİ BAŞLAT.";
        if(identified)return "LİDERE RAPOR VER.";
        if(synced)return "FENERİ BİRİ KAPATMIŞ. KİM OLDUĞUNU KAHYAYA SOR.";
        if(redPass)return pumpPower?"ARŞİV KARANLIK. GİRİŞİN YANINDAKİ HÜCREYİ VUR.":"FENERİN NEDEN KAPANDIĞINI ARŞİVDE BUL.";
        if(localPump)return "SOĞUTMA HAZIR. SENTEZ ODASINDAN KARTI AL.";
        if(scanned)return coreAt==CoreAt.Socket?"ÇEKİRDEK YUVADA. HÜCREYE ELEKTRİK VER.":"POMPANIN YUVASI BOŞ. RAFTAKİ ÇEKİRDEĞİ TAK.";
        return labPower?"LABORATUVAR AÇIK. TARAYICI SENİ TANISIN.":"LABORATUVAR KARANLIK. KAPISININ YANINDAKİ HÜCREYİ VUR.";
    }
    // ---- okunan belgeler. Olan biteni oyuncu buradan okur, ortadaki kart yalnız sonucu yazar.
    internal sealed class Record {
        public readonly string title,body;
        public Record(string t,string b){title=t;body=b;}
    }
    internal struct Paper {public int id;public Vector3 at;public float yaw;}
    internal static readonly Paper[] Papers={
        new Paper{id=3,at=Lab(3)+new Vector3(-5.05f,1.58f,-7.72f),yaw=180},
        new Paper{id=4,at=Lab(4)+new Vector3(7.72f,1.58f,3.3f),yaw=90},
        new Paper{id=5,at=Lab(7)+new Vector3(2.05f,1.58f,7.72f),yaw=0}
    };
    static readonly Record[] records={
        new Record("ÖZ LABORATUVARI       DENEME DEFTERİ","186. deneme.\nKopyanın rengi de yoğunluğu da gerçek Öz ile aynı. Şişelerin etiketini söktüm, şef hangisinin bizimki olduğunu bilemedi.\n\nSabah sonuçlar geldi. Gerçek Öz verilen örnekte Genetik Çürüme durdu. Bizim kopyada hiç yavaşlamadı.\n\nRaporu her zamanki gibi Dünya'ya yolladık. Cevap yine tek satır: Denemeye devam edin, sevkiyat aksamasın."),
        new Record("ÖZ AKTARIMI       DURUM KAYDI","Öz aktarımı istila başladığından beri aksıyor.\n\n1. gün   Hasat hattından gelen akış yarıya düştü.\n\n2. gün   Fener kapalı olduğu için sevkiyat gemileri kalkamıyor. Dolu hazneler rıhtımda bekliyor.\n\n3. gün   Alt kattan artık Öz gelmiyor. Bakmaya inen ekip geri dönmedi.\n\nBu kattaki hazneler korunuyor. Dünya'ya aktarım yapılamıyor."),
        new Record("KÂHYA       SİSTEM KAYDI","03:58   Fener'i kapatma emri alındı. Emir tesisin içinden geldi. Yetki geçerli. Emir uygulandı.\n\n03:59   Emri verenin adı kayıttan silindi. Silme yetkisi geçerli.\n\n04:00   Kumanda odasının kamera görüntüsü silindi.\n\n04:12   Kule 03 cevap bekliyor. Cevap verilmedi.\n\nŞimdi   Soğutma hazır. Seviye 3 kart tanındı. Fener'in başlatılmasına onay verildi."),
        new Record("KIZIL SOLGUNLUK       KLİNİK KAYDI","Son hastamız bugün evine döndü. Dokuz yaşında bir yerli çocuk. Annesi hepimize tek tek teşekkür etti.\n\nAilelere takibin bittiğini söyledik. Bitmedi. Bütün dosyalar yeni bir birime devredildi: Öz Verim Takibi.\n\nArtık kimse bu çocuklar hasta mı diye bakmıyor. Büyüyünce ne kadar Öz verecekler, ona bakıyorlar."),
        new Record("SOĞUTMA       VARDİYA NOTU","Gece vardiyası yine her şeyi aynı anda açmış. Elektrik yetmedi, bütün kat söndü.\n\nSon kez yazıyorum. Önce pompaya elektrik verin. Hat koparsa raftaki enerji çekirdeğini yuvaya takın, pompa onunla kendi başına döner. Elektriği ancak ondan sonra başka odaya alın.\n\nFener soğutmasız beş dakika dayanmaz."),
        new Record("ARŞİV       REDDEDİLEN DİLEKÇE","Çocuklarımızın hayatını kurtardığınız günü unutmadım. O gün size inandım.\n\nŞimdi aynı çocukların adını başka bir listede gördüm. Bu listenin ne olduğunu soruyorum. Üçüncü kez soruyorum.\n\nCevap:   Bu konu sizi ilgilendirmez.")
    };
    internal Record DeckNote {get;private set;}
    System.Action afterNote;
    void Read(int id,System.Action then=null){
        player.CancelWindup();
        DeckNote=records[id];afterNote=then;
    }
    void CloseNote(){
        DeckNote=null;
        Cue(ping,transform.position,.2f);
        var then=afterNote;afterNote=null;
        if(then!=null){then();RefreshPower();}
    }
    int AtPaper(){
        foreach(var note in Papers){
            var ray=note.at-eye.transform.position;
            if(ray.magnitude<2.5f && Vector3.Dot(eye.transform.forward,ray.normalized)>.82f)return note.id;
        }
        return -1;
    }
    internal static readonly Vector3 PlanPoint=new Vector3(-3.7f,Deck+1.95f,55.4f);      // 01, kemerlerden sonra
    internal bool OnDeck=>upstairs;
    bool planTaken,briefed;
    bool AtPlan=>!planTaken && (transform.position-PlanPoint-Vector3.down).sqrMagnitude<7;
    void TakePlan(){
        planTaken=true;
        routeArt.TakePlan();
        Cue(receiveSignal,transform.position,.3f);
        HelmetHud.Notice("KAT PLANI ALINDI",2.6f);
        HelmetHud.SetObjectiveSilent("Dağıtım odasına gir");
    }
    // Dağıtım odasına ilk giriş: neyin eksik olduğu baştan söylenir.
    void BriefLock(){
        if(briefed || !planTaken || (transform.position-Lab(2)).sqrMagnitude>62)return;
        briefed=true;
        HelmetHud.Finding("FENER KUMANDASI KİLİTLİ",new[]{"SOĞUTMA|!ÇALIŞMIYOR","SEVİYE 3 KART|!YOK","KÂHYA ONAYI|!YOK"},"FENERİ AÇMAK İÇİN ÜÇÜNÜ DE TAMAMLA");
        HelmetHud.SetObjectiveSilent("Laboratuvar kapısının yanındaki hücreye tabancayla elektrik ver");
    }
    bool deckSeen;
    int NextLab(){
        if(restarted)return 10;
        if(reported)return labPower?8:9;
        if(synced)return 8;
        if(redPass)return 7;
        if(localPump)return labDoors[0].activeSelf?5:6;
        if(scanned)return 4;
        return labPower?3:2;
    }
    bool liftMoving,upstairs,labPower,pumpPower,scanned,localPump,redPass,synced,reported,restarted;
    float liftClock;
    int offsetMinutes;
    Vector3 boarding;
    AudioSource deckBed,deckRise;
    AudioSource deckWarning,deckFright;
    float lastFright=-10f;
    int frightStep;
    void PlayDeckAccent(AudioSource source,float pitchScale,float gain){
        if(!source || !source.clip || player.IsDead)return;
        source.pitch=pitchScale;
        source.volume=gain;
        source.Play();
    }
    static AudioClip Lift(string id)=>Resources.Load<AudioClip>("Port/snd/"+id);
    void BeginResearch(){
        deckWarning=Loop("DeckWarning");
        deckFright=Loop("DeckFright");
        deckWarning.loop=deckFright.loop=false;
        deckBed=Loop("DeckVacancy");
        deckRise=Loop("DeckAscent");
        deckRise.loop=false;
        if(deckBed.clip)deckBed.Play();
        player.CancelWindup();
        boarding=transform.position;
        routeArt.InstallDeck(this);
        RefreshPower();
        pumpPower=true;      // hat, yuvası boş pompaya boşuna akıyor
        SetupLights();WireNodes();
        RefreshPower();
        floorEnded=liftMoving=true;
        Cue(Lift("LiftClose"),boarding,.8f);Cue(Lift("LiftRide"),boarding,.75f,.9f);
        HelmetHud.SetObjectiveSilent("Araştırma katına çık");
    }
    // ================================================================ ışık
    // Odayı yalnız gerçek kaynaklar aydınlatır: tavan şeritleri elektriğe bağlı, konsol, Öz haznesi ve acil lambaları kendi ışığını taşır.
    enum Glow {Steady,Broken,Alarm,Breath,Mains}      // Mains odanın elektriğiyle yanar
    struct Source {public int lab;public Vector3 at;public Color tint;public float reach;public Glow kind;}
    readonly System.Collections.Generic.List<Source> sources=new System.Collections.Generic.List<Source>();
    internal readonly Vector4[] deckRoom=new Vector4[12],deckGate=new Vector4[12],deckLamp=new Vector4[40],deckTint=new Vector4[40];
    readonly float[] roomNow=new float[11],roomGoal=new float[11],roomSince=new float[11],roomCut=new float[11],roomOut=new float[11];
    static readonly float[] roomBase={0,.005f,.030f,.004f,.003f,.022f,.010f,.003f,.010f,.003f,.003f};
    static int DeckCell(int lab)=>Mathf.RoundToInt(Grid[lab].x/16)+1+Mathf.RoundToInt((Grid[lab].y-28)/16)*4;
    void AddSource(int lab,float x,float y,float z,Color tint,float power,float reach,Glow kind=Glow.Steady){
        sources.Add(new Source{lab=lab,at=Lab(lab)+new Vector3(x,y,z),tint=tint*(power*1.4f),reach=reach,kind=kind});
    }
    float deckVision;
    void SetupLights(){
        Color ice=new Color(.36f,.86f,1),red=new Color(1,.17f,.09f),oz=new Color(1,.58f,.16f),white=new Color(.86f,.95f,1);
        AddSource(1,-3.7f,1.9f,-4.1f,ice,.55f,3.2f);                      // kat planı ekranı
        AddSource(1,0,3.2f,-1.6f,ice,.60f,3.6f,Glow.Broken);          // bozuk kemer
        AddSource(1,6.4f,3.4f,5.2f,red,.70f,4.2f,Glow.Alarm);
        AddSource(2,0,2.9f,0,ice,1.3f,7);                              // hologram
        AddSource(2,-7,1.5f,3.4f,oz,.75f,3.6f,Glow.Breath);
        AddSource(3,0,1.6f,0,ice,.45f,2.8f);
        AddSource(3,-6.7f,1.4f,0,oz,.70f,3.6f,Glow.Breath);              // numune dolapları
        AddSource(3,7,2.0f,5,ice,.7f,3.4f,Glow.Mains);
        AddSource(4,0,1.6f,0,ice,.40f,2.5f);
        AddSource(4,0,4.3f,-6.4f,red,.55f,3.4f,Glow.Alarm);
        AddSource(4,6.2f,2.6f,0,white,1.1f,5,Glow.Mains);
        AddSource(5,4.5f,4.0f,5.6f,white,1.2f,5.6f);
        AddSource(5,-4.5f,4.0f,5.6f,white,1.1f,5.5f,Glow.Broken);
        AddSource(5,4.5f,4.0f,-5.6f,white,.9f,4.6f);
        AddSource(5,0,1.6f,0,ice,.8f,4.5f);
        AddSource(6,5.7f,1.7f,-3.3f,oz,1.3f,7.5f,Glow.Breath);
        AddSource(6,0,1.7f,0,red,.55f,3.4f);                           // kart yuvası
        AddSource(7,0,1.6f,0,ice,.40f,2.5f);
        AddSource(7,0,4.3f,6.6f,red,.50f,3.2f,Glow.Alarm);
        AddSource(7,-6.6f,3.4f,-6.6f,white,1.0f,5.5f,Glow.Mains);
        AddSource(8,0,2.9f,-6.8f,ice,1.4f,7);                          // büyük ekran
        AddSource(8,6.4f,1.5f,-4.4f,ice,.6f,3.2f);AddSource(8,6.4f,1.5f,4.4f,ice,.6f,3.2f);
        AddSource(8,0,1.6f,0,ice,.8f,4.4f);
        AddSource(9,0,3.0f,6.9f,red,1.0f,4.8f);                           // FENER ekranı
        AddSource(9,0,1.6f,0,ice,.40f,2.5f);
        AddSource(9,-6.4f,3.6f,-5.6f,white,1.1f,5,Glow.Mains);
        AddSource(10,1.6f,2.0f,4.9f,red,.90f,4.6f,Glow.Alarm);         // derin asansörün kilidi
        AddSource(10,5.4f,1.7f,-5.2f,oz,.70f,3.6f,Glow.Breath);
        AddSource(10,0,1.6f,0,ice,.40f,2.5f);
        TickLights(0);
    }
    float RoomSupply(int lab){
        switch(lab){
            case 1:return 0;
            case 2:return .17f;
            case 3:return !labPower?0:labBurnt?.05f:.30f;               // pusudan sonra lambalar bir daha yanmaz
            case 4:return localPump?.05f:0;
            case 5:return 0;                                            // açık hava
            case 6:return sixDark?.04f:.88f;                                         // el değmemiş tek oda
            case 7:return redPass && !pumpPower?.05f:0;
            case 8:return .035f;
            case 9:return synced && !labPower && !restarted?.06f:0;
            default:return 0;
        }
    }
    // Komşu odadan kapı ağzına düşen ışık
    float Spill(int lab,int side){
        var d=side==0?Vector2.right:side==1?Vector2.left:side==2?Vector2.up:Vector2.down;
        var want=Grid[lab]+d*16;
        for(int j=1;j<=10;j++){
            if((Grid[j]-want).sqrMagnitude>1)continue;
            int a=Mathf.Min(lab,j),b=Mathf.Max(lab,j);
            if(a==1 && b==10)return 0;                                  // cam
            int gate=b==a+1?b:a==2 && b==5?0:a==2 && b==7?1:-1;
            if(gate<0 || (labDoors[gate] && labDoors[gate].activeSelf))return 0;
            return roomNow[j]*.55f;
        }
        return lab==1 && side==2?.26f:0;                                // asansör kabini
    }
    static float Stutter(float t,float seed)=>Mathf.PerlinNoise(t*9.5f+seed*7,seed*3.1f)>.40f?1:.10f;
    // Bozuk lamba: çoğu zaman yanar, arada bir öbek hâlinde titrer.
    static float Faulty(float t,float seed)=>Mathf.PerlinNoise(t*.55f+seed*11,seed)>.47f?1:Stutter(t*1.7f,seed);
    internal float RoomBrightness(int lab)=>roomNow[lab]+roomBase[lab];
    int LabAt(Vector3 p){
        for(int i=1;i<=10;i++)if(Mathf.Abs(p.x-Grid[i].x)<=8 && Mathf.Abs(p.z-Grid[i].y)<=8)return i;
        return 0;
    }
    void TickLights(float dt){
        float t=Time.time;
        for(int i=1;i<=10;i++){
            float want=RoomSupply(i);
            if(want>roomGoal[i]+.01f)roomSince[i]=t;                    // elektrik yeni geldi: lambalar çırpınarak yanar
            roomGoal[i]=want;
            float level=want;
            if(t-roomSince[i]<1.1f)level*=Stutter(t,i);
            if(t<roomCut[i])level*=Stutter(t*1.3f,i)*.35f;
            if(t<roomOut[i] || i==sealRoom)level=0;                                      // tam kesinti: yalnız gece görüşü
            if(i==1 || i==7 || i==9)level*=.35f+.65f*Faulty(t,i);
            roomNow[i]=dt<=0?level:Mathf.MoveTowards(roomNow[i],level,dt*(level>roomNow[i]?9:14));
        }
        for(int i=1;i<=10;i++){
            int k=DeckCell(i);
            deckRoom[k]=new Vector4(roomNow[i],roomBase[i],i==sealRoom?1:0,1);
            deckGate[k]=new Vector4(Spill(i,0),Spill(i,1),Spill(i,2),Spill(i,3));
        }
        for(int k=0;k<deckLamp.Length;k++){
            if(k>=sources.Count){deckLamp[k]=Vector4.zero;continue;}
            var s=sources[k];
            float f=s.kind==Glow.Broken?Faulty(t,k+2):s.kind==Glow.Alarm?.30f+.70f*Mathf.SmoothStep(0,1,.5f+.5f*Mathf.Sin(t*2.6f)):
                s.kind==Glow.Breath?.90f+.10f*Mathf.Sin(t*1.4f+k):s.kind==Glow.Mains?Mathf.Clamp01(roomNow[s.lab]*2.4f):1;
            if(s.lab==sealRoom && k!=coreLamp)f=0;
            var c=s.lab==10 && s.kind==Glow.Alarm && restarted?new Color(.6f,1.45f,1.7f):s.tint;      // kilit açılınca mavi
            deckLamp[k]=new Vector4(s.at.x,s.at.y,s.at.z,s.reach);
            deckTint[k]=new Vector4(c.r*f,c.g*f,c.b*f,DeckCell(s.lab));
        }
        deckVision=Mathf.MoveTowards(deckVision,NightVision?1:0,(dt<=0?1:dt)*6);
        Shader.SetGlobalFloat("_DeckVision",deckVision);
        Shader.SetGlobalVectorArray("_DeckRoom",deckRoom);
        Shader.SetGlobalVectorArray("_DeckGate",deckGate);
        Shader.SetGlobalVectorArray("_DeckLamps",deckLamp);
        Shader.SetGlobalVectorArray("_DeckTints",deckTint);
        Shader.SetGlobalFloat("_DeckOn",upstairs?1:0);
        // Eldeki silah bulunduğu yerin ışığını ve rengini alır.
        var hand=new Color(.62f,.66f,.72f);
        int here=LabAt(transform.position);
        if(here>0){
            float main=roomNow[here],low=roomBase[here];
            hand=new Color(main*.95f+low*.8f+.030f,main+low*1.1f+.042f,main*1.05f+low*1.5f+.062f);
            for(int k=0;k<sources.Count;k++){
                if(sources[k].lab!=here)continue;
                float d=(sources[k].at-eye.transform.position).magnitude/sources[k].reach;
                if(d<1){float f=(1-d)*(1-d)*.62f;hand+=new Color(deckTint[k].x*f,deckTint[k].y*f,deckTint[k].z*f);}
            }
            if(NightVision)hand+=new Color(.40f,.40f,.40f);
        }
        float shot=Mathf.Min(.8f,Shader.GetGlobalVector("_FlashPoint").w*.22f);      // kendi namlu alevi
        hand+=new Color(shot,shot*.62f,shot*.36f);
        hand=new Color(Mathf.Clamp01(hand.r),Mathf.Clamp01(hand.g),Mathf.Clamp01(hand.b),1);
        player.HandTint=shot>.05f?hand:Color.Lerp(player.HandTint,hand,dt<=0?1:1-Mathf.Exp(-9*dt));
    }
    // ---- odalar arası küçük gerilimler. Düşman yok, yalnız ses ve ışık.
    readonly bool[] deckVisited=new bool[11];
    bool visionTold,visionShut;
    float unease=-1;
    int uneasyLab;
    void TickUnease(){
        int here=LabAt(transform.position);
        if(here>0 && !deckVisited[here] && Mathf.Abs(transform.position.x-Grid[here].x)<6.6f && Mathf.Abs(transform.position.z-Grid[here].y)<6.6f){
            deckVisited[here]=true;
            if(here==4 || here==5 || here==7 || here==9){
                unease=0;uneasyLab=here;
                if(here!=5 && deckRise && deckRise.clip && !deckRise.isPlaying){
                    deckRise.volume=here==9?.145f:.105f;
                    deckRise.Play();
                }
            }
        }
        if(unease<0)return;
        float was=unease;unease+=Time.deltaTime;
        bool At(float s)=>was<s && unease>=s;
        if(uneasyLab==4){                    // karanlıkta kanalda biri yürüyor
            if(At(.6f))Behind(6.2f,-1.4f,.5f);
            if(At(1.7f))Behind(3.4f,1.1f,.62f);
            if(At(3.1f))Cue(steelHit,Lab(4)+new Vector3(-5,4.4f,5),.5f);
        }else if(uneasyLab==5){              // avluda uzak bir metal sesi
            if(At(1.2f))Cue(scrape,Lab(5)+new Vector3(-6,2,-6),.55f);
        }else if(uneasyLab==7){              // raf aralarında
            if(At(.5f))Behind(5.4f,1.3f,.58f);
            if(At(1.5f))Cue(steelHit,Lab(7)+new Vector3(5.4f,1.6f,-5),.6f);
            if(At(2.8f))Behind(2.2f,-.9f,.6f);
        }else{                               // Fener odasında ışık kesilip geri gelir
            if(At(.8f)){roomCut[9]=Time.time+2.6f;Cue(outage,transform.position,.5f);}
            if(At(2.2f))Behind(3.0f,.8f,.6f);
        }
        if(unease>4)unease=-1;
    }
    bool InTheDark(){
        int here=LabAt(transform.position);
        return here>0 && here!=5 && RoomBrightness(here)<.12f;
    }
    void OnDeckVision(){
        if(!Input.GetKeyDown(KeyCode.N))return;
        ToggleVision();
        if(NightVision)visionTold=true;else visionShut=true;
    }
    void TickResearch(){
        TickLights(Time.deltaTime);
        if(DeckNote!=null){
            if(Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape))CloseNote();
            return;
        }
        TurnView(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"));
        eye.transform.localRotation=Quaternion.Euler(pitch,0,0);
        if(liftMoving){
            float prev=liftClock;
            liftClock+=Time.deltaTime;
            float t=liftClock;
            if(prev<1 && t>=1){
                HelmetHud.Leader("Araştırma katına çıkıyorsun. Fener kumandasını bul. Dünya son sevkiyatımızı bekliyor.");
            }
            if(!upstairs && t>=2.4f){
                upstairs=true;
                Warp(boarding+Vector3.up*Deck);
            }
            if(upstairs && prev<2.5f && t>=2.5f)Cue(Lift("LiftRide"),transform.position,.4f);      // ses oyuncuyla üst kata geçer
            if(prev<3.7f && t>=3.7f)Cue(Lift("LiftBell"),transform.position,.55f);
            if(prev<4.1f && t>=4.1f)Cue(Lift("LiftOpen"),transform.position-Vector3.forward*3,1);
            // Kapı önce kilidinden kurtulup aralanır, sonra ağır ağır açılır.
            float open=.035f*Mathf.Clamp01((t-4.15f)*12)+.965f*Mathf.SmoothStep(0,1,(t-4.45f)/1.15f);
            float slide=1-Mathf.SmoothStep(0,1,t)+open;
            for(int i=0;i<2;i++)leaves[i].position=new Vector3((i*2-1)*(1+2.06f*slide),upstairs?Deck:0,68.84f);
            float phase=Mathf.Clamp01((t-1)/3);
            float bob=Mathf.Sin(phase*Mathf.PI)*(.015f*Mathf.Sin(t*40)-.115f*Mathf.Sin(phase*2*Mathf.PI));
            transform.position=boarding+Vector3.up*((upstairs?Deck:0)+bob);
            if(t>=5.65f){
                liftMoving=false;
                Warp(new Vector3(boarding.x,Deck+1,boarding.z));
                HelmetHud.SetObjectiveSilent("Kat planını al");
            }
            return;
        }
        routeArt.TickDeck(eye.transform);
        OnDeckVision();
        TickUnease();
        TickPower(Time.deltaTime);
        TickDeckFoes(Time.deltaTime);
        TickSave();
        BriefLock();
        player.TickCombat(this);
        int room=AtLabPanel();
        if(ArchiveOpen){
            if(Input.GetKeyDown(KeyCode.LeftArrow)){offsetMinutes=Mathf.Max(-6,offsetMinutes-1);Cue(ping,transform.position,.22f);}
            if(Input.GetKeyDown(KeyCode.RightArrow)){offsetMinutes=Mathf.Min(6,offsetMinutes+1);Cue(ping,transform.position,.22f);}
        }
        if(AtPlan && Input.GetKeyDown(KeyCode.E)){TakePlan();return;}
        int paper=room==0?AtPaper():-1;
        if(paper>=0 && planTaken && Input.GetKeyDown(KeyCode.E)){Read(paper);return;}
        if(planTaken && Input.GetKeyDown(KeyCode.E) && UseCore())return;
        if(coreAt==CoreAt.Hand)return;
        if(room>0 && planTaken && Input.GetKeyDown(KeyCode.E)){UseLab(room);RefreshPower();}
    }
    int AtLabPanel(){
        for(int i=2;i<=10;i++)
            if((transform.position-Lab(i)-Vector3.up).sqrMagnitude<7)return i;
        return 0;
    }
    void UnlockLab(int i,string objective){
        if(sealRoom>0 && System.Array.IndexOf(GatesOf(sealRoom),i)>=0){
            if(!sealGates.Contains(i))sealGates.Add(i);        // pusu bitince açılır
        }else if(labDoors[i] && labDoors[i].activeSelf){
            labDoors[i].SetActive(false);
            Cue(gateSlide,transform.position,.42f);
        }
        HelmetHud.SetObjectiveSilent(objective);
    }
    // i: konsolun oda numarası
    void UseLab(int i){
        Cue(receiveSignal,transform.position,.3f);
        switch(i){
        case 2:
            if(!labPower && !synced)HelmetHud.Notice("Laboratuvar kapısının yanındaki hücreye tabancayla elektrik ver",3);
            break;
        case 3:
            if(!labPower)break;
            if(scanned){Read(0);break;}
            Read(0,()=>{
                scanned=true;
                HelmetHud.Finding("VİZÖRÜN TANINDI",new[]{"KOPYA ÖZ|!İŞE YARAMIYOR","SOĞUTMA ODASI|AÇILDI"});
                Ambush(3,.8f,null,0,0);
                UnlockLab(4,"Soğutma odasında pompaya enerji çekirdeği tak");
            });
            break;
        case 4:
            if(!localPump)HelmetHud.Notice(coreAt==CoreAt.Socket?"Yuvadaki hücreye elektrik ver":"Pompanın yuvası boş   /   Raftaki çekirdeği tak",3);
            break;
        case 5:
            if(!labDoors[0].activeSelf)break;
            HelmetHud.Notice("KESTİRME AÇILDI   /   DAĞITIM ODASI");
            UnlockLab(0,"Sentez odasından Seviye 3 kartını al");
            break;
        case 6:
            if(redPass){Read(1);break;}
            redPass=true;
            routeArt.TakeLevelThree();
            Cue(ping,transform.position);
            Read(1,()=>{
                HelmetHud.Finding("SEVİYE 3 KARTI ALINDI",new[]{"ÖZ AKTARIMI|!DURMUŞ","ARŞİV|AÇILDI"},"FENER İÇİN   2 / 3");
                UnlockLab(7,"Arşive tabancayla elektrik ver");
                labDoors[1].SetActive(false);
                // Tek aydınlık oda da söner. Menfez düşer, içinden hiçbir şey çıkmaz.
                Later(.8f,()=>{sixDark=true;Cue(outage,transform.position,.7f);});
                FakeHatch(2,2.8f);
            });
            break;
        case 7:
            if(synced)break;
            if(pumpPower){HelmetHud.Notice("Arşiv karanlık   /   Girişin yanındaki hücreye elektrik ver",3);break;}
            if(offsetMinutes!=-3){HelmetHud.Notice("Önce geminin iki saatini eşitle");break;}
            synced=true;
            HelmetHud.Finding("FENER NEDEN SUSTU",new[]{"ARIZA|YOK","SONUÇ|!BİRİ KAPATTI"},"KÂHYA ODASI AÇILDI");
            UnlockLab(8,"KÂHYA'ya emri kimin verdiğini sor");
            break;
        case 8:
            if(!identified){
                Read(2,()=>{
                    identified=true;
                    HelmetHud.Finding("KÂHYA ONAYI ALINDI",new[]{"EMİR|TESİSİN İÇİNDEN","EMRİ VEREN|!SİLİNMİŞ"},"FENER İÇİN   3 / 3");
                    HelmetHud.SetObjectiveSilent("Lider'e rapor ver");
                });
                break;
            }
            if(!reported){
                reported=true;
                HelmetHud.Finding("LİDERE RAPOR",new[]{"FENER|!BİLEREK KAPATILMIŞ","KAPATAN|!BİLİNMİYOR"},"RAPOR LİDERE GÖNDERİLİYOR",
                    "Rapor alındı. Bu konuyu kimseye açma. Fener'i çalıştır.");
                HelmetHud.SetObjectiveSilent("Kapının yanındaki hücreyle elektriği Fener'e çevir");break;
            }
            if(!deckNodes[3].done)HelmetHud.Notice("Kuzey kapısının yanındaki hücreye elektrik ver",3);else Read(2);
            break;
        case 9:
            if(restarted)break;
            restarted=true;
            HelmetHud.Finding("FENER KUMANDASI",new[]{"KUMANDA|AÇIK","FENER|!CEVAP VERMİYOR","ALT KAT|!HAREKET VAR"},"DERİN ASANSÖR AÇILDI");
            BeaconWave();
            UnlockLab(10,"Derin asansörle alt kata in");break;
        case 10: HelmetHud.Notice("ALT KAT   /   HASAT     •     Prototip sonu",4);break;
        }
    }
    bool identified;
    string LabPrompt(int i){
        switch(i){
        case 2:return null;
        case 3:return scanned?"[ E ]   Deneme defterini oku":!labPower?null:"[ E ]   Vizörünü tarayıcıya okut";
        case 4:return localPump?"Soğutma hazır":"Pompanın yuvası boş";
        case 5:return labDoors[0].activeSelf?"[ E ]   Dağıtım odasına kestirmeyi aç":null;
        case 6:return redPass?"[ E ]   Aktarım kaydını oku":"[ E ]   Seviye 3 kartını al";
        case 7:return synced?null:"Arşiv karanlık   /   Girişteki hücreye elektrik ver";
        case 8:return !identified?"[ E ]   Sistem kaydını oku":!reported?"[ E ]   Lider'e rapor ver":!deckNodes[3].done?"Kapının yanındaki hücreye elektrik ver":"[ E ]   Sistem kaydını oku";
        case 9:return restarted?"Fener cevap vermiyor":"[ E ]   Fener'i başlat";
        case 10:return "[ E ]   Alt kata in";
        default:return null;
        }
    }
    void ResearchHud(){
        if(!liftMoving && planTaken && DeckNote==null && Input.GetKey(KeyCode.Tab)){deckSeen=true;DeckMapView();}
    }
    // Arşiv karşılaştırması HelmetHud.DrawArchive ile vizörde çizilir.
    internal bool ArchiveOpen=>floorEnded && !liftMoving && !synced && !pumpPower && redPass && AtLabPanel()==7;
    internal int ArchiveShift=>offsetMinutes;
    // Kabine kuzeye bakarak binilir, kapı arkada açılır. Oyuncu dönene kadar uyarı kalır.
    bool FacingBack=>transform.position.z>68.6f && upstairs && transform.forward.z>-.45f;
    string DeckHint(){
        if(FacingBack && liftClock>2.6f)return "KAPI ARKANDA   /   Arkanı dön";
        if(Sealed && !NightVision)return "[ N ]   Gece görüşünü aç";
        if(DeckNote!=null)return null;
        if(liftMoving)return liftClock<4?"ASANSÖR   /   KAT 02":"02   /   ARAŞTIRMA";
        if(!planTaken)return AtPlan?"[ E ]   Kat planını al":"Kat planını al   /   Girişteki ekran";
        if(Input.GetKey(KeyCode.Tab))return null;
        string power=PowerHint();
        if(power!=null)return power;
        if(NightVision && !visionShut && LabAt(transform.position)>0 && RoomBrightness(LabAt(transform.position))>.38f)return "[ N ]   Gece görüşünü kapat";
        int i=AtLabPanel();
        if(i==0){
            if(AtPaper()>=0)return "[ E ]   Notu oku";
            if(!visionTold && !NightVision && InTheDark())return "[ N ]   Gece görüşünü aç";
            return deckSeen?null:"[ TAB ]   Kat planını aç";
        }
        if(ArchiveOpen)return null;
        string text=LabPrompt(i);
        return string.IsNullOrEmpty(text)?null:i==10?text:text+"          [ TAB ]   Plan";
    }
    // Hologramın aynısı. Yanıp sönen nokta oyuncu, önündeki iz baktığı yön.
    void DeckMapView(){
        var map=routeArt.DeckMap;
        if(!map)return;
        float w=Mathf.Min(Screen.width*.62f,Screen.height*.78f*300/248),h=w*248/300;
        var area=new Rect((Screen.width-w)/2,(Screen.height-h)/2,w,h);
        GUI.DrawTexture(area,map);
        if(Mathf.Repeat(Time.unscaledTime*2,1)>.7f)return;
        float k=w/300;
        // Oda aralığı planda 70 x 40, dünyada 16 metre.
        float x=45+140-transform.position.x/16*70,y=40+(transform.position.z-28)/16*40;
        GUI.color=new Color(.41f,1,.83f);
        var ahead=transform.forward;
        for(int j=0;j<4;j++){
            float size=(j==0?6:3.4f-j*.6f)*k;
            GUI.DrawTexture(new Rect(area.x+(x-ahead.x*j*4)*k-size/2,area.y+(y+ahead.z*j*4)*k-size/2,size,size),Texture2D.whiteTexture);
        }
        GUI.color=Color.white;
    }
}

// ==================================================================== Kat 02 elektriği
// Kural tek: enerji borudan akar, tabancanın elektriği akışı başlatır ya da yönünü değiştirir.
public partial class GroundWalk
{
    internal sealed class Pipe {
        public Renderer[] glow;
        float front;
        bool on;
        System.Action arrive;
        public bool Live=>on;
        public void Start(System.Action then){on=true;front=0;arrive=then;}
        public void Full(){on=true;front=glow.Length;arrive=null;Show();}
        public void Stop(){on=false;arrive=null;}
        void Show(){for(int i=0;i<glow.Length;i++)glow[i].enabled=i<front;}
        public void Tick(float dt){
            float goal=on?glow.Length:0;
            if(front==goal)return;
            front=Mathf.MoveTowards(front,goal,dt*(on?13:30));
            Show();
            if(on && front>=goal && arrive!=null){var then=arrive;arrive=null;then();}
        }
    }
    internal sealed class PowerNode {
        public Vector3 at;
        public EnergyCell cell;
        public System.Func<string> blocked;      // boşsa hazır, doluysa neden çalışmadığını söyler
        public System.Action fire;
        public bool fed,done;
    }
    internal readonly System.Collections.Generic.List<PowerNode> deckNodes=new System.Collections.Generic.List<PowerNode>();
    internal Pipe labPipe,coolPipe,pumpPipe,archivePipe,beaconPipe;
    internal sealed class GateGlow {public int gate;public Renderer open,shut;}
    internal readonly System.Collections.Generic.List<GateGlow> gateGlow=new System.Collections.Generic.List<GateGlow>();
    // Enerji çekirdeği: rafta, elde, yerde, yuvada
    internal enum CoreAt {Rack,Hand,Floor,Socket}
    internal Transform core;
    internal static Vector3 CoreRack=>Lab(4)+new Vector3(5.2f,0,2.9f);
    internal static Vector3 CoreSocket=>Lab(4)+new Vector3(0,0,-5.1f);
    CoreAt coreAt;
    PortPlayer.State armed;
    int coreLamp;

    internal void WireNodes(){
        deckNodes[0].fire=()=>labPipe.Start(()=>{
            labPower=true;
            HelmetHud.Notice("LABORATUVARA ELEKTRİK GELDİ");
            UnlockLab(3,"Laboratuvara gir, vizörünü tarayıcıya okut");
        });
        deckNodes[1].blocked=()=>coreAt==CoreAt.Socket?null:"Yuva boş   /   Enerji çekirdeği gerekli";
        deckNodes[1].fire=()=>pumpPipe.Start(()=>{
            localPump=true;
            HelmetHud.Finding("SOĞUTMA HAZIR",new[]{"POMPA|ÇEKİRDEKLE ÇALIŞIYOR"},"FENER İÇİN   1 / 3");
            PostYard();
            UnlockLab(5,"Avludan geçip Sentez odasına git");
        });
        deckNodes[2].blocked=()=>redPass?null:"Seviye 3 kart gerekli";
        deckNodes[2].fire=()=>{
            coolPipe.Stop();
            archivePipe.Start(()=>{
                pumpPower=false;
                HelmetHud.Notice("ARŞİVE ELEKTRİK GELDİ");
                Ambush(7,1.0f,null,3,3,3);
                HelmetHud.SetObjectiveSilent("İki kaydın saatini eşitle");
            });
        };
        deckNodes[3].blocked=()=>reported?null:!identified?"KÂHYA onayı gerekli":"Önce Lider'e rapor ver";
        deckNodes[3].fire=()=>{
            labPipe.Stop();labPower=false;
            beaconPipe.Start(()=>{
                HelmetHud.Notice("FENER KUMANDASINA ELEKTRİK GELDİ");
                UnlockLab(9,"Fener kumandasına gir ve Fener'i başlat");
            });
        };
        coolPipe.Full();
        coreLamp=sources.Count;
        AddSource(4,5.2f,1.1f,2.9f,new Color(.36f,.86f,1),1.0f,4.2f);
        AddSource(4,0,1.9f,-5.1f,new Color(.45f,.85f,1),1.0f,4.6f,Glow.Broken);
    }
    PowerNode DeckTarget(float reach=ElectricReach){
        PowerNode best=null;float near=reach;
        foreach(var n in deckNodes){
            if(n.done)continue;
            var delta=n.at-eye.transform.position;
            float forward=Vector3.Dot(delta,eye.transform.forward),distance=delta.magnitude;
            if(forward<=0 || distance>near || (delta-forward*eye.transform.forward).magnitude>.45f+.05f*distance)continue;
            if(Physics.Raycast(eye.transform.position,delta.normalized,out var hit,distance,PortPlayer.WorldMask,QueryTriggerInteraction.Ignore) && (hit.point-n.at).sqrMagnitude>.3f)continue;
            best=n;near=distance;
        }
        return best;
    }
    void DeckElectric(ref Vector3 target){
        var n=DeckTarget();
        if(n==null){
            if(DeckTarget(20)!=null)HelmetHud.Notice("BAĞLANTI UZAKTA   /   BİRAZ YAKLAŞ",1.6f);
            return;
        }
        target=n.at;
        string why=n.blocked?.Invoke();
        if(why!=null){HelmetHud.Notice(why);Cue(steelHit,n.at,.4f);return;}
        n.fed=true;
    }
    void TickPower(float dt){
        foreach(var n in deckNodes){
            if(n.done || !n.cell.Tick(n.fed,dt))continue;
            n.done=true;
            Cue(nightOn,n.at,.45f);
            n.fire();RefreshPower();
        }
        bool before=labPower,pump=pumpPower,cool=localPump;
        foreach(var pipe in new[]{labPipe,coolPipe,pumpPipe,archivePipe,beaconPipe})pipe.Tick(dt);
        if(before!=labPower || pump!=pumpPower || cool!=localPump){Cue(gateSlide,transform.position,.3f);RefreshPower();}
        foreach(var g in gateGlow){
            bool open=g.gate<0 || !labDoors[g.gate] || !labDoors[g.gate].activeSelf;
            g.open.enabled=open;g.shut.enabled=!open;
        }
        TickCore();
    }
    void TickCore(){
        if(!core)return;
        if(coreAt==CoreAt.Hand){
            // Silaha uzanınca çekirdek yere bırakılır.
            if(player.currentState!=PortPlayer.State.EMPTY_HANDS || Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)){DropCore();return;}
            var head=eye.transform;
            float sway=Mathf.Sin(Time.time*5)*.012f*Mathf.Clamp01(new Vector2(player.velocity.x,player.velocity.z).magnitude*.3f);
            core.position=head.position+head.forward*.80f-head.up*(.46f+sway);
            core.rotation=head.rotation*Quaternion.Euler(-14,0,0);
        }
        var s=sources[coreLamp];
        s.at=core.position+Vector3.up*(coreAt==CoreAt.Hand?.25f:.2f);
        s.lab=Mathf.Max(1,LabAt(core.position));
        sources[coreLamp]=s;
    }
    void DropCore(){
        coreAt=CoreAt.Floor;
        var p=transform.position+transform.forward*.7f;
        if(Physics.Raycast(transform.position,transform.forward,1.1f,PortPlayer.WorldMask,QueryTriggerInteraction.Ignore))p=transform.position;
        p.y=Deck+.30f;
        core.position=p;core.rotation=Quaternion.Euler(0,transform.eulerAngles.y,0);
        Cue(steelHit,p,.55f);
        if(player.currentState==PortPlayer.State.EMPTY_HANDS)player.ChangeState(armed);
    }
    bool NearCore=>core && (coreAt==CoreAt.Rack || coreAt==CoreAt.Floor) && (core.position-transform.position).sqrMagnitude<4.4f;
    bool AtCoreSocket=>coreAt==CoreAt.Hand && (CoreSocket+Vector3.up-transform.position).sqrMagnitude<9.5f;
    bool UseCore(){
        if(AtCoreSocket){
            coreAt=CoreAt.Socket;
            core.position=CoreSocket+Vector3.up*1.52f;core.rotation=Quaternion.identity;
            Cue(steelHit,core.position,.8f);
            player.ChangeState(PortPlayer.State.PISTOL);
            HelmetHud.SetObjectiveSilent("Yuvadaki hücreye tabancayla elektrik ver");
            return true;
        }
        if(!NearCore)return false;
        if(coreAt==CoreAt.Rack)Ambush(4,.7f,null,1,1);
        armed=player.currentState==PortPlayer.State.EMPTY_HANDS?PortPlayer.State.PISTOL:player.currentState;
        coreAt=CoreAt.Hand;
        player.ChangeState(PortPlayer.State.EMPTY_HANDS);
        Cue(ping,core.position,.5f);
        HelmetHud.SetObjectiveSilent("Çekirdeği pompanın önündeki yuvaya tak");
        return true;
    }
    string PowerHint(){
        if(coreAt==CoreAt.Hand)return AtCoreSocket?"[ E ]   Çekirdeği yuvaya tak":"Çekirdek elinde   /   Tıklarsan bırakırsın";
        if(NearCore)return "[ E ]   Enerji çekirdeğini al";
        var n=DeckTarget();
        if(n==null)return null;
        string why=n.blocked?.Invoke();
        if(why!=null)return why;
        return player.currentState==PortPlayer.State.PISTOL?"Sağ tık basılı tut ve bırak   /   ELEKTRİK":"[ 1 ]   Tabanca   /   Sağ tık basılı tut ve bırak";
    }
}

internal sealed partial class HallKit
{
    const int Neon=0x3dff7a;
    // Neon boru. Kapalıyken koyu çelik, akım gelince parça parça yanar.
    GroundWalk.Pipe Conduit(Transform root,params Vector3[] path){
        var lit=new List<Renderer>();
        var pieces=new List<Vector3>();
        for(int i=1;i<path.Length;i++){
            Vector3 a=path[i-1],b=path[i];
            Tube(a,b,.05f,Navy);
            int n=Mathf.Max(1,Mathf.RoundToInt((b-a).magnitude/1.1f));
            for(int k=0;k<n;k++){
                var from=Vector3.Lerp(a,b,k/(float)n);pieces.Add(from);pieces.Add(Vector3.Lerp(a,b,(k+1f)/n));
                var way=(b-a).normalized*.045f;
                Tube(from-way,from+way,.10f,Steel);
            }
            Tube(b-(b-a).normalized*.07f,b+(b-a).normalized*.07f,.105f,Edge);
        }
        Flush("Boru • Gövde",root);
        selfLit=true;
        for(int k=0;k<pieces.Count;k+=2){
            Tube(pieces[k],pieces[k+1],.066f,Ice);
            for(int c=0;c<colors.Count;c++){var shade=colors[c];shade.a=200;colors[c]=shade;}
            var r=Flush("Boru • Akım",root);r.enabled=false;lit.Add(r);
        }
        selfLit=false;
        return new GroundWalk.Pipe{glow=lit.ToArray()};
    }
    void Node(GroundWalk owner,Transform root,Vector3 at,float yaw){
        selfLit=true;
        // Duvardan taşan yuva, hücre uzaktan seçilsin
        At(at,yaw);
        Part(0,0,-.05f,.86f,1.36f,.16f,Navy,.10f);
        foreach(int s in new[]{-1,1}){Part(s*.36f,0,.05f,.05f,1.1f,.03f,Ice,glow:true);Bolt(s*.36f,.60f,.05f,.03f);Bolt(s*.36f,-.60f,.05f,.03f);}
        Flush("Enerji yuvası",root);
        var cell=Cell(at,yaw,root);
        selfLit=false;
        owner.deckNodes.Add(new GroundWalk.PowerNode{at=at+Quaternion.Euler(0,yaw,0)*Vector3.back*.2f,cell=cell});
    }
    void Power(GroundWalk owner,Transform root){
        Vector3 L(int lab,float x,float y,float z)=>GroundWalk.Lab(lab)+new Vector3(x,y,z);
        const float run=4.72f;
        Node(owner,root,L(2,-7.70f,1.5f,-3.1f),-90);
        owner.labPipe=Conduit(root,L(2,-7.66f,2.1f,-3.1f),L(2,-7.66f,run,-3.1f),L(2,-7.66f,run,0),L(3,0,run,0),L(3,0,2.35f,0));
        Node(owner,root,GroundWalk.CoreSocket+new Vector3(0,.74f,.50f),180);
        owner.coolPipe=Conduit(root,L(4,0,run,7.7f),L(4,0,run,-5.1f),L(4,0,2.35f,-5.1f));
        owner.pumpPipe=Conduit(root,L(4,-.62f,.62f,-5.1f),L(4,-.62f,.62f,-6.2f),L(4,.62f,.62f,-6.2f),L(4,.62f,1.6f,-6.2f));
        Node(owner,root,L(7,2.95f,1.5f,-7.70f),180);
        owner.archivePipe=Conduit(root,L(7,2.95f,2.1f,-7.66f),L(7,2.95f,run,-7.66f),L(7,0,run,-7.66f),L(7,0,run,0),L(7,0,2.35f,0));
        Node(owner,root,L(8,3.1f,1.5f,7.70f),0);
        owner.beaconPipe=Conduit(root,L(8,3.1f,2.1f,7.66f),L(8,3.1f,run,7.66f),L(8,0,run,7.66f),L(9,0,run,0),L(9,0,2.35f,0));
        // Çekirdek yuvası: ortası boş kaide, üstte borunun açık ucu
        At(GroundWalk.CoreSocket,0);
        Guard(0,.65f,0,1.1f,1.3f,.9f);
        Part(0,.10f,0,1.3f,.20f,1.1f,Ink,.06f);Part(0,.66f,0,1.02f,.96f,.80f,Navy,.06f);
        Part(0,1.18f,0,1.16f,.10f,.94f,Steel,.05f);
        foreach(int s in new[]{-1,1}){Part(s*.42f,1.52f,0,.10f,.62f,.30f,White,.02f);Part(s*.36f,1.52f,0,.03f,.44f,.14f,Ice,glow:true);}
        Can(0,2.30f,0,.24f,.12f,Steel,false,12);Can(0,2.20f,0,.15f,.10f,Brass,false,12);
        Flush("Çekirdek yuvası",root);
        // Raf
        At(GroundWalk.CoreRack,0);
        Guard(0,.4f,0,.9f,.8f,.7f);
        Part(0,.40f,0,.86f,.80f,.66f,Steel,.05f);Part(0,.83f,0,.96f,.07f,.76f,White,.02f);
        foreach(int s in new[]{-1,1})Part(s*.36f,.99f,0,.07f,.26f,.4f,Edge,.01f);
        selfLit=true;Part(0,.50f,.34f,.5f,.10f,.02f,Ice,glow:true);selfLit=false;
        Flush("Çekirdek rafı",root);
        // Çekirdek: iki kapak arasında mavi sütun
        At(Vector3.zero,0);
        foreach(int s in new[]{-1,1}){Can(0,s*.23f,0,.17f,.10f,Steel,false,12);Can(0,s*.165f,0,.14f,.04f,Brass,false,12);}
        for(int k=0;k<4;k++){float a=k*Mathf.PI/2;Can(.145f*Mathf.Cos(a),0,.145f*Mathf.Sin(a),.018f,.40f,Edge,false,6);}
        Part(0,.33f,0,.26f,.04f,.05f,Edge);foreach(int s in new[]{-1,1})Part(s*.11f,.30f,0,.03f,.08f,.05f,Edge);
        selfLit=true;Can(0,0,0,.095f,.30f,Pale,true,12);Can(0,0,0,.115f,.10f,Ice,true,12);selfLit=false;
        owner.core=Flush("Enerji çekirdeği",root).transform;
        owner.core.position=GroundWalk.CoreRack+Vector3.up*1.15f;
    }
    readonly List<Vector4> frames=new List<Vector4>();      // xyz kapı ortası, w = kapı no * 4 + yön
    void GateFrames(GroundWalk owner,Transform root){
        foreach(var f in frames){
            int code=Mathf.RoundToInt(f.w),gate=code/4-1,turn=code%4;
            var g=new GroundWalk.GateGlow{gate=gate};
            for(int k=0;k<2;k++){
                At(new Vector3(f.x,f.y,f.z),turn*90);
                selfLit=true;
                int hue=k==0?Neon:0xff4030;
                foreach(int s in new[]{-1,1}){Part(s*2.14f,1.75f,0,.06f,2.9f,.43f,hue,glow:true);Part(s*2.3f,.35f,0,.10f,.10f,.44f,hue,glow:true);}
                Part(0,3.16f,0,4.3f,.055f,.43f,hue,glow:true);
                selfLit=false;
                var r=Flush(k==0?"Kapı • Açık":"Kapı • Kilitli",root);
                if(k==0)g.open=r;else g.shut=r;
            }
            owner.gateGlow.Add(g);
        }
    }
    // Duvarın içinden geçen Öz kanalları. Yalnız Öz'ün bulunduğu odalarda.
    void AmberInlay(){
        foreach(float y in new[]{1.70f,1.86f}){
            Part(0,y,0,15.4f,.09f,.375f,Ink);
            for(int j=0;j<7;j++)Part((j-3)*2.2f+(y>1.8f?.25f:0),y,0,1.9f,.045f,.40f,Honey,glow:true);
        }
        foreach(int s in new[]{-1,1}){
            Part(s*3.13f,3.2f,0,.16f,2.7f,.38f,Ink);
            for(int j=0;j<4;j++)Part(s*3.13f,2.1f+j*.66f,0,.06f,.5f,.40f,Honey,glow:true);
            Part(s*3.13f,1.78f,0,.34f,.34f,.41f,Steel,.05f);Part(s*3.13f,1.78f,0,.16f,.16f,.43f,Honey,glow:true,sides:6);
        }
    }
}

// ==================================================================== Kat 02 pusuları
// Her pusudan önce menfez sarsılır ve toz döker. Yaratık kırılan delikten iner.
public partial class GroundWalk
{
    sealed class Timed {public float left;public System.Action act;}
    readonly List<Timed> deckLater=new List<Timed>();
    void Later(float seconds,System.Action act)=>deckLater.Add(new Timed{left=seconds,act=act});
    void TickDeckFoes(float dt){
        if(HelmetHud.CardUp)return;            // ortadaki bilgi okunurken kimse saldırmaz
        TickSeal(dt);
        for(int i=deckLater.Count-1;i>=0;i--){
            var t=deckLater[i];
            if((t.left-=dt)>0)continue;
            deckLater.RemoveAt(i);t.act();
        }
    }
    // Yalnız ses ve kırılan menfez. İçinden kimse çıkmaz.
    void FakeHatch(int hatch,float delay){
        int h=routeArt.DeckHatch(hatch);
        if(h<0)return;
        Later(delay,()=>{routeArt.ShakeHatch(h,1.05f);Cue(rattles[hatch%2],routeArt.HatchPoint(h),.95f);PlayDeckAccent(deckWarning,1f,.09f);});
        Later(delay+1.1f,()=>{routeArt.BreakHatch(h);Cue(ventBreak,routeArt.HatchPoint(h),1);});
    }
    // ---- kilitli pusu: kapılar kapanır, oda zifiri karanlık kalır, içeridekiler ölünce açılır.
    int sealRoom;
    float trapAge;
    int sealLeft;
    System.Action sealDone;
    readonly List<int> sealGates=new List<int>();
    readonly List<PortCreature> sealFoes=new List<PortCreature>();
    bool labBurnt,sixDark;
    internal bool Sealed=>sealRoom>0;
    static int[] GatesOf(int room)=>room==3?new[]{3,4}:room==4?new[]{4,5}:room==7?new[]{7,1,8}:room==9?new[]{9,10}:new int[0];
    void Ambush(int room,float delay,System.Action done,params int[] mouths)=>Later(delay,()=>Seal(room,done,mouths));
    void Seal(int room,System.Action done,int[] mouths){
        var from=transform.position-Lab(room);
        if(sealRoom>0 || Mathf.Abs(from.x)>7 || Mathf.Abs(from.z)>7){Ambush(room,.3f,done,mouths);return;}      // oyuncu içeri girene kadar bekler
        sealRoom=room;trapAge=0;sealLeft=mouths.Length;sealDone=done;
        sealFoes.Clear();sealGates.Clear();
        foreach(int g in GatesOf(room))if(labDoors[g] && !labDoors[g].activeSelf){
            labDoors[g].SetActive(true);sealGates.Add(g);
            Cue(gateSlide,labDoors[g].GetComponent<BoxCollider>().center,.8f);
        }
        routeArt.Blind(Lab(room));
        Cue(outage,transform.position,.8f);Cue(steelHit,transform.position,.6f,.35f);
        HelmetHud.Notice("ELEKTRİK KESİLDİ   /   KAPILAR KİLİTLENDİ",3.4f);
        var seen=new List<int>();
        for(int i=0;i<mouths.Length;i++){
            int h=routeArt.DeckHatch(mouths[i]);
            float t=2.7f+i*1.5f;
            if(h<0){sealLeft--;continue;}
            if(!seen.Contains(h)){
                seen.Add(h);
                int voice=h%2;
                Later(t-1.15f,()=>{routeArt.ShakeHatch(h,1.1f);Cue(rattles[voice],routeArt.HatchPoint(h),.95f);PlayDeckAccent(deckWarning,voice==0?1f:.944f,.09f);});
                Later(t,()=>{routeArt.BreakHatch(h);Cue(ventBreak,routeArt.HatchPoint(h),1);});
            }
            Later(t+.15f,()=>{
                sealLeft--;
                DropFoe(routeArt.HatchPoint(h));
                sealFoes.Add(hostiles[hostiles.Count-1]);
            });
        }
    }
    void TickSeal(float dt){
        if(sealRoom==0)return;
        trapAge+=dt;
        bool alive=sealLeft>0 || sealFoes.Exists(c=>c && !c.IsCorpse);
        if(alive && trapAge<100)return;                     // yaratık sıkışırsa oyuncu içeride kalmasın
        if(sealRoom==3)labBurnt=true;
        sealRoom=0;
        routeArt.Unblind();
        foreach(int g in sealGates){labDoors[g].SetActive(false);Cue(gateSlide,labDoors[g].GetComponent<BoxCollider>().center,.6f);}
        Cue(ping,transform.position,.4f);
        HelmetHud.Notice("KAPILAR AÇILDI",2.6f);
        RefreshPower();
        var then=sealDone;sealDone=null;then?.Invoke();
    }
    void DropFoe(Vector3 mouth){
        encounter.StartCombat();
        SpawnVisitor(mouth.x,mouth.y-.75f,mouth.z);
        // Keep the first arrival strongest, even when two vents open together.
        float gap=Time.time-lastFright;
        if(gap>.55f){
            frightStep=gap>2.4f?0:(frightStep%2)+1;
            PlayDeckAccent(deckFright,frightStep==0?1f:frightStep==1?1.06f:.94f,frightStep==0?.135f:.085f);
            lastFright=Time.time;
        }
    }
    // ---- vizördeki ok: sıradaki yer ve adı. Başka odadaysa önce geçilecek kapıyı gösterir.
    static readonly string[] LabNames={"","GİRİŞ","DAĞITIM","ÖZ LABORATUVARI","SOĞUTMA","AVLU","SENTEZ","ARŞİV","KÂHYA","FENER KUMANDASI","DERİN ASANSÖR"};
    readonly int[] via=new int[11];
    static int GateOf(int a,int b){
        if(a>b){int t=a;a=b;b=t;}
        return b==a+1?b:a==2 && b==5?0:a==2 && b==7?1:-1;
    }
    int NextRoom(int from,int to){
        for(int i=0;i<via.Length;i++)via[i]=0;
        var line=new Queue<int>();line.Enqueue(to);via[to]=to;
        while(line.Count>0){
            int at=line.Dequeue();
            for(int j=1;j<=10;j++){
                int g=GateOf(at,j);
                if(via[j]!=0 || g<0 || (labDoors[g] && labDoors[g].activeSelf))continue;
                via[j]=at;
                if(j==from)return at;
                line.Enqueue(j);
            }
        }
        return 0;
    }
    internal bool DeckGuide(out Vector3 at,out string name){
        at=Vector3.zero;name=null;
        if(!floorEnded || !upstairs || DeckNote!=null || sealRoom>0 || (liftMoving && liftClock<4))return false;
        int room;
        void Aim(int lab,Vector3 p,string what,ref Vector3 to,ref string label,out int home){home=lab;to=p;label=what;}
        Vector3 Desk(int lab)=>Lab(lab)+Vector3.up*1.75f;
        if(!planTaken)Aim(1,PlanPoint,"KAT PLANI",ref at,ref name,out room);
        else if(!labPower && !scanned)Aim(2,deckNodes[0].at,"ELEKTRİK VER",ref at,ref name,out room);
        else if(!scanned)Aim(3,Desk(3),"TARAYICI",ref at,ref name,out room);
        else if(!localPump){
            if(coreAt==CoreAt.Hand)Aim(4,CoreSocket+Vector3.up*1.6f,"ÇEKİRDEĞİ YUVAYA TAK",ref at,ref name,out room);
            else if(coreAt==CoreAt.Socket)Aim(4,deckNodes[1].at,"ELEKTRİK VER",ref at,ref name,out room);
            else Aim(Mathf.Max(1,LabAt(core.position)),core.position,"ENERJİ ÇEKİRDEĞİ",ref at,ref name,out room);
        }
        else if(!redPass)Aim(6,Desk(6),"SEVİYE 3 KARTI",ref at,ref name,out room);
        else if(!deckNodes[2].done)Aim(7,deckNodes[2].at,"ELEKTRİK VER",ref at,ref name,out room);
        else if(!synced){
            if(ArchiveOpen)return false;
            Aim(7,Desk(7),"ARŞİV KAYDI",ref at,ref name,out room);
        }
        else if(!reported)Aim(8,Desk(8),identified?"LİDERE RAPOR VER":"KÂHYA KONSOLU",ref at,ref name,out room);
        else if(!deckNodes[3].done)Aim(8,deckNodes[3].at,"ELEKTRİK VER",ref at,ref name,out room);
        else if(!restarted)Aim(9,Desk(9),"FENERİ BAŞLAT",ref at,ref name,out room);
        else Aim(10,Desk(10),"DERİN ASANSÖR",ref at,ref name,out room);
        int here=LabAt(transform.position);
        if(here==0 || here==room)return true;
        int next=NextRoom(here,room);
        if(next==0)return true;
        at=(Lab(here)+Lab(next))*.5f+Vector3.up*2.2f;
        name=LabNames[next];
        return true;
    }
    void PostDeckSoldier(Vector3 at,bool shotgun,bool alert){
        encounter.StartCombat();
        var cap=PortData.Root.soldier.cap;
        var go=new GameObject("Kat 02 • Nöbetçi");
        at.y=Deck-cap.y+cap.height*.5f;
        go.transform.position=at;
        var soldier=go.AddComponent<PortSoldier>();
        if(shotgun)soldier.ArmShotgun();
        if(alert)soldier.AlertFinal();
    }
    bool yardPosted;
    // Avlunun kapısı açılmadan hemen önce yerleşirler, gözün önünde belirmezler.
    void PostYard(){
        if(yardPosted)return;
        yardPosted=true;
        PostDeckSoldier(Lab(5)+new Vector3(3.2f,0,4.7f),false,false);
        PostDeckSoldier(Lab(5)+new Vector3(3.0f,0,-4.8f),false,false);
        PostDeckSoldier(Lab(5)+new Vector3(5.4f,0,.9f),true,false);
        Loot.Give(LootKind.Armor,Lab(5)+new Vector3(5.4f,.05f,4.4f));
        Loot.Give(LootKind.Oz,Lab(5)+new Vector3(5.0f,.05f,-3.0f));
    }
    void BeaconWave(){
        // Karanlıkta üç yaratık, kapılar açılınca KÂHYA odasından gelen iki asker.
        Ambush(9,.6f,()=>{
            PostDeckSoldier(Lab(8)+new Vector3(-5.4f,0,1.2f),true,true);
            PostDeckSoldier(Lab(8)+new Vector3(5.6f,0,1.4f),false,true);
        },4,4,5);
    }
}

// Kat 02'nin kanı, hasarı ve ölüleri
public sealed partial class RouteArt
{
    readonly Dictionary<string,Texture2D> stains=new Dictionary<string,Texture2D>();
    int deckHatch=-1;
    Material deckMetal;
    readonly Mesh[] deckCube=new Mesh[4];
    internal int DeckHatch(int i)=>deckHatch<0 || deckHatch+i>=hatches.Count?-1:deckHatch+i;
    Texture2D Stain(string id){
        if(stains.TryGetValue(id,out var tex))return tex;
        var file=Resources.Load<TextAsset>("Port/KN/"+id);
        if(file){
            tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
            tex.LoadImage(file.bytes);Resources.UnloadAsset(file);
            tex.filterMode=FilterMode.Point;tex.wrapMode=TextureWrapMode.Clamp;assets.Add(tex);
        }else Debug.LogWarning("Eksik iz: "+id);
        return stains[id]=tex;
    }
    // Yükseklik verilir, genişlik resmin oranından gelir.
    Transform Mark(string id,int lab,float x,float y,float z,float yaw,float height,bool floor=false){
        var tex=Stain(id);
        var shader=Resources.Load<Shader>("DeckGloss");
        if(!tex || !shader || !shader.isSupported)return null;
        var t=Plane("İz "+id,tex,GroundWalk.Lab(lab)+new Vector3(x,y,z),yaw,height*tex.width/tex.height,height);
        if(floor)t.rotation=Quaternion.Euler(90,yaw,0);
        t.GetComponent<Renderer>().sharedMaterial=StainInk(id,tex,shader);
        return t;
    }
    float layer;
    void Pool(string id,int lab,float x,float z,float yaw,float height){layer+=.0004f;Mark(id,lab,x,.030f+layer%.030f,z,yaw,height,true);}
    void Dead(int kind,int lab,float x,float z){
        float tall=kind==1?.72f:1.36f;
        var t=Mark("Ceset"+kind,lab,x,tall*.5f-(kind==1?.03f:.0f),z,0,tall);
        if(t)consoles.Add(t);
    }
    // Maskeli araştırmacı: zemin kattaki S15 ile aynı beden, kanlı ve bu katın ışığını alır.
    void Masked(int lab,float x,float z,bool flip=false){
        var tex=Stain("Ceset3");
        var shader=Resources.Load<Shader>("DeckGloss");
        if(!tex || !shader || !shader.isSupported)return;
        var body=Plane("Maskeli araştırmacı",tex,GroundWalk.Lab(lab)+new Vector3(x,.03f,z),0,1,1);
        var mesh=new Mesh{name="Maskeli araştırmacı / kıvrım"};assets.Add(mesh);
        var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
        // Yere yatan kısım öne uzanır, dizi ve kaskı yerden kalkar.
        foreach(var row in new[]{(84f,0f,-.48f),(62f,0f,-.10f),(55f,.025f,.02f),(46f,.145f,.11f),(21f,.50f,.36f)}){
            int k=v.Count;
            v.Add(new Vector3(-.98f,row.Item2,row.Item3));v.Add(new Vector3(.98f,row.Item2,row.Item3));
            float l=8/128f,r=120/128f;
            uv.Add(new Vector2(flip?r:l,1-row.Item1/96));uv.Add(new Vector2(flip?l:r,1-row.Item1/96));
            if(k>0)tri.AddRange(new[]{k-2,k,k+1,k-2,k+1,k-1});
        }
        mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);mesh.RecalculateBounds();
        body.GetComponent<MeshFilter>().sharedMesh=mesh;
        body.GetComponent<Renderer>().sharedMaterial=StainInk("Ceset3",tex,shader);
        consoles.Add(body);
        Pool("Kan1",lab,x,z,(x*77+z*31)%360,1.9f);
    }
    readonly Dictionary<string,Material> stainInk=new Dictionary<string,Material>();
    Material StainInk(string id,Texture2D tex,Shader shader){
        if(stainInk.TryGetValue(id,out var m))return m;
        m=new Material(shader){mainTexture=tex};m.SetFloat("_Print",2);assets.Add(m);
        return stainInk[id]=m;
    }
    // Duvarlara ve yere yayılan izler. Kapı ağızlarına gelmez, afiş ve dolapların arkasında kalır. Her açılışta aynıdır.
    void Carnage(int lab,int walls,int floor,int seed){
        var rng=new System.Random(seed);
        float R(float a,float b)=>a+(b-a)*(float)rng.NextDouble();
        for(int i=0;i<walls;i++){
            int side=i%4;
            if(lab==1 && side==1)side=3;                       // camlı duvar
            float along=(rng.Next(2)==0?-1:1)*R(3.5f,6.9f);
            int pick=rng.Next(10);
            string id=pick<5?"Kan3":pick<7?"Kan5":pick==7?"Pence":pick==8?"Catlak":"Kursun";
            float tall=id=="Kan3"?R(1.5f,3.1f):id=="Kan5"?.62f:id=="Pence"?R(1.1f,1.7f):id=="Catlak"?R(1.6f,2.6f):.85f;
            if(id=="Kan3")along=Mathf.Sign(along)*Mathf.Clamp(Mathf.Abs(along),2.4f+tall*.46f,7.7f-tall*.46f);
            float y=id=="Kan5"?R(1.1f,1.7f):Mathf.Clamp(R(1.2f,3.0f),tall*.5f+.05f,4.7f-tall*.5f);
            layer+=.0004f;
            float off=7.72f-layer%.012f;
            float yaw=side*90;
            var p=side==0?new Vector3(along,y,off):side==1?new Vector3(off,y,along):side==2?new Vector3(along,y,-off):new Vector3(-off,y,along);
            Mark(id,lab,p.x,p.y,p.z,yaw,tall);
        }
        for(int i=0;i<floor;i++){
            int pick=rng.Next(6);
            string id=pick<2?"Kan1":pick<4?"Kan2":pick==4?"Kan4":"Yanik";
            Pool(id,lab,R(-6.4f,6.4f),R(-6.4f,6.4f),R(0,360),id=="Kan4"?R(2.8f,4.8f):R(1.1f,2.3f));
        }
    }
    void MoreMess(){
        Carnage(1,13,7,11);Carnage(2,12,7,12);Carnage(3,16,9,13);Carnage(4,16,9,14);Carnage(5,16,9,15);
        Carnage(7,16,10,17);Carnage(8,11,7,18);Carnage(9,20,12,19);Carnage(10,14,8,20);
        Masked(1,-1.2f,5.4f);Masked(2,3.4f,2.4f,true);Masked(3,-1.6f,-6.0f);Masked(3,1.8f,3.2f,true);
        Masked(4,-3.6f,5.4f,true);Masked(4,2.2f,-3.6f);Masked(5,-1.6f,-4.6f);Masked(5,.8f,5.9f,true);
        Masked(7,1.2f,1.4f,true);Masked(7,-.6f,-4.6f);Masked(8,-2.6f,1.6f);Masked(9,-1.7f,-5.6f,true);
        Masked(9,5.9f,1.6f);Masked(9,-5.6f,.8f,true);Masked(10,-2.0f,-3.6f);
    }
    // Pusuda odanın ekranları ve ışıklı yazıları da söner.
    readonly List<Renderer> blind=new List<Renderer>();
    internal void Blind(Vector3 middle){
        foreach(var r in art.GetComponentsInChildren<Renderer>()){
            var d=r.bounds.center-middle;
            if(Mathf.Abs(d.x)>7.9f || Mathf.Abs(d.z)>7.9f || d.y<-1 || d.y>9 || r.forceRenderingOff)continue;
            if(!r.sharedMaterial || r.sharedMaterial.shader!=shader || r.name.StartsWith("Düşen"))continue;
            r.forceRenderingOff=true;blind.Add(r);
        }
    }
    internal void Unblind(){foreach(var r in blind)if(r)r.forceRenderingOff=false;blind.Clear();}
    void DeckMess(){
        MoreMess();
        // 01: biri asansöre ulaşamadan ölmüş
        Pool("Kan4",1,.5f,-2.2f,176,5.2f);Pool("Kan1",1,1.1f,-5.6f,20,1.9f);Dead(1,1,1.3f,-5.7f);
        Mark("Kan3",1,-7.71f,2.0f,-1.2f,-90,2.3f);Mark("Kan5",1,-2.42f,1.5f,-2.0f,90,.62f);Pool("Kan2",1,-4.2f,.6f,70,1.3f);
        Mark("Catlak",1,5.4f,3.2f,-7.71f,180,1.9f);
        // 02: izler laboratuvara gidiyor
        Pool("Kan4",2,-4.6f,1.0f,94,4.6f);Pool("Kan2",2,2.9f,-3.2f,140,1.2f);
        Mark("Catlak",2,7.71f,3.6f,6.2f,90,2.2f);Mark("Kursun",2,3.4f,2.2f,7.71f,0,.8f);Mark("Pas",2,-7.71f,4.0f,6.4f,-90,2.2f);
        // 03
        Pool("Kan1",3,-6.4f,-4.4f,60,1.8f);Dead(2,3,-7.05f,-4.2f);Mark("Kan3",3,-7.71f,1.75f,-4.2f,-90,2.3f);
        Mark("Kan3",3,7.71f,1.9f,3.7f,90,2.0f);Pool("Kan2",3,5.6f,3.6f,0,1.4f);Pool("Kan4",3,6.0f,.6f,88,3.6f);
        Mark("Catlak",3,3.6f,3.7f,7.71f,0,1.8f);
        // 04
        Pool("Kan1",4,3.0f,-1.6f,130,2.0f);Dead(1,4,3.1f,-1.5f);Mark("Kan3",4,7.71f,2.2f,5.6f,90,2.2f);
        Mark("Kursun",4,7.71f,2.1f,-6.2f,90,.8f);Pool("Yanik",4,-1.6f,-3.4f,0,1.9f);
        Mark("Pas",4,-3.4f,3.7f,-7.71f,180,2.4f);Mark("Pas",4,2.4f,3.6f,-7.71f,180,2.0f);Mark("Pas",4,-7.71f,3.7f,2.3f,-90,2.4f);
        // 05: askerler avluyu tutamamış
        Pool("Kan1",5,-5.2f,-3.9f,0,2.0f);Pool("Kan2",5,2.6f,-1.8f,40,1.4f);Pool("Yanik",5,-.9f,4.6f,30,2.0f);
        Mark("Kursun",5,4.4f,2.0f,7.71f,0,.9f);Mark("Kursun",5,-7.71f,1.8f,-4.2f,-90,.9f);Mark("Kan3",5,-7.71f,1.8f,3.6f,-90,2.0f);
        // 06 bilerek tertemiz
        // 07
        Pool("Kan4",7,-.7f,-3.7f,4,5.2f);Pool("Kan4",7,-4.4f,.9f,82,4.4f);Pool("Kan1",7,-1.1f,1.9f,200,2.1f);Dead(1,7,-1.2f,2.4f);
        Mark("Kan3",7,-3.9f,1.9f,7.71f,0,2.5f);Mark("Kan5",7,2.36f,1.5f,-7.52f,180,.62f);Mark("Pas",7,7.71f,3.8f,4.6f,90,2.4f);Mark("Catlak",7,-5.6f,3.2f,-7.71f,180,2.0f);
        // 08
        Mark("Kan5",8,2.62f,1.4f,7.52f,0,.62f);Pool("Kan2",8,1.8f,4.6f,0,1.3f);Pool("Kan4",8,.7f,5.6f,2,4.0f);
        // 09
        Pool("Kan4",9,.7f,-4.6f,2,5.6f);Pool("Kan1",9,3.6f,-1.6f,300,2.3f);Dead(1,9,3.6f,-1.7f);
        Dead(2,9,-7.0f,3.9f);Pool("Kan1",9,-6.4f,3.8f,90,1.7f);Mark("Kan3",9,-7.71f,1.8f,3.9f,-90,2.4f);
        Mark("Kan3",9,7.71f,2.0f,-2.9f,90,2.4f);Mark("Catlak",9,-7.71f,3.3f,-3.4f,-90,2.4f);Mark("Yanik",9,3.6f,2.6f,-7.71f,180,1.8f);Mark("Kursun",9,-4.2f,2.0f,-7.71f,180,.9f);
        // 10
        Pool("Kan4",10,3.6f,.4f,92,4.4f);Pool("Kan2",10,-5.2f,-2.8f,10,1.4f);Mark("Pas",10,-2.2f,3.7f,7.71f,0,2.4f);
    }
    void DeckHatches(){
        var shader=Resources.Load<Shader>("DeckGloss");
        if(!shader || !shader.isSupported)shader=Resources.Load<Shader>("HallKit");
        if(!shader || !metal)return;
        deckMetal=new Material(shader);assets.Add(deckMetal);
        deckCube[0]=TintCube(C(0x8191a5,0));deckCube[1]=TintCube(C(0xffad49,200));deckCube[2]=TintCube(C(0x9aa4ad,0));deckCube[3]=TintCube(C(0x04070b,0));
        deckHatch=hatches.Count;
        foreach(var p in new[]{GroundWalk.Lab(3)+new Vector3(2.1f,0,-2.2f),GroundWalk.Lab(4)+new Vector3(-2.1f,0,3.0f),GroundWalk.Lab(6)+new Vector3(-2.1f,0,2.4f),
            GroundWalk.Lab(7)+new Vector3(.0f,0,3.9f),GroundWalk.Lab(9)+new Vector3(-2.0f,0,.6f),GroundWalk.Lab(9)+new Vector3(2.0f,0,-.5f)}){
            var h=new CeilingHatch{at=p+Vector3.up*4.42f,width=1.7f,depth=1.7f,deck=true};
            hatches.Add(h);
            foreach(int s in new[]{-1,1}){
                Put(h,0,h.at+new Vector3(s*.93f,.28f,0),new Vector3(.12f,.62f,1.98f));
                Put(h,0,h.at+new Vector3(0,.28f,s*.93f),new Vector3(1.98f,.62f,.12f));
                Put(h,0,h.at+new Vector3(s*.93f,-.03f,0),new Vector3(.20f,.07f,2.06f));
                Put(h,0,h.at+new Vector3(0,-.03f,s*.93f),new Vector3(2.06f,.07f,.20f));
            }
            Put(h,3,h.at+Vector3.up*.48f,new Vector3(1.8f,.06f,1.8f));
            Bars(h);
        }
    }
}

// Devrilmiş ve kırılmış eşyalar
internal sealed partial class HallKit
{
    static float R(int seed){float v=Mathf.Sin(seed*12.9898f)*43758.547f;return v-Mathf.Floor(v);}
    void Shards(Vector3 p,float spread,int n,int seed,int color=Pale){
        for(int i=0;i<n;i++){
            float a=R(seed+i*3)*6.283f,d=spread*Mathf.Sqrt(R(seed+i*3+1)),w=.05f+.11f*R(seed+i*3+2);
            At(p+new Vector3(Mathf.Cos(a)*d,.012f+i%4*.003f,Mathf.Sin(a)*d),R(seed+i*7)*360);
            Part(0,0,0,w,.012f,w*(.5f+R(seed+i*5)),color);
        }
    }
    void Papers(Vector3 p,float spread,int n,int seed){
        for(int i=0;i<n;i++){
            float a=R(seed+i*3)*6.283f,d=spread*Mathf.Sqrt(R(seed+i*3+1));
            At(p+new Vector3(Mathf.Cos(a)*d,.014f+i%5*.003f,Mathf.Sin(a)*d),R(seed+i*7)*360);
            Part(0,0,0,.30f,.008f,.42f,i%3==0?0xd9cfae:White);
            for(int j=0;j<4;j++)Part(-.02f,.006f,-.13f+j*.08f,.20f-.04f*(j%2),.004f,.016f,Steel);
        }
    }
    void FallenLocker(Vector3 p,float yaw){
        At(p,yaw);Guard(0,.30f,0,2.1f,.60f,.95f);
        Part(0,.30f,0,2.06f,.56f,.90f,Steel,.03f);Part(0,.595f,0,1.94f,.04f,.80f,Grey);
        foreach(int s in new[]{-1,1}){Part(s*.5f,.62f,0,.86f,.03f,.70f,White);for(int k=0;k<3;k++)Part(s*.5f+.22f,.64f,-.12f+k*.12f,.26f,.012f,.04f,Navy);}
        Part(-.55f,.40f,.78f,.90f,.03f,.72f,White,0,7);Part(.72f,.09f,.80f,.46f,.10f,.34f,0x7d8b99);      // açılmış kapak, dökülmüş önlük
        Part(.30f,.05f,.96f,.34f,.07f,.22f,White);
    }
    void FallenCot(Vector3 p,float yaw){
        At(p,yaw);Guard(0,.45f,0,.55f,.9f,2.2f);
        Part(-.10f,.47f,0,.12f,.90f,2.16f,Navy,.02f);Part(.02f,.47f,0,.12f,.78f,2.0f,White,.02f);
        foreach(int s in new[]{-1,1}){Part(-.42f,.47f,s*.72f,.56f,.05f,.05f,Edge);Can(-.70f,.47f,s*.72f,.08f,.05f,Ink);Part(-.42f,.80f,s*.72f,.56f,.05f,.05f,Edge);}
        Part(.42f,.03f,.30f,.62f,.05f,1.0f,White);Part(.60f,.05f,-.20f,.30f,.05f,.5f,0x8a1a18);
    }
    // Üstü çarşafla örtülü beden. Sedyede ya da yerde.
    void Sheeted(Vector3 p,float yaw,float y,bool bag=false){
        int cloth=bag?0x1b222e:0xb9c4cc,fold=bag?0x2c3646:0x95a3ae;
        At(p,yaw);
        Part(0,y+.05f,0,.66f,.10f,1.92f,fold,.04f);
        Part(0,y+.17f,-.20f,.54f,.20f,.70f,cloth,.08f);Part(0,y+.15f,.44f,.40f,.16f,.86f,cloth,.07f);
        Part(0,y+.17f,-.76f,.26f,.22f,.30f,cloth,.09f);Part(0,y+.18f,.86f,.30f,.24f,.16f,cloth,.07f);
        if(bag){Part(0,y+.285f,-.20f,.03f,.012f,.66f,Edge);Part(0,y+.24f,.44f,.03f,.012f,.80f,Edge);Part(.16f,y+.28f,-.35f,.14f,.012f,.10f,0xd9cfae);return;}
        Part(.04f,y+.276f,-.18f,.30f,.012f,.36f,0x7c1614);Part(-.04f,y+.284f,-.10f,.16f,.012f,.20f,0x4e0c0c);
        foreach(int s in new[]{-1,1})Part(s*.35f,y-.06f,.1f,.03f,.26f,1.5f,fold);
    }
    // Tavandan sarkan panel ve kopuk kablolar
    void CeilingWound(Vector3 p,float yaw){
        At(p+Vector3.up*4.98f,yaw);Part(0,0,0,1.9f,.03f,1.5f,0x05080d);
        At(p+new Vector3(0,4.55f,0),yaw,28);Part(0,0,0,1.7f,.05f,1.2f,Grey);Part(0,-.03f,0,1.4f,.02f,.9f,Steel);
        for(int k=0;k<3;k++){
            var a=p+Quaternion.Euler(0,yaw,0)*new Vector3(-.6f+k*.55f,4.95f,.35f-k*.25f);
            var b=a+new Vector3(.10f*(k-1),-.75f-.25f*k,.12f);var c=b+new Vector3(.12f,-.45f,-.10f*k);
            Tube(a,b,.022f,Ink);Tube(b,c,.022f,Ink);Tube(c,c+Vector3.down*.05f,.032f,Brass);
        }
    }
    // Kırık beton ve sac parçaları
    void Rubble(Vector3 p,float spread,int n,int seed){
        for(int i=0;i<n;i++){
            float a=R(seed+i*3)*6.283f,d=spread*Mathf.Sqrt(R(seed+i*3+1)),w=.08f+.34f*R(seed+i*3+2)*R(seed+i*11);
            At(p+new Vector3(Mathf.Cos(a)*d,w*.32f,Mathf.Sin(a)*d),R(seed+i*7)*360,R(seed+i*9)*34-17);
            Part(0,0,0,w,w*.62f,w*.82f,i%4==0?White:i%4==1?0x5c6a78:i%4==2?Grey:0x3a4654,w*.16f);
        }
    }
    // Duvarda sökülmüş panel: arkası karanlık, sac dışarı bükülmüş, kablolar sarkıyor.
    void WallWound(Vector3 p,float yaw,float y,int seed){
        At(p+Vector3.up*y,yaw);
        Part(0,0,.0f,1.7f,1.5f,.05f,0x05080d,.22f);
        for(int k=-1;k<=1;k++)Part(k*.46f,0,.035f,.06f,1.4f,.03f,0x5a3a24);
        foreach(int s in new[]{-1,1})Part(s*.93f,-.06f,.14f,.34f,1.3f,.05f,Grey,.05f,s*9);
        Part(.1f,-.86f,.22f,1.3f,.34f,.05f,Steel,.05f,-7);
        var turn=Quaternion.Euler(0,yaw,0);
        for(int k=0;k<4;k++){
            var a=p+Vector3.up*(y+.5f)+turn*new Vector3(-.55f+k*.36f,0,-.06f);
            var b=a+turn*new Vector3(.08f*(k-1),-.55f-.22f*R(seed+k),-.20f);var c=b+turn*new Vector3(.10f,-.50f*R(seed+k*3)-.15f,-.04f);
            Tube(a,b,.024f,Ink);Tube(b,c,.024f,Ink);Tube(c,c+Vector3.down*.06f,.034f,Brass);
        }
        Rubble(p+turn*new Vector3(0,0,-.7f),.95f,13,seed+60);
    }
    // Tavandan kopup çapraz kalan kiriş
    void Girder(Vector3 from,Vector3 to){
        Tube(from,to,.13f,Steel);
        for(int k=1;k<6;k++){var a=Vector3.Lerp(from,to,k/6f);Tube(a,a+(to-from).normalized*.10f,.18f,0x6b4128);}
        Rubble(new Vector3(to.x,GroundWalk.Deck,to.z),1.0f,14,(int)(to.x*7+to.z*3)+400);
    }
    void MoreWreck(int i,Vector3 p){
        Vector3 V(float x,float z,float y=0)=>p+new Vector3(x,y,z);
        switch(i){
        case 1:WallWound(V(-7.68f,-2.9f),-90,2.7f,5);Girder(V(6.6f,-3.2f,4.8f),V(4.2f,-1.6f,.15f));Rubble(V(-4.6f,-1.8f),1.5f,18,9);break;
        case 2:WallWound(V(7.68f,6.2f),90,2.4f,15);Rubble(V(5.2f,1.8f),1.5f,20,19);Rubble(V(-5.8f,5.4f),1.2f,14,23);break;
        case 3:WallWound(V(4.0f,7.68f),0,3.0f,25);WallWound(V(-7.68f,5.0f),-90,3.4f,28);Girder(V(6.9f,-1.8f,4.8f),V(5.2f,-3.2f,.15f));Rubble(V(-2.6f,1.9f),1.4f,16,29);CeilingWound(V(2.0f,4.6f),35);break;
        case 4:WallWound(V(7.68f,-5.4f),90,2.3f,35);WallWound(V(4.4f,7.68f),0,3.6f,38);Girder(V(-6.8f,7.0f,4.8f),V(-4.4f,5.2f,.15f));Rubble(V(4.4f,-2.4f),1.6f,20,39);CeilingWound(V(-3.0f,-3.4f),15);break;
        case 5:WallWound(V(7.68f,-3.8f),90,2.3f,45);WallWound(V(-3.9f,7.68f),0,2.4f,48);Girder(V(-7.0f,-1.2f,4.8f),V(-5.2f,-3.0f,.15f));Rubble(V(-.6f,-3.2f),1.7f,24,49);Rubble(V(1.6f,4.4f),1.3f,16,53);break;
        case 7:WallWound(V(4.0f,7.68f),0,2.6f,55);WallWound(V(-7.68f,-6.4f),-90,2.4f,58);Rubble(V(0,-2.6f),1.7f,22,59);Rubble(V(-4.2f,.4f),1.2f,14,63);CeilingWound(V(2.2f,1.8f),70);break;
        case 8:WallWound(V(-7.68f,-6.4f),-90,2.6f,65);Rubble(V(-4.4f,1.4f),1.5f,18,69);CeilingWound(V(-2.4f,2.8f),20);break;
        case 9:WallWound(V(7.68f,3.4f),90,2.4f,75);WallWound(V(-4.8f,-7.68f),180,2.8f,78);WallWound(V(-7.68f,-5.2f),-90,3.0f,81);Girder(V(7.0f,6.6f,4.8f),V(4.6f,4.8f,.15f));
            Girder(V(-6.9f,-6.6f,4.8f),V(-5.9f,-3.4f,.15f));Rubble(V(1.2f,-4.4f),1.7f,24,83);Rubble(V(-1.4f,3.6f),1.4f,18,87);break;
        case 10:WallWound(V(-5.0f,7.68f),0,2.4f,95);Rubble(V(-1.6f,3.4f),1.6f,20,97);CeilingWound(V(2.4f,-2.0f),50);break;
        }
    }
    // Avlunun çatısı: çelik makaslar üstünde koyu cam. Bir göz kırık, camı altında yatıyor.
    void YardRoof(Vector3 p,Mass solid){
        solid(p+Vector3.up*5.35f,new Vector3(16,.2f,16),0x070c14);
        At(p,0);
        for(int k=-4;k<=4;k++){Part(k*2,5.02f,0,.16f,.30f,16,Steel);Part(0,5.02f,k*2,16,.22f,.12f,Navy);}
        for(int k=-1;k<=1;k++){Part(k*4,4.80f,0,.30f,.16f,16,Edge);for(int j=-7;j<=7;j+=2)Part(k*4,4.80f,j,.44f,.22f,.16f,Navy);}
        for(int a=-4;a<4;a++)for(int b=-4;b<4;b++){
            if((a==-1 && b==1) || (a==0 && b==-3))continue;
            Part(a*2+1,5.16f,b*2+1,1.84f,.03f,1.88f,(a+b)%3==0?0x1c3346:0x142636);
        }
        Shards(p+new Vector3(-1,0,-3),1.2f,30,310,0x5b8ba6);Shards(p+new Vector3(1,0,5),1.0f,22,350,0x5b8ba6);
    }
    void Wreckage(int i,Vector3 p){
        MoreWreck(i,p);
        Vector3 V(float x,float z)=>p+new Vector3(x,0,z);
        switch(i){
        case 1:
            FallenLocker(V(-4.3f,4.4f),20);FallenCot(V(3.9f,-6.4f),68);Papers(V(-1.3f,.6f),2.0f,9,11);Shards(V(5.2f,.6f),1.3f,26,40);CeilingWound(V(3.9f,.6f),15);
            break;
        case 2:
            Papers(V(-3.4f,4.4f),1.9f,8,21);Shards(V(4.6f,5.4f),1.2f,18,60);Stool(V(-2.7f,-4.9f),true);
            break;
        case 3:
            Sheeted(V(7.0f,5.0f),0,.80f);Sheeted(V(7.0f,-5.4f),180,.80f);Sheeted(V(5.2f,2.4f),0,0,true);
            Shards(V(-3.0f,4.4f),1.5f,34,80);Shards(V(1.2f,6.2f),1.2f,24,120,0x7fc4d6);Papers(V(-4.4f,-6.6f),1.1f,6,31);CeilingWound(V(-2.1f,-5.2f),70);
            break;
        case 4:
            CeilingWound(V(2.2f,1.6f),-20);Shards(V(5.0f,.4f),1.4f,16,150,Steel);Papers(V(6.4f,1.8f),.8f,4,41);
            break;
        case 5:
            Sheeted(V(-5.8f,-4.4f),8,0,true);Sheeted(V(-4.8f,-4.7f),-6,0,true);Shards(V(-.9f,4.6f),1.4f,22,170,Steel);
            break;
        case 7:
            Papers(V(0,1.6f),2.2f,16,51);Papers(V(-4.2f,0),1.8f,10,71);Papers(V(3.8f,.4f),1.6f,9,91);
            Crate(V(-1.5f,-5.4f),35,.6f,.4f,.5f,2);CeilingWound(V(-2.1f,-3.4f),40);Shards(V(-6.6f,-6.6f),.9f,12,190);
            break;
        case 8:
            Papers(V(-1.8f,3.2f),1.5f,7,61);Shards(V(5.9f,1.6f),.9f,14,210);
            break;
        case 9:
            FallenLocker(V(-4.6f,-4.8f),-24);Stool(V(1.5f,5.2f),true);Stool(V(-3.0f,5.6f),true);Shards(V(3.8f,4.6f),1.6f,36,230);
            Papers(V(-2.6f,1.2f),1.9f,10,81);CeilingWound(V(2.2f,2.6f),30);CeilingWound(V(-2.3f,-1.6f),-50);
            break;
        case 10:
            for(int k=0;k<3;k++)Sheeted(V(-6.4f,-2.6f+k*1.05f),90,0,true);
            Papers(V(1.0f,-4.0f),1.6f,6,101);CeilingWound(V(-2.1f,3.2f),10);
            break;
        }
    }
}
