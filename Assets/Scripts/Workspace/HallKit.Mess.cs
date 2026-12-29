using UnityEngine;
using Hegemony.Port;

internal sealed partial class HallKit
{
    void WestRooms(Transform art,GroundWalk walk){
        var store=GameObject.Find("/R18  Patlayıcı");
        var hall=GameObject.Find("/R19  Yemekhane");
        void Deck(GameObject room){
            var floor=new Material(material);
            floor.SetFloat("_MessDeck",1);
            assets.Add(floor);
            foreach(Transform slab in room.transform)
                if(slab.TryGetComponent<Renderer>(out var r))r.sharedMaterial=slab.position.y<0?floor:material;
        }
        if(store){
            Deck(store);
            ServiceShell(-33,75,6,6,3,false);
            Flush("R18 • Emniyet panelleri ve üst hat",art);
            Rack();
            var rack=Flush("M19 • Ekipman dolabı",art);
            rack.transform.SetPositionAndRotation(new Vector3(-35.13f,0,75),Quaternion.Euler(0,-90,0));
            var solid=rack.gameObject.AddComponent<BoxCollider>();
            solid.center=Vector3.up*1.19f;
            solid.size=new Vector3(1.29f,2.38f,.77f);
        }
        if(!hall)return;
        Deck(hall);
        ServiceShell(-23,56,18,20,5,true);
        Flush("R19 • Yemekhane servis hatları",art);
        var fittings=GameObject.Find("Donanım");
        if(!fittings)return;
        Renderer table=null;
        foreach(Transform block in fittings.transform){
            var p=block.position;
            if(p.x==-24 && p.z==63 && block.localScale.x==3){
                Barricade();
                var barrier=Flush("M19 • Bağlanmış kasalar ve devrilmiş masa",art);
                barrier.transform.position=new Vector3(-24,0,63);
                block.localScale=new Vector3(3,1.2f,1.04f);
            }else if((p.x==-28 || p.x==-18.25f) && (p.z==50 || p.z==55 || p.z==60) && block.localScale.x==4){
                Renderer copy;
                if(table)copy=Object.Instantiate(table,art);
                else{
                    DiningSet();
                    table=copy=Flush("M19 • Yemek masası",art);
                }
                copy.transform.position=new Vector3(p.x,0,p.z);
                bool leaflet=p.x==-18.25f && p.z==60;
                if(leaflet)walk.brochureReady=true;
                if(p.z!=50 || p.x==-28){
                    MealTray();
                    var tray=Flush("M19 • Terk edilmiş tepsi",art);
                    tray.transform.SetPositionAndRotation(new Vector3(p.x+(p.z==55?-.68f:.92f),.902f,p.z+(p.x==-28?.12f:-.11f)),Quaternion.Euler(0,p.z==55?12:-6,0));
                }
            }else continue;
            block.GetComponent<Renderer>().forceRenderingOff=true;
        }
    }

    void Rack(){
        At(Vector3.zero,0);
        Part(0,1.207f,-.306f,1.239f,2.304f,.136f,Ink);
        Part(0,1.26f,-.229f,1.098f,1.916f,.064f,Navy);
        Part(0,.298f,0,1.173f,.445f,.698f,Steel,.041f);
        Part(0,.297f,.362f,.924f,.324f,.041f,Navy,.021f);
        Part(0,.292f,.389f,.856f,.276f,.024f,Edge,.019f);
        Part(0,.347f,.41f,.36f,.065f,.028f,Ink,.012f);
        Part(0,2.244f,0,1.257f,.239f,.741f,Steel,.045f);
        Part(0,2.247f,.378f,.582f,.127f,.054f,Ink,.026f);
        Part(0,2.248f,.414f,.491f,.056f,.021f,0xffb341,glow:true);
        foreach(int s in new[]{-1,1}){
            float x=.572f*s;
            Part(x,.043f,0,.276f,.086f,.886f,Steel,.033f);
            Part(x,1.195f,0,.124f,2.239f,.724f,White,.04f);
            foreach(float y in new[]{.223f,1.017f,2.242f}){
                Part(x,y,0,.17f,y==1.017f?.086f:.281f,.778f,Steel,.024f);
                Bolt(x,y,.401f,.028f);
            }
            for(int j=0;j<3;j++)Part(s*(.351f+j*.061f),2.25f,.374f,.032f,.142f,.018f,Ink);
            foreach(float y in new[]{.872f,1.768f}){
                Part(.316f*s,y,-.173f,.258f,.196f,.092f,Steel,.026f);
                Part(.316f*s,y,-.021f,.114f,.074f,.326f,Edge);
                Part(.316f*s,y+.049f,.132f,.12f,.136f,.065f,Navy,.014f);
                Bolt(.316f*s,y+.051f,.174f,.021f);
            }
        }
    }

