using UnityEngine;
using Hegemony.Port;
using System.Collections.Generic;

public partial class GroundWalk
{
    enum Outside { Boot,Hatch,Crater,Gate,Guard,Power,Log,Turrets,Relay,Transmission,Unlock,Opening,ApproachSeal,RaiseSeal,Done }
    Outside outside=Outside.Done;
    public bool Starting => outside==Outside.Boot;
    public bool InPod => Starting || outside==Outside.Hatch;
    public bool GuardLog { get; private set; }
    public bool LeavingPod => outside==Outside.Crater && !drewPistol;
    bool drewPistol,replyReceived;
    float reportAge;
    AudioSource consoleSound,wakeScore,horizonScore,holdScore;
    float scoreBlend=-1;
    bool scoreComplete;
    AudioClip sendSignal,receiveSignal;
    void InitPodAudio(){
        AudioSource Track(string clip,float volume){
            var source=Loop(clip);
            source.loop=false;source.volume=volume;
            return source;
        }
        consoleSound=Track("PodConsoleHard",.57f);
        wakeScore=Track("RuinedWake",.32f);
        holdScore=Loop("PodHold");
        horizonScore=Loop("RuinedOutsideLoop");
        sendSignal=Resources.Load<AudioClip>("Port/snd/UplinkTX");
        receiveSignal=Resources.Load<AudioClip>("Port/snd/UplinkRX");
        consoleSound.Play();wakeScore.Play();
    }
    bool podAudioPaused;
    void SyncPodAudio(){
        if(!consoleSound)return;
        bool pause=Cursor.lockState!=CursorLockMode.Locked || Time.timeScale==0;
        if(pause!=podAudioPaused){
            podAudioPaused=pause;
            foreach(var track in new[]{consoleSound,wakeScore,holdScore,horizonScore}){
                if(pause)track.Pause();else track.UnPause();
            }
        }
        if(pause)return;
        float dt=Time.unscaledDeltaTime;
        if(scoreComplete){
            if(!horizonScore.isPlaying)return;
            float progress=Mathf.InverseLerp(-8,-2,transform.position.z);
            float indoor=phase>=Stage.Sealed && phase<=Stage.Leap ? .043f : .085f;
            float target=phase==Stage.Approach?Mathf.SmoothStep(.33f,indoor,progress):indoor;
            horizonScore.volume=Mathf.MoveTowards(horizonScore.volume,target,dt*.16f);
            return;
        }
        if(scoreBlend<0){
            if(BootTime<16)return;
            if(!holdScore.isPlaying)holdScore.Play();
            float k=Mathf.Min(1,holdScore.volume/.30f+dt*(Starting?.24f:1.5f));
            holdScore.volume=.30f*k;
            wakeScore.volume=.32f*Mathf.Sqrt(1-k*k);
            return;
        }
        // Let the new score clear its quiet attack before fading the capsule bed.
        scoreBlend+=dt;
        horizonScore.volume=.33f*Mathf.SmoothStep(0,1,scoreBlend/.85f);
        float blend=1-Mathf.SmoothStep(0,1,(scoreBlend-.7f)/2.65f);
        wakeScore.volume=oldWake*blend;
        holdScore.volume=oldHold*blend;
        if(blend<=0){
            wakeScore.Stop();holdScore.Stop();scoreComplete=true;
        }
    }
    float oldWake,oldHold;
    public float BootTime {get;private set;}
    float lift,sealAge,launch=-1;
    Transform hatch,entry,gun,well,power,console,scanner,switchBox,beacon;
    Vector3 hatchStart,doorStart;
    Transform yard;
    readonly Dictionary<int,Material> surfaces=new Dictionary<int,Material>();
    const int Ash=0x78808b,Rock=0x34364b,Iron=0x526073,Black=0x202735,Orange=0xffb432,Blue=0x59d6ff,Green=0x64ffba;
    readonly Dictionary<string,Texture2D> yardTextures=new Dictionary<string,Texture2D>();
    Texture2D SurfaceTexture(string file){
        if(yardTextures.TryGetValue(file,out var texture))return texture;
        texture=Resources.Load<Texture2D>("YardKit/"+file);
        if(texture){texture.filterMode=FilterMode.Point;texture.wrapMode=TextureWrapMode.Repeat;}
        yardTextures[file]=texture;
        return texture;
    }
    Material FinishYard(int rgb,int kind){
        int key=(kind<<24)|rgb;
        if(surfaces.TryGetValue(key,out var mat))return mat;
        mat=new Material(Resources.Load<Shader>("VeyraYard"));
        mat.color=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        mat.SetFloat("_Kind",kind);
        if(kind!=3){
            var sheet=SurfaceTexture("grain");
            if(sheet){
                mat.SetTexture("_Sheet",sheet);
                mat.SetFloat("_Detail",kind==0?.28f:kind==1?.67f:.49f);
            }
        }
        surfaces.Add(key,mat);return mat;
    }
    Transform Block(string label,float x,float y,float z,float w,float h,float d,int col,int kind=2,bool solid=true){
        var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
        o.name=label;o.transform.SetParent(yard,false);
        o.transform.position=new Vector3(x,y,z);o.transform.localScale=new Vector3(w,h,d);
        o.GetComponent<Renderer>().sharedMaterial=FinishYard(col,kind);
        o.GetComponent<Collider>().enabled=solid;
        return o.transform;
    }
    void StartYard(){
        foreach(var d in doors)if(d.name=="Giriş")entry=d.transform;
        if(!entry)return;
        doorStart=entry.position;
        yard=new GameObject("Veyra • Dış saha").transform;
        foreach(var root in gameObject.scene.GetRootGameObjects()){
            if(root.name=="Duvarlar")foreach(Transform b in root.transform){
                if(b.position.z== -32 && b.localScale.x==32 && b.localScale.y==2)b.gameObject.SetActive(false);
                if(b.position.z<=-8 && b.TryGetComponent<Renderer>(out var face))
                    face.sharedMaterial=FinishYard(Iron,2);
            }
            if(root.name.StartsWith("R00 "))foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){
                r.sharedMaterial=FinishYard(r.name=="Zemin"?Ash:r.transform.localScale.x>1.5f && r.transform.position.y>5 && r.transform.localScale.z<.2f?0xb22029:Iron,r.name=="Zemin"?1:2);
            }
        }
        entry.GetComponent<Renderer>().sharedMaterial=FinishYard(Iron,2);
        Block("Pist",0,-.22f,-43,36,.44f,22,Ash,1);
        Block("Çarpma alanı",0,-2.22f,-70,36,.44f,16,Ash,1);
        var incline=Block("Kırık pist",0,-1.22f,-58,36,.44f,8.3f,Ash,1);
        incline.localRotation=Quaternion.Euler(-14.036f,0,0);
        var rand=new System.Random(3161);
        foreach(int side in new[]{-1,1}){
            Block("Vadi sınırı",side*17.9f,2,-55,.6f,10,47,Rock,0);
            Block("Tesis cephesi",side*22,9,-6,32,18,4,Ash,1);
            for(int i=0;i<15;i++){
                float z=-30-i*3.6f;
                var rock=Block("Bazalt",side*(16+rand.Next(4)),0,z,rand.Next(4,8),rand.Next(10,24),5,Rock,0);
                rock.rotation=Quaternion.Euler(rand.Next(-12,13),rand.Next(45),side*rand.Next(-18,18));
            }
            for(int i=0;i<6;i++){
                var slab=Block("Krater dudağı",-4+side*(5.6f+rand.Next(3)),-1.7f,-73+i*3,4,2,4,Rock,0);
                slab.rotation=Quaternion.Euler(rand.Next(-20,20),rand.Next(80),side*24);
                Block("İstila",slab.position.x-side*1.92f,-.47f,slab.position.z,.19f,1.12f,1.3f,0x83439e,0,false).rotation=slab.rotation;
            }
            for(int j=0;j<5;j++)Block("Cephe payandası",side*(6+j*5),9,-8.6f,1.25f,19,1.75f,Iron);
            Block("Kapı rayı",side*4.35f,3,-8.5f,.72f,6,1.2f,Black);
            Block("İkaz",side*4.35f,5.4f,-9.13f,.26f,.6f,.08f,Orange,3,false);
            for(int j=0;j<4;j++)Block("Karantina hattı",side*8,.69f,-29+j*5,1.5f,1.4f,2,Ash,1);
        }
        Block("Üst geçit",0,12.6f,-6,12,13,4,Ash,1);
        Block("Fener",-11,23,7,5,46,6,Black);
        Block("Sönük röle",-11,43,7,8,3,9,Iron);
        Block("Krater sınırı",0,2,-78,37,12,1,Rock,0);
        for(int j=0;j<7;j++)Block("Enkaz",-13+j*4,-1.4f,-76,4,rand.Next(4,10),3,Iron).Rotate(0,0,rand.Next(-30,30));
        Block("Öz borusu",-10,.44f,-51,9,.74f,.78f,Iron);
        Block("Kırık bağlantı",-5.55f,.44f,-51,.32f,.92f,.94f,Black);
        well=Block("Öz sızıntısı",-4,.022f,-51,3.2f,.032f,1.2f,Orange,3,false);
        Block("Öz akışı",-5.3f,.29f,-51,.22f,.54f,.23f,Orange,3,false).SetParent(well,true);
        for(int j=0;j<12;j++)Block("Damlacık",-5+rand.Next(28)*.1f,.026f,-51+rand.Next(-10,11)*.1f,.36f,.034f,.24f,Orange,3,false).SetParent(well,true);
        BuildBattlefield();
        BuildPost();
        BuildPod();
        // The second leaf sits directly behind the emergency shutter.
        closed=doorStart+new Vector3(-.24f,-.75f,.96f);
        seal.position=closed;
        seal.GetComponent<Renderer>().sharedMaterial=FinishYard(Black,2);
        var zone=FindAnyObjectByType<DeconZone>();
        if(zone)foreach(Transform part in zone.structure)
            if(part.name=="Dezenfeksiyon 10" || part==zone.arches[0].transform)
                part.position+=new Vector3(1,0,-6);
        PortGame.CorridorMinZ=-6.65f;
        Block("Karantina • Eşik",closed.x,5.26f,-7.07f,8.6f,1.48f,.52f,Black);
        Block("Karantina • Tavan",-1,4.76f,-4,11,.44f,8,Black);
        Block("Karantina • Döşeme",-1,-.086f,-4,10,.2f,8,Iron,1,false);
        foreach(int side in new[]{-1,1}){
            Block("Mühür rayı",closed.x+3.96f*side,2.25f,closed.z,.38f,4.5f,.91f,Iron);
            var wall=Block("Karantina • Bağlantı",-1+4.27f*side,2.31f,-4,.53f,4.64f,8.36f,Black);
            wall.rotation=Quaternion.Euler(0,-14.036f,0);
        }

