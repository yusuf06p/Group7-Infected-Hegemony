using UnityEngine;

internal sealed partial class HallKit
{
    const int Ochre=0xd9a445;

    void Dock(Transform art){
        var fittings=GameObject.Find("Donanım");
        if(!fittings)return;
        Renderer closed=null;
        foreach(Transform block in fittings.transform){
            var p=block.position;
            var size=block.localScale;
            if(p.z<82 || p.z>94 || p.x<0 || p.x>30)continue;
            if(size.x==6 && size.z==2.5f && (size.y==5.2f || size.y==2.6f)){
                for(int i=0;i<Mathf.RoundToInt(size.y/2.6f);i++){
                    bool open=p.x==17 && p.z==89;
                    Renderer box;
                    if(!open && closed)box=Object.Instantiate(closed,art);
                    else{
                        FreightBox(open);
                        box=Flush(open?"M15 • Açık yük":"M15 • Öz konteyneri",art);
                        if(!open)closed=box;
                    }
                    if(open)LoadRack(box.transform);
                    bool reverse=!open && (i==1 ^ (p.x==10 || p.x==24));
                    box.transform.SetPositionAndRotation(new Vector3(p.x,i*2.6f,p.z),Quaternion.Euler(0,reverse?180:0,0));
                }
            }else if(p.x==14 && p.z==94 && size.x==39.5f){
                DockWalkway();
                var deck=Flush("M16A • Sevkiyat podyumu",art).transform;
                DockRail(deck,new Vector3(11.47f,4.55f,92.043f),new Vector3(34.16f,1.1f,.065f));
                DockRail(deck,new Vector3(32.53f,4.55f,92.043f),new Vector3(2.16f,1.1f,.065f));
                for(int i=0;i<=5;i++)
                    DockRail(deck,new Vector3(-5.45f+i*7.78f,1.868f,92.2f),new Vector3(.231f,3.736f,.241f));
            }else if(p.x==30 && size.x==3 && p.z>=84 && p.z<=92 && (size.z==.5f || size.z>8)){
                if(size.z>8){
                    DockSteps();
                    var steps=Flush("M16A • Rıhtım merdiveni",art).transform;
                    foreach(float x in new[]{28.55f,31.45f})
                        foreach(float h in new[]{.61f,1.1f})
                            DockRail(steps,new Vector3(x,2+h,88),new Vector3(.066f,.064f,8.94427f),-26.565f);
                }
            }else continue;
            if(block.TryGetComponent<Renderer>(out var r))r.forceRenderingOff=true;
        }
    }

    static void DockRail(Transform parent,Vector3 position,Vector3 size,float tilt=0){
        var t=new GameObject("M16A • Çelik").transform;
        t.SetParent(parent,false);
        t.SetPositionAndRotation(position,Quaternion.Euler(tilt,0,0));
        t.gameObject.AddComponent<BoxCollider>().size=size;
    }

