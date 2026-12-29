using UnityEngine;
using Hegemony.Port;
using System.Collections.Generic;

public partial class GroundWalk
{
    enum Circuit { Standby,Archive,Brake,Bridge,Shutter,Lamps,Motor,Workers }
    readonly Dictionary<Transform,Circuit> circuits=new Dictionary<Transform,Circuit>();
    Circuit supply;
    internal Material roomLighting,deckLighting;
    internal Transform motorGate;
    internal Renderer lightCore,motorCore,trace;
    internal readonly Vector3 deskPoint=new Vector3(32.36f,1.76f,54.2f);
    internal readonly Vector3 awardPoint=new Vector3(32.36f,1.52f,56.36f);
    bool clearedMotor,enteredRefinery;
    float gateTravel,illumination;

    void RegisterLegacySocket(Transform t){
        // The old R11 marker is replaced by the two physical hoist controls.
        var p=t.position;
        if(Vector3.Distance(p,new Vector3(26.7f,1.325f,15.6f))<.25f)circuits[t]=Circuit.Archive;
        else if(Vector3.Distance(p,new Vector3(23,1.325f,68))<.25f){
            if(t.TryGetComponent<Renderer>(out var r))r.forceRenderingOff=true;
            return;
        }
        else if(Vector3.Distance(p,new Vector3(32,5.325f,100))<.25f)circuits[t]=Circuit.Shutter;
        else return;
        sockets.Add(t);
    }
    internal void BindReceiver(Renderer core,Vector3 point,bool lamp){
        var t=new GameObject(lamp?"Arıtma • Işık":"Arıtma • Motor").transform;
        t.SetParent(core.transform.parent,false);
        t.position=point;
        circuits[t]=lamp?Circuit.Lamps:Circuit.Motor;
        sockets.Add(t);
        if(lamp)lightCore=core;else motorCore=core;
        core.enabled=false;
    }
    int RefineryRecord(){
        if(!motorGate || transform.position.x<29 || transform.position.x>32.1f)return 0;
        bool ReadingPoint(Vector3 point){
            var ray=point-eye.transform.position;
            return ray.magnitude<2.7f && Vector3.Dot(eye.transform.forward,ray.normalized)>.91f &&
                !Physics.Raycast(eye.transform.position,ray.normalized,ray.magnitude,PortPlayer.WorldMask,QueryTriggerInteraction.Ignore);
        }
        return ReadingPoint(awardPoint)?12:ReadingPoint(deskPoint)?9:0;
    }
    string RefineryHint(){
        if(!motorGate || transform.position.z<46 || transform.position.z>62)return null;
        var t=TargetSocket();
        if(t && (circuits[t]==Circuit.Lamps || circuits[t]==Circuit.Motor)){
            if(clearedMotor && circuits[t]==Circuit.Motor)return "Dolum geçidi açık";
            string device=circuits[t]==Circuit.Lamps?"Salon ışıkları":"Çıkış motoru";
            return supply==circuits[t]?device+"  /  Aktif":device+"  /  Tabanca ile sağ tık basılı tut ve bırak";
        }
        int id=RefineryRecord();
        if(id==9)return "[ E ]   Arıtma raporu";
        if(id==12)return "[ E ]   Ustabaşının belgesi";
        if(gateTravel==0 && Vector3.Distance(transform.position,new Vector3(28,1,62))<2.7f)
            return "Motor enerjisiz  /  Besleme hattını izle";
        return null;
    }
    void SetRefineryPower(Circuit next){
        if(next==supply || (clearedMotor && next==Circuit.Motor))return;
        supply=next;
        bool lit=next==Circuit.Lamps;
        lightCore.enabled=lit;
        motorCore.enabled=!lit;
        trace.enabled=lit;
        routeArt.ShowSupply(lit?1:2);
        if(!clearedMotor)HelmetHud.SetObjectiveSilent(lit?"Besleme hattını takip et ve motora enerji ver":"Dolum bölümüne geç");
        Cue(ping,transform.position,.45f);
        HelmetHud.Notice(lit?"Arıtma ışıkları devrede":"Güç çıkış motoruna aktarıldı");
    }
    bool workersInRefinery;
    void TickRefinery(Vector3 p){
        if(!motorGate)return;
        float desired=supply==Circuit.Lamps?1:0;
        if(illumination!=desired){
            illumination=Mathf.MoveTowards(illumination,desired,Time.deltaTime*2);
            roomLighting.SetFloat("_Supply",illumination);
            if(deckLighting)deckLighting.SetFloat("_Supply",illumination);
        }
        // Salona girilmeden dizleri üstünde bekler, yaklaşınca kalkarlar.
        if(!testing && !workersInRefinery && p.z>32 && p.x<14){
            workersInRefinery=true;
            PostWorker(21,56,true);
            PostWorker(26,50,true);
            PostWorker(29,59,true);
        }
        if(!enteredRefinery && p.x>14.5f && p.x<34 && p.z>46 && p.z<62){
            enteredRefinery=true;
            if(supply==Circuit.Standby)HelmetHud.SetObjectiveSilent("Arıtma pultunu incele ve dolum geçidini aç");
        }
        if(!clearedMotor && gateTravel>=.99f && p.z>62.45f && p.x>25 && p.x<31){
            clearedMotor=true;
            HelmetHud.SetObjectiveSilent("Dolum köprüsüne ulaş");
        }
        bool opening=clearedMotor || supply==Circuit.Motor;
        if(!opening && Mathf.Abs(p.z-62)<1.15f && Mathf.Abs(p.x-28)<2.6f)return;
        gateTravel=Mathf.MoveTowards(gateTravel,opening?1:0,Time.deltaTime*.67f);
        motorGate.position=new Vector3(28,Mathf.SmoothStep(0,3.18f,gateTravel),62);
    }
}

