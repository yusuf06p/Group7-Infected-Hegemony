using UnityEngine;
using Hegemony.Port;

internal sealed partial class HallKit
{
    void DispatchOffice(GroundWalk walk,Transform art){
        var room=GameObject.Find("/R14  Müdürlük");
        if(!room)return;
        var fittings=GameObject.Find("Donanım");
        if(fittings)foreach(Transform t in fittings.transform)
            if(Vector3.Distance(t.position,new Vector3(27.6f,4.4f,101))<.05f)
                t.GetComponent<Renderer>().forceRenderingOff=true;
        var deck=new Material(material);
        deck.SetFloat("_DormFloor",1);
        assets.Add(deck);
        foreach(Transform slab in room.transform)
            if(slab.TryGetComponent<Renderer>(out var r))r.sharedMaterial=slab.position.y<4?deck:material;

        void Panel(float x,float z,float yaw){
            At(new Vector3(x,4,z),yaw);
            Part(0,1.5f,.018f,2,3,.055f,Ink);
            Part(0,.456f,.063f,1.96f,.831f,.079f,Steel,.048f);
            Part(0,1.68f,.061f,1.955f,1.416f,.084f,White,.085f);
            Part(0,2.71f,.061f,1.94f,.414f,.068f,Navy,.06f);
            Part(0,2.477f,.081f,1.81f,.019f,.039f,0x589bb4,glow:true);
            foreach(int k in new[]{-1,1}){
                Bolt(k*.873f,1.08f,.115f,.028f);
                Bolt(k*.873f,2.281f,.115f,.028f);
            }
        }
        for(int i=0;i<4;i++){
            Panel(26.25f,97+2*i,-90);
            Panel(33.75f,97+2*i,90);
            Panel(27+2*i,103.75f,0);
            if(i==0 || i==3)Panel(27+2*i,96.25f,180);
        }
        At(new Vector3(30,4,100),0);
        Part(0,2.96f,0,7.49f,.086f,7.49f,Ink);
        for(int i=-1;i<=1;i++){
            Part(i*2.45f,2.88f,0,2.31f,.081f,7.47f,Steel);
            Part(i*2.45f,2.818f,0,.367f,.086f,5.75f,Navy);
            Part(i*2.45f,2.768f,0,.163f,.026f,5.42f,i==0?0xbadfea:Edge,glow:i==0);
        }
        At(new Vector3(27.6f,4,101),0);
        Part(0,.377f,0,1.93f,.745f,.94f,Navy,.036f);
        Part(0,.77f,0,2,.089f,1,White,.041f);
        for(int i=-1;i<=1;i++){
            Part(i*.62f,.415f,.477f,.593f,.579f,.053f,Steel,.034f);
            Part(i*.62f,.575f,.507f,.216f,.044f,.023f,Ink);
        }
        Part(.591f,.855f,0,.595f,.09f,.417f,Ink,.04f);
        Part(.591f,1.072f,-.071f,.593f,.39f,.076f,Navy,.035f);
        for(int i=0;i<6;i++)
            Part(.536f,1.19f-i*.044f,-.027f,.363f-.045f*(i%3),.016f,.011f,Ice,glow:true);
        Flush("R14 • Müdür masası ve kota ekranı",art);

        var origin=new Vector3(30.48f,4,100.45f);
        At(origin,0);
        Part(0,.414f,0,2.018f,.806f,.738f,Navy,.053f);
        for(int i=-1;i<=1;i++)Part(i*.626f,.438f,.379f,.601f,.608f,.068f,Steel,.033f);
        for(int i=0;i<4;i++)Part(-.635f,.22f+.066f*i,.419f,.429f,.035f,.02f,Ink);
        Part(0,.877f,0,2.118f,.255f,1.01f,Steel,.061f);
        Part(0,1.053f,-.248f,2.03f,.264f,.51f,Navy,.033f);
        foreach(int k in new[]{-1,1}){
            float x=k*.978f;
            Part(x,.445f,.333f,.114f,.87f,.135f,White);
            Part(x,.059f,.37f,.302f,.107f,.304f,Steel,.033f);
            Part(x,.987f,0,.125f,.34f,1.045f,White,.049f);
            Bolt(x,.946f,.538f);
        }
        // Two slopes share the hinge at the back of the keyboard.
        At(origin,0,-16);
        Part(0,1.136f,-.054f,1.861f,.099f,.558f,Navy);
        for(int i=0;i<12;i++)for(int j=0;j<4;j++)
            Part(-.816f+i*.075f,1.206f,-.112f+j*.062f,.064f,.036f,.051f,i==0&&j==0?Brass:Edge);
        for(int i=0;i<3;i++){
            Part(.205f+i*.097f,1.199f,-.031f,.036f,.023f,.262f,Ink);
            Part(.205f+i*.097f,1.221f,-.088f+i*.052f,.076f,.049f,.05f,Grey);
        }
        for(int i=0;i<4;i++)Part(.53f+i*.092f,1.23f,-.068f,.053f,.087f,.061f,Steel);
        At(origin,0,90);
        foreach(int k in new[]{-1,1}){
            float x=k*.444f;
            Part(x,-.236f,1.195f,.418f,.418f,.062f,Steel,sides:16);
            Part(x,-.236f,1.232f,.33f,.33f,.038f,Grey,sides:16);
            Part(x,-.236f,1.254f,.276f,.276f,.02f,Ink,sides:16);
            Part(x,-.236f,1.266f,.196f,.196f,.012f,0x347e91,glow:true,sides:16);
        }
        At(new Vector3(32,4,100.495f),0);
        Part(0,.941f,0,.87f,1.87f,.76f,White,.138f);
        Part(0,.95f,.383f,.752f,1.737f,.065f,Navy,.099f);
        Part(0,.084f,0,.943f,.147f,.86f,Steel,.023f);
        for(int i=0;i<4;i++)Part(0,.247f+.061f*i,.422f,.536f,.031f,.021f,Ink);
        Part(0,1.325f,.427f,.613f,.613f,.086f,Edge,sides:20);
        Part(0,1.325f,.461f,.505f,.505f,.054f,Ink,sides:20);
        Part(0,1.325f,.492f,.369f,.369f,.019f,Navy,sides:18);
        for(int i=0;i<3;i++){
            float a=i*Mathf.PI*2/3;
            Part(.118f*Mathf.Sin(a),1.325f+.118f*Mathf.Cos(a),.515f,.062f,.098f,.039f,Brass,.011f,-i*120);
        }
        Part(.257f,.98f,.436f,.054f,.054f,.026f,Honey,glow:true,sides:10);
        for(int i=0;i<2;i++){
            Vector3 prev=Vector3.zero;
            for(int j=0;j<=12;j++){
                float t=j/12f;
                var q=new Vector3(31.245f+t*.562f,4.54f+.33f*t-.403f*Mathf.Sin(Mathf.PI*t)+i*.126f,100.047f-.15f*Mathf.Sin(t*Mathf.PI)+.09f*Mathf.Cos(t*2*Mathf.PI));
                if(j>0)Tube(prev,q,.026f,Ink);
                prev=q;
            }
        }
        var console=Flush("M17 • Yedek hat ve KÂHYA",art);
        DockRail(console.transform,new Vector3(30.48f,4.543f,100.45f),new Vector3(2.1f,1.086f,1));
        DockRail(console.transform,new Vector3(32,4.94f,100.495f),new Vector3(.87f,1.88f,.79f));
        At(new Vector3(32,5.325f,99.963f),0);
        Part(0,0,0,.138f,.138f,.021f,Ice,glow:true,sides:14);
        walk.dispatchPower=Flush("M17 • Alıcı",art);
        walk.dispatchPower.enabled=false;
        At(origin,0,90);
        foreach(int k in new[]{-1,1})Part(k*.444f,-.236f,1.279f,.199f,.199f,.014f,Ice,glow:true,sides:16);
        walk.dispatchLenses=Flush("M17 • Projektörler",art);
        walk.dispatchLenses.enabled=false;
        At(Vector3.zero,0);
        Part(0,0,0,.026f,1,.017f,Ice,glow:true);
        var bar=Flush("M17 • Sinyal",art);
        for(int i=0;i<walk.waveBars.Length;i++){
            var b=i==0?bar:Object.Instantiate(bar,art);
            b.transform.position=origin+new Vector3((i-20)*.034f,1.718f,.232f);
            b.enabled=false;
            walk.waveBars[i]=b;
        }
    }
}

