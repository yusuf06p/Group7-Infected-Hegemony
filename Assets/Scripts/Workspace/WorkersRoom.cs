using UnityEngine;
using Hegemony.Port;

public partial class GroundWalk
{
    internal Transform workersPanel;
    internal Renderer workersCore;
    internal readonly Vector3 prayerNote=new Vector3(43.01f,.831f,68.431f);
    internal readonly Vector3 manualRelease=new Vector3(34.45f,1.27f,65.62f);
    float panelSlide,panelHold;
    bool panelOpening;
    internal void ConnectDorm(Transform door,Renderer light,Vector3 pos){
        workersPanel=door;workersCore=light;
        light.enabled=false;
        var socket=new GameObject("R12 • Yan besleme").transform;
        socket.SetParent(light.transform.parent,false);
        socket.position=pos;
        circuits.Add(socket,Circuit.Workers);
        sockets.Add(socket);
    }
    bool AtRelease(){
        if(!workersPanel || transform.position.x<34.26f)return false;
        var d=manualRelease-eye.transform.position;
        return d.sqrMagnitude<5.76f && Vector3.Dot(eye.transform.forward,d.normalized)>.69f;
    }
    bool AtOffering(){
        if(!workersPanel || transform.position.x<40.5f)return false;
        var d=prayerNote-eye.transform.position;
        return d.sqrMagnitude<6.76f && Vector3.Dot(eye.transform.forward,d.normalized)>.936f
            && !Physics.Raycast(eye.transform.position,d.normalized,d.magnitude,PortPlayer.WorldMask,QueryTriggerInteraction.Ignore);
    }
    void OpenWorkersPanel(){
        panelOpening=true;
        panelHold=5;
        workersCore.enabled=true;
        Cue(steelHit,workersPanel.position,.52f);
    }
    void TickWorkersPanel(float dt){
        if(!workersPanel || (panelSlide<=0 && !panelOpening))return;
        var p=transform.position;
        bool occupied=Mathf.Abs(p.x-34)<.92f && Mathf.Abs(p.z-67)<1.56f;
        if(panelOpening && panelSlide>=1){
            float old=panelHold;
            panelHold=occupied?5:Mathf.Max(0,panelHold-dt);
            if((old>1 && panelHold<=1)||(old>.5f && panelHold<=.5f))
                Cue(ping,workersPanel.position,.18f);
            workersCore.enabled=panelHold>1 || Mathf.Repeat(panelHold,.5f)>.2f;
            if(panelHold==0){panelOpening=false;Cue(scrape,workersPanel.position,.46f);}
        }
        if(!panelOpening && occupied)OpenWorkersPanel();
        panelSlide=Mathf.MoveTowards(panelSlide,panelOpening?1:0,dt/.72f);
        workersPanel.position=new Vector3(34,1.3f,67+2.06f*Mathf.SmoothStep(0,1,panelSlide));
        if(!testing && !workerInBunks && panelSlide>.2f){
            workerInBunks=true;
            PostWorker(39.6f,67.5f,true);
        }
    }
}

public sealed partial class RouteArt
{
    void OfferingDetails(){
        var signs=Resources.Load<Texture2D>("S24");
        void Mark(int id,Vector3 p,float yaw,float size){
            var mark=Plane("S24 • Tebeşir "+id,signs,p,yaw,size,size,20);
            var mat=mark.GetComponent<Renderer>().sharedMaterial;
            mat.mainTextureScale=Vector2.one*.5f;
            mat.mainTextureOffset=new Vector2((id%2)*.5f,id<2?.5f:0);
        }
        Mark(1,new Vector3(43.639f,1.53f,68),90,.881f);
        Mark(3,new Vector3(34.36f,1.31f,68.96f),-90,.54f);
        Mark(0,new Vector3(37,1.189f,65.166f),180,.298f);
        Mark(2,new Vector3(41,1.189f,69.834f),0,.331f);
        var label=new Canvas(188,22);
        label.Box(0,0,188,22,C(0x27333d));
        label.Outline(1,1,186,20,C(0x9c8961));
        label.Text(10,8,"YETKİSİZ TOPLANTI YASAKTIR",C(0xe4cd9f));
        Plane("S5 • Uyarı",Finish(label),new Vector3(43.625f,2.064f,68),90,1.19f,.14f);
    }
}