    void FreightBox(bool open){
        At(Vector3.zero,0);
        Part(0,.11f,0,5.94f,.18f,2.41f,Ink);
        Part(0,2.48f,0,5.94f,.14f,2.41f,Steel);
        for(int i=-2;i<=2;i++)Part(i*1.33f,2.56f,0,.12f,.052f,2.31f,Edge);
        for(int s=-1;s<=1;s+=2){
            At(Vector3.zero,s==1?0:180);
            Part(0,1.3f,1.106f,5.84f,2.34f,.085f,Navy);
            for(int i=-8;i<=8;i++){
                float x=i*.324f;
                Part(x,1.3f,1.171f,.174f,2.24f,.093f,i==s*7?Ochre:Steel);
                if(i%3==0)Part(x-.068f,1.3f,1.22f,.018f,2.18f,.011f,Edge);
            }
            for(int j=0;j<2;j++){
                float y=j==0?.126f:2.474f;
                Part(0,y,1.17f,5.91f,.208f,.15f,Steel);
                Part(0,y+.077f,1.248f,5.72f,.014f,.012f,Edge);
                foreach(int k in new[]{-1,1}){
                    Part(k*2.86f,y,1.123f,.28f,.242f,.254f,Navy,.026f);
                    Part(k*2.86f,y,1.25f,.107f,.11f,.016f,Ink,.026f);
                    Part(k*2.81f,j==0?.35f:2.25f,1.201f,.338f,.264f,.092f,White,.07f);
                    Bolt(k*2.84f,j==0?.34f:2.26f,1.25f,.033f);
                    Part(k*.962f,1.3f,1.196f,.117f,2.22f,.089f,Steel);
                    Part(k*.962f,j==0?.281f:2.319f,1.218f,.263f,.135f,.061f,Edge,.05f);
                    Part(k*2.874f,1.3f,1.152f,.201f,2.17f,.148f,Steel);
                    if(j==0)Part(k*1.12f,y,1.243f,.486f,.106f,.024f,Ink);
                }
            }
            At(Vector3.zero,-90*s);
            Part(0,1.3f,2.815f,2.24f,2.25f,.105f,Ink);
            if(open && s==1){
                Part(0,1.3f,2.532f,2.18f,2.19f,.064f,Navy);
                foreach(float h in new[]{.35f,1.063f,1.776f})Part(0,h,2.749f,2.18f,.086f,.47f,Edge);
                continue;
            }
            for(int i=0;i<4;i++)Part(0,.491f+i*.539f,2.89f,2.16f,.514f,.083f,Steel,.041f);
            foreach(int k in new[]{-1,1}){
                Part(k*.54f,1.3f,2.944f,.058f,2.48f,.062f,Edge);
                for(int j=0;j<4;j++){
                    Part(k*.54f,.24f+j*.7f,2.954f,.105f,.139f,.08f,Navy,.016f);
                    Part(k*1.03f,.24f+j*.7f,2.934f,.194f,.088f,.09f,Edge);
                }
                Part(k*.682f,.866f,2.978f,.34f,.049f,.035f,Grey);
            }
            if(s<0)continue;
            Part(0,1.3f,2.943f,.544f,1.679f,.079f,Ink,.115f);
            Part(0,1.3f,2.984f,.377f,1.477f,.017f,Brass,.074f);
            Part(0,1.164f,2.995f,.355f,1.18f,.011f,0xe5972d,.047f,glow:true);
            Part(0,1.754f,3,.351f,.031f,.007f,0xffdf82,glow:true);
            for(int j=0;j<12;j++)Part(Mathf.Sin(j*4)*.128f,.71f+j*.082f,3.002f,.022f,.026f,.006f,Honey,glow:true);
            foreach(float h in new[]{.98f,1.63f})Part(0,h,3.011f,.52f,.056f,.047f,Navy);
        }
    }

    void LoadRack(Transform box){
        var shader=Resources.Load<Shader>("PurifierGlass");
        if(!shader)return;
        var glass=new Material(shader);
        assets.Add(glass);
        for(int row=0;row<3;row++){
            var shelf=new GameObject("M12 • Sevkiyat rafı").transform;
            shelf.SetParent(box,false);
            for(int j=-1;j<=1;j++)Canister(shelf,glass,j);
            Flush("M12 • Hazneler",shelf);
            shelf.SetPositionAndRotation(new Vector3(2.763f,row*.713f-.405f,0),Quaternion.Euler(0,-90,0));
        }
    }

    void DockSteps(){
        At(new Vector3(30,0,84),0);
        for(int i=0;i<16;i++){
            float y=(i+1)*.25f,z=-i*.5f;
            Part(0,y-.067f,z-.25f,2.91f,.096f,.469f,Ink);
            Part(0,y-.055f,z-.034f,2.93f,.096f,.069f,Steel);
            Part(0,y-.036f,z-.027f,2.72f,.072f,.06f,Ochre);
            for(int j=1;j<=4;j++)Part(0,y-.015f,z-j*.102f,2.86f,.03f,.028f,Edge);
            for(int j=-11;j<=11;j++)Part(j*.12f,y-.016f,z-.267f,.019f,.026f,.39f,Steel);
        }
        foreach(float x in new[]{28.55f,31.45f}){
            At(new Vector3(x,0,84),-90);
            Beam(0,.024f,8,4.024f,0,.24f,.121f,Steel);
            Beam(0,.146f,8,4.146f,0,.025f,.128f,Edge);
            for(int i=0;i<=8;i+=2){
                Part(i,i*.5f+.576f,0,.066f,1.086f,.066f,Steel);
                Part(i,i*.5f+.185f,0,.131f,.146f,.125f,Edge);
            }
            foreach(float h in new[]{.61f,1.1f})Beam(0,h,8,4+h,0,.062f,.058f,Edge);
            Part(0,.049f,0,.298f,.092f,.288f,Steel);
        }
    }

