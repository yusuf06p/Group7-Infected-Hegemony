using UnityEngine;
using System.Collections.Generic;
using Hegemony.Port;

// Artwork stays in the F6 scene. Only architecture and collision have depth.
public sealed partial class RouteArt : MonoBehaviour
{
    // Karantina koridorundaki kopuk, sallanan hatlar (LooseCables dosyanın sonunda).
    void LiveWires(){
        var go=new GameObject("R02 • Kopuk hatlar",typeof(MeshFilter),typeof(MeshRenderer));
        go.transform.SetParent(art,false);
        go.AddComponent<LooseCables>().Setup(walk,grateMaterial);
    }

    GroundWalk walk;
    Shader shader;
    readonly List<Object> assets = new List<Object>();
    readonly Dictionary<Transform,Vector3> labels = new Dictionary<Transform,Vector3>();
    readonly List<Transform> faces = new List<Transform>();
    readonly List<Renderer> hidden = new List<Renderer>();
    Transform art, terminal;
    Material display;
    Transform accessPanel,greenDoor,servicePanel,serviceDoor;
    bool annotations;
    public bool MapTaken { get; private set; }
    public bool AtPanel {
        get {
            if(!terminal || !walk.eye.enabled) return false;
            var delta=terminal.position-walk.eye.transform.position;
            return delta.sqrMagnitude<8.4f && Vector3.Dot(walk.eye.transform.forward,delta.normalized)>.52f
                && Vector3.Dot(terminal.forward,delta)>0f;
        }
    }
    public Vector3 PanelPoint => terminal ? terminal.position : Vector3.zero;
    public bool UsePanel() {
        if(!AtPanel || MapTaken) return false;
        MapTaken=true;
        display.SetFloat("_Linked",1);
        HelmetHud.Notice("Zemin kat planı vizöre aktarıldı",2.7f);
        return true;
    }
    // Kayıttan başlarken plan zaten alınmıştır.
    internal void LinkMap(){MapTaken=true;if(display)display.SetFloat("_Linked",1);}
    public void Setup(GroundWalk owner)
    {
        walk=owner;
        shader=Resources.Load<Shader>("RouteDisplay");
        art=new GameObject("Zemin • 2D yüzeyler").transform;
        AtriumSurface.Build(art,assets);
        HallKit.Install(walk,art,assets);
        if(walk.workersPanel)OfferingDetails();
        if(walk.lockerBody)LockerInterior();
        if(walk.coldDoor){
            var marks=Plane("S16B • İç kapı izleri",Resources.Load<Texture2D>("S16B"),
                walk.coldStart+new Vector3(-.29f,.456f,-.124f),0,.65f,.65f,16);
            marks.SetParent(walk.coldDoor,true);
            for(int side=-1;side<=1;side+=2){
                var mist=Plane("R10 • Zemin sisi",Texture2D.whiteTexture,
                    new Vector3(25+side*2.89f,.102f,41.4f),0,3.25f,.224f,19);
                mist.GetComponent<Renderer>().sharedMaterial.SetFloat("_Linked",.32f);
                faces.Add(mist);
            }
            var first=FoldBody("S16 • Teknisyen", "S16",new Vector3(22,.565f,41),95,1120,.958f,
                (758,0,-.444f),(603,.009f,-.202f),(487,.07f,-.048f),(331,.31f,.108f),(194,.37f,.342f));
            var second=FoldBody("S16 • Teknisyen II", "S16",new Vector3(28,.565f,41),1120,95,.932f,
                (758,0,-.424f),(611,.014f,-.225f),(466,.065f,.013f),(364,.245f,.143f),(194,.299f,.42f));
            if(first){faces.Remove(first);first.rotation=Quaternion.Euler(0,-90,0);}
            if(second){
                faces.Remove(second);second.rotation=Quaternion.Euler(0,90,0);
                second.GetComponent<Renderer>().sharedMaterial.SetFloat("_Linked",1);
            }
        }
        RefineryDisplay();
        if(GameObject.Find("R09  Arıtma")){
            // The near glove and boot rest on the floor. The visor and bent knee rise above it.
            FoldBody("S15 / Arıtma işçisi","S15",new Vector3(21.55f,.021f,51.88f),
                72,1080,.98f,(756,0,-.48f),(558,0,-.096f),(495,.025f,.018f),
                (414,.145f,.113f),(198,.48f,.36f));
        }
        var tile=GameObject.Find("Module2");
        if(tile && tile.TryGetComponent<MeshRenderer>(out var floor) && floor.sharedMaterial)
            Shader.SetGlobalTexture("_RouteTile",floor.sharedMaterial.mainTexture);
        var board=Board();
        terminal=Plane("Karantina • Kat planı",board,new Vector3(-4.25f,1.9f,5.6f),-63,2.9f,1.68f,1);
        display=terminal.GetComponent<Renderer>().sharedMaterial;
        Poster();
        Signs();
        foreach(var d in walk.doors) {
            if(d.name=="Yeşil"){
                greenDoor=d.transform;
                foreach(var r in greenDoor.GetComponentsInChildren<Renderer>(true)){
                    if(!r.sharedMaterial || !r.sharedMaterial.HasProperty("_LevelOne"))continue;
                    var props=new MaterialPropertyBlock();
                    r.GetPropertyBlock(props);
                    props.SetFloat("_LevelOne",1);
                    r.SetPropertyBlock(props);
                }
            }
            if(d.name=="Bakım")serviceDoor=d.transform;
        }
        var reader=new Canvas(130,18);
        reader.Box(0,0,130,18,ink);reader.Box(2,2,27,14,levelOne);
        reader.Text(10,6,"01",ink);reader.Text(36,6,"KART GEREKLİ",levelOne);
        for(int i=0;i<5;i++)reader.Box(116+i*2,5,1,8,levelOne);
        accessPanel=Plane("Seviye 1",Finish(reader),new Vector3(-2,4.29f,39.10f),0,1.6f,.222f);
        Notes();
        Bodies();
        DispatchCard();
        WestSigns();
        if(walk.oathReady)OathPlate();
        if(walk.brochureReady)Brochure();
        FinalRoute();
        Projections();
        Directives();
        Furnish();
        LiveWires();
        var markers=GameObject.Find("İşaretler");
        if(markers)foreach(Transform t in markers.transform) {
            Vector3 p=t.position;
            bool resource=t.name=="Öz" || t.name=="Cephane";
            if(resource)Resource(t);
            bool refineryNote=t.name=="Kayıt" && ((p.x==32 && (p.z==54 || p.z==55)) || (p.x==23 && p.z==65 && walk.lockerBody));
            if(t.name=="Kayıt" && p.x==42 && p.z==68 && walk.workersPanel)refineryNote=true;
            if(p.z>=99 && p.z<=102 && p.x>26 && p.x<=33 && (t.name=="Kayıt" || t.name=="Kart" || t.name=="Priz"))refineryNote=true;
            if(walk.brochureReady && t.name=="Kayıt" && p.x==-19 && p.z==60){
                t.position=walk.brochurePos;
                refineryNote=true;
            }
            if(walk.oathReady && t.name=="Kayıt" && p.x==-24 && p.z==83){
                t.position=new Vector3(-16.58f,1.356f,75);
                refineryNote=true;
            }
            if((resource || refineryNote || (p.z>3 && p.z<40 && p.x>=-3 && p.x<28 && t.name!="Priz")) && t.TryGetComponent<Renderer>(out var r))hidden.Add(r);
        }
        foreach(var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if(r.name.StartsWith("P1 •"))r.gameObject.SetActive(false);
        Refresh();
    }
    public void Refresh()
    {
        if(!walk || !art)return;
        bool view=walk.eye.enabled;
        art.gameObject.SetActive(view);
        foreach(var r in hidden)if(r)r.enabled=walk.ShowMarkers;
        Scan(walk.eye);
        if(!view)return;
        foreach(var board in directives)board.gameObject.SetActive(!walk.Blackout);
        if(accessPanel && greenDoor)accessPanel.gameObject.SetActive(greenDoor.gameObject.activeInHierarchy);
        if(servicePanel && serviceDoor)servicePanel.gameObject.SetActive(serviceDoor.gameObject.activeInHierarchy);
        Vector3 eye=walk.eye.transform.position;
        foreach(var t in weaponFaces){
            if(t.gameObject.activeSelf)t.rotation=walk.eye.transform.rotation;
        }
        foreach(var t in faces) {
            Vector3 forward=t.position-eye;forward.y=0;
            if(forward.sqrMagnitude>.001f)t.rotation=Quaternion.LookRotation(forward);
        }
        foreach(var pair in labels) {
            Transform t=pair.Key;
            float d=Vector3.Distance(t.position,eye);
            t.localScale=pair.Value*Mathf.Clamp(d*.31f,.31f,1f);
            t.gameObject.SetActive(annotations && d<5.7f && d>.6f);
        }
    }
    void LateUpdate(){
        Refresh();
    }
    void OnDestroy(){
        if(art)Destroy(art.gameObject);
        foreach(var a in assets)if(a)Destroy(a);
    }
    Transform Plane(string name,Texture tex,Vector3 pos,float yaw,float width,float height,float mode=0)
    {
        var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
        var t=go.transform;t.SetParent(art,false);t.position=pos;
        t.rotation=Quaternion.Euler(0,yaw,0);t.localScale=new Vector3(width,height,1);
        go.GetComponent<MeshFilter>().sharedMesh=PortFX.Quad;
        var m=new Material(shader);assets.Add(m);
        m.mainTexture=tex;m.SetFloat("_Mode",mode);
        var r=go.GetComponent<MeshRenderer>();r.sharedMaterial=m;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return t;
    }
    // 5 x 7 console alphabet with Turkish diacritics. Top-left pixel origin.
    static readonly Dictionary<char,string> glyphs=new Dictionary<char,string>{
        {'A',"0E11111F111111"},{'B',"1E11111E11111E"},{'C',"0F10101010100F"},{'D',"1E11111111111E"},
        {'E',"1F10101E10101F"},{'F',"1F10101E101010"},{'G',"0F10101311110F"},{'H',"1111111F111111"},
        {'I',"0E04040404040E"},{'J',"0702020212120C"},{'K',"11121418141211"},{'L',"1010101010101F"},
        {'M',"111B1515111111"},{'N',"11191915131311"},{'O',"0E11111111110E"},{'P',"1E11111E101010"},
        {'R',"1E11111E141211"},{'S',"0F10100E01011E"},{'T',"1F040404040404"},{'U',"1111111111110E"},
        {'V',"11111111110A04"},{'Y',"11110A04040404"},{'Z',"1F01020408101F"},{'X',"11110A040A1111"},
        {'0',"0E11131519110E"},{'1',"040C040404040E"},{'2',"0E11010204081F"},{'3',"1E01010E01011E"},
        {'4',"02060A121F0202"},{'5',"1F101E0101011E"},{'6',"0E10101E11110E"},{'7',"1F010204080808"},
        {'8',"0E11110E11110E"},{'9',"0E11110F01010E"},{'/',"01010204081010"},{'-',"0000001F000000"},
        {'.',"00000000000606"},{'>',"00080402040800"},{'+',"0004041F040400"}
    };
    static Color32 C(uint rgb,byte a=255)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,a);
    static readonly Color32 levelOne=C(0x1fff29),mint=C(0x68ffd3),cyan=C(0x43dcef),white=C(0xd6fff5),dim=C(0x247986),ink=C(0x031924,235),amber=C(0xffb559);
    sealed class Canvas {
        public int w,h;public Color32[] px;
        public Canvas(int width,int height){w=width;h=height;px=new Color32[w*h];}
        public void Box(int x,int y,int width,int height,Color32 c){
            for(int j=Mathf.Max(0,y);j<Mathf.Min(h,y+height);j++)
            for(int i=Mathf.Max(0,x);i<Mathf.Min(w,x+width);i++)px[(h-1-j)*w+i]=c;
        }
        public void Outline(int x,int y,int w,int h,Color32 c){
            Box(x,y,w,1,c);Box(x,y+h-1,w,1,c);Box(x,y,1,h,c);Box(x+w-1,y,1,h,c);
        }
        public void Text(int x,int y,string s,Color32 c,int k=1){
            foreach(char ch in s){
                int id="İÖÜŞÇĞ".IndexOf(ch);
                char letter=id<0?ch:"IOUSCG"[id];
                if(glyphs.TryGetValue(letter,out string rows)){
                    if(id==0)Box(x+k*2,y-2*k,k,k,c);
                    if(id==1||id==2){Box(x+k,y-2*k,k,k,c);Box(x+3*k,y-2*k,k,k,c);}
                    if(id==3||id==4)Box(x+2*k,y+7*k,k,2*k,c);
                    if(id==5)Box(x+k,y-2*k,k*3,k,c);
                    for(int j=0;j<7;j++){
                        int row=System.Convert.ToInt32(rows.Substring(2*j,2),16);
                        for(int i=0;i<5;i++)if((row&(16>>i))!=0)Box(x+i*k,y+j*k,k,k,c);
                    }
                }
                x+=k*6;
            }
        }
    }
    Texture2D Finish(Canvas c){
        var t=new Texture2D(c.w,c.h,TextureFormat.RGBA32,false,true){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        t.SetPixels32(c.px);t.Apply(false,true);assets.Add(t);return t;
    }
    Texture Board()
    {
        var a=new Canvas(352,204);
        a.Box(0,0,352,204,ink);a.Outline(1,1,350,202,dim);
        for(int x=0;x<2;x++)for(int y=0;y<2;y++){
            a.Box(x*330,y*202,22,2,mint);a.Box(x*350,y*188,2,16,mint);
        }
        for(int i=0;i<5;i++)a.Box(12+i*4,19-i*3,3,4+i*3,mint);
        a.Text(40,13,"VEYRA  /  ÖZ HASAT VE ARITMA KOMPLEKSİ",mint);
        a.Text(295,13,"KAT  00",white);a.Box(10,29,332,1,dim);
        a.Text(14,44,"HOŞ GELDİNİZ",white,2);
        a.Text(14,72,"KARANTİNA  /  GİRİŞ",cyan);
        a.Box(14,89,177,1,dim);
        a.Text(15,102,"01",levelOne,2);a.Text(48,102,"ANA HAL",white);a.Text(48,115,"DÜZ İLERLEYİN",cyan);
        a.Text(15,137,">",mint,2);a.Text(48,136,"GÜVENLİK",white);a.Text(48,149,"SAĞDA / BAKIM GEÇİDİ",cyan);
        a.Box(203,39,1,129,dim);
        for(int x=214;x<344;x+=5)for(int y=39;y<170;y+=5)a.Box(x,y,1,1,dim);
        a.Outline(218,43,117,28,cyan);a.Text(258,54,"ANA HAL",mint);
        a.Outline(230,70,17,95,mint);a.Outline(246,99,36,31,cyan);
        a.Outline(281,99,31,31,dim);a.Outline(258,135,37,31,dim);a.Outline(294,135,33,31,dim);
        a.Box(247,110,8,5,levelOne);a.Box(236,73,5,70,levelOne);
        a.Box(233,142,11,11,white);a.Box(235,144,7,7,ink);a.Box(237,146,3,3,mint);
        a.Text(258,111,"GÜV",white);a.Text(257,82,"SV 01",mint);
        a.Box(9,177,334,18,C(0x0c474c));a.Text(16,183,"SEVİYE 1 KART GEREKLİ",levelOne);
        a.Text(213,183,"KAT PLANI  /  E",mint);
        return Finish(a);
    }
    Transform Sign(string text,Vector3 p,float yaw,float width,Color32 accent,bool note=false){
        int size=text.Length*6+22;
        var a=new Canvas(size,17);
        a.Box(0,0,size,17,C(0x04131c,239));a.Box(0,0,3,17,accent);
        a.Box(6,4,2,9,accent);a.Box(11,4,2,9,accent);
        a.Box(0,16,size,1,dim);a.Text(17,5,text,accent);
        var t=Plane(text,Finish(a),p,yaw,width,width*17/size,note?2:0);
        if(note){labels.Add(t,t.localScale);faces.Add(t);}
        return t;
    }
    void Note(string n,float x,float y,float z){
        Sign("2D / "+n,new Vector3(x,y,z),0,.011f*(n.Length*6+52),amber,true);
    }
    void Signs(){
        Sign("01 / ANA HAL",new Vector3(-2,4.98f,39.19f),0,2.36f,levelOne);
        servicePanel=Sign("BAKIM / GÜVENLİK",new Vector3(1.42f,2.7f,23),90,1.8f,amber);
        Sign("ARŞİV",new Vector3(17.36f,2.84f,10),90,1.68f,amber);
        Sign("GÜVENLİK",new Vector3(7,2.94f,15.49f),0,1.76f,cyan);
        Sign("KOĞUŞ",new Vector3(7,3.25f,18.64f),180,1.73f,amber);
        Sign("KAT AMİRİ",new Vector3(13.28f,3.37f,24.5f),90,2.39f,cyan);
        Sign("06 / KAYIT",new Vector3(25,3.32f,15.59f),0,1.8f,cyan);
        Sign("07 / SERVİS",new Vector3(21,2.51f,28.35f),180,1.82f,amber);
        Sign("04 / AMİR",new Vector3(21,2.52f,27.6f),0,1.84f,mint);
    }
    public sealed class Supply {
        public Transform icon;
        public string title;
        public float seenAt=-10, lastVisible=-10;
        public int kind, amount;      // 0 Öz, 1 zırh, 2 pompalı, 3 tüfek
    }
    readonly List<Supply> supplies=new List<Supply>();
    public Supply Detected { get; private set; }
    public bool Focused { get; private set; }
    public float DetectionAge => Detected==null?0:Time.unscaledTime-Detected.seenAt;

    void Scan(Camera cam)
    {
        if(!cam.enabled || walk.ShowMarkers || (walk.lobby && walk.lobby.reading) ||
            (walk.dorm && walk.dorm.reading!=0)){ Detected=null;Focused=false;return; }
        float now=Time.unscaledTime, best=float.MaxValue;
        Supply selected=null;
        bool focus=false;
        foreach(var item in supplies){
            if(!item.icon || !item.icon.gameObject.activeInHierarchy)continue;
            if(!walk.CombatBlocked && Vector3.Distance(walk.transform.position,item.icon.position+Vector3.up*.7f)<.92f && TryTake(item))continue;
            Vector3 point=item.icon.position;
            Vector3 delta=point-cam.transform.position;
            float dist=delta.magnitude;
            if(dist>9.5f || dist<.15f)continue;
            var v=cam.WorldToViewportPoint(point);
            if(v.z<=0 || v.x<.09f || v.x>.91f || v.y<.13f || v.y>.89f)continue;
            float off=new Vector2((v.x-.5f)*cam.aspect,v.y-.5f).magnitude;
            bool aim=off<Mathf.Clamp(.18f/dist,.048f,.12f);
            if(Physics.Raycast(cam.transform.position,delta/dist,out var hit,dist-.04f,
                PortPlayer.WorldMask,QueryTriggerInteraction.Ignore) && hit.collider!=walk.player.body)continue;
            if(now-item.lastVisible>.85f)item.seenAt=now;
            item.lastVisible=now;
            if(!aim && now-item.seenAt>1.65f)continue;
            float score=(aim?0:2)+off+.018f*dist-(item==Detected?.075f:0);
            if(score>=best)continue;
            best=score; selected=item;focus=aim;
        }
        Detected=selected;Focused=focus;
    }

    void Resource(Transform marker)
    {
        Vector3 pos=marker.position;
        bool oz=marker.name=="Öz", rifle=!oz && (pos.x>21 || pos.z>80);
        if(rifle && pos.z<30)pos.x=21.57f;
        pos.y-=oz?.16f:.34f;
        string name=oz?"ÖZ":rifle?"TÜFEK MERMİSİ":"POMPALI FİŞEĞİ";
        int kind=oz?0:rifle?3:2;
        var t=Plane("Kaynak • "+name,SupplyIcon(kind),pos,0,.52f,.364f);
        faces.Add(t);
        supplies.Add(new Supply {icon=t,title=name,kind=kind,amount=oz?25:rifle?30:6});
    }

    void Notes(){
        Note("KIRIK MENFEZ",-4.5f,2.48f,18.6f);
        Note("KOVANLAR",-1.47f,.23f,23.1f);
        Note("BARİKAT ASKERİ",-1.18f,1.05f,25);
        Note("HASARLI KAPI",.99f,1.77f,23.32f);
        Note("GÖREVLİ",6.36f,1.03f,24.43f);
        Note("TELSİZ",10.47f,1.05f,24.63f);
        Note("TARAMA CİHAZI",12.3f,2.61f,25.63f);
        Note("CAM İZLERİ",13.33f,1.76f,24.1f);
        Note("AİLE FOTOĞRAFI",6.96f,1.33f,13.08f);
        Note("YIRTIK POSTER",8.33f,.61f,4.94f);
        Note("HARAP RANZA",9.86f,1.87f,12.6f);
        Note("DOSYALAR",20,1.27f,11.38f);
        Note("SİGORTA KUTUSU",26.64f,1.88f,15.1f);
        Note("SERVİS KABLOSU",25.94f,2.18f,23);
        Note("AMİRİN DEFTERİ",16.97f,1.31f,23.94f);
        Note("YEŞİL KART",17.88f,1.59f,24.12f);
        Note("TÜFEK",21.85f,1.58f,20);
    }
    void OathPlate(){
        var a=new Canvas(146,40);
        a.Text(8,5,"SADAKAT YEMİNİ",C(0xedc68b));
        for(int i=0;i<4;i++)a.Box(8,17+i*5,77-i*5,2,C(0x857663));
        for(int j=0;j<18;j++)a.Box(6+j*4,28-j/4,5,2,C(0x292530));
        a.Text(81,24,"ÖZ ONLARIN",C(0xe6d8b6));
        Plane("N6 • Kazınmış plaket",Finish(a),new Vector3(-16.558f,1.356f,75),90,1.69f,.456f);
    }
    void DispatchCard(){
        var gold=C(0xffd224);
        var pass=new Canvas(56,36);
        pass.Box(1,1,54,34,C(0x98600f));pass.Outline(1,1,54,34,gold);
        pass.Box(2,3,52,7,gold);pass.Box(3,13,50,20,C(0x2e200b));
        pass.Text(6,17,"02",gold,2);
        for(int i=0;i<6;i++)pass.Box(33+i*3,16,1,12,gold);
        walk.dispatchCard=Plane("Kart 02",Finish(pass),new Vector3(27.16f,5.032f,100.74f),0,.49f,.315f);
        faces.Add(walk.dispatchCard);
    }
    void Bodies(){
        var set=PortData.Root.soldier.sprite;
        var anim=System.Array.Find(set.anims,a=>a.name=="death");
        if(anim==null)return;
        var f=anim.frames[anim.frames.Length-1];var tex=PortData.Tex(set.sheet);
        int bodyRows=f.bb>=f.ry?Mathf.Min(f.rh,f.bb+1-f.ry):f.rh;
        var uv=PortData.UV(tex,f.sx+f.rx,f.sy+f.ry,f.rw,bodyRows);
        foreach(var p in new[]{new Vector3(-1.17f,.095f,24.95f),new Vector3(.39f,.095f,26.15f),new Vector3(9.11f,.14f,12.32f),new Vector3(13.56f,.14f,7.33f)}){
            var t=Plane("2D • Asker",tex,p,0,1.64f,1.64f*bodyRows/f.rw,3);
            t.position+=Vector3.up*(t.localScale.y*.5f);
            var mat=t.GetComponent<Renderer>().sharedMaterial;
            mat.mainTextureScale=uv.size;mat.mainTextureOffset=uv.position;
            faces.Add(t);
        }
        var card=new Canvas(56,36);card.Box(1,1,54,34,C(0x08741b));card.Outline(1,1,54,34,levelOne);
        card.Box(2,3,52,7,levelOne);card.Box(3,13,50,20,C(0x05240a));card.Text(6,17,"01",white,2);
        for(int i=0;i<6;i++)card.Box(33+i*3,16,1,12,levelOne);
        accessCard=Plane("Kart 01",Finish(card),new Vector3(18,1.22f,24),0,.48f,.31f);
        faces.Add(accessCard);
        var icon=HelmetHud.WeaponSymbol(3);assets.Add(icon);
        rifleIcon=Plane("Makineli tüfek",icon,new Vector3(20.94f,.87f,20),90,1.38f,.46f);
        weaponFaces.Add(rifleIcon);
        var ok=new Canvas(130,18);
        ok.Box(0,0,130,18,ink);ok.Text(12,6,"ERİŞİM ONAYLANDI",levelOne);
        unlocked=Finish(ok);
    }

    Transform accessCard,rifleIcon;
    public Transform RiflePickup => rifleIcon;
    readonly List<Transform> weaponFaces=new List<Transform>();
    Texture unlocked;
    readonly Transform[] leaves=new Transform[2];
    public void TakeCard(){
        accessCard.gameObject.SetActive(false);
        accessPanel.GetComponent<Renderer>().sharedMaterial.mainTexture=unlocked;
    }
    public void TakeRifle(){rifleIcon.gameObject.SetActive(false);}
    public void BreakPanels(float age){
        for(int i=0;i<2;i++){
            float sign=i==0?-1:1;
            if(!leaves[i]){
                var a=new Canvas(42,121);
                a.Box(0,0,42,121,C(0x263749));a.Outline(0,0,42,121,C(0x778796));
                a.Box(3,5,36,110,C(0x131e2a));a.Box(6,15,30,82,C(0x2e3b47));
                a.Box(6,66,30,6,C(0xa26527));
                for(int j=0;j<8;j++)a.Box(9,23+j*3,24,1,C(0x0e1f28));
                leaves[i]=Plane("Kopan bakım kanadı",Finish(a),Vector3.zero,90,1,2.93f);
            }
            float t=Mathf.Clamp01(age*(i==0?1.65f:1.33f));
            float fly=1-(1-t)*(1-t);
            var leaf=leaves[i];
            leaf.rotation=Quaternion.Euler(-89.5f*fly,90+sign*19*fly,0);
            float h=1.465f*Mathf.Cos(fly*Mathf.PI*.5f)+.043f+.45f*Mathf.Sin(t*Mathf.PI);
            leaf.position=new Vector3(1.72f-2.54f*fly,h,23+sign*(.5f+1.15f*fly));
        }
    }
    // The creature is silhouetted against a fixed light well recessed behind 3D slats.
    public readonly float[] ventCenters={5.4f,9.8f,14.8f,21.8f,29.7f};
    readonly List<Material> vents=new List<Material>();
    public float ClearVent(float z){
        foreach(float center in ventCenters)
            if(Mathf.Abs(z-center)<1.1f)return center+1.1f;
        return z;
    }
    public void Shadow(int index,float direction){
        StartCoroutine(Glide(vents[index],direction));
    }
    System.Collections.IEnumerator Glide(Material m,float direction){
        var set=PortData.Root.creature.sprite;
        var run=System.Array.Find(set.anims,a=>a.name=="run");
        var crouch=System.Array.Find(set.anims,a=>a.name=="jump");
        if(run==null || crouch==null)yield break;
        var tex=PortData.Tex(set.sheet);
        m.SetTexture("_Feed",tex);
        float duration=direction<0?1.52f:1.06f;
        for(float age=0;age<duration;){
            float t=age/duration;
            // First passage hesitates for a beat before the final scramble.
            float travel=direction>0?t:t<.35f?t*1.32f:t<.61f?.462f+.16f*(t-.35f):.5036f+1.273f*(t-.61f);
            bool stop=direction<0 && t>=.35f && t<.61f;
            var f=stop?crouch.frames[crouch.frames.Length-1]:run.frames[(int)(age*13)%run.frames.Length];
            var uv=PortData.UV(tex,f.sx+f.rx,f.sy+f.ry,f.rw,f.rh);
            m.SetVector("_Atlas",new Vector4(uv.x,uv.y,uv.width,uv.height));
            m.SetVector("_Passage",new Vector4(.5f+(travel-.5f)*1.5f*direction,stop?.17f:.08f+.04f*Mathf.Sin(age*28),stop?.45f:.34f,1));
            if(!walk.CombatBlocked)age+=Time.deltaTime;
            yield return null;
        }
        m.SetVector("_Passage",Vector4.zero);
    }
    void Projections()
    {
        // The original monitor shells are baked into two larger meshes.
        Material feeds=null;
        foreach(var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)){
            if(r.name!="Gözetim duvarı" && r.name!="L konsol • N8")continue;
            var props=new MaterialPropertyBlock();
            r.GetPropertyBlock(props);props.SetFloat("_Project",1);r.SetPropertyBlock(props);
            feeds=r.sharedMaterial;
        }
        var red=C(0xff505a);var blue=C(0x439dff);
        for(int i=0;i<2;i++){
            var hue=i==0?cyan:mint;
            var a=new Canvas(192,118);
            a.Box(3,1,118,14,ink);a.Box(3,1,4,14,hue);
            a.Text(12,5,i==0?"01 / MEYDAN":"02 / KARANTİNA",hue);
            for(int k=0;k<6;k++)a.Box(160+k*5,12-k,3,k+2,hue);
            a.Outline(3,16,186,96,dim);
            for(int k=0;k<2;k++){
                a.Box(3+k*173,16,13,2,hue);a.Box(3+k*173,110,13,2,hue);
                a.Box(3+k*184,16,2,9,hue);a.Box(3+k*184,103,2,9,hue);
            }
            var t=Plane("Kamera 0"+(i+1),Finish(a),new Vector3(7.07f+i*2.36f,2.6f,26.65f),0,2.31f,1.32f,5+i);
            if(feeds)t.GetComponent<Renderer>().sharedMaterial.SetTexture("_Feed",feeds.GetTexture(i==0?"_Outside":"_Hall"));
            var rack=new Canvas(32,176);
            for(int row=0;row<16;row++){
                int y=row*11;
                rack.Box(0,y,32,9,C(0x071528,240));rack.Box(1,y,30,1,dim);
                for(int j=0;j<5;j++)rack.Box(3+j*6,y+4,3,3,j==4 && row%3==0?red:j<2?blue:mint);
            }
            Plane("Sunucu",Finish(rack),new Vector3(5.69f+5.12f*i,2.19f,26.63f),0,.37f,2.05f,7);
        }
        for(int k=0;k<4;k++){
            var a=new Canvas(128,88);
            var hue=k==0?mint:k==2?red:cyan;
            string title=new[]{"TARAMA","N8 / GÖZETİM","HAT KESİLDİ","AMİR / 04"}[k];
            for(int j=0;j<11;j++)a.Box(6+j,4+j,116-2*j,77-2*j,C(0x031322,134));
            a.Box(7,3,86,14,C(0x041224,215));a.Text(12,7,title,hue);
            a.Box(5,2,31,1,hue);a.Box(5,2,2,15,hue);
            for(int j=0;j<4;j++)a.Box(102+j*5,7,3,7,hue);
            for(int j=0;j<7;j++)a.Box(13+j*15,77,11,2,j==5?red:hue);
            for(int j=0;j<8;j++)a.Box(23+j*3,80+j,82-j*6,1,C(0x25cfff,(byte)(28+j*15)));
            if(k==0){
                for(int r=9;r<=27;r+=9)for(int j=0;j<180;j++){
                    float v=j*Mathf.PI/90;
                    a.Box(64+Mathf.RoundToInt(Mathf.Cos(v)*r),46+Mathf.RoundToInt(Mathf.Sin(v)*r),1,1,dim);
                }
                a.Box(23,46,82,1,dim);a.Box(64,19,1,54,dim);a.Box(78,34,3,3,mint);
            }else if(k==2){
                for(int j=0;j<34;j++){
                    a.Box(64-j/2,21+j,2,1,red);a.Box(64+j/2,21+j,2,1,red);
                }
                a.Box(47,55,36,2,red);a.Box(63,32,3,13,red);a.Box(63,48,3,3,red);
                a.Text(28,63,"03 / ÇEVRİMDIŞI",white);
            }else{
                a.Text(15,28,k==1?"08":"01",white,3);
                a.Text(17,58,k==1?"KAYIT":"ERİŞİM",mint);
                for(int j=0;j<6;j++){
                    int y=24+j*8;
                    a.Box(62,y,46,4,dim);a.Box(62,y,13+(j*19+k*7)%32,4,j==2?red:j%2==1?mint:blue);
                    a.Box(111,y,3,4,hue);
                }
            }
            bool office=k==3;
            var pos=office?new Vector3(18.99f,1.57f,23.66f):new Vector3(7.016f+k*1.31f,1.68f,25.36f);
            Plane(title,Finish(a),pos,office?207:(k-1)*17,office?1.44f:1.24f,office?.99f:.85f,8+k);
        }
    }
    readonly List<Transform> directives=new List<Transform>();
    void Directives(){
        void Board(float z,bool west,string heading,string line,string footer,bool alert=false){
            var a=new Canvas(256,112);
            var accent=alert?C(0xff643e):heading=="ANA HAL  /  01"?levelOne:mint;
            a.Box(0,0,256,112,C(0x03131f,214));
            a.Box(0,0,4,112,accent);a.Box(10,20,236,1,accent);
            a.Text(12,7,"VEYRA  //  KARANTİNA",accent);
            a.Text(12,30,heading,white,2);
            a.Text(12,57,line,accent);
            a.Text(12,75,footer,white);
            for(int i=0;i<23;i++)a.Box(12+i*10,96,6,5,accent);
            var screen=Plane(heading,Finish(a),new Vector3(west?-4.18f:.18f,2.2f,z),west?-69:69,3.52f,1.54f,alert?10:9);
            directives.Add(screen);
            ProjectionFan(screen,alert);
        }
        Board(8.9f,false,"YERLİ PERSONEL","KİMLİĞİNİZİ HAZIRLAYIN","ATANAN HATTI İZLEYİN");
        Board(12.6f,true,"ERİŞİM SINIFLARI","01 / PERSONEL     02 / YETKİLİ","03 / MERKEZ");
        Board(17,true,"ARINDIRMA HATTI","MÜHÜR KAPANANA KADAR İLERLEYİN","SOLUNUM FİLTRENİZİ ÇIKARMAYIN");
        Board(20,false,"YETKİSİZ GEÇİŞ","SEVİYE İHLALİ ÖLÜMLE CEZALANDIRILIR","İHLALLERİ GÜVENLİĞE BİLDİRİN",true);
        Board(31,false,"ANA HAL  /  01","YEŞİL KARTINIZI OKUTUN","KART KAYBI İÇİN GÜVENLİĞE BAŞVURUN");
    }