internal sealed partial class HallKit
{
    void WorkersRoom(GroundWalk w,BoxCollider box,Transform art){
        var door=box.transform;
        foreach(var old in door.GetComponentsInChildren<Renderer>())old.forceRenderingOff=true;
        var foot=new Vector3(34,0,67);
        At(foot,90);
        Part(0,1.3f,0,2,2.6f,.438f,Ink);
        Part(0,.347f,.238f,1.97f,.661f,.063f,Navy,.037f);
        Part(0,.637f,.279f,1.958f,.058f,.033f,Brass);
        Part(0,1.653f,.231f,1.96f,1.845f,.057f,Steel,.048f);
        for(int s=-1;s<=1;s+=2){
            Part(.474f*s,1.57f,.272f,.917f,1.56f,.048f,White,.049f);
            Bolt(.813f*s,2.196f,.299f,.034f);
            Bolt(.813f*s,.955f,.299f,.034f);
        }
        Part(0,.03f,.278f,1.81f,.021f,.022f,Honey,glow:true);
        At(foot,-90);
        Part(0,1.31f,.234f,1.881f,2.46f,.051f,Steel,.04f);
        for(int j=0;j<3;j++)Part(0,.35f+j*.93f,.27f,1.82f,.092f,.03f,Edge);
        Flush("R12 • Servis paneli",door);
        At(w.manualRelease,-90);
        Part(0,0,-.065f,.38f,.54f,.198f,Navy,.056f);
        Part(0,0,.044f,.286f,.444f,.057f,Steel,.026f);
        Part(0,0,.105f,.072f,.358f,.09f,Honey,.025f,-27);
        Bolt(0,0,.17f);
        var socket=new Vector3(33.48f,.965f,65.295f);
        At(socket,90);
        Part(0,0,-.119f,.91f,.91f,.182f,Steel,.087f);
        Tube(socket+new Vector3(.04f,.35f,0),socket+new Vector3(.04f,.586f,0),.045f,Navy);
        Tube(socket+new Vector3(.04f,.586f,0),socket+new Vector3(.04f,.586f,.68f),.045f,Navy);
        Tube(socket+new Vector3(.04f,.586f,.68f),socket+new Vector3(.237f,.586f,.68f),.045f,Navy);
        Flush("R12 • Servis kablosu ve mandal",art);
        w.ConnectDorm(door,SocketHousing(socket,90,art),socket+Vector3.left*.27f);
        Shrine(w,art);
        Bunks(w,art);
    }

