using UnityEngine;
public class Dormitory:MonoBehaviour {
    public GroundWalk walk;
    public Renderer[] blocks,panels,markers;
    public Transform grate;
    public int reading {get;private set;}
    public bool triggered {get;private set;}
    public bool hasLetter,hasNotice,hasJournal;
    const string journal="Çıkışlar mühürlendi. Merkez emir vermiyor. Fener’den hiçbir şey yok.";
    float first,stamp;
    AudioSource vent;
    const string letter="Sevgili Ela,\n\nBu ay Öz payımız yine arttı, Lider'e şükürler olsun. Çocuklar iyi mi? Küçük okula başlamıştır artık.\n\nVardiyalar uzun ama işimiz önemli, her damla bir neslin geleceği. Yakında dönerim.\n\n— Deniz";
    const string notice="NÖRA v9 zorunlu güncellemesi 02:00'de yüklenecek. Baş ağrısı ve kısa süreli bellek boşlukları normaldir.";
    void Start(){
        vent=new GameObject("Menfez • T4").AddComponent<AudioSource>();
        vent.transform.SetParent(transform,false);vent.transform.position=new Vector3(10.62f,2.98f,10);
        vent.spatialBlend=.94f;vent.minDistance=3;vent.dopplerLevel=0;
    }
    void Rattle(){
        var flex=Resources.Load<AudioClip>("Port/snd/DuctFlex");
        if(flex)vent.PlayOneShot(flex,.85f);
    }
    public int Near(){
        Vector3 p=walk.transform.position;
        if(Vector3.Distance(p,new Vector3(17.27f,1,24))<1.72f)return 1;
        if(p.x>=6.6f && p.x<8.5f && Mathf.Abs(p.z-13.15f)<1.46f)return 2;
        if(p.z>4.6f && p.z<6.94f && Mathf.Abs(p.x-14.85f)<1.46f)return 7;
        return 0;
    }
    public bool Use(){
        if(reading!=0){reading=0;return true;}
        reading=Near();if(reading==0)return false;
        stamp=(reading==1?hasJournal:reading==2?hasLetter:hasNotice)?-10:Time.time;
        if(reading==1)hasJournal=true;else if(reading==2)hasLetter=true;else hasNotice=true;
        return true;
    }
    public bool IsMark(Transform t){
        foreach(var m in markers)if(m && m.transform==t)return true;
        return false;
    }
    void LateUpdate(){
        bool live=walk.eye.enabled;
        foreach(var r in panels)r.enabled=live;
        foreach(var r in blocks)r.enabled=!live;
        foreach(var r in markers)r.enabled=walk.ShowMarkers;
        var p=walk.transform.position;
        if(!triggered&&live&&reading==0&&p.x>6.3f&&p.x<18&&p.z>4&&p.z<15.9f&&(p.z<11.43f||p.x>9)){
            first=Time.time;triggered=true;Rattle();
        }
        if(!triggered)return;
        float t=Time.time-first;
        float strength=t<.48f || t>1.23f&&t<1.63f || t>2.12f&&t<2.39f?1:0;
        grate.localPosition=Vector3.down*strength*(.017f+.016f*Mathf.Sin(t*84));
        Shader.SetGlobalFloat("_Vent",strength*Mathf.Abs(Mathf.Sin(t*42)));
    }
    void OnDisable(){Shader.SetGlobalFloat("_Vent",0);}
    void OnGUI(){
        if(!walk.eye.enabled)return;
        float w=Screen.width,h=Screen.height;
        if(reading==0){
            if(Hegemony.Port.HelmetHud.Active)return;
            int id=Near();
            if(id!=0)GUI.Box(new Rect(w/2-136,h-81,272,34),id==2?"[ E ]   Gönderilmemiş mektup":"[ E ]   NÖRA sağlık bildirimi");
            return;
        }
        bool paper=reading==1 || reading==2;
        Color ink=paper?new Color(.14f,.109f,.078f):new Color(.8f,.94f,.88f);
        Color accent=paper?new Color(.53f,.13f,.072f):new Color(.26f,.94f,.77f);
        void Fill(Rect r,Color c){GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;}
        Hegemony.Port.HelmetHud.DocumentBackdrop();
        var prev=GUI.matrix;
        float s=Mathf.Min(1.25f,w/840,h/570);
        GUI.matrix=Matrix4x4.TRS(new Vector3((w-720*s)/2,(h-476*s)/2,0),Quaternion.identity,new Vector3(s,s,1));
        Fill(new Rect(0,0,720,476),paper?new Color(.899f,.843f,.713f):new Color(.028f,.097f,.11f));
        Fill(new Rect(0,0,720,7),accent);
        var style=new GUIStyle(GUI.skin.label){fontSize=21,wordWrap=true};
        style.normal.textColor=accent;style.fontStyle=FontStyle.Bold;
        GUI.Label(new Rect(32,28,660,42),reading==1?"01    /    AMİRİN DEFTERİ":paper?"02    /    GÖNDERİLMEMİŞ MEKTUP":"07    /    NÖRA SAĞLIK BİLDİRİMİ",style);
        style.fontStyle=FontStyle.Normal;style.normal.textColor=ink;
        GUI.Label(new Rect(32,84,650,266),reading==1?journal:paper?letter:notice,style);
        if(!paper){
            Fill(new Rect(32,213,651,105),new Color(.98f,.846f,.48f));style.normal.textColor=new Color(.18f,.15f,.082f);
            style.fontStyle=FontStyle.Italic;
            GUI.Label(new Rect(51,241,619,75),"“Güncellemeden beri rüya görmüyorum.”",style);
        }
        style.fontStyle=FontStyle.Bold;style.fontSize=17;style.normal.textColor=accent;
        if(reading==2)GUI.Label(new Rect(32,359,650,36),"SANSÜR ONAYI BEKLİYOR",style);
        GUI.Label(new Rect(32,416,188,42),"[ E ]    Kapat",style);
        if(Time.time-stamp<2.3f)GUI.Label(new Rect(508,416,200,42),"KAYIT EKLENDİ",style);
        GUI.matrix=prev;
    }
}

