using UnityEngine;
using Hegemony.Port;

internal sealed partial class HallKit
{
    void WestPassage(GroundWalk walk,Transform art){
        var room=GameObject.Find("/R16  Batı geçidi");
        if(!room)return;
        var deck=new Material(material);
        assets.Add(deck);
        deck.SetFloat("_WestFloor",1);
        foreach(Transform slab in room.transform)
            if(slab.TryGetComponent<Renderer>(out var r))r.sharedMaterial=slab.position.y<0?deck:material;

        void Bay(float x,float z,float yaw,int index){
            At(new Vector3(x,0,z),yaw);
            Part(0,2,.026f,2,4,.069f,Ink);
            Part(0,.387f,.076f,1.955f,.701f,.083f,Steel,.064f);
            Part(0,1.813f,.067f,1.92f,1.93f,.074f,Navy,.088f);
            Part(0,3.277f,.082f,1.955f,.758f,.105f,Steel,.049f);
            Part(0,3.157f,.139f,1.924f,.061f,.027f,Edge);
            Part(-.931f,1.88f,.109f,.136f,3.76f,.163f,Steel);
            Part(-.931f,1.815f,.204f,.109f,.704f,.049f,Edge);
            if(index%3==1){
                Part(0,1.797f,.132f,1.47f,1.49f,.121f,Steel,.082f);
                Part(0,1.812f,.21f,1.285f,1.173f,.062f,Ink,.06f);
                for(int i=0;i<9;i++)Part(0,1.33f+i*.121f,.241f,1.18f,.064f,.074f,Steel);
            }else{
                Part(0,1.863f,.126f,1.62f,1.618f,.077f,index%2==0?Grey:Edge,.113f);
                Part(0,1.438f,.167f,1.62f,.032f,.016f,Navy);
                foreach(int k in new[]{-1,1})foreach(int j in new[]{-1,1})Bolt(.681f*k,1.872f+j*.669f,.171f,.031f);
            }
            for(int j=0;j<2;j++){
                float y=.335f+j*.211f;
                Part(0,y,.162f,2,.128f,.125f,j==0?Navy:Edge);
                Part(.478f,y,.185f,.103f,.177f,.154f,Steel);
            }
        }
        for(int i=0;i<8;i++){
            Bay(-21+2*i,89.75f,0,i);
            if(i>=3)Bay(-21+2*i,84.25f,180,i+1);
        }
        for(int i=0;i<3;i++)Bay(-21.75f,85+2*i,-90,i+2);
        // R17 opening spans x -21 to -17, with a 3 m lintel.
        At(new Vector3(-19,0,84.25f),180);
        foreach(int s in new[]{-1,1}){
            Part(2.48f*s,1.5f,.046f,.458f,3,.106f,Navy);
            Part(2.146f*s,1.5f,.12f,.29f,3,.317f,Steel);
            Part(2.13f*s,1.52f,.29f,.184f,2.754f,.055f,White,.037f);
            Part(2.13f*s,1.867f,.323f,.203f,.27f,.026f,0x812633);
        }
        Part(0,3.49f,.076f,5.46f,.983f,.179f,Navy);
        Part(0,3.373f,.163f,3.397f,.59f,.144f,Steel,.071f);
        Part(0,3.029f,.217f,3.36f,.052f,.073f,0xffcf8a,glow:true);
        At(new Vector3(-21.75f,0,87),-90);
        Part(0,1.864f,.28f,1.731f,.565f,.117f,Ink,.074f);
        for(int i=-1;i<=1;i++){
            float z=i*.477f;
            Beam(z+.122f,2.031f,z-.05f,1.866f,.342f,.079f,.033f,Ochre,true);
            Beam(z-.05f,1.866f,z+.122f,1.701f,.342f,.079f,.033f,Ochre,true);
        }
        At(new Vector3(-6,0,87),90);
        Part(0,3.805f,.589f,3.161f,.353f,.173f,Ink,.055f);
        foreach(int k in new[]{-1,1})Part(k*1.279f,3.807f,.691f,.432f,.127f,.051f,0xff912a,glow:true);
        Flush("R16 • Servis panelleri ve sadakat eşiği",art);
        foreach(int k in new[]{-1,1})Part(k*1.279f,3.807f,.729f,.44f,.137f,.028f,0x78ff90,glow:true);
        walk.westSignal=Flush("R16 • Kepenk açık",art);
        walk.westSignal.enabled=false;

        At(new Vector3(-14,0,87),0);
        Part(0,3.975f,0,15.54f,.064f,5.523f,Ink);
        for(int i=0;i<8;i++){
            float x=-7+2*i;
            Part(x,3.896f,0,1.931f,.112f,2.92f,Steel);
            Part(x,3.786f,0,.126f,.189f,5.364f,Navy);
            if(i%2==0){
                Part(x,3.686f,0,.417f,.141f,2.428f,Ink);
                Part(x,3.602f,0,.219f,.034f,2.151f,i==0?0xffdfab:0xa8d4e6,glow:true);
            }
            foreach(int k in new[]{-1,1}){
                Part(x,3.592f,k*1.945f,.13f,.093f,1.068f,Edge);
                Part(x,3.753f,k*1.476f,.137f,.355f,.094f,Navy);
            }
        }
        foreach(int s in new[]{-1,1})for(int j=0;j<3;j++){
            float z=87+s*(1.681f+j*.31f);
            Tube(new Vector3(-21.71f,3.763f,z),new Vector3(-6.29f,3.763f,z),.103f,j==1?Steel:Edge);
        }
        Flush("R16 • Boru askıları ve aydınlatma",art);
    }
}

public partial class RouteArt
{
    void WestSigns(){
        Sign("SADAKAT SALONU",new Vector3(-19,3.378f,84.498f),180,2.693f,amber);
        Sign("SEVKİYAT",new Vector3(-6.688f,3.804f,87),90,1.231f,cyan);
    }
}

public partial class GroundWalk
{
    internal Renderer westSignal;
    bool westReturn;
    void TickWest(Vector3 pos){
        if(!westSignal)return;
        if(westSignal.enabled!=shutterPowered)westSignal.enabled=shutterPowered;
        if(westReturn || !yellowTaken || !shutterPowered || StewardLine!=null)return;
        if(pos.x< -6.48f && pos.x> -22 && pos.z>84 && pos.z<90){
            westReturn=true;
            HelmetHud.SetObjectiveSilent(HasLauncher?"Sadakat salonundan ana hale dön":"Sadakat salonundaki sarı kapıdan depoya gir");
        }
    }
}