    readonly float[] wallVents={18.6f,28.6f};
    readonly Dictionary<float,List<Transform>> grates=new Dictionary<float,List<Transform>>();
    Mesh metal,spark,dust;
    Material grateMaterial;
    Mesh TintCube(Color32 c){
        var mesh=Instantiate(PortFX.SplashCube);
        var colors=new Color32[mesh.vertexCount];
        for(int i=0;i<colors.Length;i++)colors[i]=c;
        mesh.colors32=colors;mesh.RecalculateNormals();assets.Add(mesh);return mesh;
    }
    Transform Piece(Mesh mesh,Vector3 position,Vector3 scale){
        var t=new GameObject("Menfez",typeof(MeshFilter),typeof(MeshRenderer)).transform;
        t.SetParent(art,false);t.position=position;t.localScale=scale;
        t.GetComponent<MeshFilter>().sharedMesh=mesh;
        t.GetComponent<MeshRenderer>().sharedMaterial=grateMaterial;
        return t;
    }
    void BuildGrates(Material mat){
        grateMaterial=mat;metal=TintCube(C(0x8191a5));spark=TintCube(C(0xffad49,100));dust=TintCube(C(0x9aa4ad));
        foreach(float z in wallVents){
            var bars=grates[z]=new List<Transform>();
            for(int i=0;i<8;i++)
                bars.Add(Piece(metal,new Vector3(-4.62f,2.04f+i*.194f,z),new Vector3(.12f,.085f,2.2f)));
            for(int j=-1;j<=1;j+=2)
                bars.Add(Piece(metal,new Vector3(-4.53f,2.72f,z+j*.68f),new Vector3(.06f,1.57f,.07f)));
        }
        BuildHatches();
    }
    // ---- tavan menfezleri. Önce titrer, sonra çubukları kopup dökülür, yerinde karanlık bir delik kalır.
    sealed class CeilingHatch {
        public Vector3 at;              // ızgaranın orta noktası
        public float width,depth;
        public Transform old;           // sahnede hazır duran kapak varsa kırılınca gizlenir
        public bool broken,deck;
        public float Floor=>deck?GroundWalk.Deck:0;
        public readonly List<Transform> bars=new List<Transform>();
    }
    readonly List<CeilingHatch> hatches=new List<CeilingHatch>();
    Mesh shaftDark;
    // 0 ve 1: dolum salonu, köprü inerken. 2: koğuş.
    void BuildHatches(){
        shaftDark=TintCube(C(0x04070b));
        foreach(var p in new[]{new Vector3(30.6f,5.46f,68.2f),new Vector3(25.4f,5.46f,63.3f)}){
            var h=new CeilingHatch{at=p,width=1.7f,depth=1.7f};
            hatches.Add(h);
            // Tavandan sarkan kanal ağzı
            foreach(int s in new[]{-1,1}){
                Piece(metal,p+new Vector3(s*.93f,.26f,0),new Vector3(.12f,.60f,1.98f));
                Piece(metal,p+new Vector3(0,.26f,s*.93f),new Vector3(1.98f,.60f,.12f));
                Piece(metal,p+new Vector3(s*.93f,-.03f,0),new Vector3(.20f,.07f,2.06f));
                Piece(metal,p+new Vector3(0,-.03f,s*.93f),new Vector3(2.06f,.07f,.20f));
            }
            Piece(shaftDark,p+Vector3.up*.44f,new Vector3(1.8f,.06f,1.8f));
            Bars(h);
        }
        hatches.Add(new CeilingHatch{at=new Vector3(10.615f,2.955f,10),width=2.02f,depth=1.26f,old=walk.dorm?walk.dorm.grate:null});
    }
    // 0 çelik, 1 kıvılcım, 2 toz, 3 karanlık. Üst kattaki menfez o katın ışığını alır.
    Transform Put(CeilingHatch h,int kind,Vector3 p,Vector3 size){
        var t=Piece(h.deck?deckCube[kind]:kind==0?metal:kind==1?spark:kind==2?dust:shaftDark,p,size);
        if(h.deck)t.GetComponent<MeshRenderer>().sharedMaterial=deckMetal;
        return t;
    }
    void Bars(CeilingHatch h){
        for(int i=0;i<8;i++)h.bars.Add(Put(h,0,h.at+new Vector3(0,0,(i-3.5f)*h.depth/8),new Vector3(h.width,.05f,.085f)));
        foreach(int s in new[]{-1,1})h.bars.Add(Put(h,0,h.at+new Vector3(s*h.width*.27f,.045f,0),new Vector3(.075f,.05f,h.depth)));
    }
    public Vector3 HatchPoint(int i)=>hatches[i].at;
    public void ShakeHatch(int i,float seconds){
        if(i<hatches.Count && !hatches[i].broken)StartCoroutine(Rattle(hatches[i],seconds));
    }
    System.Collections.IEnumerator Rattle(CeilingHatch h,float seconds){
        var home=new List<Vector3>();
        foreach(var bar in h.bars)home.Add(bar.position);
        float next=0;
        for(float t=0;t<seconds && !h.broken;t+=Time.deltaTime){
            // Üç vuruş: aralarda kısa sessizlik
            float hit=Mathf.Repeat(t/seconds*3,1)<.55f?1:0;
            for(int k=0;k<h.bars.Count;k++)h.bars[k].position=home[k]+Vector3.up*(hit*.03f*Mathf.Sin(t*83+k));
            if(hit>0 && t>=next){next=t+.05f;Chip(h,false,.4f);}
            yield return null;
        }
        if(!h.broken)for(int k=0;k<h.bars.Count;k++)h.bars[k].position=home[k];
    }
    public void BreakHatch(int i){
        if(i>=hatches.Count || hatches[i].broken)return;
        var h=hatches[i];
        h.broken=true;
        if(h.old){
            foreach(var r in h.old.GetComponentsInChildren<Renderer>())r.forceRenderingOff=true;
            Piece(shaftDark,h.at+Vector3.up*.02f,new Vector3(h.width,.02f,h.depth));
            foreach(int s in new[]{-1,1}){            // boş çerçeve yerinde kalır
                Piece(metal,h.at+new Vector3(s*(h.width*.5f+.03f),0,0),new Vector3(.08f,.11f,h.depth+.12f));
                Piece(metal,h.at+new Vector3(0,0,s*(h.depth*.5f+.03f)),new Vector3(h.width+.12f,.11f,.08f));
            }
            Bars(h);
        }
        for(int k=0;k<h.bars.Count;k++){
            if(k==0 || k==6)StartCoroutine(Dangle(h.bars[k],k==0?1:-1));     // iki çubuk bir ucundan asılı kalır
            else StartCoroutine(Tumble(h.bars[k],h.at,k,h.Floor));
        }
        for(int k=0;k<34;k++)Chip(h,k%4==0,1);
    }
    void Chip(CeilingHatch h,bool hot,float power){
        var p=h.at+new Vector3(Random.Range(-.45f,.45f)*h.width,-.05f,Random.Range(-.45f,.45f)*h.depth);
        StartCoroutine(Crumb(Put(h,hot?1:2,p,Vector3.one*(hot?.035f:Random.Range(.04f,.09f))),power,h.Floor));
    }
    System.Collections.IEnumerator Crumb(Transform t,float power,float ground){
        Vector3 start=t.position,size=t.localScale,v=new Vector3(Random.Range(-2.6f,2.6f)*power,Random.Range(-3.2f,.4f)*power,Random.Range(-2.6f,2.6f)*power);
        float life=Random.Range(.35f,.8f);
        for(float a=0;a<life;a+=Time.deltaTime){
            var p=start+v*a-Vector3.up*(5.5f*a*a);
            p.y=Mathf.Max(ground+.04f,p.y);
            t.position=p;t.localScale=size*(1-a/life*.8f);
            yield return null;
        }
        Destroy(t.gameObject);
    }
    System.Collections.IEnumerator Dangle(Transform t,int side){
        // Dönme noktası çubuğun bir ucu
        Vector3 pivot=t.position+Vector3.right*(side*t.localScale.x*.5f);
        // Kopan parça kısa kalır, baş hizasına sarkmaz.
        t.localScale=new Vector3(.72f,t.localScale.y,t.localScale.z);
        var arm=Vector3.left*(side*.36f);
        for(float a=0;a<2.2f;a+=Time.deltaTime){
            float angle=side*(74+26*Mathf.Exp(-a*2.1f)*Mathf.Sin(a*9))*Mathf.Min(1,a*7);
            var q=Quaternion.Euler(0,0,angle);
            t.rotation=q;t.position=pivot+q*arm;
            yield return null;
        }
    }
    System.Collections.IEnumerator Tumble(Transform t,Vector3 from,int k,float ground){
        Vector3 p=t.position,away=p-from;away.y=0;
        Vector3 v=away.normalized*Random.Range(.6f,2f)+new Vector3(Random.Range(-1.3f,1.3f),Random.Range(-3f,-1f),Random.Range(-1.3f,1.3f));
        Vector3 axis=Random.onUnitSphere;
        var spin=Quaternion.identity;
        float floor=ground+.04f+k*.007f,rate=Random.Range(260f,620f);
        bool bounced=false;
        for(float a=0;a<3;a+=Time.deltaTime){
            v+=Vector3.down*(14*Time.deltaTime);
            p+=v*Time.deltaTime;
            spin=Quaternion.AngleAxis(rate*Time.deltaTime,axis)*spin;
            if(p.y<=floor){
                p.y=floor;
                if(bounced)break;
                bounced=true;v=new Vector3(v.x*.5f,-v.y*.24f,v.z*.5f);rate*=.5f;
            }
            t.position=p;t.rotation=spin;
            yield return null;
        }
        t.position=p;t.rotation=Quaternion.Euler(0,Random.Range(0,360f),0);
    }
    public void BreakVent(float z){
        if(!grates.TryGetValue(z,out var bars))return;
        grates.Remove(z);
        for(int i=0;i<bars.Count;i++)StartCoroutine(Scatter(bars[i],.32f+.026f*Mathf.Abs(i-3),true,i));
        for(int i=0;i<30;i++){
            bool hot=i%3==0;
            var chip=Piece(hot?spark:dust,new Vector3(-4.59f,2.72f,z),Vector3.one*(hot?.038f:.072f));
            StartCoroutine(Scatter(chip,.33f,false,i));
        }
    }
    System.Collections.IEnumerator Scatter(Transform t,float delay,bool bar,int i){
        Vector3 start=t.position;
        float age=0;
        while(age<delay){
            if(bar)t.position=start+Vector3.right*(.034f*Mathf.Sin(age*61+i));
            age+=Time.deltaTime;yield return null;
        }
        Vector3 velocity=new Vector3(Random.Range(1.7f,bar?4.5f:7f),Random.Range(-1f,2.7f),Random.Range(-2f,2f));
        var end=Quaternion.Euler(i<8?0:90,Random.Range(-50,50),0);
        float floor=.055f+i*.009f;
        float duration=bar?(velocity.y+Mathf.Sqrt(velocity.y*velocity.y+26*(start.y-floor)))/13:Random.Range(.18f,.54f);
        Vector3 size=t.localScale;
        for(float a=0;a<duration;a+=Time.deltaTime){
            float k=a/duration;
            t.position=start+velocity*a-Vector3.up*(6.5f*a*a);
            t.rotation=Quaternion.Slerp(Quaternion.identity,end,k)*Quaternion.AngleAxis(k*360,Vector3.right);
            if(!bar)t.localScale=size*(1-k);
            yield return null;
        }
        if(!bar){Destroy(t.gameObject);yield break;}
        t.rotation=end;t.position=new Vector3(start.x+velocity.x*duration,floor,start.z+velocity.z*duration);
    }

