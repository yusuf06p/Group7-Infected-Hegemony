using UnityEngine;
using Hegemony.Port;

internal sealed partial class HallKit
{
    const int Claret=0x772834, Leather=0x963e47, Gilt=0xbc9057;
    void LoyaltyHall(GroundWalk walk,Transform art){
        var room=GameObject.Find("/R17  Sadakat");
        var fittings=GameObject.Find("Donanım");
        if(!room || !fittings)return;
        var floor=new Material(material);
        floor.SetFloat("_Loyalty",1);
        assets.Add(floor);
        foreach(Transform t in room.transform)
            if(t.TryGetComponent<Renderer>(out var r))r.sharedMaterial=t.position.y<0?floor:material;

        Renderer intact=null;
        foreach(Transform block in fittings.transform){
            var p=block.position;
            if(Vector3.Distance(p,new Vector3(-24,4,83.65f))<.04f){
                block.gameObject.SetActive(false);
                continue;
            }
            if((p.x!=-26 && p.x!=-20) || p.z<69 || p.z>81 || !Mathf.Approximately(block.localScale.x,3.6f))continue;
            int row=Mathf.RoundToInt((p.z-69)/3);
            bool damaged=row==2 && p.x==-20;
            Renderer bench;
            if(!damaged && intact)bench=Object.Instantiate(intact,art);
            else{
                Pews(damaged);
                bench=Flush(damaged?"M18 • Kırılmış sıra":"M18 • Dörtlü sıra",art);
                if(!damaged)intact=bench;
            }
            var center=new Vector3(-27.56f+row*1.746f,0,p.x==-26?71.13f:78.87f);
            var orient=Quaternion.Euler(0,damaged?-83:-90,0);
            bench.transform.SetPositionAndRotation(center,orient);
            block.SetPositionAndRotation(center+Vector3.up*.45f,orient);
            block.GetComponent<Renderer>().forceRenderingOff=true;
        }
        LoyaltyWalls();
        Flush("R17 • Tören salonu",art);
        OathPlaque();
        Flush("M18 • Yemin plaketi",art);
        Lectern();
        var stand=Flush("M18 • Kürsü",art);
        stand.transform.SetPositionAndRotation(new Vector3(-18.04f,0,77.7f),Quaternion.Euler(0,90,0));
        stand.gameObject.AddComponent<BoxCollider>().center=new Vector3(0,.604f,0);
        stand.GetComponent<BoxCollider>().size=new Vector3(1.22f,1.208f,.816f);
        walk.oathReady=true;
    }

    void Pews(bool damaged){
        At(Vector3.zero,0);
        Part(0,.341f,0,3.58f,.134f,.394f,Navy);
        foreach(float y in new[]{.268f,.422f})Part(0,y,0,3.604f,.043f,.72f,Steel,.013f);
        foreach(int k in new[]{-1,1}){
            float x=k*1.478f;
            Part(x,.028f,0,.336f,.056f,.714f,Edge,.026f);
            Part(x,.165f,0,.176f,.257f,.389f,Steel);
            Part(x,.165f,.19f,.072f,.234f,.038f,Navy);
            for(int i=-1;i<=1;i+=2)Part(x+i*.107f,.062f,.26f,.045f,.026f,.046f,Ink);
        }
        for(int i=0;i<4;i++){
            float x=(i-1.5f)*.886f;
            Part(x,.466f,.035f,.816f,.086f,.58f,Claret,.037f);
            Part(x,.514f,.043f,.785f,.063f,.547f,Leather,.028f);
            Part(x,.505f,.32f,.646f,.012f,.012f,0xb36861);
            if(damaged && i==0){
                Part(x,.619f,-.27f,.113f,.377f,.085f,Steel,.018f,-17);
                Part(x+.081f,.796f,-.27f,.108f,.04f,.102f,Grey,.012f,-17);
                Part(x,.068f,.559f,.716f,.122f,.376f,Navy,.05f,4);
                Part(x,.137f,.575f,.643f,.082f,.35f,Claret,.032f,4);
                continue;
            }
            Part(x,.747f,-.27f,.175f,.606f,.089f,Steel);
            Part(x,.939f,-.269f,.7f,.378f,.117f,Navy,.064f);
            Part(x,.943f,-.194f,.649f,.333f,.103f,Claret,.051f);
            Part(x,.947f,-.134f,.609f,.293f,.047f,Leather,.044f);
            Part(x,.946f,-.335f,.579f,.263f,.025f,Steel,.032f);
            foreach(int k in new[]{-1,1})Bolt(x+k*.228f,.939f,-.365f,.019f);
        }
    }