    void DockWalkway(){
        At(new Vector3(14,4,94),0);
        Part(0,-.167f,0,39.5f,.238f,3.97f,Ink);
        for(int i=0;i<20;i++){
            float x=(i-9.5f)*1.975f;
            Part(x,-.029f,0,.067f,.058f,3.97f,Edge);
            for(int j=1;j<=15;j++)Part(x+(j-8)*.123f,-.025f,0,.023f,.041f,3.86f,Steel);
            for(int j=0;j<3;j++){
                float z=(j-1)*1.945f;
                Part(x,-.033f,z,1.97f,.066f,.079f,Steel);
                if(j==2 && (x<13.8f || x>18.2f))Part(x,-.016f,z+.017f,1.85f,.039f,.068f,Ochre);
            }
        }
        for(int i=-15;i<=15;i++)Part(0,-.026f,i*.122f,39.45f,.031f,.024f,Edge);
        Part(0,-.183f,1.975f,39.48f,.242f,.085f,Steel);
        for(int i=0;i<10;i++){
            float x=-19.65f+i*3.93f;
            for(int j=0;j<4;j++){
                float y=j%2==0?-.32f:-.869f;
                Beam(x+j*.9825f,y,x+(j+1)*.9825f,-1.189f-y,1.867f,.088f,.088f,Steel);
            }
            Part(x+1.965f,-.912f,1.872f,3.93f,.11f,.137f,Navy);
            if(i%2==0){
                Part(x+1.965f,-1.009f,1.874f,1.92f,.112f,.182f,Steel);
                Part(x+1.965f,-1.052f,1.91f,1.68f,.055f,.154f,0xbceaff,glow:true);
            }
        }
        for(int i=0;i<=5;i++){
            float x=-19.45f+i*7.78f;
            Part(x,-2.132f,1.8f,.231f,3.736f,.241f,Steel);
            Part(x,-3.947f,1.8f,.469f,.106f,.415f,Edge);
            Part(x,-.172f,2.018f,.24f,.254f,.059f,White,.032f);
            Bolt(x,-.172f,2.054f);
            foreach(int s in new[]{-1,1})
                if(i+s>=0 && i+s<=5)Beam(x,-1.72f,x+s*.882f,-.933f,1.81f,.105f,.115f,Steel);
        }
        void Rail(float start,float end,int bays){
            for(int j=0;j<=bays;j++){
                float x=Mathf.Lerp(start,end,j/(float)bays);
                Part(x,.539f,1.957f,.057f,1.108f,.064f,Steel);
                Part(x,.067f,1.957f,.115f,.133f,.108f,Edge);
            }
            foreach(float h in new[]{.606f,1.1f})Part((start+end)/2,h,1.957f,end-start,.061f,.065f,Edge);
        }
        Rail(-19.61f,14.55f,18);
        Rail(17.45f,19.61f,1);
    }
}