    void DiningSet(){
        At(Vector3.zero,0);
        Part(0,.826f,0,3.975f,.097f,1.018f,Steel);
        Part(0,.861f,0,4,.078f,1.044f,White);
        Part(0,.363f,0,3.392f,.111f,.106f,Navy);
        foreach(int k in new[]{-1,1}){
            float x=k*1.593f;
            Part(x,.037f,0,.32f,.074f,.572f,Steel);
            Part(x,.427f,0,.207f,.738f,.334f,Navy);
            Part(x,.448f,0,.096f,.657f,.375f,Edge);
            Part(x,.197f,0,.132f,.114f,1.49f,Steel);
            Part(0,.398f,k*.652f,3.931f,.098f,.314f,Steel);
            for(int j=0;j<4;j++){
                float u=(j-1.5f)*.971f;
                Part(u,.466f,k*.652f,.929f,.088f,.302f,Claret,.038f);
                Part(u,.504f,k*.652f,.89f,.043f,.275f,Leather,.017f);
            }
            foreach(int s in new[]{-1,1}){
                Part(x,.036f,.651f*s,.241f,.072f,.289f,Edge);
                Part(x,.202f,.651f*s,.106f,.337f,.113f,Navy);
            }
        }
        At(Vector3.zero,0,90);
        foreach(int s in new[]{-1,1}){
            Part(0,s*.469f,.901f,3.893f,.013f,.005f,Edge);
            Part(s*1.913f,0,.904f,.064f,.389f,.009f,Steel);
            foreach(int k in new[]{-1,1})Part(s*1.854f,k*.379f,.905f,.046f,.046f,.013f,Navy,sides:8);
        }
    }

    void MealTray(){
        At(Vector3.zero,0,90);
        Part(0,0,.019f,.642f,.405f,.034f,Steel,.039f);
        Part(0,0,.041f,.604f,.372f,.022f,Grey,.034f);
        foreach(int i in new[]{-1,1}){
            Part(i*.146f,.083f,.054f,.248f,.139f,.012f,Steel,.018f);
            Part(i*.146f,.083f,.061f,.215f,.104f,.006f,Edge,.017f);
        }
        Part(0,-.083f,.054f,.534f,.134f,.012f,Steel,.02f);
        Part(0,-.083f,.061f,.491f,.103f,.006f,Edge,.016f);
    }

    void Barricade(){
        At(Vector3.zero,0);
        Part(0,.61f,-.179f,2.996f,1.175f,.104f,White,.074f);
        Part(0,.608f,-.119f,2.842f,1.043f,.062f,0x665044,.047f);
        foreach(int k in new[]{-1,1}){
            float x=.659f*k;
            Part(x,.418f,.20f,1.231f,.818f,.596f,Steel,.068f);
            Part(x,.735f,.211f,1.25f,.151f,.606f,Edge,.031f);
            Part(x,.612f,.507f,.348f,.149f,.063f,Navy,.021f);
            Part(x,.621f,.549f,.208f,.042f,.032f,Edge);
            Part(x,.385f,.218f,1.261f,.086f,.629f,Ochre);
            Part(x+k*.267f,.431f,.546f,.091f,.84f,.046f,Ochre);
            Part(x+k*.267f,.389f,.577f,.133f,.137f,.027f,Navy,.012f);
            Part(x+k*.267f,.389f,.596f,.086f,.078f,.021f,Edge);
            Part(x+k*.267f,.855f,.235f,.091f,.054f,.66f,Ochre);
            Part(x+k*.267f,1.013f,-.078f,.091f,.37f,.041f,Ochre);
            Part(x+k*.267f,1.205f,-.165f,.091f,.038f,.226f,Ochre);
            Part(x+k*.267f,.606f,-.25f,.091f,1.203f,.052f,Ochre);
            foreach(int j in new[]{-1,1}){
                Part(x+j*.516f,.423f,.487f,.122f,.776f,.07f,Navy);
                Bolt(x+j*.516f,.699f,.536f,.033f);
            }
            Part(k*1.309f,.998f,.183f,.103f,.112f,.64f,Steel);
            Part(k*1.309f,.998f,.491f,.174f,.178f,.073f,Edge);
            Part(k*1.227f,1.033f,-.359f,.121f,.111f,.33f,Navy);
            Part(k*1.227f,.994f,-.476f,.461f,.379f,.113f,Claret,.052f);
        }
        Beam(-1.15f,.58f,-.14f,1.223f,-.281f,.089f,.047f,Steel);
        Beam(-.14f,1.223f,.499f,1.163f,-.281f,.079f,.047f,Steel);
    }

