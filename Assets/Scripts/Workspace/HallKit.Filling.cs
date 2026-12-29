using UnityEngine;

internal sealed partial class HallKit
{
    // X follows the rollers' feed direction. Build at the origin before placing the module.
    void FillingLines(Transform art){
        var group=GameObject.Find("Donanım");
        var shader=Resources.Load<Shader>("PurifierGlass");
        if(!group || !shader)return;
        var glass=new Material(shader);
        assets.Add(glass);
        foreach(Transform block in group.transform){
            var p=block.position;
            if(p.x!=28 || (p.z!=66 && p.z!=77) || block.localScale!=new Vector3(1.3f,.8f,3))continue;
            var root=new GameObject("M12 • Öz dolum bandı").transform;
            root.SetParent(art,false);
            ConveyorFrame();
            FillingHead();
            for(int i=-1;i<=1;i++)Canister(root,glass,i);
            Flush("M12 • Şasi, rulolar ve dolum kafası",root);
            root.SetPositionAndRotation(new Vector3(p.x,0,p.z),Quaternion.Euler(0,-90,0));
            // Retain the original low cover collider and the routes on both sides.
            block.GetComponent<Renderer>().forceRenderingOff=true;
        }
    }

    void ConveyorFrame(){
        At(Vector3.zero,0);
        Part(0,.399f,0,2.79f,.21f,1.025f,Navy,.065f);
        Part(0,.56f,0,2.9f,.15f,1.01f,Ink);
        for(int i=-10;i<=10;i++){
            float x=i*.136f;
            float r=Mathf.Abs(i)==10?.097f:.062f;
            float y=.8f-r;
            Tube(new Vector3(x,y,-.526f),new Vector3(x,y,.526f),r,i%3==0?Grey:Edge);
        }
        for(int s=-1;s<=1;s+=2){
            At(Vector3.zero,s==1?0:180);
            Part(0,.63f,.547f,3,.392f,.118f,Ink,.107f);
            Part(0,.63f,.604f,2.98f,.331f,.035f,Steel,.089f);
            Part(0,.615f,.63f,.802f,.295f,.043f,Navy,.04f);
            Part(0,.618f,.658f,.61f,.21f,.032f,Steel,.034f);
            for(int k=-1;k<=1;k+=2){
                float x=k*1.189f;
                Part(x,.054f,.484f,.264f,.072f,.264f,Edge,.018f);
                Part(x,.242f,.482f,.142f,.361f,.15f,Steel,.019f);
                Part(x,.138f,.491f,.159f,.062f,.167f,Navy);
                Part(k*.943f,.643f,.618f,1.107f,.397f,.098f,White,.087f);
                Part(k*1.125f,.646f,.672f,.04f,.37f,.018f,Grey);
                Part(k*1.335f,.655f,.682f,.245f,.245f,.05f,Steel,sides:12);
                Part(k*1.335f,.655f,.719f,.164f,.164f,.032f,Ink,sides:12);
                Bolt(k*1.335f,.655f,.744f,.061f);
                Part(k*.443f,.629f,.674f,.086f,.386f,.081f,Navy,.018f);
                Part(k*.443f,.646f,.724f,.034f,.153f,.023f,Honey,glow:true);
                for(int b=-1;b<=1;b+=2){
                    Bolt(k*.573f,.643f+b*.117f,.679f,.022f);
                    Bolt(k*1.018f,.643f+b*.117f,.679f,.022f);
                    Bolt(k*.242f,.619f+b*.063f,.685f,.015f);
                }
            }
            for(int j=0;j<8;j++){
                float a=j*Mathf.PI/8,b=(j+1)*Mathf.PI/8;
                Vector3 Cable(float t)=>new Vector3(s*(.761f+.245f*Mathf.Cos(t)),.419f-.196f*Mathf.Sin(t),-s*.523f);
                Tube(Cable(a),Cable(b),.019f,Ink);
            }
        }
    }

    void FillingHead(){
        At(Vector3.zero,90);
        Part(-.551f,1.204f,0,.145f,.902f,.152f,Steel,.029f);
        Part(-.551f,1.274f,.084f,.094f,.542f,.034f,White,.018f);
        Part(-.551f,.93f,0,.212f,.25f,.227f,Grey,.046f);
        Bolt(-.551f,.938f,.124f,.064f);
        Part(-.274f,1.612f,0,.651f,.114f,.133f,Edge,.02f);
        Part(-.274f,1.61f,.072f,.412f,.042f,.025f,Ink);
        foreach(float x in new[]{-.551f,0f}){
            Part(x,1.615f,0,.191f,.211f,.208f,White,.034f);
            Part(x,1.611f,.114f,.128f,.128f,.046f,Navy,sides:12);
            Part(x,1.611f,.141f,.101f,.101f,.019f,Grey,sides:12);
            Beam(x,1.611f,x+.027f,1.641f,.157f,.012f,.013f,Ink);
        }
        Tube(Vector3.up*1.467f,Vector3.up*1.525f,.052f,Brass);
        Tube(Vector3.up*1.399f,Vector3.up*1.467f,.026f,Edge);
        for(int j=0;j<10;j++){
            Vector3 Hose(float angle)=>new Vector3(0,1.66f+.183f*Mathf.Sin(angle),.15f+.15f*Mathf.Cos(angle));
            Tube(Hose(j*Mathf.PI/10),Hose((j+1)*Mathf.PI/10),.027f,Steel);
        }
    }