internal sealed partial class HallKit
{
    void Shutter(GroundWalk walk,BoxCollider door,Transform art){
        walk.dockDoor=door;
        foreach(var old in door.GetComponentsInChildren<Renderer>(true))old.forceRenderingOff=true;
        var center=door.transform.position-Vector3.up*2;
        foreach(int side in new[]{1,-1}){
            At(center,-90*side);
            Part(0,2,.055f,6,4,.11f,Ink);
            for(int i=0;i<19;i++){
                float y=.295f+i*.2f;
                Part(0,y,.121f,5.96f,.185f,.092f,i%5==0?0x38495b:Steel,.019f);
                Part(0,y+.069f,.167f,5.92f,.014f,.012f,Edge);
            }
            Part(0,.096f,.135f,5.98f,.19f,.14f,Navy);
            Part(0,.124f,.21f,5.87f,.081f,.03f,Steel);
        }
        var curtain=Flush("M16B • Kepenk kanadı",art);
        walk.dockCurtain=curtain.transform;
        var sheet=new Material(material);
        sheet.SetFloat("_Shutter",1);
        assets.Add(sheet);
        curtain.sharedMaterial=sheet;
        foreach(int side in new[]{1,-1}){
            At(center,-90*side);
            foreach(int k in new[]{-1,1}){
                float x=k*3.26f;
                Part(x,2,.347f,.51f,4,.232f,Navy);
                Part(x,2.44f,.466f,.451f,2.99f,.09f,Steel,.052f);
                Part(k*3.012f,2,.277f,.104f,4,.249f,Edge);
                Part(x+k*.116f,2.76f,.521f,.207f,.88f,.058f,White,.039f);
                Part(x,.523f,.421f,.566f,1.046f,.398f,White,.078f);
                Part(x,.461f,.623f,.548f,.92f,.021f,Navy);
                for(int i=0;i<3;i++)Beam(x-.248f,.044f+i*.298f,x+.248f,.279f+i*.298f,.64f,.126f,.02f,Ochre);
                foreach(float y in new[]{1.18f,3.67f})Bolt(x,y,.523f);
            }
            Part(3.26f,1.8f,.536f,.285f,.507f,.094f,Ink,.052f);
            Part(3.26f,1.84f,.59f,.211f,.211f,.058f,Edge,sides:10);
            Part(3.26f,1.84f,.63f,.145f,.145f,.056f,0x653522,sides:10);
            if(side<0){
                Part(0,3.903f,.336f,6.21f,.19f,.213f,Navy);
                continue;
            }
            Part(0,4.461f,.52f,6.956f,.919f,.657f,Navy,.135f);
            Part(0,4.49f,.833f,6.73f,.682f,.18f,Steel,.093f);
            foreach(float x in new[]{-3.27f,-1.28f,1.28f,3.27f}){
                Part(x,4.485f,.61f,Mathf.Abs(x)>3?.532f:.245f,1,.736f,White,.082f);
                Bolt(x,4.197f,.984f);
                Bolt(x,4.781f,.984f);
            }
            Part(-2.28f,4.49f,.942f,1.14f,.46f,.077f,Edge,.037f);
            Part(2.35f,4.46f,.759f,.801f,.928f,.675f,Navy,.144f);
            Part(2.35f,4.46f,1.116f,.548f,.562f,.082f,Steel,.059f);
            foreach(float x in new[]{2.14f,2.56f})Bolt(x,4.67f,1.166f);
            Beam(1.4f,4.29f,1.67f,4.29f,.956f,.066f,.055f,Ink);
            Beam(1.67f,4.29f,1.79f,4.55f,.956f,.066f,.055f,Ink);
            Beam(1.79f,4.55f,2.04f,4.55f,.956f,.066f,.055f,Ink);
        }
        Flush("M16B • Motor, kılavuzlar ve tamponlar",art);
        foreach(int side in new[]{1,-1}){
            At(center,-90*side);
            Part(3.26f,1.84f,.664f,.148f,.148f,.033f,0x69ff91,glow:true,sides:10);
        }
        walk.dockSignal=Flush("M16B • Güç",art);
        walk.dockSignal.enabled=false;
    }

