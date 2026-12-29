using UnityEngine;
using System.Collections.Generic;
using Hegemony.Port;

// Artwork stays in the F6 scene. Only architecture and collision have depth.
public sealed class RouteArt : MonoBehaviour
{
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
    public bool UsePanel() {
        if(!AtPanel || MapTaken) return false;
        MapTaken=true;
        display.SetFloat("_Linked",1);
        HelmetHud.Notice("Zemin kat planı vizöre aktarıldı",2.7f);
        return true;
    }
    public void Setup(GroundWalk owner)
    {
        walk=owner;
        shader=Resources.Load<Shader>("RouteDisplay");
        art=new GameObject("Zemin • 2D yüzeyler").transform;
        var tile=GameObject.Find("Module2");
        if(tile && tile.TryGetComponent<MeshRenderer>(out var floor) && floor.sharedMaterial)
            Shader.SetGlobalTexture("_RouteTile",floor.sharedMaterial.mainTexture);
        var board=Board();
        terminal=Plane("Karantina • Kat planı",board,new Vector3(-4.25f,1.9f,5.6f),-63,2.9f,1.68f,1);
        display=terminal.GetComponent<Renderer>().sharedMaterial;
        Poster();
        Signs();
        foreach(var d in walk.doors) {
            if(d.name=="Yeşil")greenDoor=d.transform;
            if(d.name=="Bakım")serviceDoor=d.transform;
        }
        var reader=new Canvas(130,18);
        reader.Box(0,0,130,18,ink);reader.Box(2,2,27,14,mint);
        reader.Text(10,6,"01",ink);reader.Text(36,6,"KART GEREKLİ",mint);
        for(int i=0;i<5;i++)reader.Box(116+i*2,5,1,8,cyan);
        accessPanel=Plane("Seviye 1",Finish(reader),new Vector3(-2,4.05f,39.49f),0,2.15f,.30f);
        Notes();
        Bodies();
        Furnish();
        Projections();
        Directives();
        var markers=GameObject.Find("İşaretler");
        if(markers)foreach(Transform t in markers.transform) {
            Vector3 p=t.position;
            bool resource=t.name=="Öz" || t.name=="Cephane";
            if(resource)Resource(t);
            if((resource || (p.z>3 && p.z<40 && p.x>=-3 && p.x<28 && t.name!="Priz")) && t.TryGetComponent<Renderer>(out var r))hidden.Add(r);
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
        if(Input.GetKeyDown(KeyCode.F4))annotations=!annotations;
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
    static readonly Color32 mint=C(0x68ffd3),cyan=C(0x43dcef),white=C(0xd6fff5),dim=C(0x247986),ink=C(0x031924,235),amber=C(0xffb559);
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
        a.Text(15,102,"01",mint,2);a.Text(48,102,"ANA HAL",white);a.Text(48,115,"DÜZ İLERLEYİN",cyan);
        a.Text(15,137,">",mint,2);a.Text(48,136,"GÜVENLİK",white);a.Text(48,149,"SAĞDA / BAKIM GEÇİDİ",cyan);
        a.Box(203,39,1,129,dim);
        for(int x=214;x<344;x+=5)for(int y=39;y<170;y+=5)a.Box(x,y,1,1,dim);
        a.Outline(218,43,117,28,cyan);a.Text(258,54,"ANA HAL",mint);
        a.Outline(230,70,17,95,mint);a.Outline(246,99,36,31,cyan);
        a.Outline(281,99,31,31,dim);a.Outline(258,135,37,31,dim);a.Outline(294,135,33,31,dim);
        a.Box(247,110,8,5,mint);a.Box(236,73,5,70,mint);
        a.Box(233,142,11,11,white);a.Box(235,144,7,7,ink);a.Box(237,146,3,3,mint);
        a.Text(258,111,"GÜV",white);a.Text(257,82,"SV 01",mint);
        a.Box(9,177,334,18,C(0x0c474c));a.Text(16,183,"SEVİYE 1 KART GEREKLİ",white);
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
        Sign("01 / ANA HAL",new Vector3(-2,4.94f,39.37f),0,2.36f,mint);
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
            if(!walk.CombatBlocked && Vector3.Distance(walk.transform.position,item.icon.position+Vector3.up*.7f)<.92f){
                int slot=item.title=="ÖZ"?0:item.title=="POMPALI FİŞEĞİ"?2:3;
                int gain=slot==0?Mathf.Min(25,100-(int)walk.player.currentHealth):
                    Mathf.Min(slot==2?6:30,walk.player.MaxAmmo(slot)-walk.player.Ammo(slot));
                if(gain>0){
                    if(slot==0)walk.player.Heal(gain,0);
                    else walk.player.AddAmmo((PortPlayer.State)slot,gain);
                    HelmetHud.Notice(item.title+"  +"+gain,1.2f);
                    item.icon.gameObject.SetActive(false);
                    continue;
                }
            }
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
        var a=new Canvas(40,28);
        var shell=C(0xff5142);var cap=C(0xebba71);
        var c=oz?mint:rifle?cap:shell;
        if(oz){
            a.Box(10,3,20,24,ink);a.Box(13,0,14,4,dim);a.Box(12,6,16,16,dim);
            a.Box(14,7,12,14,mint);a.Box(15,8,2,11,white);
            a.Box(10,11,20,5,ink);a.Box(18,8,4,11,ink);a.Box(15,12,10,3,mint);
            a.Box(12,24,16,1,cyan);
        }else{
            a.Box(1,9,38,17,ink);a.Box(2,23,36,3,C(0x495264));
            for(int i=0;i<(rifle?6:4);i++){
                int x=3+i*(rifle?6:9),w=rifle?5:7;
                a.Box(x,4,w,14,C(0x465060));a.Box(x,6,w,4,c);a.Box(x+1,4,1,11,white);
                a.Box(x,16,w,2,cap);a.Box(x+1,rifle?1:3,w-2,rifle?4:1,c);
            }
            a.Box(3,20,34,2,c);a.Box(16,19,8,5,dim);
        }
        string name=oz?"ÖZ":rifle?"TÜFEK MERMİSİ":"POMPALI FİŞEĞİ";
        var t=Plane("Kaynak • "+name,Finish(a),pos,0,.52f,.364f);
        faces.Add(t);
        supplies.Add(new Supply {icon=t,title=name});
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
    void Bodies(){
        var set=PortData.Root.soldier.sprite;
        var anim=System.Array.Find(set.anims,a=>a.name=="death");
        if(anim==null)return;
        var f=anim.frames[anim.frames.Length-1];var tex=PortData.Tex(set.sheet);
        var uv=PortData.UV(tex,f.sx+f.rx,f.sy+f.ry,f.rw,f.rh);
        foreach(var p in new[]{new Vector3(-1.17f,.095f,24.95f),new Vector3(.39f,.095f,26.15f),new Vector3(9.11f,.14f,12.32f),new Vector3(13.56f,.14f,7.33f),new Vector3(12.12f,.04f,-41.65f)}){
            var t=Plane("2D • Asker",tex,p,0,1.64f,1.64f*f.rh/f.rw,3);
            t.position+=Vector3.up*(t.localScale.y*.5f);
            var mat=t.GetComponent<Renderer>().sharedMaterial;
            mat.mainTextureScale=uv.size;mat.mainTextureOffset=uv.position;
            faces.Add(t);
            var stain=PortFX.Stain("Yüzey izi",p-Vector3.up*.018f,Vector3.up,p.z,new Vector2(1.96f,1.32f),new Color(.42f,.3f,.36f,.8f));
            stain.transform.SetParent(art);
        }
        var card=new Canvas(56,36);card.Box(1,1,54,34,ink);card.Outline(1,1,54,34,mint);
        card.Box(2,3,52,7,mint);card.Text(6,17,"01",white,2);
        for(int i=0;i<6;i++)card.Box(33+i*3,16,1,12,mint);
        accessCard=Plane("Kart 01",Finish(card),new Vector3(18,1.22f,24),0,.48f,.31f);
        faces.Add(accessCard);
        var icon=HelmetHud.WeaponSymbol(3);assets.Add(icon);
        rifleIcon=Plane("Makineli tüfek",icon,new Vector3(20.94f,.87f,20),90,1.38f,.46f);
        weaponFaces.Add(rifleIcon);
        var ok=new Canvas(130,18);
        ok.Box(0,0,130,18,ink);ok.Text(12,6,"ERİŞİM ONAYLANDI",mint);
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
            var accent=alert?C(0xff643e):mint;
            a.Box(0,0,256,112,C(0x03131f,214));
            a.Box(0,0,4,112,accent);a.Box(10,20,236,1,accent);
            a.Text(12,7,"VEYRA  //  KARANTİNA",accent);
            a.Text(12,30,heading,white,2);
            a.Text(12,57,line,accent);
            a.Text(12,75,footer,white);
            for(int i=0;i<23;i++)a.Box(12+i*10,96,6,5,accent);
            directives.Add(Plane(heading,Finish(a),new Vector3(west?-4.18f:.18f,2.2f,z),west?-69:69,3.52f,1.54f,alert?10:9));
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

    public Transform HatchSign()=>Sign("VEYRA   /   01",new Vector3(-4,-.24f,-68.76f),0,1.25f,cyan);
    public void BattleRemains(){
        var rand=new System.Random(263);
        var scorch=new Canvas(96,80);
        for(int y=0;y<80;y++)for(int x=0;x<96;x++){
            float radius=new Vector2((x-48)/46f,(y-40)/38f).magnitude;
            if(radius+.34f*(float)rand.NextDouble()<1)
                scorch.Box(x,y,1,1,C(0x0b0b11,(byte)(205*(1-radius*.68f))));
        }
        var stain=Finish(scorch);
        foreach(Vector3 site in new[]{new Vector3(7,-.5f,-56),new Vector3(-11,0,-43),new Vector3(10,0,-21)}){
            var mark=Plane("İs / çarpma izi",stain,site+Vector3.up*.035f,0,7.9f,8.4f);
            mark.rotation=Quaternion.Euler(site.z< -54?76:90,0,0);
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
        Sign("03 / NÖBET",new Vector3(7.72f,3.64f,-41),-90,2.74f,amber);
        Sign("03 / NÖBET",new Vector3(11.45f,3.18f,-36.14f),180,3.62f,amber);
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
        Sign("VEYRA  /  ÖZ HASAT KOMPLEKSİ",new Vector3(0,8,-9.02f),0,9.2f,mint);
        var badge=new Canvas(72,86);
        badge.Box(0,0,72,86,C(0x1a222b));badge.Outline(1,1,70,84,C(0x747882));
        for(int i=0;i<7;i++)for(int j=0;j<6;j++)
            badge.Box(3+i*10+j,4+j,5,1,amber);
        badge.Text(10,18,"03",C(0xbac4c2),5);
        badge.Box(7,59,58,2,C(0x973421));badge.Text(10,68,"DIŞ SAHA",white);
        var marker=Finish(badge);
        Plane("Kule kimliği",marker,new Vector3(11.5f,2.1f,-45.88f),0,2.68f,3.19f,4);
        Plane("Kule kimliği",marker,new Vector3(7.44f,1.01f,-43.89f),-90,1.31f,1.58f,4);
        var chevron=new Canvas(96,18);
        for(int i=0;i<8;i++)for(int j=0;j<14;j++)
            chevron.Box(2+i*12+j/2,2+j,6,1,C(0xd09134,217));
        var warning=Finish(chevron);
        foreach(int side in new[]{-1,1}){
            var tape=Plane("Giriş hattı",warning,new Vector3(2.26f*side,.039f,-10.4f),0,3.94f,.7f,4);
            tape.rotation=Quaternion.Euler(90,0,0);
            Plane("Kaide ikazı",warning,new Vector3(8*side,1.18f,-30.37f),0,1.32f,.22f,4);
        }
        Sign("ACİL KİLİT",new Vector3(4.35f,2.42f,-9.3f),0,1.44f,cyan);
    }
    public Transform PostWeapon(){
        var a=new Canvas(128,40);
        a.Box(5,10,76,8,dim);a.Box(4,9,9,12,white);
        a.Box(10,10,58,2,white);a.Box(19,18,43,7,dim);
        a.Box(25,15,31,9,C(0x753532));
        for(int i=0;i<7;i++)a.Box(26+i*4,16,2,7,C(0xff5535));
        a.Box(58,9,37,15,ink);a.Outline(58,9,37,15,cyan);
        a.Box(64,12,24,4,C(0xff5436));a.Box(91,12,29,8,dim);
        for(int j=0;j<12;j++)a.Box(78+j/2,23+j,11,1,dim);
        a.Box(111,17,11,12,dim);
        var weapon=Plane("Plazma pompalı",Finish(a),new Vector3(11.62f,.88f,-41),-90,1.75f,.55f,0);
        weaponFaces.Add(weapon);
        return weapon;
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
        // Archive aisles: cabinets wrap the blockout colliders.
        for(int row=0;row<2;row++)for(int bay=0;bay<3;bay++){
            float x=20+bay*3,z=6.5f+row*7;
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
        Plane("Kule • Sadakat",poster,new Vector3(9.94f,1.88f,-37.18f),180,1.62f,1.88f,4);
        Plane("Cephe • Sadakat",poster,new Vector3(-8.5f,2.7f,-8.39f),0,3.38f,3.91f,4);
    }
}