    void ServiceShell(float x,float z,float w,float d,float height,bool dining){
        void Section(float x0,float z0,float yaw,float span,float bottom=0){
            At(new Vector3(x0,0,z0),yaw);
            float h=height-bottom;
            int n=Mathf.CeilToInt(span/2.35f);
            float size=span/n;
            Part(0,bottom+h*.5f,.031f,span,h,.074f,Ink);
            for(int i=0;i<n;i++){
                float u=(i+.5f)*size-span*.5f;
                if(bottom==0){
                    Part(u,.511f,.093f,size-.051f,.942f,.096f,Steel,.054f);
                    Part(u,.212f,.14f,size-.074f,.124f,.054f,Navy);
                    Part(u,1.068f,.109f,size-.026f,.101f,.11f,dining?Claret:Ochre);
                    Part(u,1.841f,.092f,size-.096f,1.32f,.083f,dining?White:Edge,.105f);
                    foreach(int s in new[]{-1,1})Bolt(u+s*(size*.5f-.165f),1.311f,.146f,.028f);
                }
                if(dining){
                    Part(u,3.978f,.094f,size-.066f,1.798f,.093f,Navy,.055f);
                    Part(u,4.23f,.144f,size-.239f,.668f,.064f,Steel,.033f);
                    for(int j=0;j<4;j++)Part(u,4.02f+j*.147f,.187f,size-.451f,.067f,.052f,Ink);
                    if(bottom==0)Part(u,2.792f,.087f,size-.055f,.426f,.073f,Edge);
                }else Part(u,2.705f,.088f,size-.098f,.286f,.068f,Navy);
                Part(u-size*.5f+.051f,bottom+h*.5f,.097f,.089f,h,.181f,Steel);
            }
        }
        float west=x-w/2+.25f,east=x+w/2-.25f,north=z+d/2-.25f,south=z-d/2+.25f;
        Section(west,z,-90,d);
        Section(x,south,180,w);
        float opening=dining?4:2;
        float flank=(d-opening)*.5f;
        foreach(int k in new[]{-1,1}){
            Section(east,z+k*(flank+opening)*.5f,90,flank);
            if(dining)Section(x+k*5.5f,north,0,7);
        }
        if(dining){
            Section(east,z,90,4,3);
            Section(x,north,0,4,3);
        }else Section(x,north,0,6);
        At(new Vector3(x,height,z),0);
        Part(0,-.009f,0,w-.49f,.06f,d-.49f,Ink);
        int count=dining?5:2;
        for(int i=0;i<count;i++){
            float v=(i-(count-1)*.5f)*(dining?3.81f:2.72f);
            Part(0,-.101f,v,w-.51f,.117f,dining?3.65f:2.58f,Navy);
            Part(0,-.226f,v,w-.53f,.164f,.263f,Steel);
            foreach(int k in new[]{-1,1}){
                float u=k*(dining?4.871f:1.17f);
                float length=dining?3.43f:1.62f;
                Part(u,-.352f,v,length,.132f,.481f,Ink);
                Part(u,-.429f,v,length-.174f,.049f,.245f,dining?0xc0dcdf:0xffc875,glow:true);
            }
        }
        if(dining)foreach(int k in new[]{-1,1}){
            At(new Vector3(x+k*1.693f,height,z),0);
            Part(0,-.23f,0,.461f,.286f,19.458f,Steel);
            for(int i=-4;i<=4;i++)Part(0,-.272f,i*2.135f,.53f,.299f,.119f,Edge);
        }
    }
}

public partial class GroundWalk
{
    internal bool brochureReady;
    internal readonly Vector3 brochurePos=new Vector3(-19,.918f,59.83f);
    bool AtBrochure(){
        if(!brochureReady)return false;
        var delta=brochurePos-eye.transform.position;
        return delta.magnitude<2.68f && Vector3.Dot(eye.transform.forward,delta.normalized)>.924f &&
            !Physics.Raycast(eye.transform.position,delta.normalized,delta.magnitude-.045f,PortPlayer.WorldMask,QueryTriggerInteraction.Ignore);
    }
}

public partial class RouteArt
{
    void Brochure(){
        var a=new Canvas(100,68);
        var red=C(0x922634);var paper=C(0xe9ce97);var blue=C(0x244050);
        a.Box(0,0,100,68,paper);a.Outline(1,1,98,66,blue);
        a.Box(2,2,96,15,red);a.Text(10,6,"UYUM PROGRAMI",white);
        a.Box(49,17,2,49,C(0xb39567));
        a.Box(5,20,41,31,blue);
        for(int j=0;j<11;j++){
            int r=Mathf.RoundToInt(Mathf.Sqrt(121-j*j));
            a.Box(25-r,35+j,2*r,1,amber);
            a.Box(25-r,35-j,2*r,1,amber);
        }
        for(int i=0;i<6;i++){
            a.Box(55,23+6*i,35-(i%3)*4,2,blue);
            a.Box(5,55+i,37,1,red);
        }
        a.Box(55,60,39,3,red);
        var t=Plane("N11 • Uyum programı",Finish(a),walk.brochurePos,0,.586f,.399f);
        t.rotation=Quaternion.Euler(90,-13,0);
    }
}
