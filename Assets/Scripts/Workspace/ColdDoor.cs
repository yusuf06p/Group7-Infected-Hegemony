using System.Collections.Generic;
using UnityEngine;

internal static partial class PaintedGate
{
    public static bool Freezer(Transform door,Transform art,List<Object> owned){
        var table=Resources.Load<TextAsset>("Gates/M11");
        var tex=Resources.Load<Texture2D>("Gates/GateM11");
        var shader=Resources.Load<Shader>("Gates/PaintedGate");
        if(!table || !tex || !shader)return false;
        var mat=new Material(shader){mainTexture=tex};
        owned.Add(mat);
        foreach(var old in door.GetComponentsInChildren<Renderer>(true))old.forceRenderingOff=true;
        var leaf=new Sheet{scale=.00345f,cold=true};
        var frame=new Sheet{scale=.00345f,cold=true};
        for(int s=-1;s<=1;s+=2){
            leaf.origin=frame.origin=door.position-Vector3.up*1.5f;
            leaf.front=frame.front=Vector3.forward*s;
            leaf.right=frame.right=Vector3.left*s;
            leaf.level=frame.level=s==1?.91f:.73f;
            leaf.Relief(table.text,'L',0);
            if(s==1)frame.Relief(table.text,'F',.28f);
        }
        Bake("M11 • Buzlu ray ve kasa",frame,mat,art,owned);
        Bake("M11 • İzole kanat",leaf,mat,door,owned);
        return true;
    }
}

internal sealed partial class HallKit
{
    internal void ColdDoor(GroundWalk walk,BoxCollider box,Transform art){
        var door=box.transform;
        if(!PaintedGate.Freezer(door,art,assets))return;
        walk.coldDoor=door;
        var foot=door.position-Vector3.up*1.5f;
        walk.coldStart=door.position;
        // A deep receiver replaces the illustrated chain on both faces.
        for(int side=0;side<2;side++){
            At(foot,side*180);
            Part(0,1.523f,.133f,1.57f,.373f,.034f,Ink,.02f);
            Part(0,1.523f,.16f,1.52f,.289f,.042f,Navy,.038f);
            Part(0,1.523f,.189f,1.36f,.14f,.039f,Steel,.027f);
            for(int s=-1;s<=1;s+=2){
                Part(s*.335f,1.523f,.214f,.051f,.26f,.049f,Edge,.009f);
                Part(s*.755f,1.61f,.199f,.113f,.156f,.067f,Steel,.023f);
                Bolt(s*.755f,1.61f,.233f,.044f);
            }
            Part(0,1.523f,.213f,.31f,.262f,.056f,Steel,.044f);
            Part(0,1.587f,.247f,.093f,.022f,.014f,Ice,glow:true);
        }
        Flush("M11 • Kilit yatağı",door);
        At(foot,0);
        Part(1.07f,3.145f,.457f,4.54f,.163f,.162f,Navy);
        Part(1.07f,3.145f,.55f,4.54f,.058f,.043f,Edge);
        for(int j=-1;j<=3;j++)Part(j,3.15f,.35f,.135f,.305f,.32f,Steel,.026f);
        Flush("M11 • İç sürgü rayı",art);
        // The link pivots are unscaled siblings of the moving mesh.
        for(int i=-7;i<=7;i++){
            const int n=12;
            Vector3 Rim(int j){
                float a=j*2*Mathf.PI/n;
                return new Vector3(.079f*Mathf.Cos(a),.043f*Mathf.Sin(a),0);
            }
            for(int j=0;j<n;j++)Tube(Rim(j),Rim(j+1),.014f,j<6?Grey:Edge);
            var link=Flush("M11 • Halka",art).transform;
            walk.links[i+7]=link;
            link.position=walk.ChainPoint(i);
            link.rotation=walk.ChainAngle(i,Mathf.Atan(.48f*i/7)*Mathf.Rad2Deg);
        }
        for(int i=0;i<10;i++){
            At(Vector3.zero,0);
            Part(0,0,0,.032f+(i%3)*.013f,.082f,.039f,0xb7dfea,sides:5);
            var chip=Flush("M11 • Kırağı",art).transform;
            chip.gameObject.SetActive(false);
            walk.chips[i]=chip;
        }
        var haze=new GameObject("M11 • Soğuk hava",typeof(MeshFilter),typeof(MeshRenderer));
        haze.transform.SetParent(art,false);
        haze.transform.position=foot+new Vector3(0,.213f,.312f);
        haze.transform.localScale=new Vector3(2.31f,.47f,1);
        haze.GetComponent<MeshFilter>().sharedMesh=Hegemony.Port.PortFX.Quad;
        walk.coldMist=new Material(Resources.Load<Shader>("RouteDisplay"));
        assets.Add(walk.coldMist);
        walk.coldMist.SetFloat("_Mode",19);
        haze.GetComponent<MeshRenderer>().sharedMaterial=walk.coldMist;
        walk.mistPlane=haze.transform;
    }
}

