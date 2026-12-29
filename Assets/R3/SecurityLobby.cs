using UnityEngine;

public class SecurityLobby:MonoBehaviour {
    public GroundWalk walk;
    public Renderer[] panels;
    public Renderer officeSkin,record,spawn,glass;
    public Transform office;
    public bool reading {get;private set;}
    public bool logged {get;private set;}
    public bool failed {get;private set;}
    float noticeUntil,recordUntil;
    const string body="Dış saha savunma yönetimi FENER AĞI'na devredilmiştir. Taretler, kalkanlar ve kapılar merkezden yönetilecektir.\n\nNöbet personeli %60 azaltılmıştır.\nOtomasyon onaylandı.";
    public bool AtConsole(){
        Vector3 p=walk.transform.position;
        return p.z<=24.98f && Vector3.Distance(p,new Vector3(8.33f,1,24.76f))<2.16f;
    }
    bool Front(Transform target)=>target==office && walk.transform.position.x<office.position.x;
    public string Hint(Transform target){
        if(AtConsole())return "[ E ]   08   Savunma devri";
        if(Front(target))return "[ E ]   Ofis kilidini incele";
        return null;
    }
    public bool Use(Transform target){
        if(reading){reading=false;return true;}
        if(AtConsole()){
            reading=true;
            if(!logged){logged=true;recordUntil=Time.time+2.3f;}
            return true;
        }
        if(Front(target)){
            failed=true;noticeUntil=Time.time+4;
            if(Hegemony.Port.HelmetHud.Active)Hegemony.Port.HelmetHud.Alert("HUD_LOCK_FAULT",3);
            return true;
        }
        return false;
    }
    void LateUpdate(){
        bool view=walk.eye.enabled;
        foreach(var r in panels)r.enabled=view;
        officeSkin.enabled=view;
        spawn.enabled=walk.ShowMarkers;record.enabled=walk.ShowMarkers;
    }
    void OnGUI(){
        if(!walk.eye.enabled)return;
        var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=Mathf.Clamp(Screen.height/36,15,24)};
        Color amber=new Color(1,.75f,.34f);
        style.normal.textColor=amber;
        void RectFill(Rect r,Color c){GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;}
        if(!reading){
            if(!Hegemony.Port.HelmetHud.Active && failed && Time.time<noticeUntil){
                var r=new Rect(Screen.width/2-195,Screen.height*.18f,390,46);
                RectFill(r,new Color(.025f,.065f,.082f,.95f));GUI.Label(r,"Kilit arızası. Başka bir yol bul.",style);
            }
            return;
        }
        float w=Mathf.Min(Screen.width*.84f,760),h=Mathf.Min(Screen.height*.76f,428);
        float x=(Screen.width-w)/2,y=(Screen.height-h)/2;
        Hegemony.Port.HelmetHud.DocumentBackdrop();
        RectFill(new Rect(x,y,w,h),new Color(.024f,.068f,.092f,.98f));
        RectFill(new Rect(x,y,w,4),amber);
        style.alignment=TextAnchor.MiddleLeft;
        GUI.Label(new Rect(x+26,y+10,w-52,50),"N8    /    GÜVENLİK BİLDİRİMİ",style);
        RectFill(new Rect(x+26,y+63,w-52,1),new Color(.19f,.34f,.38f));
        style.wordWrap=true;style.normal.textColor=new Color(.82f,.92f,.93f);
        style.fontSize=Mathf.Clamp((int)(h/19),13,21);
        GUI.Label(new Rect(x+26,y+65,w-52,h-129),body,style);
        style.normal.textColor=amber;
        GUI.Label(new Rect(x+26,y+h-56,w-52,46),"[ E ]   Kapat",style);
        if(Time.time<recordUntil){
            style.alignment=TextAnchor.MiddleRight;
            GUI.Label(new Rect(x+26,y+h-56,w-52,46),"KAYIT EKLENDİ",style);
        }
    }
}