    public void SurfaceFiber(Vector3 pos,float size,float yaw){
        var vine=Plane("A18 / Lif",Resources.Load<Texture2D>("YardKit/A18"),pos,0,size,size,15);
        vine.rotation=Quaternion.Euler(90,yaw,0);
    }
    // The same projection crosses the flat runway and the tilted crater ramp.
    void Skid(Vector3 site,float yaw,float length,Texture2D image){
        Vector3 forward=Quaternion.Euler(0,yaw,0)*Vector3.back;
        Vector3 along=Quaternion.Euler(0,-12,0)*forward;
        Vector3 across=Vector3.Cross(along,Vector3.up);
        var origin=site-forward*(length*.192f);
        float extent=length*.59f;
        var mark=Plane("A17 / Sürüklenme",image,origin,0,1,1,14);
        var mesh=new Mesh{name="A17 / Pist eğimi"};assets.Add(mesh);
        var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
        void Row(float z){
            int n=v.Count;
            for(int j=0;j<2;j++){
                var point=new Vector3(origin.x+(2*j-1)*extent,.032f+Mathf.Clamp((z+54)*.25f,-2,0),z);
                var delta=point-origin;
                v.Add(delta);
                uv.Add(new Vector2(.5f+Vector3.Dot(delta,along)/length,
                    .5f+Vector3.Dot(delta,across)/(length*.5625f)));
            }
            if(n>0)tri.AddRange(new[]{n-2,n,n+1,n-2,n+1,n-1});
        }
        Row(origin.z-extent);
        foreach(float boundary in new[]{-62f,-54f})
            if(Mathf.Abs(origin.z-boundary)<extent)Row(boundary);
        Row(origin.z+extent);
        mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);mesh.RecalculateBounds();
        mark.GetComponent<MeshFilter>().sharedMesh=mesh;
    }
    public void BattleRemains(){
        var rand=new System.Random(263);
        var skid=Resources.Load<Texture2D>("YardKit/A17");
        foreach(Vector3 site in new[]{new Vector3(7,-.5f,-56),new Vector3(-11,0,-43),new Vector3(10,0,-21)}){
            Skid(site,site.z< -54?149:site.x<0?-43:36,site.z< -54?12:site.x<0?8:7,skid);
            var smoke=new Canvas(76,148);
            for(int j=0;j<29;j++){
                float k=j/28f;
                int x=23+(int)(25*k)+rand.Next(-6,7),y=140-j*5;
                int size=rand.Next(5,10)+(int)(12*k);
                for(int b=-size;b<=size;b++)for(int a=-size;a<=size;a++){
                    float dist=(a*a+b*b)/(float)(size*size);
                    if(dist+rand.Next(24)*.01f>1)continue;
                    smoke.Box(x+a,y+b,1,1,C(j%3==0?0x191925u:0x11121bu,(byte)(174*(1-dist*.54f)*(1-k*.89f))));
                }
            }
            for(int i=0;i<48;i++)smoke.Box(rand.Next(15,38),rand.Next(104,147),1,rand.Next(1,4),C(0xef7034,165));
            var plume=Plane("Piksel duman",Finish(smoke),site+new Vector3(.15f,5.34f,.8f),0,4.4f,8.6f,13);
            faces.Add(plume);
        }
        var debris=new Canvas(80,36);
        for(int j=0;j<33;j++){
            int x=rand.Next(4,69),y=rand.Next(8,31);
            debris.Box(x,y,rand.Next(2,11),rand.Next(1,5),C(0x1d1f2b));
            debris.Box(x,y,rand.Next(1,6),1,C(0x54617c));
        }
        var fragments=Finish(debris);
        for(int j=0;j<16;j++){
            var scrap=Plane("Parçalanmış zırh",fragments,new Vector3((j%2==0?1:-1)*rand.Next(3,12),.028f,rand.Next(-52,-13)),0,2.6f,1.17f);
            scrap.rotation=Quaternion.Euler(90,rand.Next(180),0);
        }
    }
    Transform yardLog,offlineLog;
    public Transform YardProjection(){
        var anchor=new Vector3(13.19f,1.8f,-39.59f);
        var record=new Canvas(160,100);
        record.Box(2,1,155,87,C(0x031829,196));
        record.Box(2,1,4,16,mint);record.Box(6,1,148,1,cyan);
        record.Text(12,6,"03 / NÖBET KAYDI",mint);
        for(int i=0;i<5;i++)record.Box(130+i*4,13-i,2,2+i,cyan);
        record.Text(12,28,"04",white,3);record.Text(50,28,"40",cyan,3);
        record.Text(13,59,"SON İLETİ",mint);
        for(int i=0;i<8;i++){
            record.Box(99,24+i*6,48,3,dim);
            record.Box(99,24+i*6,12+(11*i)%34,3,i==4?C(0xff5238):i%2==0?cyan:mint);
        }
        record.Box(11,73,137,1,dim);record.Text(12,78,"E / KAYDI OKU",white);
        for(int i=0;i<10;i++)record.Box(28+i*4,88+i,104-i*8,1,C(0x37ffdc,(byte)(27+i*10)));
        yardLog=Plane("Kule 03 / Nöbet raporu",Finish(record),anchor,-90,1.86f,1.24f,9);
        yardLog.gameObject.SetActive(false);
        var off=new Canvas(124,44);
        off.Box(2,2,120,38,C(0x0b1021,166));
        off.Box(3,2,80,2,dim);
        off.Text(10,10,"KULE 03",cyan);
        off.Text(10,24,"YEDEK GÜÇ GEREKLİ",amber);
        offlineLog=Plane("Kule 03 / Yedek devre",Finish(off),anchor-Vector3.up*.33f,-90,1.3f,.47f,10);
        return yardLog;
    }
    public void ActivateYardProjection(){
        offlineLog.gameObject.SetActive(false);
        yardLog.gameObject.SetActive(true);
    }
    public void PostSigns(){
        var field=new Canvas(128,88);
        field.Box(4,4,120,70,C(0x041629,154));
        field.Outline(4,4,120,70,dim);
        for(int k=0;k<3;k++)for(int t=0;t<96;t++){
            float theta=t*Mathf.PI/48;
            int r=8+k*8;
            field.Box(64+Mathf.RoundToInt(r*Mathf.Cos(theta)),47+Mathf.RoundToInt(r*Mathf.Sin(theta)),1,1,dim);
        }
        field.Text(10,9,"FENER / 01",cyan);
        field.Text(10,42,"03",white,2);
        field.Box(38,47,53,1,dim);field.Box(64,21,1,53,dim);
        field.Box(81,37,3,3,amber);
        for(int j=0;j<8;j++)field.Box(99,22+6*j,10+(j*3)%11,2,j==5?amber:mint);
        for(int j=0;j<13;j++)field.Box(18+3*j,75+j,92-6*j,1,C(0x55caff,(byte)(18+10*j)));
        Plane("Taret / Tanı hologramı",Finish(field),new Vector3(.34f,2.18f,-36),90,1.48f,1.04f,8);
        Sign("VEYRA  /  ÖZ HASAT KOMPLEKSİ",new Vector3(0,10.94f,-9.012f),0,9.2f,mint);
        var badge=new Canvas(72,86);
        badge.Box(0,0,72,86,C(0x1a222b));badge.Outline(1,1,70,84,C(0x747882));
        for(int i=0;i<7;i++)for(int j=0;j<6;j++)
            badge.Box(3+i*10+j,4+j,5,1,amber);
        badge.Text(10,18,"03",C(0xbac4c2),5);
        badge.Box(7,59,58,2,C(0x973421));badge.Text(10,68,"DIŞ SAHA",white);
        var marker=Finish(badge);
        Plane("Kule kimliği",marker,new Vector3(11.5f,.88f,-45.54f),0,.61f,.74f,4);
        Plane("Kule kimliği",marker,new Vector3(7.748f,.88f,-43.45f),-90,.63f,.76f,4);
        var chevron=new Canvas(96,18);
        for(int i=0;i<8;i++)for(int j=0;j<14;j++)
            chevron.Box(2+i*12+j/2,2+j,6,1,C(0xd09134,217));
        var warning=Finish(chevron);
        foreach(int side in new[]{-1,1}){
            var tape=Plane("Giriş hattı",warning,new Vector3(2.26f*side,.039f,-10.4f),0,3.94f,.7f,4);
            tape.rotation=Quaternion.Euler(90,0,0);
            Plane("Kaide ikazı",warning,new Vector3(8*side,1.18f,-30.204f),0,1.32f,.22f,4);
        }
    }
    Transform FoldBody(string label,string path,Vector3 point,float left,float right,float halfWidth,
                  params (float row,float y,float z)[] rows){
        var texture=Resources.Load<Texture2D>(path);
        if(!texture)return null;
        var guard=Plane(label,texture,point,0,1,1,16);
        // Continuous UVs across the floor, bent torso and helmet. Local -Z faces the viewer.
        var folded=new Mesh{name=label+" / Zemin kıvrımı"};assets.Add(folded);
        var vertices=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();
        void Fold(float row,float y,float z){
            int k=vertices.Count;
            vertices.Add(new Vector3(-halfWidth,y,z));vertices.Add(new Vector3(halfWidth,y,z));
            uv.Add(new Vector2(left/texture.width,1-row/texture.height));
            uv.Add(new Vector2(right/texture.width,1-row/texture.height));
            if(k>0)indices.AddRange(new[]{k-2,k,k+1,k-2,k+1,k-1});
        }
        foreach(var row in rows)Fold(row.row,row.y,row.z);
        folded.SetVertices(vertices);folded.SetUVs(0,uv);folded.SetTriangles(indices,0);folded.RecalculateBounds();
        guard.GetComponent<MeshFilter>().sharedMesh=folded;
        faces.Add(guard);
        return guard;
    }
    public Texture2D PostShotgunTexture { get; private set; }
    public Transform PostWeapon(){
        var point=new Vector3(12.12f,.028f,-41.65f);
        FoldBody("A19 / Nöbetçi","YardKit/A19",point,96,1056,.91f,
            (642,0,-.29f),(503,0,-.028f),(492,.013f,0),(249,.474f,0));
        var pool=PortFX.Stain("Nöbetçi / Yüzey izi",point-Vector3.up*.017f,Vector3.up,.36f,
            new Vector2(2.07f,1.31f),Color.white);
        pool.transform.SetParent(art);
        PostShotgunTexture=ShotgunnerArt.Weapon;
        var weapon=Plane("Plazma pompalı",PostShotgunTexture,new Vector3(11.62f,.88f,-41),-90,1.5f,.4375f,0);
        weaponFaces.Add(weapon);
        return weapon;
    }

    void ProjectionFan(Transform screen,bool alert){
        var p=screen.position+screen.forward*.068f-Vector3.up*(screen.localScale.y*.5f+.065f);
        Plane("Optik yayılım",Texture2D.whiteTexture,p,screen.eulerAngles.y,1.84f,.21f,alert?18:17).SetParent(screen,true);
    }

    void Furnish()
    {
        // One combined mesh for the non-interactive frames, strips and pipework.
        var verts=new List<Vector3>();var cols=new List<Color32>();var tris=new List<int>();
        var cube=PortFX.SplashCube;var v=cube.vertices;var tri=cube.triangles;
        Color32 steel=C(0x58667a),rim=C(0x394659),dark=C(0x162130),light=C(0x93bfc4),strip=C(0x69ebed,100),gold=C(0xffad48,100);
        void Box(float x,float y,float z,float w,float h,float d,Color32 c){
            var center=new Vector3(x,y,z);var scale=new Vector3(w,h,d);
            int n=verts.Count;
            foreach(var pt in v){verts.Add(center+Vector3.Scale(pt,scale));cols.Add(c);}
            foreach(var index in tri)tris.Add(n+index);
        }
        void Projector(Transform screen,bool alert){
            // Follow the display yaw, but keep the hardware dimensions in metres.
            var q=screen.rotation;
            var basePoint=screen.position-Vector3.up*(screen.localScale.y*.5f+.24f);
            void Part(float x,float y,float z,float w,float h,float d,Color32 color){
                int n=verts.Count;
                var pos=basePoint+q*new Vector3(x,y,z);
                foreach(var pt in v){verts.Add(pos+q*Vector3.Scale(pt,new Vector3(w,h,d)));cols.Add(color);}
                foreach(int index in tri)tris.Add(n+index);
            }
            var beam=alert?C(0xff5a28,100):C(0x48ebda,100);
            float reach=screen==terminal?.96f:.87f;
            Part(0,.27f,reach,.62f,.98f,.17f,rim);
            Part(0,.23f,reach-.10f,.44f,.72f,.10f,dark);
            Part(0,.02f,reach*.5f,.26f,.16f,reach,steel);
            Part(0,.1f,reach*.5f,.10f,.04f,reach,dark);
            Part(0,0,.105f,1.22f,.18f,.37f,dark);
            Part(0,.085f,.08f,1.05f,.06f,.24f,steel);
            Part(0,.121f,.068f,.84f,.025f,.08f,beam);
            Part(0,.012f,-.086f,.57f,.041f,.02f,beam);
            foreach(int side in new[]{-1,1}){
                Part(side*.57f,0,.09f,.14f,.23f,.42f,rim);
                Part(side*.57f,.045f,-.13f,.082f,.042f,.025f,beam);
                for(int j=0;j<4;j++)Part(side*(.34f+j*.045f),0,-.09f,.019f,.094f,.02f,steel);
            }
        }
        Projector(terminal,false);
        ProjectionFan(terminal,false);
        foreach(var screen in directives){
            Projector(screen,screen.GetComponent<Renderer>().sharedMaterial.GetFloat("_Mode")==10);
        }
        // West return behind the angled map. The extended sector lacks its modular wall.
        Box(-5.31f,2.84f,6,.24f,5.68f,4.05f,dark);
        foreach(float z in new[]{5f,7f}){
            Box(-5.16f,2.77f,z,.14f,4.12f,1.92f,rim);
            Box(-5.07f,2.83f,z,.085f,3.42f,1.76f,dark);
            Box(-5.01f,1.02f,z,.065f,.10f,1.81f,steel);
            for(int j=0;j<5;j++)Box(-5.01f,3.77f+j*.12f,z,.10f,.054f,1.36f,rim);
        }
        Box(-4.98f,3.51f,6,.08f,.049f,3.54f,strip);
        foreach(float z in wallVents){
            Box(-4.83f,2.72f,z,.18f,1.72f,2.36f,C(0x030509));
            foreach(int side in new[]{-1,1}){
                Box(-4.65f,2.72f+side*.84f,z,.29f,.12f,2.46f,steel);
                Box(-4.65f,2.72f,z+side*1.15f,.29f,1.7f,.13f,rim);
                Box(-4.495f,3.55f,z+side*.92f,.025f,.045f,.24f,gold);
            }
        }
        foreach(var p in new[]{new Vector3(-4,.57f,9),new Vector3(.08f,.57f,15)}){
            Box(p.x,p.y,p.z,1,.78f,1.92f,rim);
            foreach(int side in new[]{-1,1}){
                Box(p.x,.98f,p.z+side*.87f,1.08f,.17f,.22f,steel);
                Box(p.x,.26f,p.z+side*.87f,1.02f,.12f,.22f,dark);
                Box(p.x+side*.51f,.8f,p.z,.04f,.07f,1.64f,gold);
                foreach(int j in new[]{-1,1})Box(p.x+side*.43f,.14f,p.z+j*.72f,.14f,.28f,.28f,dark);
            }
            var cart=new GameObject("Nakil arabası").AddComponent<BoxCollider>();
            cart.transform.SetParent(art,false);cart.transform.position=p;cart.size=new Vector3(1.08f,1.14f,2);
        }
        foreach(float z in ventCenters){
            const float x=-2,y=4.28f;
            var face=Plane("Menfez / iç yüzey",Texture2D.whiteTexture,new Vector3(x,y,z),0,5.96f,.82f,12);
            vents.Add(face.GetComponent<Renderer>().sharedMaterial);
            for(int side=-1;side<=1;side+=2){
                Box(x,y+side*.43f,z,6.3f,.095f,.49f,steel);
                Box(x+side*3.34f,y,z,.78f,.94f,.55f,dark);
                Box(x+side*3.02f,y,z,.12f,.88f,.61f,rim);
                float front=z+side*.19f;
                for(int k=-2;k<=2;k++)Box(x,y+k*.155f,front,6.02f,.034f,.054f,rim);
                for(int k=-1;k<=1;k++)Box(x+k*1.8f,y,front,.07f,.81f,.084f,steel);
                Box(x+2.7f,y-.43f,front+side*.061f,.22f,.034f,.032f,C(0x9f5023,100));
            }
        }
        var units=GameObject.Find("/Donanım");
        if(units)foreach(Transform t in units.transform){
            var p=t.position;
            if(Mathf.Abs(p.x-26)<.01f && (Mathf.Abs(p.z-6.5f)<.01f || Mathf.Abs(p.z-13.5f)<.01f))
                t.position=new Vector3(27.2f,p.y,p.z);
        }
        // Archive aisles: cabinets wrap the blockout colliders.
        for(int row=0;row<2;row++)for(int bay=0;bay<3;bay++){
            // Doğu sırası duvara yaslı durur, orta hat arşiv kapısına açık kalır.
            float x=bay==2?27.2f:20+bay*3,z=6.5f+row*7;
            int side=row==0?1:-1;
            Box(x,1.23f,z,1.075f,2.46f,3.06f,dark);
            foreach(int sign in new[]{-1,1}){
                for(int k=-1;k<=1;k++)Box(x+sign*.55f,1.23f,z+k*1.47f,.074f,2.52f,.095f,steel);
                for(int level=0;level<6;level++)Box(x+sign*.55f,.17f+level*.44f,z,.115f,.063f,3,steel);
                for(int level=0;level<5;level++)for(int j=0;j<6;j++){
                    if((j+level*3+bay)%11==0)continue;
                    Box(x+sign*.552f,.389f+level*.44f,z-1.21f+j*.48f,.04f,.35f,.439f,(j+level)%3==0?steel:rim);
                    Box(x+sign*.581f,.42f+level*.44f,z-1.21f+j*.48f,.025f,.056f,.22f,dark);
                }
            }
            float front=z+side*1.55f;
            Box(x,1.26f,front,.98f,2.38f,.075f,rim);
            Box(x,1.92f,front+side*.047f,.82f,.042f,.035f,bay==1?gold:strip);
            for(int j=0;j<8;j++)Box(x,.34f+j*.072f,front+side*.044f,.62f,.04f,.027f,dark);
            Sign("A-0"+(bay+1+row*3),new Vector3(x,1.61f,front+side*.061f),row==0?180:0,.74f,cyan);
        }
        // Service spine and low amber guide lights.
        for(int j=0;j<6;j++){
            float z=17.5f+j*2.5f;
            for(int side=-1;side<=1;side+=2){
                float x=25.5f+side*1.14f;
                Box(x,1.44f,z,.15f,2.88f,.215f,steel);
                Box(x-side*.086f,.55f,z,.047f,.32f,.102f,gold);
                Box(x-side*.11f,2.57f,z,.2f,.23f,.365f,rim);
            }
            Box(25.5f,2.85f,z,2.43f,.17f,.22f,rim);
            if(j%2==0)Box(25.5f,2.749f,z,.71f,.037f,.142f,strip);
        }
        for(int i=0;i<4;i++)Box(24.72f+.23f*i,2.7f,23.8f,.145f,.14f,14.85f,i==1?steel:dark);
        Box(26.55f,.31f,23.9f,.19f,.21f,15,rim);
        for(int i=0;i<5;i++){
            float x=18.92f+i*1.44f;
            Box(x,2.68f,30.5f,.17f,.23f,2.45f,steel);
            if(i%2==0)Box(x,2.55f,30.5f,.12f,.03f,.64f,gold);
        }
        // Supervisor's workstation and storage.
        Box(18,.87f,24,2.92f,.105f,1.26f,steel);
        Box(18,.7f,23.39f,2.84f,.08f,.03f,strip);
        Box(18.99f,.96f,23.66f,1.13f,.078f,.24f,dark);
        Box(18.99f,1.005f,23.66f,.84f,.02f,.043f,strip);
        for(int i=-1;i<=1;i++){
            float x=8.326f+1.31f*i;
            Box(x,1.2f,25.36f,1.06f,.066f,.23f,dark);
            Box(x,1.24f,25.36f,.87f,.015f,.055f,i<0?mint:i==0?cyan:C(0xff4146,100));
        }
        Box(17.27f,.95f,24,.32f,.042f,.42f,light);
        Box(22.6f,1,20,1.01f,2.08f,1.68f,steel);
        Box(22.06f,1.04f,20,.08f,1.8f,1.51f,dark);
        for(int i=0;i<4;i++)Box(22, .45f+i*.36f,20,.06f,.05f,1.38f,rim);
        Box(22,1.86f,20,.05f,.035f,1.37f,gold);
        for(int j=0;j<6;j++){
            Box(14.96f+1.55f*j,1.93f,18.33f,1.45f,3.54f,.16f,rim);
            Box(14.96f+1.55f*j,2.62f,18.43f,1.33f,.055f,.04f,j==2?strip:steel);
        }
        for(int j=0;j<2;j++){
            float x=j==0?19:23,z=j==0?23:10;
            for(int i=-2;i<=2;i++){
                Box(x+i*1.88f,3.84f,z,.13f,.24f,j==0?9.4f:11.5f,rim);
                Box(x+i*1.88f,3.65f,z,.58f,.13f,1.32f,dark);
                if(i%2==0)Box(x+i*1.88f,3.565f,z,.28f,.038f,1.15f,strip);
            }
        }
        // Scanning head on the former camera bracket.
        Box(12.66f,3.56f,26,.17f,.66f,.18f,steel);
        Box(12.66f,3.25f,26,.54f,.22f,.61f,rim);
        for(int i=-2;i<=2;i++){
            Box(12.61f,3.05f+i*.068f,26,.56f-.047f*Mathf.Abs(i),.069f,.71f-.08f*Mathf.Abs(i),dark);
            Box(12.304f+.023f*Mathf.Abs(i),3.05f+i*.068f,26,.052f,.044f,.47f-.08f*Mathf.Abs(i),i==0?strip:steel);
        }
        var mesh=new Mesh();mesh.name="Kat 00 • donanım";mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts);mesh.SetTriangles(tris,0);mesh.SetColors(cols);mesh.RecalculateNormals();assets.Add(mesh);
        var obj=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));obj.transform.SetParent(art,false);
        obj.GetComponent<MeshFilter>().sharedMesh=mesh;
        var mat=new Material(Resources.Load<Shader>("RouteSteel"));assets.Add(mat);
        obj.GetComponent<MeshRenderer>().sharedMaterial=mat;
        BuildGrates(mat);
    }

    void Poster(){
        var a=new Canvas(128,148);
        a.Box(0,0,128,148,C(0x9d8967));a.Box(3,3,122,142,C(0x71241f));
        for(int y=5;y<93;y++)for(int x=4;x<124;x++){
            float u=x-64,v=y-53;
            if(Mathf.Cos(Mathf.Atan2(u,v)*16)>.28f)a.Box(x,y,1,1,C(0xb74b2a));
            if(u*u+v*v<1060)a.Box(x,y,1,1,C(0xf9b663));
        }
        var black=C(0x111420);
        for(int j=0;j<17;j++){int h=9+(j*17)%22;a.Box(5+j*7,99-h,6,h,black);}
        a.Box(3,95,122,50,black);a.Box(59,42,10,56,black);a.Box(53,39,22,12,black);a.Box(56,42,16,4,C(0xff4219));
        a.Text(23,103,"SADAKAT",C(0xffcc89),2);a.Text(17,124,"YAŞAMDIR",C(0xffcc89),2);
        var rng=new System.Random(3161);
        for(int i=0;i<630;i++)a.Box(rng.Next(128),rng.Next(148),rng.Next(1,4),1,C(0x3c292a));
        for(int y=0;y<148;y++){a.Box(0,y,rng.Next(4),1,default);if(y>111)a.Box(128-(y-110)/2,y,32,1,default);}
        var poster=Finish(a);
        Plane("Sadakat • 2D",poster,new Vector3(8.33f,1.86f,4.63f),180,2.31f,2.66f,4);
        Propaganda();
    }

    void Propaganda(){
        // The supplied portraits include their own frames. Sample only the framed rectangle.
        void Print(string id,string room,Vector3 p,float yaw,float height,int effect=0){
            var tex=Resources.Load<Texture2D>("Propaganda/"+id);
            if(!tex){Debug.LogWarning("Eksik afiş: "+id);return;}
            var rect=new Rect(0,0,tex.width,tex.height);
            if(id=="L01")rect=new Rect(147,234,570,684);
            if(id=="Y03")rect=new Rect(110,139,644,874);
            float aspect=rect.width/rect.height;
            var t=Plane(room+" • "+id,tex,p,yaw,height*aspect,height,21);
            var m=t.GetComponent<Renderer>().sharedMaterial;
            m.SetVector("_Atlas",new Vector4(rect.x/tex.width,rect.y/tex.height,rect.width/tex.width,rect.height/tex.height));
            int rows=id switch {
                "L01" or "Y03" => 252,
                "P2" => 240,
                "P3" or "P6" => 216,
                _ => 288
            };
            m.SetVector("_Passage",new Vector4(Mathf.Round(rows*aspect),rows,effect,0));
            if(effect==2)m.SetTexture("_Feed",Resources.Load<Texture2D>("S24"));
        }
        Print("L01","Kule",new Vector3(14.728f,2.15f,-41.28f),90,1.52f);
        Print("L01","R4",new Vector3(18,2.13f,27.59f),0,1.68f);
        Print("L01","R14",new Vector3(27,5.68f,103.63f),0,1.34f);
        // Facing east from the benches, positive Z is on the viewer's left.
        Print("Y03","R17",new Vector3(-16.49f,4.53f,79.28f),90,4.36f);
        Print("L01","R17",new Vector3(-16.49f,4.53f,70.72f),90,4.36f);
        InstallFlags();
        Print("P2","R9",new Vector3(33.32f,4.45f,56),90,4.52f);
        Print("P3","R8",new Vector3(0,8.74f,67.54f),0,8.52f,1);
        Print("P4","R11",new Vector3(22.45f,1.98f,71),-90,2.36f);
        // Rıhtım merdiveninden inerken tam karşıda.
        Print("P4","R13",new Vector3(32.02f,2.9f,80.45f),180,3.4f);
        Print("P5","R19",new Vector3(-31.54f,2.56f,56),-90,2.84f);
        Print("P7","R19",new Vector3(-19.8f,2.42f,65.58f),0,2.6f);
        Print("P6","R19",new Vector3(-23,2.5f,46.46f),180,2.52f);
        Print("Y03","R12",new Vector3(43.628f,1.55f,69.5f),90,1.16f);
        // Ranzaların üstünde kalır, yazısı kapanmaz.
        Print("P7","R12",new Vector3(39.85f,1.8f,73.628f),0,1.44f,2);
    }
}