    void DockShell(Transform art){
        var room=GameObject.Find("/R13  Rıhtım");
        if(!room)return;
        var deck=new Material(material);
        assets.Add(deck);
        deck.SetFloat("_DockFloor",1);
        foreach(Transform slab in room.transform)
            if(slab.TryGetComponent<Renderer>(out var surface))surface.sharedMaterial=slab.position.y<0?deck:material;

        // Facings stop at the edges of the R11, R14 and R16 openings.
        void Bay(float x,float z,float yaw,float width,float low,float high){
            At(new Vector3(x,0,z),yaw);
            float y=(low+high)/2,h=high-low;
            Part(0,y,.025f,width,h,.066f,Ink);
            int rows=Mathf.CeilToInt(h/2.55f);
            for(int j=0;j<rows;j++){
                float cy=low+(j+.5f)*h/rows;
                Part(0,cy,.074f,width-.11f,h/rows-.085f,.07f,j%2==0?Navy:0x364557,.112f);
                Part(0,cy+h/rows*.5f-.12f,.113f,width-.36f,.035f,.011f,Steel);
            }
            Part(-width*.5f+.097f,y,.113f,.166f,h,.171f,Steel);
            if(low==0){
                Part(0,.276f,.145f,width-.076f,.47f,.104f,Steel,.045f);
                Part(0,.513f,.184f,width-.16f,.046f,.032f,Ochre);
            }
            if(high<9)return;
            Part(0,7.91f,.143f,width-.049f,.81f,.179f,Edge,.072f);
            Part(0,7.91f,.237f,width-.271f,.662f,.064f,White,.079f);
            Part(0,7.39f,.158f,width,.152f,.197f,Navy);
            Part(0,7.34f,.259f,width*.56f,.036f,.024f,0x83cde3,glow:true);
            foreach(int k in new[]{-1,1}){
                Bolt(k*(width*.5f-.291f),7.91f,.279f);
                Beam(k*.05f,9.77f,k*(width*.5f-.2f),8.42f,.206f,.13f,.122f,Steel);
            }
        }
        for(int i=0;i<10;i++)Bay(-4+i*4,80.25f,180,4,i==8?5:0,10);
        for(int i=0;i<8;i++)Bay(-4+i*4,95.75f,0,4,0,10);
        Bay(27,95.75f,0,2,0,10);
        Bay(30,95.75f,0,4,0,4);
        Bay(30,95.75f,0,4,7,10);
        Bay(33,95.75f,0,2,0,10);
        for(int i=0;i<4;i++)Bay(33.75f,82+i*4,90,4,0,10);
        Bay(-5.75f,82,-90,4,0,10);
        Bay(-5.75f,87,-90,6,4,10);
        Bay(-5.75f,93,-90,6,0,10);
        Flush("R13 • Servis duvarları",art);
        At(new Vector3(14,0,88),0);
        Part(0,9.964f,0,39.5f,.093f,15.5f,Ink);
        foreach(float z in new[]{-4.8f,4.8f,0}){
            Part(0,9.62f,z,39.5f,.31f,.66f,Steel);
            Part(0,9.44f,z,39.5f,.11f,.803f,Navy);
            for(int j=-2;j<=2;j++){
                Part(j*8,9.32f,z,3.69f,.183f,.51f,Ink);
                Part(j*8,9.23f,z,3.43f,.045f,.314f,0xc7eaff,glow:true);
            }
        }
        for(int i=0;i<10;i++){
            float x=i*4-18;
            Part(x,9.78f,0,.292f,.28f,15.5f,Steel);
            Part(x,9.605f,0,.414f,.084f,15.5f,Navy);
        }
        Flush("R13 • Tavan kirişleri ve armatürler",art);
    }
}

public partial class GroundWalk
{
    internal BoxCollider dockDoor;
    internal Transform dockCurtain;
    internal Renderer dockSignal;
    bool shutterPowered;

    System.Collections.IEnumerator RaiseShutter(){
        shutterPowered=true;
        dockSignal.enabled=true;
        Cue(gateSlide,dockDoor.transform.position,.5f);
        Vector3 closedSize=dockDoor.size,closedCenter=dockDoor.center;
        for(float t=0;t<1;t+=Time.deltaTime/2.4f){
            float travel=Mathf.SmoothStep(0,1,t);
            dockCurtain.position=Vector3.up*(4*travel);
            dockDoor.size=new Vector3(closedSize.x,closedSize.y*(1-travel),closedSize.z);
            dockDoor.center=closedCenter+Vector3.up*(closedSize.y*travel*.5f);
            yield return null;
        }
        dockCurtain.gameObject.SetActive(false);
        dockDoor.gameObject.SetActive(false);
    }
}