    void Canister(Transform parent,Material glass,int index){
        float x=index*.884f;
        At(new Vector3(x,0,0),0,90);
        void Ring(float y,float r,float h,int color,bool lit=false){
            Part(0,0,y,r*2,r*2,h,color,glow:lit,sides:16);
        }
        Ring(.832f,.188f,.067f,Navy);
        Ring(.834f,.194f,.039f,Edge);
        Ring(.867f,.173f,.018f,Steel);
        Ring(1.273f,.19f,.078f,Navy);
        Ring(1.28f,.195f,.047f,Edge);
        Ring(1.31f,.16f,.018f,Grey);
        Ring(1.327f,.067f,.027f,Steel);
        float amount=index<0?0:index==0?.48f:.89f;
        const float bottom=.871f,height=.371f;
        if(amount>0){
            Ring(bottom+height*amount*.5f,.15f,height*amount,0xb3691e,true);
            Ring(bottom+height*amount,.166f,.008f,0xffcf65,true);
        }
        var jar=new GameObject("M12 • Hazne").transform;
        jar.SetParent(parent,false);
        float scale=height/2.04f;
        jar.localPosition=new Vector3(x,bottom-.68f*scale,0);
        jar.localScale=new Vector3(.173f,scale,.173f);
        TankWindow(false,glass,jar,amount==0?0:.68f+amount*2.04f);
    }
}

internal sealed partial class HallKit
{
    void WorkerLocker(GroundWalk walk,Transform art){
        var basePoint=new Vector3(22.32f,0,65);
        At(basePoint,-90);
        Part(0,1.15f,0,1.36f,2.3f,.125f,Navy,.047f);
        Part(0,.31f,.23f,1.36f,.61f,.49f,Steel,.044f);
        Part(0,.34f,.493f,1.13f,.41f,.061f,Grey,.024f);
        for(int i=-4;i<=4;i++)Part(i*.1f,.327f,.534f,.056f,.174f,.026f,Ink);
        Part(0,.64f,.255f,1.26f,.063f,.49f,Edge);
        Part(0,2.27f,.22f,1.38f,.14f,.553f,White,.037f);
        Part(0,2.187f,.418f,.68f,.022f,.071f,Ice,glow:true);
        for(int s=-1;s<=1;s+=2){
            Part(s*.625f,1.433f,.22f,.112f,1.661f,.531f,Steel,.028f);
            Part(s*.625f,1.433f,.5f,.104f,1.641f,.055f,White,.028f);
            Bolt(s*.625f,2.129f,.538f,.024f);
            Bolt(s*.625f,.719f,.538f,.024f);
            Part(-.646f,1.421f+s*.553f,.566f,.098f,.168f,.112f,Edge,.022f);
        }
        var frame=Flush("S17 • İşçi dolabı",art);
        walk.lockerBody=frame.gameObject.AddComponent<BoxCollider>();
        walk.lockerBody.center=basePoint+new Vector3(.24f,1.17f,0);
        walk.lockerBody.size=new Vector3(.59f,2.34f,1.36f);
        // Hinge on the south jamb. Keep the northern approach to the winch clear.
        At(Vector3.zero,0);
        Part(0,0,0,1.19f,1.59f,.065f,White,.044f);
        Part(0,0,.041f,1.095f,1.488f,.042f,Steel,.028f);
        Part(0,0,.072f,.96f,1.367f,.023f,Navy,.04f);
        for(int s=-1;s<=1;s+=2){
            for(int j=-2;j<=2;j++)Part(0,s*.507f+j*.059f,.096f,.69f,.034f,.033f,Edge);
            Part(-.49f,s*.31f,.113f,.089f,.126f,.091f,Steel);
        }
        var lid=Flush("S17 • Açık kapak",art);
        var yaw=Quaternion.Euler(0,22,0);
        lid.transform.SetPositionAndRotation(basePoint+new Vector3(.56f,1.425f,-.64f)+yaw*Vector3.right*.59f,yaw*Quaternion.Euler(0,180,0));
        lid.gameObject.AddComponent<BoxCollider>().size=new Vector3(1.19f,1.59f,.14f);
    }
}

public sealed partial class RouteArt
{
    void LockerInterior(){
        var inside=Plane("S17 • Rozet ve muska",Resources.Load<Texture2D>("S17"),
            new Vector3(22.405f,0,65),-90,1,1);
        var mesh=new Mesh{name="S17 • Arka panel ve raf"};
        assets.Add(mesh);
        var v=new System.Collections.Generic.List<Vector3>();
        var uv=new System.Collections.Generic.List<Vector2>();
        var tris=new System.Collections.Generic.List<int>();
        void Row(float row,float y,float depth){
            int n=v.Count;
            v.Add(new Vector3(-.572f,y,-depth));v.Add(new Vector3(.572f,y,-depth));
            uv.Add(new Vector2(0,1-row/1152));uv.Add(new Vector2(1,1-row/1152));
            if(n>0)tris.AddRange(new[]{n-2,n,n+1,n-2,n+1,n-1});
        }
        Row(1152,.669f,.353f);
        Row(1017,.842f,.353f);
        Row(937,.856f,0);
        Row(0,2.205f,0);
        mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);
        inside.GetComponent<MeshFilter>().sharedMesh=mesh;
    }
}

public partial class GroundWalk
{
    internal BoxCollider lockerBody;
    bool AtLockerNote(){
        if(!lockerBody || eye.transform.position.x<22.86f)return false;
        var ray=new Vector3(22.62f,.911f,64.766f)-eye.transform.position;
        if(ray.sqrMagnitude>6.25f || Vector3.Dot(ray.normalized,eye.transform.forward)<.943f)return false;
        return Physics.Raycast(eye.transform.position,ray.normalized,out var hit,ray.magnitude,
            Hegemony.Port.PortPlayer.WorldMask,QueryTriggerInteraction.Ignore) && hit.collider==lockerBody;
    }
}
