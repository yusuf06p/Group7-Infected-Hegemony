using UnityEngine;

public partial class GroundWalk
{
    enum Page { Closed, Main, Options, Keys, Exit, Launch }
    Page page;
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
        "W A S D","Hareket","SHIFT","Koş","BOŞLUK","Zıpla","E","Etkileşim / oku",
        "SOL TIK","Ateş","SAĞ TIK","Şarj et ve bırak","1  2  3  /  TEKER","Silah seç",
        "0","Silahı indir","N","Gece görüşü","TAB","Kat planı","ESC","Kapat / duraklat","BOŞLUK","Açılışı atla"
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
        Go(Page.Main);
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
            if(i==0){
                if(titleScreen)Go(Page.Launch);
                else {ReleaseMenu();Focus(true);}
            }else Go(i==1?Page.Options:i==2?Page.Keys:Page.Exit);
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
    void SetLook(int percent){
        sensitivity=Mathf.Clamp(percent,10,300);
        PlayerPrefs.SetInt(LookKey,sensitivity);
    }
    void MenuInput(){
        if(page==Page.Launch){
            if(Time.unscaledTime-menuLaunchAt>=1.05f){
                ReleaseMenu();Focus(true);
                InitPodAudio();
                Cue(strike,transform.position,.52f);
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
        int count=page==Page.Main?4:page==Page.Keys?1:2;
        Vector2 pointer=MenuPointer();
        if(pointer!=lastPointer){
            lastPointer=pointer;
            float start=page==Page.Main?329:page==Page.Options?455:page==Page.Exit?427:515;
            for(int i=0;i<count;i++)
                if(new Rect(84,start+i*62,443,51).Contains(pointer))selected=i;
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
        void Row(int i,string txt,int y){
            var rect=new Rect(84,y,443,51);
            if(rect.Contains(pointer) && e.isMouse){
                selected=i;
                if(e.type==EventType.MouseDown && e.button==0){click=i;e.Use();}
            }
            bool active=i==selected;
            Box(84,y,443,51,active?Mint:new Color(.05f,.14f,.15f,.6f));
            Box(84,y,4,51,active?Color.white:Subtle);
            Label(active?">":"·",104,y+5,30,active?Ink:Subtle);
            Label(txt,143,y+4,30,active?Ink:Color.white);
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
                Label(Binds[i],653,157+i*18,24,Signal);
                Label(Binds[i+1],905,157+i*18,24,Color.white);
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
            }else if(page==Page.Exit){
                Label("OYUNDAN ÇIKILSIN MI?",84,346,32,Signal);
                Row(0,"GERİ",427);Row(1,"ÇIKIŞI ONAYLA",489);
            }else{
                Row(0,titleScreen?"OYUNA BAŞLA":"DEVAM ET",329);
                Row(1,"AYARLAR",391);Row(2,"KONTROLLER",453);Row(3,"ÇIKIŞ",515);
            }
        }
        Label(page==Page.Options?"SOL / SAĞ   AYARLA     ESC   GERİ":"YUKARI / AŞAĞI   SEÇ     ENTER   ONAYLA",84,659,21,Subtle);
        Label(titleScreen?"İNİŞ KAPSÜLÜ   /   01":"OYUN DURAKLATILDI",980,659,21,Mint);
        float fade=page==Page.Launch?Mathf.SmoothStep(0,1,(time-menuLaunchAt)/.78f):1-Mathf.SmoothStep(0,1,(time-menuAt)/.42f);
        Box(-Screen.width,-Screen.height,1280+2*Screen.width,720+2*Screen.height,new Color(0,0,0,fade));
        GUI.matrix=old;GUI.color=color;GUI.depth=depth;
        if(click>=0)Choose(click);
    }
}