    // Faceted stones have solid faces and a brighter core on the aisle side.
    void AmberStone(Vector3 center,float radius,float tall,int seed){
        Vector3 Corner(int k,int layer){
            float a=(k+seed*.31f+layer*.22f)*Mathf.PI/3;
            float size=radius*(layer==1?1:.64f)*(.97f+.103f*Mathf.Sin(7*k+seed));
            return center+new Vector3(Mathf.Cos(a)*size,(layer-1)*tall*.77f,Mathf.Sin(a)*size);
        }
        void Facet(Vector3 a,Vector3 b,Vector3 c,int color){
            int n=points.Count;
            var rgb=new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,255);
            points.Add(a);points.Add(b);points.Add(c);
            colors.Add(rgb);colors.Add(rgb);colors.Add(rgb);
            Tri(n,n+1,n+2);
        }
        for(int k=0;k<6;k++){
            for(int j=0;j<2;j++){
                var a=Corner(k,j);var b=Corner(k+1,j);
                var c=Corner(k,j+1);var d=Corner(k+1,j+1);
                Facet(a,b,c,j==0?0xb95b18:k%2==0?0xffbe42:0xdb781c);
                Facet(c,d,b,j==0?0xe7831b:k%3==0?0xffdd75:0xf6a424);
            }
            Facet(Corner(k,2),Corner(k+1,2),center+Vector3.up*tall,Honey);
            Facet(Corner(k,0),Corner(k+1,0),center-Vector3.up*tall,0x954114);
        }
    }

    void Shrine(GroundWalk w,Transform art){
        Vector3 p=new Vector3(43.076f,0,68);
        At(p,90);
        Part(0,.322f,0,1.368f,.608f,.837f,Navy,.044f);
        Part(0,.323f,.42f,1.26f,.462f,.041f,Steel,.03f);
        Part(0,.061f,0,1.4f,.112f,.859f,Edge,.026f);
        Part(0,.614f,0,1.4f,.134f,.87f,Steel,.037f);
        Part(0,.688f,0,1.323f,.03f,.815f,Edge,.023f);
        for(int s=-1;s<=1;s+=2){
            Part(.421f*s,.318f,.445f,.088f,.427f,.037f,Navy);
            Part(.421f*s,.539f,.473f,.102f,.235f,.054f,Edge,.018f);
            Part(.421f*s,.503f,.508f,.073f,.074f,.029f,Grey,.009f);
            Part(.618f*s,.65f,.382f,.138f,.132f,.148f,Grey,.027f);
            Bolt(.618f*s,.644f,.466f,.025f);
            Part(.14f*s,.31f,.483f,.036f,.117f,.065f,Ink);
        }
        Part(0,.258f,.494f,.307f,.047f,.046f,Ink);
        var basePlate=p+new Vector3(.283f,.733f,-.1f);
        Part(.1f,.718f,-.283f,.165f,.042f,.159f,Steel);
        var elbow=basePlate+Vector3.up*.457f;
        var top=elbow+new Vector3(-.105f,.128f,0);
        var hook=top+new Vector3(-.259f,0,.1f);
        Tube(basePlate,elbow,.033f,Steel);Tube(elbow,top,.033f,Edge);Tube(top,hook,.033f,Steel);
        Tube(hook,hook+Vector3.up*.046f,.018f,Grey);
        for(int s=-1;s<=1;s+=2)Tube(hook+Vector3.forward*(s*.028f),hook-Vector3.up*.25f,.006f,0xb98a53);
        for(int j=0;j<4;j++)Tube(hook-Vector3.up*(.239f+j*.013f),hook-Vector3.up*(.248f+j*.013f),.019f,0xaf7836);
        AmberStone(hook-Vector3.up*.398f,.109f,.149f,2);
        for(int j=-2;j<=2;j++)AmberStone(p+new Vector3(-.295f+.041f*j*j,.738f,j*.119f),.051f,.038f,j+3);
        for(int j=0;j<6;j++){
            float x=-.174f+j*.055f;
            int tone=j%2==0?0x605957:0x464347;
            Part(.541f,.717f,-x,.39f,.026f+j%2*.018f,.059f,tone);
            float len=.23f+.049f*Mathf.Sin(j*4);
            Part(.718f,.719f-len/2,-x,.036f,len,.059f,tone);
        }
        At(p+new Vector3(-.067f,.725f,.43f),90,90);
        Part(0,0,0,.29f,.206f,.009f,0xeeddb5);
        At(p+new Vector3(.081f,.793f,.43f),90,32);
        Part(0,0,0,.291f,.176f,.009f,0xf9e6bf);
        for(int j=-2;j<=2;j++)Part(0,j*.026f,.006f,.194f+j*.014f,.006f,.006f,0x826b4c);
        var chest=Flush("M14 • Kehribar adakları",art);
        var box=chest.gameObject.AddComponent<BoxCollider>();
        box.center=p+Vector3.up*.35f;box.size=new Vector3(.89f,.7f,1.415f);
    }
    void Bunks(GroundWalk w,Transform art){
        var fittings=GameObject.Find("Donanım");
        if(fittings)foreach(Transform t in fittings.transform){
            var p=t.position;
            if((p.x!=37 && p.x!=41)||(p.z!=64 && p.z!=71)||t.localScale.y!=1.45f)continue;
            t.GetComponent<Renderer>().forceRenderingOff=true;
            int facing=p.z==64?180:0;
            At(new Vector3(p.x,0,p.z),facing);
            int sheet=p.x==37?0x696760:0x646d79;
            for(int s=-1;s<=1;s+=2){
                for(int j=-1;j<=1;j+=2){
                    Part(.646f*s,.727f,j*1.093f,.088f,1.45f,.089f,Steel,.012f);
                    Part(.646f*s,.079f,j*1.093f,.124f,.152f,.121f,Edge,.018f);
                }
                Part(.638f*s,1.293f,0,.045f,.061f,2.209f,Edge);
                Part(.633f*s,.985f,0,.082f,.1f,2.168f,Steel);
                Bolt(.627f*s,1.303f,1.15f,.024f);
            }
            for(int k=0;k<2;k++){
                float y=.217f+.748f*k;
                Part(0,y,0,1.295f,.109f,2.168f,Navy,.023f);
                Part(0,y+.097f,0,1.198f,.107f,2.058f,0x908b7d,.041f);
                Part(.057f*(k-1),y+.193f,-.781f,.819f,.119f,.345f,0xa49c87,.055f);
                Part(0,y+.168f,.246f,1.208f,.066f,1.487f,k==0?sheet:0x535967,.028f);
                for(int j=0;j<4;j++)Part(0,y+.207f,.347f+j*.126f,1.206f,.021f,.04f,sheet);
                Part(0,y+.224f,1.109f,1.244f,.333f,.076f,Steel,.026f);
                Part(0,y+.224f,1.151f,1.106f,.264f,.019f,Navy,.021f);
            }
            for(int j=0;j<4;j++)Part(.461f,.231f+j*.244f,1.152f,.267f,.037f,.051f,Edge);
            Part(.308f,.606f,1.15f,.033f,1.127f,.059f,Steel);
        }
        for(int side=0;side<4;side++){
            for(int j=0;j<(side<2?6:5);j++){
                float t=side<2?63+j*2:35+j*2;
                if(side==0 && t==67)continue;
                At(side<2?new Vector3(side==0?34.25f:43.75f,0,t):new Vector3(t,0,side==2?62.25f:73.75f),
                    side==0?-90:side==1?90:side==2?180:0);
                Part(0,1.3f,.017f,2,2.6f,.031f,Ink);
                Part(0,.374f,.062f,1.985f,.709f,.079f,Navy,.029f);
                Part(0,.765f,.06f,1.99f,.045f,.082f,Edge);
                Part(0,1.551f,.054f,1.964f,1.49f,.071f,side==1?0x535963:0x9f9f99,.043f);
                for(int s=-1;s<=1;s+=2){
                    Bolt(.894f*s,.895f,.098f,.021f);
                    Bolt(.894f*s,2.196f,.098f,.021f);
                }
                Part(0,2.47f,.086f,1.999f,.247f,.14f,Steel);
                Part(0,2.455f,.163f,2,.05f,.041f,Edge);
            }
        }
        Flush("R12 • Koğuş ve dört ranza",art);
        At(new Vector3(39,2.6f,68),0,-90);
        Part(0,0,.024f,9.49f,11.49f,.041f,Ink);
        for(int i=-2;i<=2;i++){
            Part(1.853f*i,0,.059f,1.777f,11.442f,.055f,Navy);
            if(i%2==0)continue;
            for(int s=-1;s<=1;s+=2){
                Part(1.853f*i,s*3.41f,.108f,.383f,2.072f,.085f,Steel);
                Part(1.853f*i,s*3.41f,.16f,.142f,1.871f,.029f,i==1 && s==1?Edge:0x8b9da7,glow:true);
            }
        }
        for(int i=0;i<4;i++)Part(0,-4.2f+i*2.8f,.109f,9.45f,.08f,.049f,Steel);
        var roof=Flush("R12 • Alçak tavan",art);
        int ix=w.roofs.Length;
        System.Array.Resize(ref w.roofs,ix+1);w.roofs[ix]=roof;
        var room=GameObject.Find("/R12  Yerli koğuşu");
        if(room)foreach(Transform slab in room.transform){
            if(slab.position.y>0 || !slab.TryGetComponent<Renderer>(out var floor))continue;
            var deck=new Material(material);
            deck.SetFloat("_DormFloor",1);
            assets.Add(deck);
            floor.sharedMaterial=deck;
        }
    }
}
