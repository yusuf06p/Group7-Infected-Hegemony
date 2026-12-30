using System.Collections;
using UnityEngine;

// Açılış dizisi: 11 resim, 10 terminal ekranı. Bütün geçişler tam saniyede, müzik (IntroScore) aynı saniyelerde vurur.
// Süre değişirse müzik de yeniden üretilmeli.
public partial class GroundWalk
{
    readonly struct IntroShot
    {
        public readonly int end, frame;
        public readonly string text, file;
        public IntroShot(int end, int frame) { this.end=end; this.frame=frame; text=file=null; }
        public IntroShot(int end, string file, string text) { this.end=end; this.file=file; this.text=text; frame=0; }
    }

    static readonly IntroShot[] introShots = {
        new IntroShot(4,"IMPARATORLUK","3161\nİnsanoğlu, Dünya’dan\nyüzlerce gezegene hükmediyor."),
        new IntroShot(8,1),
        new IntroShot(13,"GENETIK_CURUME","İnsanoğlu ömrünü uzatmak için\nbedenine müdahale etti.\nBu müdahaleler Genetik Çürüme’ye yol açtı."),
        new IntroShot(17,2),
        new IntroShot(23,"OZ","Yönetimin bulamadığı çareyi O buldu.\nVeyra’nın Öz’ünü.\nİnsanoğlunun desteğiyle yönetimi ele geçirdi."),
        new IntroShot(27,3),
        new IntroShot(31,4),
        new IntroShot(38,"VEYRA","Veyra halkı yokluk ve hastalık içindeydi.\nİnsanoğlu açlığa, hastalığa\nve savaşa son verdi.\nLider, halkın içinden bir Temsilci atadı."),
        new IntroShot(42,5),
        new IntroShot(49,"SAVUNMA_AGI","Öz’ün tek kaynağı Veyra, Dünya kadar değerliydi.\nİnsanoğlu, gezegeni kalkanlarla ve silahlı\ndronlarla donatmak için servet harcadı."),
        new IntroShot(53,6),
        new IntroShot(59,"HASATCILAR","Hasatçılar ilk darbeyi Dünya’ya indirdi.\nİnsanoğlunun filoları onları püskürttü.\nSavaş böyle başladı."),
        new IntroShot(63,"FENER","Sonra Veyra’nın Fener’i söndü.\nBütün savunma ağı sustu."),
        new IntroShot(67,7),
        new IntroShot(71,8),
        new IntroShot(78,"SEVKIYAT","Temsilci’den haber yok. Öz sevkiyatı kesildi.\nGenetik Çürüme’yi durduran tek kaynak\nartık Dünya’ya ulaşmıyor."),
        new IntroShot(82,9),
        new IntroShot(86,"GOREV","Lider, Veyra görevi için seni seçti.\nKalan Öz sana ayrıldı."),
        new IntroShot(90,10),
        new IntroShot(94,11),
        new IntroShot(99,"","DÜNYA’NIN SON UMUDU SENSİN.")
    };

    static readonly Color IntroBone=new Color32(206,209,212,255), IntroRed=new Color32(226,32,30,255),
        IntroViolet=new Color32(182,92,255,255), IntroGreen=new Color32(84,255,120,255),
        IntroAmber=new Color32(255,176,58,255), IntroSteel=new Color32(92,104,116,255);

    const float IntroHold=1f, IntroLead=.4f, IntroReveal=2.5f, IntroDark=2.7f;
    const int IntroFence=12, IntroHarvest=11, IntroSize=44, IntroStep=68;
    bool showIntro, introRevealed;
    int introIndex, introTyped, introDeck, introFxSide;
    float introStart, introPress, introKeyAt, introSyncAt, introLast;
    Texture2D introImage, introLines;
    GUIStyle introStyle;
    AudioSource[] introMusic, introFx;
    AudioSource introKeys;
    AudioClip[] introClicks;
    AudioClip introReturn, introOpen, introDown;
    GameObject introRig;
    float ShotTime => Time.unscaledTime-introStart-(introIndex==0?0:introShots[introIndex-1].end);
    bool IntroFinal => introIndex==introShots.Length-1;