// Karantina koridoru: tavandan sarkan kopuk hatlar. Sallanır, arada uçları ark yapar.
public sealed class LooseCables : MonoBehaviour
{
    const int Nodes=11,Sides=5;
    sealed class Wire {
        public Vector3 root;
        public float length,thick,next,burstEnd,nextPop,seed;
        public Color32 skin;
        public readonly Vector3[] p=new Vector3[Nodes],old=new Vector3[Nodes];
        public Light flash;
        public AudioSource voice;
    }
    readonly List<Wire> wires=new List<Wire>();
    readonly List<Vector3> points=new List<Vector3>(),normals=new List<Vector3>();
    readonly List<Color32> tint=new List<Color32>();
    readonly List<int> faces=new List<int>();
    static readonly Color Arc=new Color(.62f,.86f,1f);      // elektrik her yerde soğuk mavi
    readonly AudioClip[] zaps=new AudioClip[4];
    AudioSource hum;
    PuffCloud sparks;
    GroundWalk walk;
    Mesh mesh;
    float rest;

    public void Setup(GroundWalk owner,Material mat){
        walk=owner;
        mesh=new Mesh{name="Kopuk hatlar"};mesh.MarkDynamic();
        GetComponent<MeshFilter>().sharedMesh=mesh;
        var r=GetComponent<MeshRenderer>();
        r.sharedMaterial=mat;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        for(int i=0;i<4;i++)zaps[i]=Resources.Load<AudioClip>("Port/snd/WireZap"+i);
        sparks=PuffCloud.Create(transform);
        var buzz=new GameObject("Hat vızıltısı").transform;buzz.SetParent(transform,false);
        hum=Voice(buzz,2.2f,11);
        hum.clip=Resources.Load<AudioClip>("Port/snd/WireHum");hum.loop=true;
        // Saydamlık 100: koridor ışığından bağımsız renk (RouteSteel).
        Color32 black=new Color32(52,59,74,100),orange=new Color32(176,70,34,100),grey=new Color32(98,110,126,100);
        Hang(1.05f,10.8f,2.75f,.050f,black);
        Hang(-3.05f,17.7f,2.95f,.054f,black);Hang(-1.2f,18.25f,3.35f,.044f,orange);
        Hang(-5.05f,23.6f,2.7f,.047f,grey);
        Hang(-1.45f,27.7f,3.2f,.054f,black);Hang(-2.75f,28.2f,2.6f,.041f,orange);
        Hang(.95f,34.6f,2.9f,.050f,black);
        Rebuild();
    }
    static AudioSource Voice(Transform at,float near,float far){
        var a=at.gameObject.AddComponent<AudioSource>();
        a.playOnAwake=false;a.spatialBlend=1;a.dopplerLevel=0;
        a.rolloffMode=AudioRolloffMode.Linear;a.minDistance=near;a.maxDistance=far;
        return a;
    }
    void Hang(float x,float z,float length,float thick,Color32 skin){
        var w=new Wire{root=new Vector3(x,5.9f,z),length=length,thick=thick,skin=skin,seed=Random.value*50,next=Random.Range(.5f,4f)};
        for(int i=0;i<Nodes;i++)w.p[i]=w.old[i]=w.root+Vector3.down*(length*i/(Nodes-1))+new Vector3(.05f*Mathf.Sin(i*.7f+w.seed),0,.05f*Mathf.Cos(i*.6f+w.seed));
        var tip=new GameObject("Kopuk uç").transform;
        tip.SetParent(transform,false);
        w.flash=tip.gameObject.AddComponent<Light>();
        w.flash.color=Arc;w.flash.range=6.5f;w.flash.intensity=0;w.flash.shadows=LightShadows.None;w.flash.enabled=false;
        w.voice=Voice(tip,3.2f,21);
        wires.Add(w);
    }
    void Update(){
        if(!walk || !walk.player)return;
        var hero=walk.transform.position;
        bool here=hero.z>-7 && hero.z<44 && hero.x>-9 && hero.x<5 && !walk.CombatBlocked;
        if(!here){
            if(hum.isPlaying)hum.Pause();
            foreach(var w in wires)w.flash.enabled=false;
            return;
        }
        float dt=Mathf.Min(Time.deltaTime,.05f);
        rest+=dt;
        Wire near=null;float best=99;
        foreach(var w in wires){
            float d=(Tip(w)-hero).magnitude;
            if(d<best){best=d;near=w;}
            Live(w,d);
        }
        // Vızıltı hep en yakındaki uçtan gelir.
        if(near!=null){
            hum.transform.position=Vector3.MoveTowards(hum.transform.position,Tip(near),30*dt);
            hum.volume=.42f*Mathf.InverseLerp(11,2.5f,best)*(.75f+.25f*Mathf.PerlinNoise(Time.time*5,3));
            if(!hum.isPlaying && hum.clip)hum.Play();
        }
        int steps=0;
        while(rest>=1/60f && steps++<4){rest-=1/60f;foreach(var w in wires)Sway(w,hero);}
        if(steps>0)Rebuild();
    }
    static Vector3 Tip(Wire w){return w.p[Nodes-1];}
    void Live(Wire w,float distance){
        float now=Time.time;
        if(w.burstEnd<=0 || now>w.burstEnd){
            w.flash.enabled=false;
            w.next-=Time.deltaTime;
            if(w.next>0)return;
            // Yakındaki uç daha sık çakar. Hepsi aynı anda patlamaz.
            w.next=Random.Range(1.5f,4.6f)*Mathf.Lerp(.75f,1.7f,Mathf.InverseLerp(4,18,distance));
            w.burstEnd=now+Random.Range(.16f,.52f);w.nextPop=0;
            var clip=zaps[Random.Range(0,zaps.Length)];
            if(clip){
                w.voice.transform.position=Tip(w);
                w.voice.pitch=Random.Range(.9f,1.12f);
                w.voice.PlayOneShot(clip,Random.Range(.7f,1f));
            }
        }
        if(now<w.nextPop)return;
        w.nextPop=now+Random.Range(.03f,.085f);
        var tip=Tip(w);
        w.flash.enabled=true;
        w.flash.transform.position=tip;
        w.flash.intensity=Random.Range(.8f,3.4f);
        // Ark ucu savurur.
        var kick=Random.insideUnitSphere;kick.y*=.3f;
        for(int i=Nodes-4;i<Nodes;i++)w.old[i]-=kick*(.034f*(i-Nodes+5)/4f);
        var down=(tip-w.p[Nodes-2]).normalized;
        sparks.Add(tip,Vector3.zero,.15f,.05f,.06f,Arc,0,0,1);
        int n=Random.Range(3,8);
        for(int i=0;i<n;i++){
            var v=(down+Random.insideUnitSphere*1.3f)*Random.Range(1.2f,3.6f);
            sparks.Add(tip,v,.013f,.004f,Random.Range(.25f,.75f),Color.Lerp(Color.white,Arc,Random.value),.5f,9,1);
        }
    }
    void Sway(Wire w,Vector3 hero){
        const float step=1/60f;
        float t=Time.time;
        var wind=new Vector3(Mathf.Sin(t*.8f+w.seed)+.5f*Mathf.Sin(t*1.9f+w.seed*2),0,Mathf.Cos(t*.63f+w.seed*1.3f))*.55f;
        // Altından hızla geçen oyuncu havayı sürükler.
        var run=walk.player.velocity;run.y=0;
        var side=Tip(w)-hero;side.y=0;
        wind+=run*(.42f*Mathf.Clamp01(1-side.magnitude/2.4f));
        for(int i=1;i<Nodes;i++){
            var move=(w.p[i]-w.old[i])*.988f;
            w.old[i]=w.p[i];
            // Kablo dümdüz asılmaz, eski kıvrımını biraz korur.
            var bend=new Vector3(Mathf.Sin(i*1.05f+w.seed),0,Mathf.Cos(i*.85f+w.seed*2))*3.4f;
            w.p[i]+=move+(Vector3.down*9.8f+bend+wind*(i/(float)(Nodes-1)))*(step*step);
        }
        float gap=w.length/(Nodes-1);
        for(int k=0;k<7;k++){
            w.p[0]=w.root;
            for(int i=1;i<Nodes;i++){
                var d=w.p[i]-w.p[i-1];
                float len=Mathf.Max(.0001f,d.magnitude);
                var fix=d*((len-gap)/len);
                if(i==1)w.p[i]-=fix;
                else{w.p[i-1]+=fix*.5f;w.p[i]-=fix*.5f;}
            }
        }
    }
    void Tube(Vector3[] line,int from,int count,float a,float b,Color32 c,Color32 band,int every){
        int first=points.Count;
        for(int i=0;i<count;i++){
            var dir=(line[Mathf.Min(from+i+1,from+count-1)]-line[Mathf.Max(from+i-1,from)]).normalized;
            var x=Vector3.Cross(dir,Mathf.Abs(dir.x)>.8f?Vector3.forward:Vector3.right).normalized;
            var y=Vector3.Cross(dir,x);
            float r=Mathf.Lerp(a,b,i/(float)(count-1));
            for(int j=0;j<Sides;j++){
                float q=j*2*Mathf.PI/Sides;
                var n=x*Mathf.Cos(q)+y*Mathf.Sin(q);
                points.Add(line[from+i]+n*r);normals.Add(n);tint.Add(every>0 && i%every==every-1?band:c);
            }
        }
        for(int i=0;i<count-1;i++)for(int j=0;j<Sides;j++){
            int p=first+i*Sides+j,q=first+i*Sides+(j+1)%Sides;
            faces.Add(p);faces.Add(p+Sides);faces.Add(q);faces.Add(q);faces.Add(p+Sides);faces.Add(q+Sides);
        }
    }
    readonly Vector3[] strand=new Vector3[3];
    void Rebuild(){
        points.Clear();normals.Clear();tint.Clear();faces.Clear();
        Color32 copper=new Color32(226,142,78,100),band=new Color32(118,128,142,100),hot=new Color32(196,232,255,100);
        foreach(var w in wires){
            int start=points.Count;
            Tube(w.p,0,Nodes,w.thick,w.thick,w.skin,band,5);
            float glow=w.flash.enabled?Mathf.Clamp01(w.flash.intensity/3):0;
            // Ark sırasında kablonun son bölümü aydınlanır.
            for(int i=Nodes-3;i<Nodes;i++)for(int j=0;j<Sides;j++)
                tint[start+i*Sides+j]=Color32.Lerp(w.skin,hot,glow*(i-Nodes+4)/3f*.8f);
            // Soyulmuş uçta ayrılan bakır teller
            var tip=Tip(w);
            var dir=(tip-w.p[Nodes-2]).normalized;
            for(int k=0;k<4;k++){
                float q=k*1.57f+w.seed;
                var o=new Vector3(Mathf.Cos(q),0,Mathf.Sin(q));
                strand[0]=tip+o*(w.thick*.4f);strand[1]=tip+dir*.07f+o*.035f;strand[2]=tip+dir*(.11f+.03f*k)+o*(.06f+.012f*k);
                var c=Color32.Lerp(copper,hot,glow);
                Tube(strand,0,3,.013f,.005f,c,c,0);
            }
        }
        mesh.Clear();
        mesh.SetVertices(points);mesh.SetNormals(normals);mesh.SetColors(tint);mesh.SetTriangles(faces,0);
        mesh.RecalculateBounds();
    }
    void OnDisable(){if(hum)hum.Pause();foreach(var w in wires)if(w.flash)w.flash.enabled=false;}
    void OnDestroy(){if(mesh)Destroy(mesh);}
}