        ModelYard();
        player.owned[2]=false;player.ammo[2]=0;player.currentHealth=50;
        player.ChangeState(PortPlayer.State.PISTOL);
        Warp(new Vector3(-4,-1.06f,-70));transform.rotation=Quaternion.identity;
        outside=Outside.Boot;
        HelmetHud.SetObjectiveSilent("");
        OpenMenu(true);
        Physics.SyncTransforms();
    }
    readonly List<Mesh> yardMeshes=new List<Mesh>();
    void ModelYard(){
        const int steel=0x647b92,trim=0x344659,iron=0x273448,shadow=0x101c29,
            rust=0x984535, stripe=0xdb9639,lamp=0xffba51, cold=0x79cce7;
        var verts=new List<Vector3>();var tint=new List<Color32>();var triangles=new List<int>();
        var model=new Material(FinishYard(Iron,2));
        model.SetFloat("_Model",1);model.SetFloat("_Detail",.42f);
        surfaces[-501]=model;
        void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int color){
            int n=verts.Count;
            verts.Add(a);verts.Add(b);verts.Add(c);verts.Add(d);
            Color32 value=new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,
                (byte)(color==lamp || color==cold?80:255));
            for(int j=0;j<4;j++)tint.Add(value);
            triangles.Add(n);triangles.Add(n+1);triangles.Add(n+2);
            triangles.Add(n);triangles.Add(n+2);triangles.Add(n+3);
        }
        void Bake(string label,Transform parent){
            var mesh=new Mesh{name=label,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.SetVertices(verts);mesh.SetColors(tint);mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();yardMeshes.Add(mesh);
            var go=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial=model;
            go.transform.SetParent(parent,true);
            verts.Clear();triangles.Clear();tint.Clear();
        }
        // Chamfered plate with separate edge faces.
        void Plate(float x,float y,float z,float w,float h,float depth,float cut,int col,float yaw=0){
            float a=w*.5f,b=h*.5f,c=Mathf.Min(cut,Mathf.Min(a,b)*.94f);
            var center=new Vector3(x,y,z);
            var rot=Quaternion.Euler(0,yaw,0);
            Vector3 P(float u,float v)=>center+rot*new Vector3(u,v,-depth*.5f);
            var p=new[]{P(-a+c,-b),P(-a,-b+c),P(-a,b-c),P(-a+c,b),P(a-c,b),P(a,b-c),P(a,-b+c),P(a-c,-b)};
            Vector3 dz=rot*Vector3.forward*depth;
            for(int i=0;i<8;i++){
                Vector3 u=p[i],v=p[(i+1)%8];
                Face(u,u+dz,v+dz,v,col);
            }
            for(int i=1;i<7;i+=2){
                Face(p[0],p[i],p[i+1],p[i+2],col);
                Face(p[i+2]+dz,p[i+1]+dz,p[i]+dz,p[0]+dz,col);
            }
        }
        void Tube(Vector3 a,Vector3 b,float radius,int col,int sides=10){
            Vector3 axis=(b-a).normalized;
            Vector3 u=Vector3.Cross(axis,Mathf.Abs(axis.y)>.96f?Vector3.right:Vector3.up).normalized*radius;
            Vector3 v=Vector3.Cross(axis,u);
            Vector3 prev=u;
            for(int i=1;i<=sides;i++){
                float t=i*2*Mathf.PI/sides;
                Vector3 next=u*Mathf.Cos(t)+v*Mathf.Sin(t);
                Face(a+prev,a+next,b+next,b+prev,col);
                if(i%2==0){
                    float m=(i-2)*2*Mathf.PI/sides;
                    Vector3 first=u*Mathf.Cos(m)+v*Mathf.Sin(m);
                    Face(a,a+next,a+prev,a+first,col);
                    Face(b,b+first,b+prev,b+next,col);
                }
                prev=next;
            }
        }
        void Cable(Vector3 from,Vector3 to,float sag,float radius){
            Vector3 last=from;
            for(int j=1;j<=12;j++){
                float k=j/12f;
                var point=Vector3.Lerp(from,to,k)-Vector3.up*(4*k*(1-k)*sag);
                Tube(last,point,radius,shadow,6);
                last=point;
            }
        }
        foreach(int side in new[]{-1,1}){
            // Hydraulic door jambs; leave the electrical socket and indicator exposed.
            float x=side*5.31f;
            Plate(x,3,-8.65f,1.25f,6,1.11f,.21f,iron);
            Plate(x,3.08f,-9.24f,.94f,4.72f,.12f,.14f,shadow);
            Tube(new Vector3(x,.43f,-9.36f),new Vector3(x,5.68f,-9.36f),.19f,steel,12);
            Tube(new Vector3(x,.52f,-9.36f),new Vector3(x,2.46f,-9.36f),.34f,trim,12);
            foreach(float y in new[]{.65f,2.36f,4.78f,5.4f})
                Tube(new Vector3(x,y,-9.36f),new Vector3(x,y+.13f,-9.36f),.39f,y>4?trim:rust,12);
            Plate(x,.44f,-9.42f,1.53f,.86f,1.54f,.19f,trim);
            Plate(side*4.64f,6.26f,-8.86f,2.63f,1.25f,1.51f,.36f,trim);
            Plate(side*4.64f,6.28f,-9.64f,2.01f,.64f,.13f,.16f,shadow);
            for(int j=0;j<5;j++)Plate(side*(3.96f+.34f*j),6.28f,-9.73f,.21f,.25f,.07f,.04f,j==4?rust:lamp);
            for(int bay=0;bay<3;bay++){
                float bx=side*(8.5f+5*bay);
                Plate(bx,17.56f,-8.6f,5.04f,.85f,1.63f,.15f,iron);
                Plate(bx,16.99f,-9.31f,4.34f,.26f,.19f,.07f,trim);
                Plate(bx,16.92f,-9.44f,2.22f,.06f,.07f,.02f,cold);
                for(int j=0;j<2;j++){
                    float py=6.2f+j*.95f;
                    Tube(new Vector3(bx-2.43f,py,-8.74f),new Vector3(bx+2.43f,py,-8.74f),j==0?.29f:.17f,j==0?trim:rust);
                    for(int k=-1;k<=1;k++){
                        Vector3 m=new Vector3(bx+k*1.84f,py,-8.74f);
                        Tube(m-Vector3.right*.08f,m+Vector3.right*.08f,j==0?.35f:.23f,steel);
                    }
                }
                float pier=bx+side*2.48f;
                Plate(pier,2.41f,-9.16f,1.57f,4.8f,1.38f,.37f,trim);
                Plate(pier,1.36f,-9.92f,.93f,1.95f,.18f,.14f,iron);
                for(int k=0;k<6;k++)Plate(pier,.78f+k*.23f,-10.05f,.72f,.095f,.18f,.03f,shadow);
                Cable(new Vector3(bx-2.3f,10.74f,-9.24f),new Vector3(bx+2.35f,10.35f,-9.26f),1.12f,.046f);
            }
            // Tower service conduits and roof handrails.
            float z=-41+4.46f*side;
            Tube(new Vector3(7.7f,5.56f,z),new Vector3(15.28f,5.56f,z),.052f,steel,8);
            for(int j=0;j<=4;j++){
                float tx=7.7f+1.89f*j;
                Tube(new Vector3(tx,4.61f,z),new Vector3(tx,5.58f,z),.05f,trim,8);
            }
            for(int j=0;j<2;j++){
                float tx=13.64f+j*.48f;
                Tube(new Vector3(tx,.09f,z+.32f*side),new Vector3(tx,4.3f,z+.32f*side),.14f,trim);
                for(float y=.57f;y<4;y+=1.24f)
                    Tube(new Vector3(tx,y,z+.32f*side),new Vector3(tx,y+.14f,z+.32f*side),.185f,steel);
            }
            Plate(9.79f,7.57f,-41+side*2.21f,.37f,3.88f,.47f,.09f,iron);
            Plate(12,7.5f,-41+side*2.55f,4.55f,2.87f,.35f,.32f,trim);
            for(int j=0;j<4;j++)Plate(12,6.78f+j*.43f,-41+side*2.8f,3.86f,.22f,.39f,.05f,iron);
        }
        Plate(0,6.13f,-9,7.32f,.58f,1.58f,.11f,iron);
        Plate(0,5.93f,-9.83f,5.18f,.08f,.08f,.02f,cold);
        Plate(0,8.16f,-8.51f,10.03f,2.14f,.83f,.44f,shadow);
        Plate(0,9.33f,-8.86f,10.68f,.33f,1.68f,.13f,trim);
        // Upper gate extraction fans.
        foreach(float x in new[]{-3.45f,0,3.45f}){
            var center=new Vector3(x,13.72f,-8.33f);
            Tube(center,center-Vector3.forward*.57f,1.56f,trim,20);
            center.z-=.61f;
            Tube(center,center-Vector3.forward*.12f,1.33f,shadow,20);
            center.z-=.21f;
            for(int i=0;i<10;i++){
                float a=i*2*Mathf.PI/10;
                Vector3 radial=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
                Vector3 tangent=new Vector3(-radial.y,radial.x,0);
                Face(center+radial*.26f,center+radial*1.23f+tangent*.29f,center+radial*1.27f-tangent*.17f,center+radial*.24f-tangent*.18f,trim);
            }
            Tube(center,center-Vector3.forward*.28f,.36f,steel);
            for(int j=-2;j<=2;j++)Plate(x,13.72f+.42f*j,-9.52f,2.83f-Mathf.Abs(j)*.22f,.058f,.13f,.02f,iron);
        }
        Plate(12,9.54f,-41,5.86f,.51f,6.39f,.19f,iron);
        Tube(new Vector3(12,9.6f,-41),new Vector3(12,13.96f,-41),.094f,steel);
        for(int j=0;j<5;j++)Plate(12,11.42f+j*.49f,-41,2.66f-j*.39f,.079f,.12f,.025f,trim);
        Tube(new Vector3(12,13.94f,-41),new Vector3(12,14.26f,-41),.112f,lamp);
        Cable(new Vector3(12,11.32f,-41),new Vector3(14.8f,6.1f,-24),3.62f,.061f);
        Tube(new Vector3(14.8f,0,-24),new Vector3(14.8f,6.36f,-24),.14f,iron);
        Cable(new Vector3(14.8f,6.1f,-24),new Vector3(11,9.65f,-9.16f),1.63f,.057f);
        // Turret swivel, barrel shrouds and paired optical sensors.
        for(int i=0;i<3;i++){
            float x=-11+i*5;
            Tube(new Vector3(x,1.45f,-36),new Vector3(x,1.84f,-36),1.17f,trim,14);
            Tube(new Vector3(x,1.82f,-36),new Vector3(x,1.91f,-36),1.21f,rust,14);
            Plate(x,2.57f,-36,2.02f,.56f,1.93f,.2f,iron);
            Plate(x,2.68f,-36.96f,.72f,.29f,.32f,.07f,shadow);
            Plate(x,2.69f,-37.14f,.52f,.074f,.06f,.026f,0xa13721);
            foreach(float s in new[]{-1f,1f}){
                float tx=x+.46f*s;
                for(int j=0;j<5;j++){
                    Vector3 m=new Vector3(tx,2.16f,-37.13f-j*.35f);
                    Tube(m,m-Vector3.forward*.19f,.255f,trim);
                }
                Vector3 end=new Vector3(tx,2.16f,-38.76f);
                Tube(end,end-Vector3.forward*.37f,.28f,steel);
                Tube(end-Vector3.forward*.37f,end-Vector3.forward*.39f,.205f,shadow);
            }
        }
        Tube(new Vector3(13.22f,.95f,-39.59f),new Vector3(13.22f,1.08f,-39.59f),.42f,trim);
        Tube(new Vector3(13.22f,1.08f,-39.59f),new Vector3(13.22f,1.11f,-39.59f),.29f,cold);
        // Build each bay in its own tangent frame, including side-facing equipment.
        void Panel(string type,float x,float y,float z,float w,float h,float yaw=0){
            var rot=Quaternion.Euler(0,yaw,0);
            Vector3 At(float u,float v,float d)=>new Vector3(x,y,z)+rot*new Vector3(u*w,v*h,-d);
            float unit=Mathf.Min(1,Mathf.Min(w,h));
            void Pad(float u,float v,float d,float width,float height,float depth,int col){
                var p=At(u,v,d*unit);
                Plate(p.x,p.y,p.z,w*width,h*height,depth*unit,.11f*unit,col,yaw);
            }
            Pad(0,0,0,1,1,.13f,trim);
            Pad(0,0,.075f,.9f,.88f,.055f,shadow);
            if(type=="jbox"){
                Pad(-.22f,0,.15f,.35f,.78f,.19f,iron);
                for(int j=-1;j<=1;j++){
                    Tube(At(.17f,j*.24f,.09f*unit),At(.17f,j*.24f,.23f*unit),.104f*unit,steel);
                    Tube(At(.17f,j*.24f,.23f*unit),At(.17f,j*.24f,.25f*unit),.068f*unit,j==0?stripe:shadow);
                    Pad(-.21f,j*.2f,.25f,.18f,.05f,.03f,j==0?cold:steel);
                }
                return;
            }
            if(type=="wall_band"){
                for(int k=-1;k<=1;k++){
                    Pad(.31f*k,0,.16f,.27f,.61f,.22f,iron);
                    Pad(.31f*k,0,.28f,.19f,.12f,.04f,k==0?stripe:steel);
                }
                return;
            }
            if(type=="wall_panel"){
                Pad(-.125f,.04f,.115f,.57f,.76f,.09f,iron);
                Pad(-.12f,.25f,.17f,.43f,.25f,.07f,trim);
                Pad(-.12f,-.30f,.175f,.46f,.05f,.08f,steel);
                for(int k=0;k<2;k++){
                    float u=.25f+.10f*k;
                    Tube(At(u,-.34f,.15f*unit),At(u,.35f,.15f*unit),.067f*unit,k==0?steel:rust,8);
                }
                for(int j=-1;j<=1;j++)Pad(.3f,j*.31f,.22f,.24f,.046f,.085f,trim);
                for(int j=0;j<4;j++)Pad(-.12f,-.18f+j*.076f,.185f,.39f,.036f,.08f,shadow);
                return;
            }
            for(int k=-2;k<=2;k++)Pad(0,k*.15f,.14f,.76f,.083f,.19f,k==2?steel:iron);
        }
        foreach(int side in new[]{-1,1}){
            // Recessed bays between the original structural piers.
            for(int j=0;j<4;j++){
                float x=side*(8.5f+j*5);
                for(int k=0;k<3;k++)Panel("wall_panel",x,2.65f+k*5.35f,-8.06f,3.66f,4.82f);
                for(int k=0;k<3;k++)Panel("wall_band",x,5.22f+5.35f*k,-8.13f,3.69f,.43f);
                for(int k=0;k<5;k++)
                    Block("Panjur",x,12.3f+.34f*k,-8.31f,3.1f,.15f,.48f,Black,2,false);
                Block("İkaz / cephe",x,10.1f,-8.25f,1.4f,.11f,.13f,j%2==0?0xc34c32:0x313348,3,false);
            }
            for(int j=0;j<3;j++){
                Panel("trim",side*4.34f,2.92f+j*.82f,-9.26f,.64f,.75f);
                Panel("wall_panel",9.26f+2.19f*j,2.05f,-41+side*4.55f,2.13f,3.84f,side>0?180:0);
                Panel("wall_band",9.26f+2.19f*j,3.55f,-41+side*3.94f,2.15f,.42f,side>0?0:180);
            }
            Panel("wall_panel",7.74f,.98f,-41+side*2.9f,2.31f,1.7f,90);
            Panel("wall_panel",14.69f,2.23f,-41+side*2.68f,2.42f,3.58f,90);
            if(side==1)for(int j=0;j<3;j++)Panel("ceil_panel",9.91f,5.47f,-42.45f+j*1.45f,1.32f,1.5f,90);
            for(int j=0;j<4;j++){
                float z=-64+j*5;
                float y=Mathf.Clamp((z+54)*.25f,-2,0);
                float x=-4+side*3.55f;
                Block("Pist kenarı",x,y+.13f,z,.49f,.31f,.94f,Black,2,false);
                Block("Pist ışığı",x,y+.3f,z,.22f,.04f,.51f,j==1&&side<0?0x50372b:0xe59545,3,false);
            }
            for(int j=0;j<3;j++){
                float z=-29+j*5;
                Panel("trim",side*8,.69f,z-1.06f,1.19f,1.04f);
                Panel("jbox",side*7.18f,.72f,z,.74f,.8f,90);
            }
        }
        Panel("jbox",13.23f,1.48f,-42.26f,.84f,.94f,90);
        for(int j=0;j<3;j++){
            Panel("wall_panel",-11+5*j,.82f,-37.06f,1.89f,1.34f);
            Panel("jbox",-9.94f+5*j,.56f,-36,.48f,.54f,-90);
        }
        for(int j=0;j<3;j++){
            float z=-37.94f-j*.86f;
            Block("Sigorta kanalı",14.55f,2.83f,z,.25f,2.45f,.15f,Iron,2,false);
        }
        Block("Kablo tavası",14.36f,3.49f,-41,.36f,.28f,7.9f,Black,2,false);
        Panel("wall_band",14.12f,3.48f,-41,7.9f,.29f,90);
        Panel("wall_band",0,6.55f,-8.17f,8.3f,.6f);
        for(int i=0;i<3;i++)Panel("wall_panel",-3.8f+3.8f*i,11.7f,-8.09f,3.7f,4.6f);
        Bake("Veyra • Ağır savunma ve havalandırma",yard);
        // Recessed service drains, rim rails and recessed runway lights.
        foreach(int side in new[]{-1,1}){
            for(int j=0;j<10;j++){
                float z=-52.9f+j*2.15f,x=-4+side*3.45f;
                Plate(x,.025f,z,.77f,.046f,2.11f,.02f,shadow);
                for(int k=0;k<9;k++)
                    Plate(x,.061f,z-.9f+.223f*k,.58f,.07f,.1f,.024f,k==4 && j%2==0?lamp:trim);
                Plate(x+side*.38f,.066f,z,.1f,.11f,2.07f,.026f,iron);
            }
            for(int j=0;j<4;j++){
                float z=-29+j*5;
                Plate(8*side,1.41f,z,1.68f,.22f,2.18f,.085f,trim);
                Plate(8*side,1.53f,z,1.34f,.085f,1.82f,.035f,iron);
                if(j<3)for(int k=0;k<2;k++)
                    Cable(new Vector3(8*side,1.26f-k*.45f,z+.87f),new Vector3(8*side,1.26f-k*.45f,z+4.13f),.36f,.047f);
            }
        }
        // Faceted guard monument around the existing plaza collision core.
        Plate(0,.55f,-20,4.2f,.88f,4.17f,.2f,iron);
        Plate(0,1.02f,-20,4.39f,.18f,4.33f,.07f,trim);
        Plate(0,1.23f,-20,3.5f,.29f,3.25f,.11f,shadow);
        Plate(0,6.51f,-20,3.21f,2.72f,2.32f,.5f,trim);
        Plate(0,7.93f,-20,2.51f,.48f,2.41f,.22f,shadow);
        Plate(0,9.04f,-20,1.93f,2.18f,1.87f,.37f,trim);
        Plate(0,9.19f,-20.99f,1.76f,.51f,.32f,.19f,shadow);
        Plate(0,9.55f,-21.04f,2.1f,.32f,.57f,.12f,steel);
        Plate(0,8.60f,-21.02f,.87f,.84f,.43f,.17f,iron);
        for(int j=0;j<5;j++)Plate(0,4.9f+.47f*j,-21.18f,2.58f-.13f*j,.52f,.34f,.2f,j%2==0?iron:trim);
        foreach(int side in new[]{-1,1}){
            Plate(side*1.79f,7.12f,-20,1.44f,1.49f,2.58f,.37f,iron);
            Tube(new Vector3(side*1.87f,6.82f,-20),new Vector3(side*1.86f,4.95f,-20.71f),.54f,trim,8);
            Tube(new Vector3(side*1.86f,4.95f,-20.71f),new Vector3(side*.38f,5.46f,-21.82f),.51f,iron,8);
            Plate(side*.71f,3,-20,1.36f,3.69f,2.06f,.24f,iron);
            Plate(side*.75f,1.67f,-20.41f,1.44f,.68f,2.59f,.18f,trim);
        }
        Tube(new Vector3(0,1.15f,-21.75f),new Vector3(0,6.24f,-21.75f),.16f,steel,8);
        Plate(0,4.84f,-21.78f,1.68f,.22f,.46f,.09f,trim);
        // Reinforced passage follows the two-metre offset into the quarantine wing.
        for(int i=0;i<8;i++){
            float z=i-7.5f,x=-(z+8)*.25f;
            Plate(x,4.48f,z,8.25f,.20f,.95f,.08f,iron);
            for(int j=-2;j<=2;j++){
                float xx=x+1.55f*j;
                Plate(xx,.018f,z,1.52f,.019f,.965f,.009f,j==0?trim:iron);
                if(Mathf.Abs(j)==2)Plate(xx,.033f,z,.076f,.012f,.73f,0,steel);
            }
            foreach(int side in new[]{-1,1}){
                float edge=x+side*3.93f;
                Plate(edge,2.22f,z,.99f,4.38f,.19f,.13f,trim,-14.036f+side*90);
                Plate(edge-side*.12f,2.35f,z,.81f,3.24f,.12f,.12f,iron,-14.036f+side*90);
                Plate(edge-side*.2f,1.13f,z,.83f,.071f,.07f,.03f,cold,-14.036f+side*90);
                if(i%2==0)Plate(x+side*2,4.34f,z,1.71f,.1f,.39f,.04f,cold);
            }
        }
        for(int k=-1;k<=1;k++)
            Tube(new Vector3(.27f*k,4.21f,-6.71f),new Vector3(-2+.27f*k,4.21f,0),.11f,k==0?rust:trim);
        Bake("Karantina • Geçiş ve meydan",yard);
        for(int j=-1;j<=1;j++){
            Plate(closed.x+j*2.61f,2.25f,closed.z,2.57f,4.39f,.54f,.24f,trim);
            foreach(int face in new[]{-1,1}){
                float z=closed.z+face*.29f;
                Plate(closed.x+j*2.61f,2.23f,z,2.26f,3.97f,.12f,.24f,iron);
                for(int k=0;k<6;k++)Plate(closed.x+j*2.61f-1+.4f*k,.6f,z+.08f*face,.33f,.17f,.09f,.035f,k%2==0?shadow:stripe);
                Plate(closed.x+j*2.61f,3.26f,z+.08f*face,1.83f,.14f,.08f,.045f,cold);
            }
        }
        Bake("Karantina • İç mühür",seal);
        for(int k=-2;k<=2;k++){
            Plate(-4,-.46f+.58f*k,-68.69f,2.44f,.54f,.066f,.11f,iron);
            if(k!=0)Plate(-4,-.46f+.58f*k,-68.74f,1.28f,.09f,.07f,.034f,trim);
        }
        Bake("Kapsül • Kilit plakaları",hatch);
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<3;j++){
                float y=1.03f+j*1.96f;
                Plate(s*2,y,-8.33f,3.82f,1.86f,.26f,.28f,trim);
                Plate(s*2,y,-8.51f,3.31f,1.51f,.18f,.23f,iron);
                for(int k=0;k<6;k++)
                    Plate(s*(.81f+k*.46f),y,-8.64f,.139f,1.12f,.11f,.046f,j==1?rust:trim);
            }
            Plate(s*.18f,3,-8.72f,.28f,5.94f,.33f,.1f,steel);
            for(int k=0;k<6;k++)Plate(s*.36f,.6f+.93f*k,-8.88f,.56f,.23f,.17f,.072f,stripe);
        }
        Bake("Acil kilit • Hareketli zırh",entry);
    }
    void BuildBattlefield(){
        var sky=eye.GetComponent<Skybox>();
        if(!sky)sky=eye.gameObject.AddComponent<Skybox>();
        var night=Resources.Load<Shader>("VeyraNight");
        if(night && night.isSupported){
            sky.material=surfaces[-2]=new Material(night);
            eye.clearFlags=CameraClearFlags.Skybox;
        }else{
            eye.clearFlags=CameraClearFlags.SolidColor;
            eye.backgroundColor=new Color32(7,10,23,255);
        }
        var rng=new System.Random(9207);
        // Keep the runway centre, amber spill, tower door and turret panel clear.
        Transform Fragment(string label,float x,float y,float z,float w,float h,float d,int tint,float angle,float roll=0,int kind=2){
            var part=Block(label,x,y,z,w,h,d,tint,kind,false);
            part.rotation=Quaternion.Euler(0,angle,roll);return part;
        }
        void Wreck(float x,float y,float z,float yaw,float scale){
            var body=new GameObject("Parçalanmış nakliye aracı").transform;
            body.SetParent(yard,false);
            void Panel(string label,float u,float v,float w,float a,float b,float c,int tint,float roll=0,float pitch=0,int kind=2){
                var part=Block(label,u,v,w,a,b,c,tint,kind,false);
                part.SetParent(body,false);part.localRotation=Quaternion.Euler(pitch,0,roll);
            }
            Panel("Omurga",0,.72f,0,2.4f,1.4f,5.6f,Black);
            Panel("Zırh",0,1.55f,.24f,2.12f,.4f,4.6f,Iron);
            Panel("Kırık kokpit",0,1.72f,-1.58f,1.7f,.85f,1.73f,Black,0,-19);
            Panel("Ön cam",0,1.89f,-2.45f,1.56f,.64f,.06f,0x0b192b,0,-19);
            for(int s=-1;s<=1;s+=2){
                Panel("Kanat",s*2.12f,.89f,.61f,2.65f,.17f,2.18f,Iron,s==1?21: -13);
                Panel("Kiriş",s*1.15f,1.23f,0,.33f,.75f,5.3f,Ash,s*14);
                Panel("Filo işareti",s*1.345f,1.2f,-.48f,.055f,.57f,.56f,0x912c21,s*14);
                Panel("Yırtık kuyruk",s*.93f,2.03f,2.24f,.16f,s==1?2.28f:1.15f,.89f,Iron,-s*22,28);
                for(int k=0;k<5;k++)
                    Panel("Soğutucu",s*.63f,1.8f,1.04f+.22f*k,.8f,.12f,.115f,Black);
                Panel("Motor",s*.68f,1,2.92f,1.08f,1.04f,.73f,Iron);
                Panel("Yanık egzoz",s*.68f,1,3.31f,.81f,.8f,.08f,Black);
                Panel("Kor",s*.68f,1,3.36f,.48f,.064f,.04f,0xe15c26,0,0,3);
            }
            body.position=new Vector3(x,y,z);body.rotation=Quaternion.Euler(6,yaw,-12);
            body.localScale=Vector3.one*scale;
            var bounds=body.gameObject.AddComponent<BoxCollider>();
            bounds.size=new Vector3(2.55f,1.94f,5.8f);bounds.center=Vector3.up*.86f;
        }
        Wreck(7,-.6f,-56,149,1.33f);
        Wreck(-11,.04f,-43,-43,.83f);
        Wreck(10,.05f,-21,36,.69f);
        // Broken communications mast and exposed reinforcement bars.
        Fragment("Kopmuş anten",-9.8f,2.5f,-26,.22f,6.8f,.22f,Iron,0,39);
        for(int i=0;i<5;i++){
            Fragment("Dipol",-10.4f-i*.34f,3.3f+i*.42f,-26,3-i*.37f,.105f,.13f,Ash,0,39);
        }
        for(int j=0;j<7;j++){
            float x=j%2==0?5.2f:-10.3f;
            float z=-48+j*4.65f;
            if(j==1 || j==3)continue;
            float h=.56f+.21f*rng.Next(4);
            float turn=rng.Next(-35,36);
            Block("Kırık mevzi",x,h*.5f,z,2.6f,h,1.1f,Ash,1).Rotate(0,turn,0);
            for(int k=0;k<4;k++)
                Fragment("Donatı",x-.65f+.44f*k,h+.14f,z,.045f,.36f+.09f*k,.045f,Iron,0,rng.Next(-23,23));
        }
        for(int i=0;i<84;i++){
            float z=-60+rng.Next(48);
            float x=(i%2==0?1:-1)*(2.4f+.1f*rng.Next(104));
            if((x>5 && z< -34 && z> -48) || (Mathf.Abs(x+4)<2 && z< -46) || (x> -2 && x<3 && z< -33 && z> -39))continue;
            float h=Mathf.Min(0,(z+54)*.25f);
            float size=.19f+rng.Next(14)*.059f;
            Fragment("Şarapnel",x,h+.065f,z,size,.13f,size*.52f,(i%3==0?Ash:Iron),rng.Next(180),rng.Next(-18,19),i%3==0?1:2);
        }
        routeArt.BattleRemains();
    }
    void BuildPost(){
        Block("Kule 03",11.5f,4.4f,-41,8,.55f,10,Iron);
        Block("Kule arka duvar",15,2,-41,.5f,4.5f,9,Ash,1);
        foreach(int side in new[]{-1,1}){
            Block("Kule duvarı",11.5f,2,-41+side*4.25f,7,4.5f,.5f,Iron);
            Block("Pencere",8,1,-41+side*2.9f,.32f,2,2.6f,Iron);
            Block("Lento",8,3.75f,-41+side*2.9f,.32f,1,2.6f,Black);
            Block("Kasa",8,2,-41+side*1.55f,.5f,4,.24f,Black);
        }
        Block("Gözetleme kulesi",12,7,-41,4,5,5,Ash,1);
        beacon=Block("Kule lambası",9.93f,8,-41,.16f,.58f,4,Orange,3,false);
        Block("Sehpa",13.94f,.47f,-41,1,.94f,4,Black);
        power=Block("Şebeke",13.36f,1.58f,-41,.13f,.53f,.53f,Blue,3,false);
        console=routeArt.YardProjection();
        gun=routeArt.PostWeapon();
        for(int i=0;i<3;i++){
            float x=-11+i*5;
            Block("Savunma kaidesi",x,.8f,-36,2,1.6f,2,Ash,1);
            Block("Taret",x,2.15f,-36,1.72f,1.08f,1.6f,Iron);
            foreach(int side in new[]{-1,1})
                Block("Devre dışı",x+side*.46f,2.16f,-37.69f,.29f,.29f,2.4f,Black);
        }
        scanner=Block("Taret tanısı",.05f,1.37f,-36,.15f,.64f,.84f,Orange,3,false);
        switchBox=Block("Acil kilit",4.35f,1.55f,-9.16f,.6f,.78f,.14f,Blue,3,false);
        routeArt.PostSigns();
    }
    System.Collections.IEnumerator VentPod(){
        var decon=FindAnyObjectByType<DeconZone>();
        if(!decon || decon.arches.Length==0)yield break;
        var arch=decon.arches[0];
        var mist=arch.GetComponentInChildren<Renderer>(true);
        if(!mist)yield break;
        var hiss=arch.GetComponent<AudioSource>();
        if(hiss)Cue(hiss.clip,hatchStart,.65f);
        var vent=new GameObject("Kapsül tahliyesi");
        var fog=new Material(mist.sharedMaterial);
        surfaces[-1]=fog;
        foreach(int side in new[]{-1,1}){
            var sheet=new GameObject("Basınç",typeof(MeshFilter),typeof(MeshRenderer));
            sheet.transform.SetParent(vent.transform);
            sheet.GetComponent<MeshFilter>().sharedMesh=PortFX.Quad;
            sheet.GetComponent<MeshRenderer>().sharedMaterial=fog;
            sheet.transform.position=hatchStart+new Vector3(side*.81f,.22f,-.14f);
            sheet.transform.localScale=new Vector3(1.8f,2.5f,1);
            sheet.transform.rotation=Quaternion.Euler(0,0,side*22);
        }
        for(float age=0;age<2.36f;age+=Time.deltaTime){
            fog.SetFloat("_Age",age);yield return null;
        }
        Destroy(vent);
    }
    void BuildPod(){
        Block("Kapsül omurgası",-4,-.5f,-71.35f,3,3.5f,.3f,Black);
        Block("Tavan",-4,1.11f,-70,3,.25f,3.2f,Iron);
        foreach(int side in new[]{-1,1}){
            Block("Kabuk",-4+side*1.38f,-.46f,-70,.26f,3.3f,3,Iron);
            for(int j=0;j<4;j++){
                Block("Kaburga",-4+side*1.18f,-.48f,-71+j*.78f,.22f,3,.14f,Black);
                Block("Kılavuz",-4+side*1.04f,-.2f,-71+j*.78f,.05f,.7f,.07f,Green,3,false);
            }
        }
        hatch=Block("Ayrılma kapağı",-4,-.46f,-68.55f,2.58f,3.16f,.25f,Iron);
        hatchStart=hatch.position;
        foreach(int side in new[]{-1,1}){
            Block("Kilit",-4+side*.84f,-.47f,-68.77f,.23f,3,.2f,Black).SetParent(hatch,true);
            Block("Cıvata",-4+side*.84f,-.35f,-68.88f,.12f,.4f,.05f,Orange,3,false).SetParent(hatch,true);
        }
        routeArt.HatchSign().SetParent(hatch,true);
    }
    void To(Outside next,string goal){
        outside=next;HelmetHud.SetObjectiveSilent(goal);
    }
    bool See(Transform t,float range=3.2f){
        if(!t || !t.gameObject.activeInHierarchy)return false;
        Vector3 delta=t.position-eye.transform.position;
        return delta.magnitude<range && Vector3.Dot(eye.transform.forward,delta.normalized)>.66f &&
            (!Physics.Raycast(eye.transform.position,delta.normalized,out var hit,delta.magnitude-.05f,PortPlayer.WorldMask,QueryTriggerInteraction.Ignore) || hit.transform==t);
    }
    public enum Guide { None, Essence, Tower, Weapon, Power, Log, Turret, Switch }
    public Guide YardGuide(out Vector3 target){
        target=Vector3.zero;
        if(InPod || LeavingPod || GuardLog || outside==Outside.Done || MapOpen)return Guide.None;
        var pos=transform.position;
        float distance=Vector3.Distance(pos,new Vector3(11.8f,1,-41));
        if(outside<=Outside.Gate && player.currentHealth<PortPlayer.MAX_HEALTH && well.gameObject.activeSelf &&
           pos.z< -49 && Vector3.Distance(pos,well.position)<17.5f){
            target=well.position+Vector3.up*.24f;
            return Guide.Essence;
        }
        if(outside==Outside.Guard || (outside==Outside.Gate && distance<12)){
            if(distance>5.8f){
                target=new Vector3(7.5f,2.5f,-41);
                return Guide.Tower;
            }
            target=gun.position;
            return Guide.Weapon;
        }
        if(outside==Outside.Power){target=power.position;return Guide.Power;}
        if(outside==Outside.Log){target=console.position;return Guide.Log;}
        if(outside==Outside.Turrets){target=scanner.position;return Guide.Turret;}
        if(outside==Outside.Unlock){target=switchBox.position;return Guide.Switch;}
        return Guide.None;
    }
    string YardHint(){
        if(outside==Outside.Hatch)return "[ E ]   Kapsül kapağını ayır";
        if(outside==Outside.Relay)return "[ E ]   Merkeze durum raporu gönder";
        if(outside==Outside.Log && See(console))return "[ E ]   Nöbet raporunu oku";
        if(outside==Outside.Turrets && See(scanner))return "[ E ]   Taret hattını tara";
        if((outside==Outside.Power && See(power)) || (outside==Outside.Unlock && See(switchBox)))
            return "[ 1 ] Tabanca  /  Sağ tuşu basılı tut ve bırak";
        if(outside<Outside.Unlock && transform.position.z> -12)return outside<=Outside.Power?"ACİL KİLİT   /   Kule 03 çevrimdışı":"ACİL KİLİT   /   Yetki bekleniyor";
        return null;
    }
    bool YardElectric(ref Vector3 target){
        if(outside==Outside.Done)return false;
        Transform socket=outside==Outside.Power?power:outside==Outside.Unlock?switchBox:null;
        if(!See(socket,3.6f))return true;
        target=socket.position;
        socket.GetComponent<Renderer>().sharedMaterial=FinishYard(Green,3);
        Cue(nightOn,target,.55f);
        if(socket==power){
            beacon.GetComponent<Renderer>().enabled=true;
            Block("Kule aydınlatması",11.8f,4.08f,-41,.47f,.08f,6,Green,3,false);
            Block("Güç hattı",7.72f,3.28f,-41,.13f,.13f,3.1f,Green,3,false);
            foreach(var mat in surfaces.Values)if(mat.HasProperty("_PostPower"))mat.SetFloat("_PostPower",1);
            routeArt.ActivateYardProjection();
            beacon.GetComponent<Renderer>().sharedMaterial=FinishYard(Green,3);
            To(Outside.Log,"Kule 03  /  Nöbet raporunu oku");
        }else{
            To(Outside.Opening,"Tesise gir");
            Cue(steelHit,entry.position);
            Cue(scrape,entry.position,.94f,.42f);
        }
        return true;
    }
    void SkipYard(bool warp){
        if(outside==Outside.Done)return;
        scoreComplete=true;consoleSound.Stop();wakeScore.Stop();holdScore.Stop();
        if(!horizonScore.isPlaying)horizonScore.Play();
        GuardLog=false;outside=Outside.Done;launch=-1;
        hatch.gameObject.SetActive(false);gun.gameObject.SetActive(false);
        entry.gameObject.SetActive(false);
        seal.position=closed+Vector3.up*4.65f;
        player.currentHealth=PortPlayer.MAX_HEALTH;
        if(!player.Owns(2))player.GiveWeapon(PortPlayer.State.SHOTGUN,24);
        if(warp){
            Warp(new Vector3(-2,1,-6));transform.rotation=Quaternion.identity;pitch=0;
            HelmetHud.SetObjectiveSilent("Karantina koridoruna gir");
        }
    }
    void TickYard(){
        bool use=Input.GetKeyDown(KeyCode.E);
        var pos=transform.position;
        if(outside<=Outside.Power){
            beacon.GetComponent<Renderer>().enabled=Mathf.Repeat(Time.time,1.65f)<1.22f;
        }
        if(Starting){
            if(!podAudioPaused && Time.timeScale>0)BootTime+=Time.unscaledDeltaTime;
            if(Input.GetKeyDown(KeyCode.Space)){
                BootTime=22;
            }
            if(BootTime<22)return;
            consoleSound.Stop();
            Cue(receiveSignal,pos,.33f);
            outside=Outside.Hatch;
            HelmetHud.Leader("Hayattasın. Güzel. Fener kulesi kuzeyde. Yolun açık değil. Kendin aç.");
            return;
        }
        if(outside==Outside.Hatch && use){
            launch=0;StartCoroutine(VentPod());
            hatch.GetComponent<Collider>().enabled=false;
            Cue(strike,pos,.57f);Cue(ventBreak,hatch.position,.48f);
            oldWake=wakeScore.volume;oldHold=holdScore.volume;
            scoreBlend=0;horizonScore.Play();
            To(Outside.Crater,"Bölgeyi incele");
            return;
        }
        if(LeavingPod && pos.z> -67.9f && player.body.isGrounded){
            drewPistol=true;
            player.ChangeState(PortPlayer.State.PISTOL);
            player.PlayEquip();
        }
        if(launch>=0){
            launch+=Time.deltaTime;
            float k=Mathf.Min(1,launch/1.18f);
            hatch.position=hatchStart+new Vector3(-4.8f*k,14*k*(1-k)-1.37f*k,6*k);
            hatch.rotation=Quaternion.Euler(450*k,33*k,0);
            if(k>=1)launch=-1;
        }
        if(well.gameObject.activeSelf && Mathf.Abs(pos.x+4)<2 && Mathf.Abs(pos.z+51)<1.1f){
            player.currentHealth=PortPlayer.MAX_HEALTH;
            well.gameObject.SetActive(false);Cue(receiveSignal,pos,.31f);
            HelmetHud.Notice("ÖZ   /   SAĞLIK YENİLENDİ",2.2f);
        }
        if(outside==Outside.Crater && pos.z> -49)To(Outside.Gate,"Tesis kapısını kontrol et");
        if(outside==Outside.Gate && (pos.z> -13 || (pos.x>6 && pos.z> -46 && pos.z< -36))){
            To(Outside.Guard,"Kule 03  /  Tesise bir giriş yolu bul");
            Cue(steelHit,entry.position,.48f);
        }
        if(outside==Outside.Guard && OnWeapon(gun)){
            gun.gameObject.SetActive(false);
            player.GiveWeapon(PortPlayer.State.SHOTGUN,24);
            To(Outside.Power,"Tabancayla mavi bağlantıya güç ver");
        }else if(outside==Outside.Log && use && See(console)){
            GuardLog=true;player.CancelWindup();
        }else if(outside==Outside.Turrets && use && See(scanner)){
            scanner.GetComponent<Renderer>().sharedMaterial=FinishYard(Green,3);
            Cue(ping,pos);
            HelmetHud.Notice("HASAR YOK  /  GÜÇ VAR  /  YETKİLİ KAPATMA",4);
            To(Outside.Relay,"FENER AĞI  /  Yetkili kod tespit edildi");
        }else if(outside==Outside.Relay && use){
            reportAge=0;
            Cue(sendSignal,pos,.51f);
            To(Outside.Transmission,"Kapsül rölesi  /  Rapor gönderiliyor...");
        }else if(outside==Outside.Transmission){
            float previous=reportAge;reportAge+=Time.deltaTime;
            if(previous<2.25f && reportAge>=2.25f)
                HelmetHud.SetObjectiveSilent("Rapor iletildi  /  Merkez bekleniyor");
            if(!replyReceived && reportAge>=5.25f){
                replyReceived=true;
                Cue(receiveSignal,pos,.48f);
                HelmetHud.SetObjectiveSilent("Merkez  /  Gelen ileti");
            }
            if(previous<5.9f && reportAge>=5.9f)
                HelmetHud.Leader("Yetkili kod… Bunu kimseyle paylaşma. Fener'e ulaş. İçeri gir.");
            if(reportAge>=12.5f)To(Outside.Unlock,"Ana kapının sağındaki şaltere güç ver");
        }else if(outside==Outside.Opening){
            lift=Mathf.Min(1,lift+Time.deltaTime/3.7f);
            entry.position=doorStart+Vector3.up*6.3f*Mathf.SmoothStep(0,1,lift);
            if(lift>=1){
                entry.gameObject.SetActive(false);
                To(Outside.ApproachSeal,"Karantina kapısına yaklaş");
            }
        }else if(outside==Outside.ApproachSeal){
            sealAge+=Time.deltaTime;
            if(sealAge<.65f || Mathf.Abs(pos.x-closed.x)>3.3f || pos.z<closed.z-3.15f)return;
            outside=Outside.RaiseSeal;
            sealAge=0;
            Cue(steelHit,closed,.84f);
            Cue(scrape,closed,.78f,.42f);
            HelmetHud.SetObjectiveSilent("Karantina koridoruna gir");
        }else if(outside==Outside.RaiseSeal){
            // Release the latches before lifting the second door on its own drive.
            sealAge+=Time.deltaTime;
            float inner=Mathf.Clamp01((sealAge-.48f)/5.6f);
            seal.position=closed+Vector3.up*4.65f*Mathf.SmoothStep(0,1,inner);
            if(inner>=1){
                Cue(steelHit,seal.position,.54f);
                outside=Outside.Done;
                HelmetHud.SystemMsg("TABANCA  /  ELEKTRİK\nSağ tuşu basılı tutup bırak. Elektrik atışı hasar vermez, düşmanı 1,25 saniye sendeletir. Kuşatıldığında yol açmak için kullan.",5.4f);
            }
        }
    }
    void OnDestroy(){
        ReleaseMenu();
        if(globe)Destroy(globe);
        foreach(var mesh in yardMeshes)if(mesh)Destroy(mesh);
        foreach(var m in surfaces.Values)if(m)Destroy(m);
    }
}