    void BeginIntro(){
        showIntro=false;
        Go(Page.Intro);
        Cursor.visible=false;
        introIndex=0;
        introPress=-1;
        introRevealed=false;
        introTyped=0;
        SetupIntroAudio();
        introStart=introLast=Time.unscaledTime;
        IntroSeek();
        PlayIntro(introKeys,introOpen,.7f);
    }

    // ---------------------------------------------------------------- Ses
    // Menüdeyken dinleyici durdurulmuş olur, bu kaynaklar ondan etkilenmez.
    void SetupIntroAudio(){
        introRig=new GameObject("Açılış sesi");
        AudioSource Source(){
            var a=introRig.AddComponent<AudioSource>();
            a.playOnAwake=false;a.spatialBlend=0;a.volume=0;a.priority=0;
            a.ignoreListenerPause=true;
            return a;
        }
        AudioClip Clip(string id)=>Resources.Load<AudioClip>("Port/snd/"+id);
        introMusic=new[]{Source(),Source()};
        introFx=new[]{Source(),Source()};
        introKeys=Source();introKeys.volume=1;
        introMusic[0].clip=introMusic[1].clip=Clip("IntroScore");
        introClicks=new AudioClip[6];
        for(int i=0;i<6;i++)introClicks[i]=Clip("IntroKey"+i);
        introReturn=Clip("IntroReturn");introOpen=Clip("IntroOpen");introDown=Clip("IntroDown");
        introDeck=introFxSide=0;
    }
    static void PlayIntro(AudioSource source,AudioClip clip,float volume,float pitch=1){
        if(!source || !clip)return;
        source.pitch=pitch;
        source.PlayOneShot(clip,volume);
    }
    // Plan atlanınca müzik de yeni yerine kısa bir geçişle taşınır.
    void IntroSeek(){
        introSyncAt=Time.unscaledTime+1.2f;
        introDeck^=1;
        var deck=introMusic[introDeck];
        float at=Time.unscaledTime-introStart;
        if(!deck.clip || at>=deck.clip.length-.1f)return;
        deck.Play();
        deck.time=Mathf.Max(0,at);
        deck.volume=at<.1f?.75f:0;
    }
    void TickIntroAudio(){
        float now=Time.unscaledTime,dt=Mathf.Min(.1f,now-introLast);
        introLast=now;
        for(int i=0;i<2;i++){
            introMusic[i].volume=Mathf.MoveTowards(introMusic[i].volume,i==introDeck?.75f:0,dt*3.6f);
            if(i!=introDeck && introMusic[i].volume<=0 && introMusic[i].isPlaying)introMusic[i].Stop();
            bool live=i==introFxSide && introShots[introIndex].frame!=0;
            introFx[i].volume=Mathf.MoveTowards(introFx[i].volume,live?.9f:0,dt*(live?8f:1.5f));
        }
        var deck=introMusic[introDeck];
        if(now>=introSyncAt && deck.isPlaying && Mathf.Abs(deck.time-(now-introStart))>.3f)IntroSeek();
    }
    IEnumerator EndIntroAudio(float seconds){
        var rig=introRig;var music=introMusic;var fx=introFx;
        introRig=null;
        float t=0;
        var from=new[]{music[0].volume,music[1].volume,fx[0].volume,fx[1].volume};
        while(t<seconds && rig){
            t+=Time.unscaledDeltaTime;
            float left=Mathf.Clamp01(1-t/seconds);
            music[0].volume=from[0]*left;music[1].volume=from[1]*left;
            fx[0].volume=from[2]*left*left;fx[1].volume=from[3]*left*left;
            yield return null;
        }
        if(rig)Destroy(rig);
    }

    // ---------------------------------------------------------------- Akış
    int TypedCount(float seconds){
        var text=introShots[introIndex].text;
        if(IntroFinal){
            int word=text.IndexOf("SENSİN");
            if(seconds>=IntroReveal)return Mathf.Min(text.Length,word+1+Mathf.FloorToInt((seconds-IntroReveal)*60));
            return Mathf.Clamp(Mathf.FloorToInt((seconds-.7f)*13),0,word);
        }
        seconds-=IntroLead;
        int i=0;
        while(i<text.Length){
            seconds-=text[i]=='\n'?.2f:text[i]=='.'?.12f:text[i]==','?.08f:1f/32;
            if(seconds<0)break;
            i++;
        }
        return i;
    }