public partial class GroundWalk
{
    internal Transform coldDoor,mistPlane;
    internal Material coldMist;
    internal Vector3 coldStart;
    internal readonly Transform[] links=new Transform[15],chips=new Transform[10];
    bool chainBroken;
    float coldTime;
    internal Vector3 ChainPoint(int i){
        float q=i/7f;
        return coldStart+new Vector3(.748f*q,-.064f+.177f*q*q,.307f);
    }
    internal Quaternion ChainAngle(int i,float angle){
        return Quaternion.Euler(0,0,angle)*Quaternion.Euler(i%2==0?0:66,0,0);
    }
    public bool HitChain(Collider surface,Vector3 hit){
        if(chainBroken || !coldDoor || !surface || surface.transform!=coldDoor)return false;
        float q=(hit.x-coldStart.x)/.748f;
        if(Mathf.Abs(q)>1.07f || Mathf.Abs(hit.y-coldStart.y+.064f-.177f*q*q)>.115f)return false;
        chainBroken=true;
        Cue(chainSnap,hit,.95f);
        foreach(var chip in chips)chip.gameObject.SetActive(true);
        return true;
    }
    void TickColdDoor(float dt){
        TickColdRoom(dt);
        if(!chainBroken || coldTime>=3.6f)return;
        float prev=coldTime,t=coldTime=Mathf.Min(3.6f,coldTime+dt);
        if(prev<.42f && t>=.42f)Cue(doorBash,coldStart,.7f);
        if(prev<.57f && t>=.57f)Cue(chainDrop,ChainPoint(0)-Vector3.up*1.4f,.75f);
        if(prev<1.98f && t>=1.98f)Cue(doorBash,coldDoor.position,.6f);
        float inward=Mathf.SmoothStep(0,.64f,(t-.42f)/.44f);
        float slide=Mathf.SmoothStep(0,2.17f,(t-.86f)/1.12f);
        Vector3 offset=new Vector3(slide,0,-inward);
        coldDoor.position=coldStart+offset;
        // The centre link drops free. The two tails swing from the side lugs.
        float drop=Mathf.Min(t,.535f);
        links[7].position=ChainPoint(0)+new Vector3(.29f*drop,-4.905f*drop*drop,.73f*drop);
        links[7].rotation=Quaternion.Euler(90*drop/.535f,270*drop,0);
        for(int s=-1;s<=1;s+=2){
            Vector3 anchor=ChainPoint(s*7)+offset;
            for(int j=0;j<7;j++){
                int i=(7-j)*s;
                float age=Mathf.Max(0,t-j*.012f);
                float swing=1-Mathf.Exp(-3.8f*age)*Mathf.Cos(7*age);
                float angle=Mathf.LerpUnclamped(Mathf.Atan(.48f*i/7)*Mathf.Rad2Deg,s*90,swing);
                links[i+7].SetPositionAndRotation(anchor,ChainAngle(i,angle));
                anchor+=Quaternion.Euler(0,0,angle)*Vector3.left*(s*.108f);
            }
        }
        for(int i=0;i<chips.Length;i++){
            float age=Mathf.Max(0,t-.38f-i*.031f);
            if(age>.79f){chips[i].gameObject.SetActive(false);continue;}
            chips[i].position=coldStart+new Vector3((i-4.5f)*.175f,1.46f-4.65f*age*age,.45f+age*(.24f+i*.08f));
            chips[i].rotation=Quaternion.Euler(0,i*55,age*(i+2)*66);
        }
        float mist=Mathf.Clamp01((t-.83f)/2.77f);
        coldMist.SetFloat("_Linked",Mathf.Sin(Mathf.PI*mist));
        mistPlane.position=coldStart+new Vector3(0,-1.28f,.32f+mist*1.6f);
        if(t>=3.6f)mistPlane.gameObject.SetActive(false);
    }
}
