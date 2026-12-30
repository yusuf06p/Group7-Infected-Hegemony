using System.Collections.Generic;
using Hegemony.Port;
using UnityEngine;
using UnityEngine.SceneManagement;

public partial class GroundWalk
{
    enum Page { Closed, Main, Options, Keys, Restart, Exit, Launch, Intro, End }
    Page page;
    static bool restarting;
    bool titleScreen, oldAudioPause;
    float resumeScale, menuLaunchAt, menuAt;
    int selected, sensitivity=100;
    Vector2 lastPointer;
    Vector2 MenuPointer(){
        float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        Vector3 pos=Input.mousePosition;
        return new Vector2(640+(pos.x-Screen.width*.5f)/scale,360+(Screen.height*.5f-pos.y)/scale);
    }
    const string LookKey="Veyra.LookPercent";
    Font terminal, heading;
    GUIStyle ui;
    Texture2D globe;
    static readonly Color Mint=new Color32(104,255,184,255), Ink=new Color32(3,12,16,255),
        Subtle=new Color32(118,168,157,255), Signal=new Color32(255,168,85,255);
    static readonly string[] Binds={
        "W A S D","Hareket","SHIFT","İleri atıl (2 şarj)","SHIFT + WASD","Yönlü atıl","BOŞLUK","Zıpla","E","Etkileşim / oku",
        "SOL TIK","Ateş","SAĞ TIK","Şarj et ve bırak","1  2  3  /  TEKER","Silah seç",
        "0","Silahı indir","N","Gece görüşü","TAB","Kat planı","ESC","Kapat / duraklat","ENTER","Kalibrasyonu atla"
    };
    void OpenMenu(bool first){
        titleScreen=first;
        menuAt=Time.unscaledTime;
        sensitivity=Mathf.Clamp(PlayerPrefs.GetInt(LookKey,100),10,300);
        terminal=Resources.Load<Font>("Port/fonts/VT323");
        heading=Resources.Load<Font>("Port/fonts/Doto");
        oldAudioPause=AudioListener.pause;
        resumeScale=Time.timeScale;
        Time.timeScale=0;
        AudioListener.pause=true;
        Focus(false);
        player.CancelWindup();
        if(first && (restarting || resuming)){
            restarting=false;
            Go(Page.Launch);
            menuLaunchAt-=.8f;
        }else Go(Page.Main);
    }
    void Go(Page next){
        lastPointer=MenuPointer();
        selected=0;
        page=next;
        if(next==Page.Launch)menuLaunchAt=Time.unscaledTime;
    }
    void ReleaseMenu(){
        if(page==Page.Closed)return;
        Time.timeScale=resumeScale;
        AudioListener.pause=oldAudioPause;
        PlayerPrefs.Save();
        Go(Page.Closed);
    }
    void Choose(int i){
        if(page==Page.Main){
            var rows=MainRows();
            if(i<rows.Count)rows[i].Value();
        }else if(page==Page.Restart && i==1){
            ReleaseMenu();
            Time.timeScale=1;
            Shader.SetGlobalVector("_FlashPoint",Vector4.zero);
            restarting=true;resuming=false;
            SceneManager.LoadScene(gameObject.scene.buildIndex);
        }else if(page==Page.Exit && i==1){
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit();
#endif
        }else if(page==Page.Options && i==0)SetLook(100);
        else Go(Page.Main);
    }
    // Ana menü satırları. Kayıt varsa en üstte o durur.
    List<KeyValuePair<string,System.Action>> MainRows(){
        var rows=new List<KeyValuePair<string,System.Action>>();
        void Add(string name,System.Action act)=>rows.Add(new KeyValuePair<string,System.Action>(name,act));
        var save=ReadSave();
        if(titleScreen){
            if(save!=null)Add("DEVAM ET   /   "+SaveNames[save.id],()=>{resuming=true;Go(Page.Launch);});
            Add(save!=null?"YENİ OYUN":"OYUNA BAŞLA",()=>{resuming=false;showIntro=true;Go(Page.Launch);});
        }else{
            Add("DEVAM ET",()=>{ReleaseMenu();Focus(true);});
            if(save!=null)Add("SON KAYDA DÖN",()=>{
                ReleaseMenu();
                Time.timeScale=1;
                Shader.SetGlobalVector("_FlashPoint",Vector4.zero);
                resuming=true;
                SceneManager.LoadScene(gameObject.scene.buildIndex);
            });
        }
        Add("AYARLAR",()=>Go(Page.Options));
        Add("KONTROLLER",()=>Go(Page.Keys));
        if(!titleScreen)Add("BAŞTAN BAŞLA",()=>Go(Page.Restart));
        Add("ÇIKIŞ",()=>Go(Page.Exit));
        return rows;
    }
    static float RowTop(int count)=>count>5?296:329;
    static float RowStep(int count)=>count>5?50:62;
    void SetLook(int percent){
        sensitivity=Mathf.Clamp(percent,10,300);
        PlayerPrefs.SetInt(LookKey,sensitivity);
    }
    void EnterGame(){
        ReleaseMenu();Focus(true);
        InitPodAudio();
        if(resuming){resuming=false;ResumeSave();}
        else Cue(strike,transform.position,.52f);
    }
    void MenuInput(){
        if(page==Page.Intro){TickIntro();return;}
        if(page==Page.End){TickEnd();return;}
        if(page==Page.Launch){
            if(Time.unscaledTime-menuLaunchAt>=1.05f){
                if(showIntro)BeginIntro();
                else EnterGame();
            }
            return;
        }
        if(Cursor.lockState!=CursorLockMode.None || !Cursor.visible)Focus(false);
        if(Input.GetKeyDown(KeyCode.Escape)){
            if(page!=Page.Main)Go(Page.Main);
            else if(!titleScreen)Choose(0);
            else Go(Page.Exit);
            return;
        }
        int count=page==Page.Main?MainRows().Count:page==Page.Keys?1:2;
        Vector2 pointer=MenuPointer();
        if(pointer!=lastPointer){
            lastPointer=pointer;
            float start=page==Page.Main?RowTop(count):page==Page.Options?455:(page==Page.Exit || page==Page.Restart)?427:515;
            for(int i=0;i<count;i++)
                if(new Rect(84,start+i*(page==Page.Main?RowStep(count):62),443,page==Page.Main?RowStep(count)-11:51).Contains(pointer))selected=i;
        }
        if(Input.GetKeyDown(KeyCode.UpArrow))selected=(selected+count-1)%count;
        if(Input.GetKeyDown(KeyCode.DownArrow))selected=(selected+1)%count;
        if(page==Page.Options){
            if(Input.GetKeyDown(KeyCode.LeftArrow))SetLook(sensitivity-5);
            if(Input.GetKeyDown(KeyCode.RightArrow))SetLook(sensitivity+5);
        }
        if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter))Choose(selected);
    }

    // Orthographic, stepped terrain contours on the navigation display.
    Texture2D Survey(){
        const int n=384;
        var data=new Color32[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            float u=(x-192)/151f,v=(y-192)/151f,r=Mathf.Sqrt(u*u+v*v);
            float intensity=0;
            if(r<=1){
                float z=Mathf.Sqrt(1-r*r);
                float h=Mathf.PerlinNoise(8+u*3,7+v*3+z)+.29f*Mathf.PerlinNoise(5+u*10,8+v*10);
                float contour=Mathf.Repeat(h*12,1);
                intensity=(contour<.15f?.52f:h>.66f?.22f:.06f)*(.65f+.35f*v-.25f*u);
                if(y%3==0)intensity*=.6f;
                if(Mathf.Abs(Mathf.Sin(Mathf.Atan2(u,z)*8))<.043f || Mathf.Abs(Mathf.Sin(Mathf.Asin(v)*8))<.041f)intensity+=.16f;
            }
            if(Mathf.Abs(r-1)<.005f || Mathf.Abs(r-1.16f)<.003f)intensity=.62f;
            if(r>1.07f && r<1.125f && Mathf.Abs(Mathf.Sin(Mathf.Atan2(v,u)*60))<.21f)intensity=.5f;
            if(x==192 || y==192)intensity+=.28f;
            data[y*n+x]=new Color(Mint.r,Mint.g,Mint.b,Mathf.Clamp01(intensity));
        }
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
        tex.SetPixels32(data);tex.Apply(false,true);return tex;
    }
    void DrawMenu(){
        if(page==Page.Intro){DrawIntro();return;}
        if(page==Page.End){DrawEnd();return;}
        var e=Event.current;
        if(e.type!=EventType.Repaint && !e.isMouse)return;
        var old=GUI.matrix;var color=GUI.color;int depth=GUI.depth;
        GUI.depth=-1000;
        Vector2 pointer=MenuPointer();
        float k=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        GUI.color=Ink;
        GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*k)/2,(Screen.height-720*k)/2,0),Quaternion.identity,new Vector3(k,k,1));
        if(ui==null)ui=new GUIStyle{alignment=TextAnchor.MiddleLeft,clipping=TextClipping.Clip};
        void Box(float x,float y,float w,float h,Color c){
            GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
        }
        void Label(string s,float x,float y,int size,Color c,bool title=false){
            ui.font=title?heading:terminal;ui.fontSize=size;ui.normal.textColor=c;
            GUI.color=Color.white;GUI.Label(new Rect(x,y,1150,size*1.35f),s,ui);
        }
        int click=-1;
        void Row(int i,string txt,float y,float h=51){
            var rect=new Rect(84,y,443,h);
            float drop=(h-43)*.5f;
            if(rect.Contains(pointer) && e.isMouse){
                selected=i;
                if(e.type==EventType.MouseDown && e.button==0){click=i;e.Use();}
            }
            bool active=i==selected;
            Box(84,y,443,h,active?Mint:new Color(.05f,.14f,.15f,.6f));
            Box(84,y,4,h,active?Color.white:Subtle);
            Label(active?">":"·",104,y+drop+1,30,active?Ink:Subtle);
            Label(txt,143,y+drop,30,active?Ink:Color.white);
        }
        float time=Time.unscaledTime;
        Box(84,69,1112,1,Subtle);
        Box(84,646,1112,1,Subtle);
        Label("VEYRA   //   ÖZ HASAT TESİSİ",84,28,24,Mint);
        Label("SİSTEM   /   3161",1012,28,22,Subtle);
        Label("INFECTED",80,110,70,Color.white,true);
        Label("HEGEMONY",80,182,82,Mint,true);
        if(page==Page.Keys){
            Label("KONTROLLER",653,101,33,Mint);
            for(int i=0;i<Binds.Length;i+=2){
                Label(Binds[i],653,157+i*16,24,Signal);
                Label(Binds[i+1],905,157+i*16,24,Color.white);
            }
            Row(0,"GERİ",515);
        }else{
            if(!globe)globe=Survey();
            GUI.color=Color.white;GUI.DrawTexture(new Rect(672,98,508,508),globe);
            float pulse=.55f+.45f*Mathf.Sin(time*3);
            Box(974,292,12,12,Signal);
            Box(986,297,75,2,Signal);
            Label("VEYRA",1069,279,26,Signal);
            Box(686,147+Mathf.Repeat(time*68,419),480,2,new Color(.28f,1,.7f,.18f*pulse));
            Label("03   /   KUZEY SEKTÖRÜ",815,589,22,Subtle);
            if(page==Page.Options){
                Label("FARE HASSASİYETİ",84,325,28,Color.white);
                Label("%"+sensitivity,449,325,28,Mint);
                var track=new Rect(84,375,443,44);
                if(track.Contains(pointer) && e.button==0 && (e.type==EventType.MouseDown || e.type==EventType.MouseDrag)){
                    SetLook(10+Mathf.RoundToInt((pointer.x-84)/443*290));e.Use();
                }
                float width=443*(sensitivity-10)/290f;
                Box(84,394,443,5,Subtle);Box(84,394,width,5,Mint);Box(79+width,382,10,29,Mint);
                Row(0,"VARSAYILANA DÖN",455);Row(1,"GERİ",517);
            }else if(page==Page.Exit || page==Page.Restart){
                bool restart=page==Page.Restart;
                Label(restart?"BAŞTAN BAŞLANSIN MI?":"OYUNDAN ÇIKILSIN MI?",84,346,32,Signal);
                if(restart)Label("Mevcut ilerlemen silinecek.",84,388,23,Subtle);
                Row(0,"GERİ",427);Row(1,restart?"BAŞTAN BAŞLA":"ÇIKIŞI ONAYLA",489);
            }else{
                var rows=MainRows();
                for(int i=0;i<rows.Count;i++)Row(i,rows[i].Key,RowTop(rows.Count)+i*RowStep(rows.Count),RowStep(rows.Count)-11);
            }
        }
        if(page!=Page.Main || !titleScreen)Label(page==Page.Options?"SOL / SAĞ   AYARLA     ESC   GERİ":"YUKARI / AŞAĞI   SEÇ     ENTER   ONAYLA",84,659,21,Subtle);
        Label(titleScreen?"İNİŞ KAPSÜLÜ   /   01":"OYUN DURAKLATILDI",980,659,21,Mint);
        float fade=page==Page.Launch?Mathf.SmoothStep(0,1,(time-menuLaunchAt)/.78f):1-Mathf.SmoothStep(0,1,(time-menuAt)/.42f);
        Box(-Screen.width,-Screen.height,1280+2*Screen.width,720+2*Screen.height,new Color(0,0,0,fade));
        GUI.matrix=old;GUI.color=color;GUI.depth=depth;
        if(click>=0)Choose(click);
    }
}