public sealed partial class RouteArt
{
    Renderer supplyScreen;
    readonly Texture2D[] supplyFrames=new Texture2D[3];
    internal void ShowSupply(int index){
        if(supplyScreen)supplyScreen.sharedMaterial.mainTexture=supplyFrames[index];
    }
    void RefineryDisplay(){
        if(!walk.motorGate)return;
        for(int i=0;i<3;i++){
            var a=new Canvas(224,94);
            var accent=i==0?amber:mint;
            a.Box(0,0,224,94,ink);a.Outline(0,0,224,94,accent);
            a.Text(9,7,"VEYRA  /  ARITMA    09",cyan);
            a.Box(9,19,205,1,dim);
            a.Text(9,29,i==0?"BESLEME YOK":i==1?"SALON AKTİF":"MOTOR AKTİF",accent,2);
            a.Text(9,53,"TEK HAT   /   IŞIK VEYA MOTOR",white);
            for(int j=0;j<2;j++){
                var hue=i==j+1?mint:dim;
                a.Box(10+105*j,70,8,8,hue);
                a.Text(23+j*105,71,j==0?"AYDINLATMA":"DOLUM KAPISI",hue);
            }
            supplyFrames[i]=Finish(a);
        }
        var screen=Plane("M10B • Dağıtım",supplyFrames[0],walk.deskPoint,90,2.34f,.98f,9);
        supplyScreen=screen.GetComponent<Renderer>();
        for(int s=-1;s<=1;s+=2)
            Plane("M10B • Işın",Texture2D.whiteTexture,walk.deskPoint+new Vector3(0,-.57f,s*1.04f),90,.54f,.23f,17);
        var note=new Canvas(72,96);
        note.Box(0,0,72,96,C(0xe5d4ac));note.Outline(3,3,66,90,C(0x935321));
        note.Text(9,11,"YILIN",ink);note.Text(9,22,"SADIK",ink);note.Text(9,33,"İŞÇİSİ",ink);
        for(int i=0;i<5;i++)note.Box(9,48+i*5,51-i*3,2,C(0x857865));
        note.Box(45,74,13,11,C(0x9a4130));
        Plane("N12 • Belge",Finish(note),walk.awardPoint,90,.54f,.72f,0);
    }
}

