using System.Collections.Generic;
using UnityEngine;

// Local X/Y are the face axes. Positive depth points towards the viewer.
internal sealed partial class HallKit
{
    const int Ink=0x111925, Navy=0x233041, Steel=0x425269, Edge=0x738398,
        White=0xcad8e2, Grey=0x9bafc0, Ice=0x80eaff, Green=0x22ff29, Yellow=0xffcd24;
    readonly List<Vector3> points=new List<Vector3>();
    readonly List<Color32> colors=new List<Color32>();
    readonly List<int> faces=new List<int>();
    readonly List<Object> assets;
    readonly Material material;
    Vector3 origin;
    Quaternion rotation;
    HallKit(Shader shader,List<Object> owned){
        assets=owned;
        material=new Material(shader);
        assets.Add(material);
    }
    void At(Vector3 p,float yaw,float tilt=0){
        origin=p;
        rotation=Quaternion.Euler(tilt,yaw,0);
    }
    bool selfLit;
    void Tri(int a,int b,int c){faces.Add(a);faces.Add(b);faces.Add(c);}
    void Part(float x,float y,float z,float w,float h,float d,int rgb,
              float cut=0,float angle=0,bool glow=false,int sides=0){
        var col=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,(byte)(glow?selfLit?200:255:0));      // 200: odanın elektriğinden bağımsız ışır
        var q=rotation*Quaternion.AngleAxis(angle,Vector3.forward);
        var p=origin+rotation*new Vector3(x,y,-z);
        int start=points.Count;
        int count=sides>0?sides:cut>0?8:4;
        float a=w*.5f,b=h*.5f;
        cut=Mathf.Min(cut,Mathf.Min(a,b)*.95f);
        float bevel=Mathf.Min(.027f,Mathf.Min(d*.32f,Mathf.Min(w,h)*.08f));
        int rings=glow || d<.055f?2:3;
        for(int k=0;k<rings;k++){
            float inset=k==0 && rings==3?bevel:0;
            float depth=k==0?-d/2:k==rings-1?d/2:-d/2+bevel;
            for(int j=0;j<count;j++){
                float u,v;
                if(sides>0){
                    float t=2*Mathf.PI*j/count;
                    u=(a-inset)*Mathf.Cos(t);v=(b-inset)*Mathf.Sin(t);
                }else{
                    int i=count==4?j*2:j;
                    float c=Mathf.Max(cut,inset);
                    u=i==0||i==5?-a+c:i==1||i==4?a-c:i<4?a-inset:-a+inset;
                    v=i==2||i==7?b-c:i==3||i==6?-b+c:i<2?b-inset:-b+inset;
                }
                points.Add(p+q*new Vector3(u,v,depth));colors.Add(col);
            }
            int first=start+k*count;
            if(k==0 || k==rings-1)
                for(int j=1;j<count-1;j++)Tri(first,first+j,first+j+1);
            if(k>0)for(int j=0;j<count;j++){
                int i=first+j,l=first+(j+1)%count;
                Tri(i-count,i,l);Tri(l,l-count,i-count);
            }
        }
    }
    void Beam(float x,float y,float x2,float y2,float z,float w,float d,int color,bool lit=false){
        float dx=x2-x,dy=y2-y;
        Part((x+x2)/2,(y+y2)/2,z,Mathf.Sqrt(dx*dx+dy*dy),w,d,color,0,Mathf.Atan2(dy,dx)*Mathf.Rad2Deg,lit);
    }
    void Bolt(float x,float y,float z,float r=.045f){
        Part(x,y,z,r*2,r*2,.035f,Ink,sides:8);
        Part(x,y,z+.022f,r*1.34f,r*1.34f,.02f,Edge,sides:6);
    }
    Renderer Flush(string name,Transform parent){
        var mesh=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        mesh.SetVertices(points);mesh.SetColors(colors);mesh.SetTriangles(faces,0);
        assets.Add(mesh);
        var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
        go.GetComponent<MeshFilter>().sharedMesh=mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial=material;
        go.transform.SetParent(parent,true);
        points.Clear();colors.Clear();faces.Clear();
        return go.GetComponent<MeshRenderer>();
    }
    public static void Install(GroundWalk walk,Transform art,List<Object> owned){
        var shader=Resources.Load<Shader>("HallKit");
        if(!shader)return;
        var kit=new HallKit(shader,owned);
        foreach(var door in walk.doors){
            if(door.name=="Zincir")kit.ColdDoor(walk,door,art);
            if(door.name=="Gizli")kit.WorkersRoom(walk,door,art);
            if(door.name=="Yeşil" || door.name=="Sarı")
                {
                // Boyalı M03 / M04. Kaynak dosyalar eksikse eski çizime döner.
                if(!PaintedGate.Install(door.transform,door.name=="Sarı",art,owned))
                    kit.Gate(door.transform,door.name=="Sarı",art);
            }
        }
        var hall=GameObject.Find("R08  Ana hal");
        if(walk.coldDoor)new HallKit(shader,owned).ColdRoom(walk,art);
        kit.FillingLines(art);
        kit.Dock(art);
        kit.DockShell(art);
        kit.DispatchOffice(walk,art);
        kit.WestPassage(walk,art);
        kit.LoyaltyHall(walk,art);
        kit.WestRooms(art,walk);
        kit.TransitionBay(walk,art);
        kit.LoyaltyRoute(walk,art);
        foreach(var d in walk.doors)if(d.name=="Kepenk")kit.Shutter(walk,d,art);
        if(GameObject.Find("R11  Dolum")){
            kit.WorkerLocker(walk,art);
            if(walk.bridge)kit.Hoist(walk,art);
        }
        if(!hall)return;
        kit.Shaft();
        kit.Pinch(new Vector3(0,0,56),HallKitShaft.Half/4);
        HallKitShaft.Fit(hall.transform);
        kit.Flush("M09 • Şaft",art);
        foreach(Transform t in hall.transform)
            if(t.name=="Blok" && Mathf.Abs(t.position.y-.5f)<.01f &&
                Mathf.Abs(t.localScale.y-1)<.01f && t.TryGetComponent<Renderer>(out var r))
                r.forceRenderingOff=true; // retain the existing safety collisions
        for(int side=-1;side<=1;side+=2)
            foreach(float z in new[]{43.4f,50.6f,61.4f,65.1f})
                kit.Column(art,new Vector3(side*13.54f,0,z),side*90);
        foreach(float x in new[]{-10f,8f}){
            kit.Column(art,new Vector3(x,0,40.46f),180);
            kit.Column(art,new Vector3(x,0,67.54f),0);
        }

        kit.Flush("M09B • Kolonlar",art);
        for(int x=0;x<4;x++)for(int z=0;z<4;z++){
            kit.At(new Vector3(-10.5f+7*x,14,43.5f+7*z),0,-90);
            kit.Ceiling();
        }
        kit.Flush("M09D • Tavan",art);
        kit.Purifiers(art);
        var roomKit=new HallKit(shader,owned);
        roomKit.Refinery(walk,art);
        if(walk.roomLighting)kit.Station(walk,art);
    }

    void Gate(Transform door,bool yellow,Transform art){
        Vector3 size=door.lossyScale,basePos=door.position-Vector3.up*(size.y/2);
        float yaw=size.z>size.x?90:0,w=Mathf.Max(size.x,size.z),h=size.y;
        float half=w/2,span=Mathf.Min(half*.71f,h*.42f);
        int hue=yellow?Yellow:Green;
        // Keep the existing door object, interaction collider and game state.
        foreach(var old in door.GetComponentsInChildren<Renderer>(true))
            if(old.transform!=door)old.forceRenderingOff=true;
        for(int face=0;face<2;face++){
            At(basePos,yaw+180*face);
            Part(0,h/2,.275f,w,h,.062f,Ink);
            for(int s=-1;s<=1;s+=2){
                float x=s*half*.50f;
                Part(x,h*.5f,.334f,half-.04f,h-.10f,.094f,Steel,.09f);
                for(int j=0;j<3;j++){
                    float y=h*(j+.5f)/3;
                    Part(x,y,.39f,half-.15f,h/3-.13f,.06f,yellow?Navy:0x0b4821,.085f);
                    Part(x,y,.425f,half-.22f,h/3-.21f,.025f,yellow?0x354356:0x169c32,.055f);
                    if(!yellow){
                        float inner=s*span*.5f;
                        Part(inner,y,.45f,span-.32f,h/3-.43f,.045f,0x0b5926,.08f);
                        Part(inner,y,.478f,span-.41f,h/3-.53f,.064f,0x21b538,.07f);
                        for(int edge=-1;edge<=1;edge+=2)
                            Bolt(s*.35f,y+edge*(h/6-.39f),.523f);
                    }
                    Bolt(s*(half-.22f),y+.22f,.452f);
                }
                Part(s*half*.81f,h*.49f,.51f,.34f,.34f,.20f,Steel,.055f);
                Part(s*half*.81f,h*.49f,.626f,.2f,.1f,.05f,Edge);
                if(!yellow){
                    Part(s*span,h/2,.48f,.16f,h-.24f,.11f,Ink);
                    Part(s*span,h/2,.55f,.082f,h-.3f,.08f,Edge,.02f);
                    for(int j=1;j<=5;j++)
                        Part(s*span,h*j/6,.61f,.23f,.15f,.14f,Steel,.02f);
                    for(int j=1;j<=2;j++)
                        Part(x,h*j/3,.477f,half-.24f,.13f,.085f,Steel,.03f);
                    Part(s*(span+half)*.5f,h*.49f,.535f,half-span,.55f,.12f,Steel,.08f);
                    Part(s*(half-.14f),h*.49f,.607f,.055f,1.34f,.04f,hue,glow:true);
                }else for(int up=-1;up<=1;up+=2){
                    float tx=s*half*.79f,ty=h*(.5f+up*.39f);
                    Beam(0,h*.5f,tx,ty,.50f,.26f,.12f,Ink);
                    Beam(0,h*.5f,tx,ty,.59f,.16f,.11f,Edge);
                    Beam(0,h*.5f,tx*.65f,Mathf.Lerp(h*.5f,ty,.65f),.655f,.19f,.09f,Steel);
                    Bolt(tx,ty,.68f,.105f);
                }
            }
            if(yellow){
                float r=Mathf.Min(.66f,w*.21f);
                for(int j=0;j<4;j++)
                    Part(0,h*.5f,.72f+j*.05f,r*(2-j*.21f),r*(2-j*.21f),.077f,
                        j==0?Ink:j==1?Steel:j==2?Yellow:Navy,glow:j==2,sides:6);
                for(int j=0;j<6;j++)Bolt(Mathf.Cos(j*Mathf.PI/3)*r*.86f,h*.5f+Mathf.Sin(j*Mathf.PI/3)*r*.86f,.84f);
            }
        }
        Flush(yellow?"M04 • Altıgen kilit":"M03 • Pistonlu kanat",door);
        // Fixed jambs remain when the door leaf is deactivated.
        for(int face=0;face<2;face++){
            At(basePos,yaw+180*face);
            for(int s=-1;s<=1;s+=2){
                float x=s*(half+.23f);
                Part(x,h*.5f,.47f,.53f,h,.36f,Ink);
                for(int j=0;j<4;j++){
                    Part(x,h*(j+.5f)/4,.65f,.46f,h/4-.035f,.18f,White,.045f);
                    Bolt(x-.14f,h*(j+.5f)/4+.19f,.75f);
                    Bolt(x+.14f,h*(j+.5f)/4-.19f,.75f);
                }
                Part(x,1.43f,.79f,.31f,.5f,.12f,Ink,.055f);
                Part(x,1.5f,.858f,.17f,.075f,.025f,hue,glow:true);
                Part(x,1.33f,.86f,.18f,.08f,.032f,Steel);
            }
            Part(0,h+.31f,.51f,w+1,.66f,.41f,White,.16f);
            Part(0,h+.17f,.732f,w+.04f,.37f,.11f,Ink,.08f);
            for(int j=0;j<(yellow?2:1);j++)
                Part(0,h+.17f+(yellow?j*.14f-.07f:0),.80f,Mathf.Min(2.6f,w*.61f),yellow?.072f:.13f,.04f,hue,.02f,glow:true);
        }
        Flush("Erişim kasası • "+door.name,art);
    }

    void Shaft(){
        Vector3 center=new Vector3(0,0,56);
        for(int i=0;i<4;i++){
            var rot=Quaternion.Euler(0,90*i,0);
            At(center+rot*Vector3.forward*4,i*90);
            Part(0,-4,.01f,8,7.99f,.05f,Ink);
            for(int j=0;j<8;j++){
                float x=j-3.5f;
                Part(x,.02f,0,.993f,.12f,.54f,Steel,.02f);
                Part(x,-.14f,.17f,.98f,.22f,.19f,Navy);
                for(int k=0;k<5;k++)
                    Part(x,-1.15f-1.5f*k,.04f,.966f,1.44f,.066f,k%2==0?Steel:Navy,.04f);
                if(j==0)continue;
                float post=x-.5f;
                Part(post,.10f,0,.16f,.085f,.17f,Ink);
                Part(post,.57f,0,.061f,.91f,.067f,Steel);
                Part(post,.99f,0,.1f,.103f,.107f,Edge);
                Part(post,-4.15f,.10f,.092f,7.6f,.14f,Steel);
            }
            for(int k=0;k<3;k++){
                Part(0,.38f+k*.304f,0,8,k==2?.077f:.042f,.067f,Edge);
                Part((k-1)*2.35f,-.34f,.19f,1.82f,.19f,.19f,Ink);
                Part((k-1)*2.35f,-.34f,.30f,1.55f,.067f,.044f,Ice,glow:true);
            }
            Part(4,.53f,0,.5f,1.07f,.5f,White,.065f);
            Part(4,1.045f,0,.52f,.095f,.52f,Grey,.03f);
            Part(4,.11f,0,.54f,.12f,.54f,Navy);
            for(int s=-1;s<=1;s+=2){
                float x=s*2.5f;
                for(int j=-1;j<=1;j++)
                    Part(x+j*.21f,-4.2f,.19f,.15f,7.5f,.16f,j==0?Edge:Navy,.05f);
                for(int k=1;k<=5;k++)Part(x,-k*1.34f,.25f,.75f,.11f,.19f,Steel);
                Part(x-.92f,-1.24f,.12f,.61f,.58f,.11f,Ink);
                for(int k=0;k<6;k++)Part(x-.92f,-1.04f-.071f*k,.18f,.55f,.031f,.05f,Edge);
            }
            for(int j=0;j<3;j++)Part(0,-2.35f-j*.19f,.15f,7.5f,.14f,.15f,Steel);
            if(i%2==0){
                foreach(float x in new[]{-.32f,.32f})Part(x,-4.3f,.31f,.066f,7.2f,.087f,Edge);
                for(int j=0;j<23;j++)Part(0,-.92f-.304f*j,.31f,.63f,.048f,.05f,Steel);
            }
        }
        At(center-Vector3.up*7.97f,0,90);
        Part(0,0,0,8,8,.02f,Ink);
    }

    void Column(Transform parent,Vector3 p,float yaw){
        At(p,yaw);
        var support=new GameObject("M09B • Taşıyıcı").AddComponent<BoxCollider>();
        support.transform.SetParent(parent,false);
        support.transform.SetPositionAndRotation(p,rotation);
        support.center=new Vector3(0,6.25f,-.21f);
        support.size=new Vector3(1.16f,12.5f,.79f);
        for(int side=-1;side<=1;side+=2){
            float x=side*.43f;
            Part(x,6.4f,.11f,.14f,12.8f,.36f,Navy);
            Part(x,6.4f,.28f,.06f,12.8f,.055f,Steel);
            Beam(x,12,side*1.42f,13.54f,.30f,.34f,.65f,Steel);
            Beam(x,12,side*1.42f,13.54f,.64f,.15f,.042f,Navy);
            Beam(x,.97f,side*.83f,.14f,.31f,.21f,.59f,Steel);
            Part(side*.79f,.075f,.31f,.48f,.14f,.9f,Navy);
        }
        for(int j=0;j<3;j++){
            Part((j-1)*.22f,6.55f,.16f,.165f,12.9f,.22f,Steel);
            float y=2.57f+4*j;
            Part(0,y,.32f,1.16f,3.33f,.29f,Ink,.12f);
            for(int s=-1;s<=1;s+=2){
                Part(0,y+s*.78f,.47f,1.1f,1.54f,.22f,White,.076f);
                foreach(float x in new[]{-.425f,.425f})Bolt(x,y+s*1.4f,.59f,.048f);
            }
            Part(0,y,.59f,.087f,3.07f,.04f,Steel);
            Part(0,y,.618f,.034f,3.06f,.024f,Ice,glow:true);
            Part(0,y-1.46f,.62f,.22f,.26f,.10f,Navy,.025f);
            Part(0,y-1.46f,.68f,.069f,.07f,.02f,Ice,glow:true);
            Part(0,y-2,.25f,1.23f,.25f,.48f,Steel,.033f);
            Bolt(.47f,y-2,.5f);Bolt(-.47f,y-2,.5f);
        }
    }

    void Ceiling(){
        Part(0,0,.04f,7,7,.1f,Ink);
        for(int s=-1;s<=1;s+=2){
            Part(s*2.91f,0,.2f,1.13f,6.98f,.26f,Navy);
            for(int j=0;j<4;j++){
                float y=-2.625f+1.75f*j;
                Part(s*2.91f,y,.35f,1.04f,1.67f,.17f,White,.08f);
                Bolt(s*3.29f,y+.68f,.45f);
                Bolt(s*2.53f,y-.68f,.45f);
            }
            Part(s*2.11f,0,.24f,.33f,5.25f,.3f,Steel);
            Part(s*2.11f,0,.405f,.18f,4.55f,.05f,0xd2f5ff,glow:true);
            Part(s*.82f,0,.22f,.57f,7,.28f,Steel);
            for(int j=-1;j<=1;j+=2){
                Part(s*.82f,j*1.53f,.385f,.55f,.79f,.12f,Ink,.035f);
                for(int k=0;k<6;k++)Part(s*.82f,j*1.53f-.3f+.12f*k,.45f,.49f,.05f,.045f,Steel);
                Part(s*(1.55f+j*.255f),0,.395f,.115f,7,.47f,Steel);
            }
            for(int j=0;j<10;j++){
                float x=(j%2==0?1.29f:1.81f)*s;
                Beam(x,-3.5f+j*.7f,3.1f*s-x,-2.8f+j*.7f,.492f,.093f,.16f,Navy);
            }
            Part(0,s*3.04f,.39f,2.44f,.87f,.19f,White,.07f);
            Part(0,s*3.04f,.49f,.028f,.82f,.014f,Steel);
        }
        for(int j=-1;j<=1;j++)Part(j*.225f,0,.24f,.18f,7,.22f,Steel);
        Part(0,0,.48f,3.7f,.18f,.17f,Navy);
    }
}