// ==================================================================== Kayıt noktaları
// Tek kayıt tutulur, ilerledikçe kendiliğinden yenilenir. Ölünce ve ana menüden buradan sürer.
public partial class GroundWalk
{
    [System.Serializable] sealed class SaveData {
        public int id,weapon;
        public float health,armor;
        public bool[] owned;
        public int[] ammo;
    }
    const string SaveKey="Veyra.Kayit1";
    static readonly string[] SaveNames={"","KARANTİNA","GÜVENLİK","ANA HAL","DOLUM KÖPRÜSÜ","RIHTIM","GÖZCÜ","ARAŞTIRMA KATI","ÖZ LABORATUVARI","SENTEZ","KÂHYA ODASI"};
    static bool resuming;
    int reached;
    static SaveData ReadSave(){
        try{
            var data=JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey,""));
            return data!=null && data.id>0 && data.id<SaveNames.Length && data.owned!=null && data.owned.Length==5 && data.ammo!=null && data.ammo.Length==5?data:null;
        }catch(System.ArgumentException){return null;}
    }
    internal static bool HasSave=>ReadSave()!=null;
    internal static void ResumeNext()=>resuming=true;
    int Progress(){
        if(floorEnded)return liftMoving?reached:reported?10:redPass && DeckNote==null?9:scanned?8:7;
        if(finalStarted)return finalCleared?reached:6;
        if(dockCleared && yellowTaken && shutterPowered && StewardLine==null)return 5;
        if(crane==CranePhase.Seated)return 4;
        if(phase==Stage.Hall)return 3;
        if(phase>=Stage.Dorm)return 2;
        return outside==Outside.Done && entryPassed?1:0;
    }
    void TickSave(){
        if(testing || player.IsDead)return;
        int now=Progress();
        if(now<=reached)return;
        reached=now;
        var data=new SaveData{id=now,weapon=(int)player.currentState,health=player.currentHealth,armor=player.currentArmor,
            owned=(bool[])player.owned.Clone(),ammo=(int[])player.ammo.Clone()};
        PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(data));
        PlayerPrefs.Save();
        HelmetHud.Saved("KAYDEDİLDİ      "+SaveNames[now]);
    }
    void OpenDoor(string name){foreach(var d in doors)if(d && d.name==name)d.gameObject.SetActive(false);}
    void Face(Vector3 at,float yaw){
        Warp(at);transform.rotation=Quaternion.Euler(0,yaw,0);pitch=0;eye.transform.localRotation=Quaternion.identity;
    }
    void ResumeSave(){
        var s=ReadSave();
        if(s==null)return;
        reached=s.id;
        if(s.id==1)SkipYard(true);
        else{
            LobbyStart();
            routeArt.LinkMap();
            entryPassed=mapLearned=true;
        }
        if(s.id>=3){
            Goal(Stage.Hall,"Ana hale gir");
            cardTaken=powerRestored=guardPosted=archiveGuardsPosted=true;
            routeArt.TakeCard();
            if(s.owned[3])routeArt.TakeRifle();
            OpenDoor("Yeşil");OpenDoor("Güç");
            if(lobby && lobby.office)lobby.office.gameObject.SetActive(false);
            Face(new Vector3(-7,1,41.4f),0);
        }
        if(s.id>=4){
            hallPair=workersInRefinery=enteredRefinery=clearedMotor=true;gateTravel=1;
            if(crane!=CranePhase.Seated && curtain){
                brakeCore.enabled=driveCore.enabled=true;brakeArm.localRotation=Quaternion.Euler(0,0,48);
                crane=CranePhase.Lowering;craneTime=LowerSeconds;
                TickHoist(0);
                routeArt.BreakHatch(0);routeArt.BreakHatch(1);
            }
            Face(new Vector3(26,1,67.4f),0);
        }
        if(s.id>=5){
            yellowTaken=dockCleared=enteredDispatch=bootStarted=true;dockGroup=2;
            if(dispatchCard)dispatchCard.gameObject.SetActive(false);
            if(dispatchPower)dispatchPower.enabled=true;
            if(dockDoor)StartCoroutine(RaiseShutter());else shutterPowered=true;
            DispatchGoal();
            Face(new Vector3(10,1,88.4f),270);
        }
        if(s.id>=6){
            westReturn=loyaltyEncounter=depotDirected=true;
            if(launcherPickup)launcherPickup.gameObject.SetActive(false);
            foreach(var d in doors)if(d && d.name=="Sarı" && DepotDoor(d.transform))d.gameObject.SetActive(false);
            HelmetHud.SetObjectiveSilent("Ana haldeki istilayı temizle");
            Face(new Vector3(-7,1,41.4f),0);
        }
        // Can çok azken kaydedilmişse oyuncu çıkmaza girmesin.
        player.owned=(bool[])s.owned.Clone();
        player.ammo=(int[])s.ammo.Clone();
        if(s.id>=6)player.owned[3]=player.owned[4]=true;
        void Least(int slot,int amount){if(player.Owns(slot))player.ammo[slot]=Mathf.Min(player.MaxAmmo(slot),Mathf.Max(player.ammo[slot],amount));}
        Least(2,12);Least(3,60);Least(4,s.id==6?Balance.Now.launcher.ammo:4);
        player.currentHealth=Mathf.Clamp(s.health,60,PortPlayer.MAX_HEALTH);
        player.currentArmor=Mathf.Clamp(s.armor,0,PortPlayer.MAX_ARMOR);
        player.ChangeState(s.weapon>0 && player.Owns(s.weapon)?(PortPlayer.State)s.weapon:PortPlayer.State.PISTOL);
        if(s.id>=7){
            Face(new Vector3(0,1,72),0);
            BeginResearch();
            if(s.id>=8)DeckResume(s.id);
        }
        encounter.StartCombat();
        HelmetHud.Saved("KAYITTAN DEVAM      "+SaveNames[s.id]);
    }
    void DeckResume(int id){
        // Asansör yolculuğu atlanır.
        liftClock=5;upstairs=true;liftMoving=false;
        for(int i=0;i<2;i++)leaves[i].position=new Vector3((i*2-1)*3.06f,Deck,68.84f);
        planTaken=briefed=deckSeen=visionTold=true;
        routeArt.TakePlan();
        void Lit(int k){var n=deckNodes[k];n.fed=n.done=true;for(int j=0;j<12;j++)if(n.cell.Tick(true,1))break;}
        void Open(params int[] list){foreach(int k in list)if(labDoors[k])labDoors[k].SetActive(false);}
        labPower=scanned=true;Lit(0);labPipe.Full();Open(3,4);
        var at=Lab(3)+new Vector3(2.6f,1,.4f);float yaw=200;
        string goal="Soğutma odasında pompaya enerji çekirdeği tak";
        if(id==8)Ambush(3,2.4f,null,0,0);else labBurnt=true;
        if(id>=9){
            localPump=redPass=yardPosted=sixDark=true;
            Lit(1);pumpPipe.Full();
            coreAt=CoreAt.Socket;core.position=CoreSocket+Vector3.up*1.52f;core.rotation=Quaternion.identity;
            routeArt.TakeLevelThree();
            Open(5,0,7,1);
            at=Lab(6)+new Vector3(-.4f,1,3.2f);yaw=0;goal="Arşive tabancayla elektrik ver";
        }
        if(id>=10){
            pumpPower=false;coolPipe.Stop();Lit(2);archivePipe.Full();
            synced=identified=reported=true;offsetMinutes=-3;
            Open(8);
            at=Lab(8)+new Vector3(0,1,-2.8f);yaw=0;goal="Kapının yanındaki hücreyle elektriği Fener'e çevir";
        }
        for(int i=1;i<deckVisited.Length;i++)deckVisited[i]=i<=(id>=10?8:id>=9?6:3);
        Face(new Vector3(at.x,Deck+1,at.z),yaw);
        RefreshPower();
        HelmetHud.SetObjectiveSilent(goal);
    }
}