public partial class GroundWalk
{
    internal Renderer dispatchPower,dispatchLenses;
    internal readonly Renderer[] waveBars=new Renderer[41];
    internal Transform dispatchCard;
    internal bool yellowTaken;
    bool enteredDispatch,bootStarted;
    public string StewardLine {get;private set;}
    public float StewardAge {get;private set;}
    static readonly string[] reports={
        "…Güç… yetersiz. Yedek hat… etkin.",
        "Kimlik taranıyor… Süper asker. Son nesil. Kayıtlı değil… kayıt ekleniyor.",
        "Sevkiyat kepengi… açılıyor.",
        "Uyarı… çekirdek erişilemez… alt kat… … kapanıyor."
    };
    int reportIndex;
    float ReportDuration => reports[reportIndex].Length*.055f+2.45f;
    public float StewardFade => Mathf.Clamp01(Mathf.Min(StewardAge,ReportDuration-StewardAge)*4);

    int DeskTarget(){
        if(!dispatchCard || transform.position.z<98 || transform.position.y<4)return 0;
        float best=.892f;
        int choice=0;
        void Test(Vector3 pos,int id){
            var dir=pos-eye.transform.position;
            float score=Vector3.Dot(dir.normalized,eye.transform.forward);
            if(dir.magnitude>2.55f || score<=best)return;
            if(Physics.Raycast(eye.transform.position,dir.normalized,dir.magnitude-.055f,PortPlayer.WorldMask,QueryTriggerInteraction.Ignore))return;
            best=score;choice=id;
        }
        if(!yellowTaken)Test(dispatchCard.position,2);
        Test(new Vector3(28.191f,5.072f,101.04f),3);
        return choice;
    }
    string DispatchHint(){
        if(!dispatchPower || transform.position.z<96 || transform.position.y<4)return null;
        if(StewardLine!=null)return "";
        int target=DeskTarget();
        if(target==2)return "[ E ]   Seviye 2 sarı kartı al";
        if(target==3)return "[ E ]   Kota yazışması";
        var socket=TargetSocket();
        if(!bootStarted && socket && circuits[socket]==Circuit.Shutter)
            return "[ 1 ]   Tabanca   /   Sağ tuşu basılı tut ve bırak";
        return null;
    }
    bool DispatchUse(){
        if(StewardLine!=null)return true;
        switch(DeskTarget()){
            case 2:
                yellowTaken=true;
                dispatchCard.gameObject.SetActive(false);
                Cue(ping,transform.position);
                HelmetHud.Notice("ERİŞİM   /   SEVİYE 2   SARI");
                DispatchGoal();
                return true;
            case 3:
                if(dorm)dorm.ReadFacilityRecord(3);
                return true;
            default:return false;
        }
    }
    void DispatchGoal(){
        // KÂHYA pusu sırasında susarsa hedefi değiştirmesin.
        if(dockGroup>0 && !dockCleared)return;
        HelmetHud.SetObjectiveSilent(!shutterPowered?"KÂHYA terminaline tabancayla güç ver":
            !yellowTaken?"Müdür masasındaki sarı kartı al":"Rıhtımın batı kepenginden geç");
    }
    void TickDispatch(Vector3 pos){
        if(!dispatchPower)return;
        if(!enteredDispatch && pos.z>96 && pos.z<104 && pos.x>26 && pos.x<34 && pos.y>4){
            enteredDispatch=true;
            DispatchGoal();
        }
        if(StewardLine==null)return;
        StewardAge+=Time.deltaTime;
        int index=reportIndex;
        if(StewardAge>=ReportDuration){
            NextReport(index+1);
            if(StewardLine==null)return;
        }
        for(int j=0;j<waveBars.Length;j++){
            float h=WaveAmplitude(j);
            waveBars[j].transform.localScale=new Vector3(1,h*.48f,1);
        }
    }
    public float WaveAmplitude(int j){
        float t=Mathf.Floor(StewardAge*16);
        float gate=Mathf.Sin(t*.61f)<-.73f?.045f:1;
        return .046f+gate*Mathf.Abs(Mathf.Sin(.71f*j+t*.53f)*Mathf.Cos(.27f*j-t*.17f))*(1-Mathf.Abs(j-20)*.047f);
    }
    void NextReport(int index){
        if(index==0){
            bootStarted=true;
            dispatchPower.enabled=true;
        }
        bool active=index<reports.Length;
        if(active)reportIndex=index;
        StewardLine=active?reports[index]:null;
        StewardAge=0;
        dispatchLenses.enabled=active;
        foreach(var bar in waveBars){
            bar.enabled=active;
            bar.transform.localScale=new Vector3(1,.024f,1);
        }
        // Açılış, konuşma ve kapanış sesleri HelmetHud.TickComm içinde.
        if(index==2)StartCoroutine(RaiseShutter());
        if(!active)DispatchGoal();
    }
}