    void Lectern(){
        At(Vector3.zero,0);
        Part(0,.057f,0,1.08f,.114f,.795f,Navy,.048f);
        Part(0,.178f,0,.912f,.196f,.672f,Steel,.035f);
        Part(0,.669f,0,.848f,.906f,.538f,Navy,.065f);
        Part(0,.677f,.29f,.381f,.776f,.07f,Edge,.039f);
        Part(0,.677f,.333f,.303f,.693f,.053f,Claret,.043f);
        for(int k=-1;k<=1;k+=2){
            Part(k*.365f,.69f,.273f,.171f,.876f,.139f,White,.027f,-k*4);
            Part(k*.412f,.15f,.353f,.086f,.271f,.202f,Edge,.025f,-k*12);
            foreach(float y in new[]{.314f,1.045f})Bolt(k*(y<.5f?.34f:.394f),y,.349f,.028f);
        }
        Part(0,1.122f,0,1.098f,.159f,.673f,Steel,.039f);
        Part(0,1.199f,.311f,1.208f,.192f,.184f,White,.026f);
        At(Vector3.zero,0,12);
        Part(0,1.221f,.266f,1.29f,.084f,.829f,Navy,.03f);
        Part(0,1.271f,.266f,1.133f,.034f,.723f,Steel);
        foreach(int k in new[]{-1,1})Part(.61f*k,1.29f,.269f,.058f,.068f,.792f,Edge);
        var a=new Vector3(.388f,1.335f,-.168f);
        var b=a+new Vector3(.04f,.17f,-.018f);
        var c=b+new Vector3(.186f,-.039f,.081f);
        Tube(a,b,.018f,Edge);
        Tube(b,c,.014f,Navy);
        Tube(c,c+new Vector3(.138f,-.043f,.028f),.038f,Ink);
    }

    void OathPlaque(){
        At(new Vector3(-16.25f,0,75),90);
        Part(0,1.356f,.205f,2.014f,.651f,.134f,Gilt,.027f);
        Part(0,1.356f,.274f,1.925f,.561f,.042f,Navy,.025f);
        for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)Bolt(i*.891f,1.356f+j*.208f,.306f,.025f);
    }

    void LoyaltyWalls(){
        void Span(float x,float z,float yaw,float width,float low,int count){
            At(new Vector3(x,0,z),yaw);
            float w=width/count,h=8-low,y=low+h*.5f;
            Part(0,y,.024f,width,h,.064f,Ink);
            for(int i=0;i<count;i++){
                float u=(i+.5f)*w-width*.5f;
                Part(u,y,.079f,w-.065f,h-.084f,.091f,Navy,.043f);
                Part(u,5.066f,.13f,w-.236f,3.821f,.074f,Steel,.09f);
                Part(u,5.066f,.177f,w-.429f,3.58f,.049f,0x222936,.079f);
                Part(u,6.884f,.194f,w-.372f,.048f,.044f,Gilt);
                if(low==0){
                    Part(u,1.491f,.138f,w-.17f,2.364f,.077f,Edge,.103f);
                    Part(u,1.521f,.18f,w-.253f,2.193f,.04f,0x424858,.08f);
                    Part(u,.181f,.121f,w-.03f,.283f,.187f,Steel);
                    Part(u,2.823f,.139f,w-.043f,.174f,.12f,Claret);
                }
                Part(u,7.54f,.146f,w-.05f,.323f,.137f,Claret);
            }
        }
        Span(-16.25f,75,90,18,0,8);
        Span(-29.75f,70,-90,8,0,4);Span(-29.75f,80,-90,8,0,4);
        Span(-29.75f,75,-90,2,3,1);
        Span(-25.5f,83.75f,0,9,0,4);Span(-16.5f,83.75f,0,1,0,1);
        Span(-19,83.75f,0,4,3,2);
        Span(-27.5f,66.25f,180,5,0,2);Span(-18.5f,66.25f,180,5,0,2);
        Span(-23,66.25f,180,4,3,2);
        At(new Vector3(-23,0,75),0);
        Part(0,7.975f,0,13.5f,.069f,17.5f,Ink);
        for(int i=-3;i<=3;i++){
            float z=i*2.38f;
            Part(0,7.815f,z,13.41f,.219f,.346f,Steel);
            Part(0,7.69f,z,13.41f,.076f,.49f,Navy);
            foreach(int k in new[]{-1,1}){
                Part(k*4.27f,7.591f,z,2.477f,.182f,.327f,Ink);
                Part(k*4.27f,7.49f,z,2.267f,.043f,.166f,k==1?0xffd397:0x99b8cf,glow:true);
            }
        }
    }
}

public partial class GroundWalk
{
    internal bool oathReady;
    bool loyaltyEncounter;
    bool ReadingOath(){
        if(!oathReady)return false;
        var delta=new Vector3(-16.561f,1.356f,75)-eye.transform.position;
        return delta.magnitude<2.68f && Vector3.Dot(eye.transform.forward,delta.normalized)>.925f &&
            !Physics.Raycast(eye.transform.position,delta.normalized,delta.magnitude-.04f,PortPlayer.WorldMask,QueryTriggerInteraction.Ignore);
    }
    void TickLoyalty(Vector3 pos){
        if(!oathReady || loyaltyEncounter || !shutterPowered || !yellowTaken || StewardLine!=null)return;
        if(pos.x<=-30 || pos.x>=-16 || pos.z<=66 || pos.z>=84)return;
        loyaltyEncounter=true;
        SpawnVisitor(-28.64f,.12f,70,false);
        SpawnVisitor(-25.22f,.12f,82.63f,false);
    }
}