    void AdvanceIntro(bool skip){
        if(introImage){Resources.UnloadAsset(introImage);introImage=null;}
        if(skip || ++introIndex==introShots.Length){
            if(introLines){Destroy(introLines);introLines=null;}
            StartCoroutine(EndIntroAudio(skip?.8f:4f));
            EnterGame();
            return;
        }
        introRevealed=false;
        introTyped=0;
        int frame=introShots[introIndex].frame;
        if(frame!=0){
            introImage=Resources.Load<Texture2D>("Port/Intro/"+frame);
            introFxSide^=1;
            var fx=introFx[introFxSide];
            fx.Stop();
            fx.clip=Resources.Load<AudioClip>("Port/snd/IntroFx"+frame);
            fx.volume=.9f;
            if(fx.clip)fx.Play();
        }else if(!IntroFinal)PlayIntro(introKeys,introOpen,.7f);
    }

    void TickIntro(){
        float now=Time.unscaledTime;
        var shot=introShots[introIndex];
        if(Input.GetKeyDown(KeyCode.Escape)){AdvanceIntro(true);return;}
        if(Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.Return)||
           Input.GetKeyDown(KeyCode.KeypadEnter)||Input.GetMouseButtonDown(0))introPress=now;
        if(introPress>=0){
            if(now-introPress>=IntroHold){AdvanceIntro(true);return;}
            if(!Input.GetKey(KeyCode.Space)&&!Input.GetKey(KeyCode.Return)&&
               !Input.GetKey(KeyCode.KeypadEnter)&&!Input.GetMouseButton(0)){
                introPress=-1;
                if(shot.text!=null && !IntroFinal && !introRevealed && TypedCount(ShotTime)<shot.text.Length){
                    introRevealed=true;
                    introTyped=shot.text.Length;
                    PlayIntro(introKeys,introReturn,.8f);
                }else{
                    introStart=now-shot.end;
                    if(!IntroFinal)IntroSeek();
                }
            }
        }
        float before=ShotTime-Time.unscaledDeltaTime;
        while(page==Page.Intro && now-introStart>=introShots[introIndex].end){AdvanceIntro(false);before=-1;}
        if(page!=Page.Intro)return;
        TickIntroAudio();
        shot=introShots[introIndex];
        if(introIndex==IntroFence && before<IntroDark && ShotTime>=IntroDark)PlayIntro(introKeys,introDown,.95f);
        if(shot.text==null || introRevealed)return;
        int count=TypedCount(ShotTime);
        if(count<=introTyped)return;
        char c=shot.text[count-1];
        bool wrap=shot.text.IndexOf('\n',introTyped,count-introTyped)>=0;
        introTyped=count;
        if(IntroFinal && ShotTime>=IntroReveal)return;          // SENSİN kelimesini müzik vurur
        if(wrap){introKeyAt=now+.12f;PlayIntro(introKeys,introReturn,.75f);}
        else if(c!=' ' && now>=introKeyAt){
            introKeyAt=now+(IntroFinal?0:.052f);
            PlayIntro(introKeys,introClicks[Random.Range(0,introClicks.Length)],Random.Range(.5f,.72f)*(IntroFinal?1.35f:1),Random.Range(.93f,1.07f));
        }
    }

    // ---------------------------------------------------------------- Çizim
    static Color IntroInk(string line,int i,Color plain){
        bool Covers(string key,int skip){
            for(int at=line.IndexOf(key);at>=0;at=line.IndexOf(key,at+1))
                if(i>=at+skip && i<at+key.Length)return true;
            return false;
        }
        if(Covers("Hasatçılar",0))return IntroViolet;
        if(Covers("çareyi O",7))return IntroRed;
        if(Covers("SENSİN",0))return IntroGreen;
        if(Covers("Öz",0))return IntroAmber;
        return plain;
    }
    static Color Fade(Color c,float a){c.a*=a;return c;}

    void DrawIntro(){
        if(Event.current.type!=EventType.Repaint)return;
        var matrix=GUI.matrix;
        var color=GUI.color;
        int depth=GUI.depth;
        GUI.depth=-1000;
        GUI.color=Color.black;
        GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
        float k=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*k)/2,(Screen.height-720*k)/2,0),
            Quaternion.identity,new Vector3(k,k,1));
        var shot=introShots[introIndex];
        float t=ShotTime, left=shot.end-(Time.unscaledTime-introStart);
        if(shot.frame!=0){
            // Siyahtan aydınlanır, siyaha kararır. Filo sahnesi müziğin vuruşuyla birden açılır.
            float light=Mathf.SmoothStep(0,1,t/(shot.frame==7?.3f:.85f))*Mathf.SmoothStep(0,1,left/.65f);
            GUI.color=new Color(light,light,light,1);
            if(introImage)GUI.DrawTexture(new Rect(0,0,1280,720),introImage,ScaleMode.ScaleToFit);
            if(shot.frame==7){                                  // yıldırım, gök gürültüsüyle aynı anda
                float bolt=0;
                foreach(float at in new[]{1.7f,1.84f,3.2f})if(t>=at)bolt=Mathf.Max(bolt,Mathf.Exp(-(t-at)*9));
                GUI.color=new Color(.78f,.62f,1,bolt*.3f*light);
                GUI.DrawTexture(new Rect(0,0,1280,720),Texture2D.whiteTexture);
            }
        }else DrawTerminal(shot,t,left);
        if(introPress>=0){
            GUI.color=IntroRed;
            GUI.DrawTexture(new Rect(0,716,1280*Mathf.Clamp01((Time.unscaledTime-introPress)/IntroHold),4),Texture2D.whiteTexture);
        }
        GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;
    }

    void DrawTerminal(IntroShot shot,float t,float left){
        if(introStyle==null)introStyle=new GUIStyle{font=Resources.Load<Font>("Port/fonts/ChakraPetchBold"),alignment=TextAnchor.MiddleLeft};
        float show=Mathf.SmoothStep(0,1,t/.22f)*Mathf.SmoothStep(0,1,left/.35f);
        bool dead=introIndex==IntroFence && t>=IntroDark;
        if(dead)show*=Mathf.Repeat(t*23,1)<.35f && t<IntroDark+.4f?.9f:Mathf.Lerp(.55f,.16f,(t-IntroDark)/.6f);
        void Box(float x,float y,float w,float h,Color c){
            GUI.color=Fade(c,show);GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
        }
        void Print(float x,float y,string s,int size,Color ink){
            introStyle.fontSize=size;introStyle.normal.textColor=Color.white;
            GUI.color=Fade(ink,show);
            GUI.Label(new Rect(x,y-size,1240,size*2),s,introStyle);
        }
        // Sondaki boşluk da ölçülsün diye araya işaret konur.
        float Wide(string s,int size){
            introStyle.fontSize=size;
            return introStyle.CalcSize(new GUIContent(s+"|")).x-introStyle.CalcSize(new GUIContent("|")).x;
        }
        void Right(float x,float y,string s,int size,Color ink)=>Print(x-Wide(s,size),y,s,size,ink);
        string text=shot.text;
        int count=introRevealed?text.Length:TypedCount(t);
        bool typing=count<text.Length;
        // Renkli kelime ekrana düşünce bütün terminal o rengi alır.
        Color accent=introIndex==IntroHarvest && count>=10?IntroViolet:IntroFinal && t>=IntroReveal?IntroGreen:IntroRed;
        Color chrome=introIndex==IntroHarvest && count>=10?new Color(.45f,.27f,.66f):IntroSteel;

        if(!IntroFinal){
            // Köşe ayraçları ve başlık
            foreach(float x in new[]{56f,1224f})foreach(float y in new[]{40f,680f}){
                float sx=x<640?0:-26, sy=y<360?0:-26;
                Box(x+sx,y-(y<360?0:2),26,2,chrome);Box(x-(x<640?0:2),y+sy,2,26,chrome);
            }
            Box(76,60,10,18,accent);
            Print(98,69,"İNSANOĞLU İMPARATORLUĞU ARŞİVİ",22,accent);
            int page=0,pages=0;
            for(int i=0;i<introShots.Length-1;i++)if(introShots[i].text!=null){pages++;if(i<=introIndex)page++;}
            Right(1204,69,"KAYIT "+page.ToString("00")+" / "+pages.ToString("00"),22,chrome);
            Box(76,95,1128,1,Fade(chrome,.6f));
            string path="C:\\ARSIV\\3161\\"+shot.file+".LOG";
            Print(76,124,path.Substring(0,Mathf.Clamp(Mathf.FloorToInt(t*90),0,path.Length)),18,Fade(chrome,.9f));
            if(t>.3f)Right(1204,124,dead?"BAĞLANTI YOK":typing?"OKUNUYOR":"TAMAM",18,Fade(dead?IntroRed:chrome,.9f));

            // Altta sinyal çubukları ve bütün kaydın ilerlemesi
            for(int i=0;i<56;i++){
                float n=Mathf.PerlinNoise(i*.37f,Time.unscaledTime*(typing?6:1.4f));
                float h=dead?2:2+58*n*n*(typing?1:.35f);
                Box(76+i*9,622-h,5,h,Fade(accent,.28f+.4f*n));
            }
            Box(76,640,1128,1,Fade(chrome,.6f));
            float done=Mathf.Clamp01((Time.unscaledTime-introStart)/introShots[introShots.Length-1].end);
            for(int i=0;i<40;i++)Box(76+i*11,655,8,9,Fade(i<done*40?accent:chrome,i<done*40?.85f:.2f));
            if(introIndex==0)Right(1204,659,"BOŞLUK İLERLE  /  BASILI TUT ATLA",18,chrome);
            else{
                float now=Time.unscaledTime-introStart;
                Right(1204,659,"T+ "+((int)now/60).ToString("00")+":"+((int)now%60).ToString("00")+"."+((int)(now*10)%10),18,chrome);
            }
        }

        string[] lines=text.Split('\n');
        int size=IntroFinal?72:IntroSize, rowStep=IntroStep;
        float x0=IntroFinal?(1280-Wide(text,size))*.5f:136;
        float yy=IntroFinal?360:356-(lines.Length-1)*rowStep*.5f;
        float jolt=introIndex==IntroHarvest && count>=10?Mathf.Max(0,1-(t-IntroLead-.3f)*1.6f):0;
        for(int row=0;row<lines.Length;row++){
            string line=lines[row];
            int visible=Mathf.Clamp(count,0,line.Length);
            bool current=count<=line.Length;
            if(!IntroFinal)Print(84,yy,(row+1).ToString("00"),18,Fade(current?accent:chrome,current?.95f:.45f));
            if(!IntroFinal)Box(120,yy-22,2,44,Fade(current?accent:chrome,current?.9f:.3f));
            for(int i=0;i<visible;){
                Color ink=IntroInk(line,i,IntroBone);
                int j=i+1;
                while(j<visible && IntroInk(line,j,IntroBone)==ink)j++;
                string run=line.Substring(i,j-i);
                float x=x0+Wide(line.Substring(0,i),size);
                if(ink!=IntroBone){                             // renkli kelime ekranda parlar
                    if(ink==IntroViolet && jolt>0)x+=Mathf.Round((Mathf.PerlinNoise(t*40,3)-.5f)*26*jolt);
                    float glow=IntroFinal?.13f:.09f;int r=IntroFinal?4:2;
                    Print(x-r,yy,run,size,Fade(ink,glow));Print(x+r,yy,run,size,Fade(ink,glow));
                    Print(x,yy-r,run,size,Fade(ink,glow));Print(x,yy+r,run,size,Fade(ink,glow));
                }
                Print(x,yy,run,size,ink);
                i=j;
            }
            if(current){
                if((typing && !IntroFinal) || Mathf.Repeat(Time.unscaledTime,.8f)<.45f)
                    Box(x0+Wide(line.Substring(0,visible),size)+5,yy-size*.39f,size*.46f,size*.78f,accent);
                break;
            }
            count-=line.Length+1;
            yy+=rowStep;
        }

        // Tüplü ekran çizgileri
        if(!introLines){
            introLines=new Texture2D(1,4,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Repeat};
            introLines.SetPixels32(new[]{new Color32(0,0,0,70),new Color32(0,0,0,30),new Color32(0,0,0,0),new Color32(0,0,0,0)});
            introLines.Apply(false,true);
        }
        GUI.color=new Color(1,1,1,show);
        GUI.DrawTextureWithTexCoords(new Rect(0,0,1280,720),introLines,new Rect(0,0,1,180));
        if(IntroFinal && t>=IntroReveal){
            GUI.color=Fade(IntroGreen,.20f*Mathf.Exp(-(t-IntroReveal)*4));
            GUI.DrawTexture(new Rect(0,0,1280,720),Texture2D.whiteTexture);
        }
    }
}