internal sealed partial class HallKit
{
    internal void Station(GroundWalk walk,Transform art){
        var center=new Vector3(32.44f,0,54.2f);
        void Desk(){At(center,90);}
        Desk();
        Part(0,.5f,0,2.82f,.94f,.82f,Navy,.08f);
        Part(0,.12f,0,2.89f,.21f,.9f,Ink,.04f);
        Part(0,.54f,.43f,1.27f,.65f,.064f,Steel,.063f);
        for(int i=-5;i<=5;i++)Part(i*.076f,.35f,.472f,.04f,.15f,.032f,Ink);
        Part(0,.98f,0,3.04f,.18f,1.16f,Grey,.05f);
        Part(0,.96f,.59f,1,.044f,.032f,Ice,glow:true);
        for(int s=-1;s<=1;s+=2){
            Desk();
            Part(s*1.38f,.52f,0,.22f,.96f,1.03f,Steel,.035f);
            Part(s*1.35f,.083f,0,.49f,.15f,1.29f,Navy,.025f);
            Beam(s*1.24f,.19f,s*1.48f,.87f,.54f,.064f,.076f,Edge);
            Part(s*1.46f,1.11f,-.14f,.14f,.37f,.83f,White,.065f);
            Part(s*1.44f,1.015f,.33f,.16f,.23f,.51f,White,.044f);
            Part(s*.85f,.41f,.46f,.37f,.29f,.092f,Edge,.041f);
            for(int j=0;j<2;j++){
                Vector3 a=center+new Vector3(-.48f,.405f,-s*(.77f+.15f*j));
                var b=a+Vector3.left*.175f;
                var c=b+new Vector3(-.07f,-.1f,0);
                var d=c+new Vector3(0,-.148f,.081f*s);
                Tube(a,b,.046f,Steel);Tube(b,c,.046f,Edge);Tube(c,d,.046f,Steel);
                Tube(d,d+Vector3.right*.3f,.046f,Steel);
            }
            At(center+new Vector3(-.08f,0,-s*1.04f),90,90);
            for(int k=0;k<4;k++)
                Part(0,0,1.093f+k*.024f,.46f-.084f*k,.46f-.084f*k,.05f,
                     k==0?Steel:k==1?Grey:k==2?Ink:Ice,glow:k==3,sides:12);
        }
        At(center+new Vector3(0,1.066f,0),90,90);
        Part(0,0,.013f,2.8f,1.03f,.044f,Navy,.035f);
        for(int i=-5;i<=5;i++){
            float x=i*.132f;
            Part(x,-.23f,.047f,.095f,.32f,.031f,Ink);
            Part(x,-.23f+(i%3)*.045f,.084f,.093f,.061f,.051f,Edge);
            Part(x,.083f,.073f,.08f,.08f,.085f,Steel,sides:10);
        }
        At(center+new Vector3(.396f,1.25f,0),90,33);
        Part(0,0,0,2.81f,.46f,.168f,White,.04f);
        Part(0,0,.098f,2.72f,.39f,.06f,Navy,.033f);
        for(int i=-8;i<=8;i++){
            for(int j=-1;j<=1;j++)
                Part(i*.152f,j*.109f,.15f,.103f,.076f,.056f,(i+2*j)%7==0?Honey:Edge,.012f,glow:(i+2*j)%7==0);
        }
        At(walk.awardPoint,90);
        Part(0,0,-.062f,.705f,.91f,.106f,Steel,.05f);
        Part(0,-.995f,-.062f,.11f,1.11f,.109f,Navy);
        Part(0,.351f,.018f,.23f,.05f,.05f,Grey);
        var console=Flush("M10B • Kumanda pultu",art);
        var body=console.gameObject.AddComponent<BoxCollider>();
        body.center=center+Vector3.up*.555f;body.size=new Vector3(1.22f,1.11f,3.05f);

        void Receiver(Vector3 pos,float yaw,bool lamp){
            var core=SocketHousing(pos,yaw,art);
            walk.BindReceiver(core,pos+rotation*Vector3.back*.27f,lamp);
        }
        Receiver(new Vector3(33.56f,1.52f,52.12f),90,true);
        Receiver(new Vector3(25.4f,1.52f,61.56f),0,false);
        StationLine(walk,art);
    }
    Renderer SocketHousing(Vector3 pos,float yaw,Transform art){
            At(pos,yaw);
            Part(0,0,0,.8f,.8f,.17f,Steel,.098f);
            Part(0,0,.091f,.69f,.69f,.054f,Edge,.06f);
            for(int j=0;j<3;j++){
                Part(0,0,.138f+j*.026f,.5f-j*.07f,.5f-j*.07f,.049f,j==0?Ink:j==1?Steel:Navy,sides:24);
                float a=j*120;
                Part(-.151f*Mathf.Sin(a*Mathf.Deg2Rad),.151f*Mathf.Cos(a*Mathf.Deg2Rad),.232f,
                     .071f,.109f,.059f,Brass,.009f,a);
            }
            Part(0,0,.222f,.155f,.155f,.031f,Ink,sides:16);
            Part(0,.293f,.136f,.21f,.033f,.028f,Honey,glow:true);
            for(int s=-1;s<=1;s+=2)for(int v=-1;v<=1;v+=2)Bolt(.29f*s,.29f*v,.127f);
            Flush("A16 • Güç yuvası",art);
            Part(0,0,.248f,.135f,.135f,.025f,Ice,glow:true,sides:16);
            Part(0,.293f,.156f,.21f,.033f,.028f,Green,glow:true);
            return Flush("A16 • Enerji",art);
    }
    void StationLine(GroundWalk walk,Transform art){
        for(int i=0;i<2;i++){
            int col=i==0?Steel:Honey;
            float r=i==0?.064f:.023f;
            float x=33.43f-i*.062f,z=61.43f-i*.062f,h=3.37f;
            var a=new Vector3(x,h,52.12f);
            var b=new Vector3(x,h,z);
            var c=new Vector3(25.4f,h,z);
            Tube(a-Vector3.up*1.49f,a,r,col);Tube(a,b,r,col);Tube(b,c,r,col);Tube(c,c-Vector3.up*1.49f,r,col);
            if(i==1){
                for(int k=0;k<colors.Count;k++){var shade=colors[k];shade.a=255;colors[k]=shade;}
            }
            var line=Flush("Motor besleme hattı",art);
            if(i==1){walk.trace=line;line.enabled=false;}
        }

        At(Vector3.zero,0);
        Part(0,1.5f,0,4,3,.34f,Ink);
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<3;j++){
                Part(s*.994f,j+.5f,0,1.92f,.94f,.41f,Steel,.085f);
                Part(s*.994f,j+.5f,0,1.8f,.81f,.44f,Navy,.062f);
            }
            Part(s*1.53f,1.5f,0,.126f,2.9f,.486f,Edge);
            Part(s*.075f,1.5f,0,.049f,2.55f,.456f,Honey,glow:true);
        }
        var gate=Flush("R9 • Dolum motoru",art).transform;
        var collider=gate.gameObject.AddComponent<BoxCollider>();
        collider.center=Vector3.up*1.5f;collider.size=new Vector3(4,3,.49f);
        gate.position=new Vector3(28,0,62);
        walk.motorGate=gate;
    }
}
