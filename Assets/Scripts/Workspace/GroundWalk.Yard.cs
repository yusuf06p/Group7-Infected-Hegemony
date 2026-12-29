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
    readonly AudioClip[] podKeys=new AudioClip[4];
    void InitPodAudio(){
        AudioSource Track(string clip,float volume){
            var source=Loop(clip);
            source.loop=false;source.volume=volume;
            return source;
        }
        consoleSound=Track("PodCalibration",.57f);
        for(int i=0;i<podKeys.Length;i++)podKeys[i]=Resources.Load<AudioClip>("Port/snd/PodKey"+i);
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
            foreach(var track in new[]{consoleSound,wakeScore,holdScore,horizonScore,deckBed,deckRise,deckWarning,deckFright}){
                if(!track)continue;
                if(pause)track.Pause();else track.UnPause();
            }
        }
        if(pause)return;
        float dt=Time.unscaledDeltaTime;
        if(floorEnded && deckBed && deckBed.clip){
            horizonScore.volume=Mathf.MoveTowards(horizonScore.volume,0,dt*.08f);
            if(horizonScore.volume==0 && horizonScore.isPlaying)horizonScore.Stop();
            bool quiet=liftMoving || DeckNote!=null || player.IsDead;
            float level=quiet?.055f:InTheDark()?.168f:.123f;
            deckBed.volume=Mathf.MoveTowards(deckBed.volume,level,dt*.045f);
            if(deckRise.isPlaying && quiet)deckRise.volume=Mathf.MoveTowards(deckRise.volume,.035f,dt*.12f);
            return;
        }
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
    public const float BootDuration=23.8f;
    public float BootTime {get;private set;}
    float lift,sealAge,launch=-1;
    float titleStart=float.NegativeInfinity;
    public float LandingTitleAge=>Time.time-titleStart;
    Renderer essencePipe;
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
            Block("Vadi sınırı",side*17.9f,2,-55,.6f,10,47,Rock,0).GetComponent<Renderer>().enabled=false;
            Block("Tesis cephesi",side*22,9,-6,32,18,4,Ash,1);
            for(int i=0;i<15;i++){
                // Preserve the random sequence used by the other exterior props.
                rand.Next(4);rand.Next(4,8);rand.Next(10,24);
                rand.Next(-12,13);rand.Next(45);rand.Next(-18,18);
            }
            for(int i=0;i<6;i++){
                // Keep the original seeded sequence for the remaining props.
                rand.Next(3);rand.Next(-20,20);rand.Next(80);
            }
            for(int j=0;j<5;j++)Block("Cephe payandası",side*(6+j*5),9,-8.6f,1.25f,19,1.75f,Iron);
            Block("Kapı rayı",side*4.35f,3,-8.5f,.72f,6,1.2f,Black);
            Block("İkaz",side*4.35f,5.4f,-9.13f,.26f,.6f,.08f,Orange,3,false);
            for(int j=0;j<4;j++)Block("Karantina hattı",side*8,.69f,-29+j*5,1.5f,1.4f,2,Ash,1);
        }
        Block("Üst geçit",0,12.6f,-6,12,13,4,Ash,1);
        Block("Krater sınırı",0,2,-78,37,12,1,Rock,0).GetComponent<Renderer>().enabled=false;
        for(int j=0;j<7;j++)Block("Enkaz",-13+j*4,-1.4f,-76,4,rand.Next(4,10),3,Iron).Rotate(0,0,rand.Next(-30,30));
        Block("Öz borusu",-10,.44f,-51,9,.74f,.78f,Iron).GetComponent<Renderer>().enabled=false;
        Block("Kırık bağlantı",-5.55f,.44f,-51,.32f,.92f,.94f,Black).GetComponent<Renderer>().enabled=false;
        well=new GameObject("Öz sızıntısı").transform;
        well.SetParent(yard,false);
        Shader.SetGlobalFloat("_YardSpillLive",1);
        well.position=new Vector3(-4,.022f,-51);
        // Preserve the seeded positions of the remaining yard props.
        for(int j=0;j<12;j++){rand.Next(28);rand.Next(-10,11);}
        BuildBattlefield();
        BuildPost();
        BuildPod();
        // Keep the seal and decontamination arch at the actual corridor entrance.
        seal.position=closed;
        seal.GetComponent<Renderer>().sharedMaterial=FinishYard(Black,2);
        PortGame.CorridorMinZ=closed.z+.3f;
        Block("Karantina • Eşik",closed.x,5.26f,closed.z-.29f,8.6f,1.48f,.52f,Black);
        Block("Karantina • Tavan",-1,4.76f,-4,11,.44f,8,Black);
        Block("Karantina • Döşeme",-1,-.086f,-4,10,.2f,8,Iron,1,false);
        foreach(int side in new[]{-1,1}){
            Block("Mühür rayı",closed.x+3.96f*side,2.25f,closed.z,.38f,4.5f,.91f,Iron);
            var wall=Block("Karantina • Bağlantı",-1+4.27f*side,2.31f,-4,.53f,4.64f,8.36f,Black);
            wall.rotation=Quaternion.Euler(0,-14.036f,0);
        }

        ModelYard();
        BuildReferences();
        BuildLocks();
        BuildStatue();
        player.owned[2]=false;player.ammo[2]=0;player.currentHealth=50;
        player.ChangeState(PortPlayer.State.PISTOL);
        Warp(new Vector3(-4,-1.06f,-70));transform.rotation=Quaternion.identity;
        outside=Outside.Boot;
        HelmetHud.SetObjectiveSilent("");
        OpenMenu(true);
        Physics.SyncTransforms();
    }
    readonly List<Mesh> yardMeshes=new List<Mesh>();
    readonly List<Transform> yardCover=new List<Transform>();
    void ModelYard(){
        const int ion=0x58ccff;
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
                (byte)(color==ion?32:color==lamp || color==cold || color==0x89dc83?80:255));
            for(int j=0;j<4;j++)tint.Add(value);
            triangles.Add(n);triangles.Add(n+1);triangles.Add(n+2);
            triangles.Add(n);triangles.Add(n+2);triangles.Add(n+3);
        }
        Transform Bake(string label,Transform parent){
            var mesh=new Mesh{name=label,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.SetVertices(verts);mesh.SetColors(tint);mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();yardMeshes.Add(mesh);
            var go=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial=model;
            go.transform.SetParent(parent,true);
            verts.Clear();triangles.Clear();tint.Clear();
            return go.transform;
        }
        // Chamfered plate with separate edge faces.
        void Plate(float x,float y,float z,float w,float h,float depth,float cut,int col,float yaw=0,float roll=0){
            float a=w*.5f,b=h*.5f,c=Mathf.Min(cut,Mathf.Min(a,b)*.94f);
            var center=new Vector3(x,y,z);
            var rot=Quaternion.Euler(0,yaw,roll);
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
        // A05. X follows the supply line, with the open end facing the runway.
        void EssenceLine(){
            const int oxide=0x814b37, paint=0x983d42, lining=0x302827, lip=0xb29c89;
            const int count=24;
            Vector3 Axis(float x)=>new Vector3(x,.55f,-51);
            Vector3 Rad(int i){
                float t=i*Mathf.PI*2/count;
                return new Vector3(0,Mathf.Cos(t),Mathf.Sin(t));
            }
            void Sleeve(float x,float end,float radius,int color)=>Tube(Axis(x),Axis(end),radius,color,count);
            Sleeve(-14.5f,-7.3f,.417f,0x495761);
            for(int j=0;j<4;j++){
                float x=-13.95f+j*1.58f;
                Sleeve(x,x+.09f,.444f,trim);
                Sleeve(x+.09f,x+.114f,.438f,oxide);
            }
            foreach(float x in new[]{-8.15f,-7.39f}){
                int finish=x < -8?0x506174:0x805447;
                Sleeve(x-.1f,x+.1f,.535f,shadow);
                Sleeve(x-.09f,x-.012f,.566f,finish);
                Sleeve(x+.012f,x+.09f,.566f,finish);
                Sleeve(x+.075f,x+.087f,.57f,steel);
                for(int i=0;i<count;i+=2){
                    Vector3 p=Axis(x)+Rad(i)*.492f;
                    Tube(p-Vector3.right*.13f,p+Vector3.right*.13f,.049f,iron,6);
                    Tube(p+Vector3.right*.13f,p+Vector3.right*.14f,.034f,finish,6);
                }
            }
            for(int i=2;i<count;i+=6){
                Vector3 offset=Rad(i)*.493f;
                Tube(Axis(-8.02f)+offset,Axis(-7.52f)+offset,.026f,steel,8);
            }
            // Dark corrugated insulation shows through a split in the jacket.
            Sleeve(-7.31f,-6.23f,.345f,lining);
            for(int j=0;j<9;j++){
                float x=-6.99f+j*.045f;
                Sleeve(x,x+.023f,.36f,j%3==0?0x625043:shadow);
            }
            var rng=new System.Random(316105);
            var shell=new Vector3[count,8];
            for(int i=0;i<count;i++){
                float chip=rng.Next(-6,7)*.01f;
                float split=-6.82f+chip+.066f*Mathf.Cos(i*.52f);
                float tip=-5.57f+chip+.145f*Mathf.Cos(i*1.57f);
                float flare=.427f+rng.Next(0,12)*.01f;
                Vector3 At(float x,float r)=>Axis(x)+Rad(i)*r;
                shell[i,0]=At(-7.33f,.418f);
                shell[i,1]=At(split-.052f,.414f+chip*.29f);
                shell[i,2]=At(split+.066f,.436f-chip*.25f);
                shell[i,3]=At(-6.48f+chip,.414f);
                shell[i,4]=At(-6.23f+chip*.61f,.422f);
                shell[i,5]=At(-5.99f+chip,.421f);
                shell[i,6]=At(tip-.12f,.423f+chip*.45f);
                shell[i,7]=At(tip,flare);
            }
            for(int i=0;i<count;i++){
                int j=(i+1)%count;
                Vector3 Inner(int k,int n)=>shell[k,n]-Rad(k)*.042f;
                for(int n=0;n<7;n++){
                    if(n==1 || (n>=5 && (i%12==5 || i%12==6)))continue;
                    var a=shell[i,n];var b=shell[j,n];var c=shell[j,n+1];var d=shell[i,n+1];
                    int color=n==3 && i%7!=2?paint:rng.Next(6)==0?oxide:0x53606a;
                    Face(a,b,c,d,color);
                    Face(Inner(i,n),Inner(i,n+1),Inner(j,n+1),Inner(j,n),lining);
                    if(n==0 || n==6 || (n==4 && (i%12==5 || i%12==6)))
                        Face(d,c,Inner(j,n+1),Inner(i,n+1),lip);
                    if(n==2)Face(a,Inner(i,n),Inner(j,n),b,oxide);
                    if(n>=5 && i%12==4)Face(b,Inner(j,n),Inner(j,n+1),c,lip);
                    if(n>=5 && i%12==7)Face(a,d,Inner(i,n+1),Inner(i,n),oxide);
                }
            }
            foreach(int i in new[]{3,8,16,21}){
                var p=Axis(-6.04f)+Rad(i)*.32f;
                var bend=Axis(-5.64f)+Rad(i)*.36f;
                var end=Axis(-5.34f)+Rad(i)*.48f;
                Tube(p,bend,.019f,shadow,6);
                Cable(bend,end,.053f,.018f);
                Tube(end,end+Vector3.right*.043f,.009f,oxide,6);
            }
            essencePipe=Bake("A05 / Çelik gömlek ve kırık flanşlar",yard).GetComponent<Renderer>();
            var glow=new MaterialPropertyBlock();
            glow.SetFloat("_Essence",1);
            essencePipe.SetPropertyBlock(glow);
            // A shallow, continuous waterline inside the torn liner, rolling over its lower lip.
            const int honey=0xe89220, deep=0xb95c10, meniscus=0xffbe43;
            Vector3[] lastRow=null;
            void Sheet(float x,float y,float width,float drift,float thickness){
                var row=new Vector3[9];
                for(int k=0;k<row.Length;k++){
                    float u=(k-4)*.25f;
                    row[k]=new Vector3(x,y-.009f*u*u,-51+drift+width*u);
                    if(lastRow==null || k==0)continue;
                    Face(lastRow[k-1],lastRow[k],row[k],row[k-1],k==1 || k==8?deep:honey);
                }
                if(lastRow!=null){
                    Vector3 dy=Vector3.down*thickness;
                    Face(lastRow[0],row[0],row[0]+dy,lastRow[0]+dy,deep);
                    Face(lastRow[8],lastRow[8]+dy,row[8]+dy,row[8],deep);
                }
                lastRow=row;
            }
            Sheet(-6.26f,.303f,.291f,0,.13f);
            Sheet(-5.78f,.30f,.289f,0,.13f);
            Sheet(-5.56f,.294f,.243f,.012f,.125f);
            Sheet(-5.38f,.275f,.196f,.026f,.14f);
            Sheet(-5.315f,.237f,.174f,.033f,.151f);
            Sheet(-5.28f,.15f,.163f,.035f,.102f);
            Sheet(-5.24f,.071f,.202f,.039f,.042f);
            Sheet(-5.11f,.037f,.316f,.05f,.018f);

            // Uneven lobes, a thin dark wet edge and a few separated beads.
            void Spill(Vector3 p,float w,float d,float phase){
                Vector3 Edge(int k){
                    float a=(k%count)*Mathf.PI*2/count;
                    float r=1+.16f*Mathf.Sin(3*a+phase)+.12f*Mathf.Cos(5*a-phase)+.063f*Mathf.Sin(9*a);
                    return new Vector3(Mathf.Cos(a)*w,0,Mathf.Sin(a)*d)*r;
                }
                for(int i=0;i<count;i++){
                    var a=Edge(i);var b=Edge(i+1);
                    Vector3 low=p-Vector3.up*.008f;
                    Face(p,p+b*.83f,p+a*.83f,p,honey);
                    Face(p+a*.83f,p+b*.83f,low+b*.95f,low+a*.95f,i%7==1?meniscus:deep);
                    Face(low+a*.95f,low+b*.95f,low+b,low+a,0x703716);
                }
            }
            Spill(new Vector3(-4.04f,.032f,-51),1.31f,.59f,.7f);
            Spill(new Vector3(-5.04f,.044f,-50.96f),.54f,.41f,2);
            Spill(new Vector3(-3.55f,.034f,-51.37f),.69f,.37f,4);
            Spill(new Vector3(-4.27f,.036f,-50.54f),.48f,.265f,1);
            for(int j=0;j<9;j++){
                float size=rng.Next(3,12)*.01f;
                Spill(well.position+new Vector3(rng.Next(-14,15)*.1f,.010f+j*.0006f,
                    (j%2==0?1:-1)*rng.Next(7,10)*.1f),size,size*.69f,j);
            }
            glow.SetFloat("_Essence",2);
            Bake("A05 / Öz akışı ve birikinti",well).GetComponent<Renderer>().SetPropertyBlock(glow);
        }
        EssenceLine();
        // A07. The two banks share an inner edge, leaving the central ramp unobstructed.
        void CraterBank(int side){
            var rockRng=new System.Random(307+side);
            float Noise(float extent)=>(float)(rockRng.NextDouble()*2-1)*extent;
            float Grade(float z)=>Mathf.Clamp((z+54)*.25f,-2,0);
            Vector3 Bank(float u,float y,float z)=>new Vector3(-4+side*u,y,z);
            // Winding follows a right-handed local frame on both banks.
            void Skin(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int tint){
                if(side>0)Face(a,b,c,d,tint);else Face(d,c,b,a,tint);
            }
            const int stone=0x303341, chalk=0xd2b991, bone=0xe4cfa8;
            float cap=0;
            for(int cell=0;cell<6;cell++){
                float center=-73+cell*3, top=Grade(center)+1.52f+Noise(.09f);
                float inner=4.15f+Noise(.08f);
                var body=Block("A07 / Bazalt",-4+side*(inner+1.69f),(top-2.35f)*.5f,center,3.38f,top+2.35f,3,stone,0);
                body.GetComponent<Renderer>().enabled=false;
                Plate(body.position.x,body.position.y-.16f,center,3.36f,top+2.35f,3,.13f,0x1e202c);
                // Stagger the fractured column faces below the concrete overhang.
                for(int row=0;row<2;row++)for(int k=0;k<4;k++){
                    float z=center-1.125f+.75f*k+Noise(.07f);
                    float y=top-.69f-row*.79f+Noise(.08f);
                    float reach=Noise(.09f);
                    Plate(-4+side*(inner+.06f+reach),y,z,.77f,.91f,.32f,.15f+Noise(.07f),
                        (k+row+cell)%3==0?0x404451:stone,90+Noise(12),Noise(12));
                }
                // Each slab has a chipped lip and an oblique joint across the top.
                float cut=center+Noise(.39f);
                for(int part=0;part<2;part++){
                    float lo=part==0?center-1.49f:cut+.016f;
                    float hi=part==0?cut-.016f:center+1.49f;
                    float h=top+Noise(.045f);
                    if(cell==3 && part==0)cap=h+.028f;
                    if((side>0 && cell==3 && part==0) || (side<0 && cell==4 && part==1))
                        routeArt.SurfaceFiber(Bank(inner+.47f,h+.012f,(lo+hi)*.5f),1.51f,side>0?32:-62);
                    int col=part==0?0x858485:0x75777d;
                    var edge=new[]{
                        Bank(inner-.22f,h,lo+.17f),Bank(inner-.24f+Noise(.09f),h,(lo+hi)*.5f),
                        Bank(inner-.16f,h,hi-.12f),Bank(inner+.13f,h,hi),
                        Bank(inner+3.4f,h,hi+(part==0?.27f:0)),
                        Bank(inner+3.4f,h,lo+(part==1?.27f:0)),Bank(inner+.08f,h,lo)};
                    var mid=Bank(inner+1.2f,h,(lo+hi)*.5f);
                    for(int n=0;n<edge.Length;n++){
                        Vector3 a=edge[n],b=edge[(n+1)%edge.Length];
                        var down=Vector3.down*.31f;
                        Skin(mid,a,b,mid,col);
                        Skin(a,a+down,b+down,b,0x585962);
                    }
                    float stripeZ=(lo+hi)*.5f;
                    Plate(-4+side*(inner+2.93f),h+.005f,stripeZ,.115f,.012f,hi-lo-.11f,.004f,0xa4a49e);
                }
                if(cell%2==1){
                    var rod=Bank(inner-.07f,top-.17f,center+.72f);
                    Tube(rod,rod+new Vector3(-side*.49f,-.16f,.14f),.033f,0x654d41,6);
                }
            }
            // One fossil per bank. Only the nearer one has a surviving steel strap.
            float anchor=side>0?-65.1f:-63.28f;
            float height=Grade(anchor)+.93f;
            Vector3 Rib(float t)=>Bank(3.69f,height-.43f*t*t+.08f*t,anchor+side*t*2.22f);
            Vector3 CoralPoint(int n,int k){
                float t=n*.1f-1;
                float angle=k*Mathf.PI*.2f;
                float r=.18f-.104f*t+(n==0?.07f:0);
                return Rib(t)+new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0)*r;
            }
            for(int n=0;n<20;n++){
                float t=n*.1f-1;
                var a=Rib(t);var b=Rib(t+.1f);
                float radius=.18f-.104f*t+(n==0?.07f:0);
                for(int k=0;k<10;k++)
                    Skin(CoralPoint(n,k),CoralPoint(n,k+1),CoralPoint(n+1,k+1),CoralPoint(n+1,k),
                        k>=5?0xac9274:n%5==0?chalk:bone);
                if(n==19)Tube(b,b+Vector3.forward*side*.035f,.076f,chalk,10);
                if(n==4 || n==13)Tube(a,a+new Vector3(0,.22f,side*.076f),.079f,chalk,6);
                if(n%3==1 && n<16){
                    var pit=a+Vector3.left*side*(radius-.018f);
                    Tube(pit,pit-Vector3.right*side*.025f,.038f,0x80684c,8);
                }
            }
            var root=Rib(-1);
            Tube(root,root-Vector3.forward*side*.014f,.354f,chalk,10);
            Tube(root,root-Vector3.forward*side*.032f,.206f,0x8c7257,10);
            if(side<0)return;
            var path=new[]{Bank(4.72f,cap,anchor),Bank(3.62f,cap,anchor),
                Bank(3.39f,cap-.23f,anchor),Bank(3.39f,height-.12f,anchor),
                Bank(3.74f,height-.41f,anchor),Bank(3.88f,height-.87f,anchor)};
            for(int n=1;n<path.Length;n++){
                var a=path[n-1];var b=path[n];var half=Vector3.forward*.181f;
                Face(a-half,a+half,b+half,b-half,trim);
                Face(a-half,b-half,b+half,a+half,iron);
                foreach(int sign in new[]{-1,1})Tube(a+half*sign,b+half*sign,.022f,steel,4);
            }
            Tube(Bank(4.5f,cap-.35f,anchor),Bank(4.5f,cap+.07f,anchor),.102f,steel,6);
            Tube(Bank(3.75f,height-.72f,anchor),Bank(4.22f,height-.72f,anchor),.093f,steel,6);
            // Thin double-sided strips in the fissure, with no emissive tint.
            void Fiber(Vector3 a,Vector3 b,float r){
                var w=Vector3.forward*r;
                Face(a-w,b-w*.64f,b+w*.64f,a+w,0x64395f);
                Face(a+w,b+w*.64f,b-w*.64f,a-w,0x64395f);
            }
            var prev=Bank(3.75f,height-.28f,anchor+.21f);
            for(int n=1;n<=8;n++){
                var next=Bank(3.77f,height-.28f-.092f*n,anchor+.21f+.104f*Mathf.Sin(n*1.25f));
                Fiber(prev,next,.028f-n*.002f);
                if(n%2==0)Fiber(prev,next+new Vector3(0,-.07f,n%4==0?.135f:-.133f),.012f);
                prev=next;
            }
        }
        CraterBank(-1);
        CraterBank(1);
        Bake("A07 / Krater",yard);
        // A08. The beacon is a distant silhouette. Keep the sky visible through the bore.
        void BeaconFrame(){
            const int ash=0x666970, frame=0x344256, inset=0x1b2532;
            const float cx=-11, cz=7, cy=35.8f;
            Plate(cx,16.1f,cz,19,7.8f,8,1.1f,ash);
            Plate(cx,19.18f,cz,19.4f,1.18f,8.4f,.27f,trim);
            for(int i=-3;i<=3;i++){
                float x=cx+i*3;
                Plate(x,16,cz,1.33f,8.73f,9.03f,.22f,ash);
                Plate(x,14,cz-.72f,1.45f,4.5f,9.63f,.47f,0x50555f);
            }
            foreach(int s in new[]{-1,1}){
                float x=cx+s*5.45f;
                Plate(x,21.31f,cz,4.37f,5.2f,5.9f,.73f,ash);
                foreach(float dz in new[]{-1.57f,1.57f}){
                    Plate(x,34.39f,cz+dz,.66f,23.22f,.69f,.11f,frame);
                    Plate(x-s*.16f,34.39f,cz+dz-.36f,.124f,23.06f,.09f,.02f,steel);
                    Plate(x+s*1.98f,33.38f,cz+dz,.41f,20.54f,.53f,.078f,frame);
                    for(int k=0;k<10;k++){
                        float y=23.39f+k*2;
                        Vector3 a=new Vector3(x,y,cz+dz),b=a+Vector3.right*s*1.98f;
                        Tube(a,b,.17f,frame,4);
                        Tube(a,b+Vector3.up*2,.143f,trim,4);
                        Tube(b,a+Vector3.up*2,.143f,trim,4);
                        if(dz<0)Tube(a,a+new Vector3(0,2,3.14f),.17f,frame,4);
                    }
                    Plate(x+s*.99f,cy,cz+dz,1.82f,3.15f,.32f,.08f,0x445063);
                    Tube(new Vector3(x,45.63f,cz+dz),new Vector3(x+s*2,43.28f,cz+dz),.22f,frame,4);
                }
                foreach(int sign in new[]{-1,1}){
                    var start=new Vector3(x,cy+sign*7.22f,cz);
                    Tube(start,new Vector3(cx+s*2.49f,cy+sign*4.66f,cz),.42f,frame,4);
                }
            }
            Vector3 Arc(int k,float radius,float depth){
                float a=k*Mathf.PI/24;
                return new Vector3(cx+radius*Mathf.Cos(a),cy+radius*Mathf.Sin(a),cz+depth);
            }
            void Hoop(float r0,float r1,float z0,float z1,int col){
                for(int k=0;k<48;k++){
                    var a=Arc(k,r0,z0);var b=Arc(k+1,r0,z0);
                    var c=Arc(k+1,r1,z1);var d=Arc(k,r1,z1);
                    Face(a,b,c,d,col);
                }
            }
            Hoop(4.23f,4.23f,.85f,-.85f,inset);
            Hoop(4.23f,4.48f,-.85f,-1.12f,trim);
            Hoop(4.48f,5.36f,-1.12f,-1.12f,frame);
            Hoop(5.36f,5.52f,-1.12f,-.89f,steel);
            Hoop(5.52f,5.52f,-.89f,.85f,inset);
            Hoop(5.52f,4.23f,.85f,.85f,frame);
            for(int k=0;k<48;k+=4)
                Tube(Arc(k,4.55f,-1.13f),Arc(k,5.32f,-1.13f),.044f,0x67463d,4);
        }
        BeaconFrame();
        Bake("A08 / Fener",yard);

        // A06 local origin is the centre of the fixed collar. Front faces -Z.
        void TurretHead(){
            const int armor=0x626e7a, rim=0x90989d, plate=0x465260, red=0x863a41, dark=0x171d26;
            void Ring(float y,float top,float r,int col)=>Tube(Vector3.up*y,Vector3.up*top,r,col,32);
            Ring(1.5f,1.69f,1.14f,plate);
            Ring(1.69f,1.86f,.99f,dark);
            Ring(1.86f,1.92f,1.04f,armor);
            for(int k=0;k<32;k++){
                float a=k*Mathf.PI/16;
                Plate(Mathf.Sin(a),1.785f,Mathf.Cos(a),.135f,.115f,.1f,.012f,trim,k*11.25f);
            }
            Plate(0,2.10f,0,1.97f,.4f,1.45f,.09f,plate);
            Plate(0,2.11f,-.74f,1.21f,.33f,.06f,.05f,armor);
            Plate(0,2.01f,-.78f,.49f,.13f,.045f,.024f,dark);
            Plate(0,3.11f,.18f,1.76f,1.34f,1.74f,.18f,plate);
            Plate(0,3.02f,-.71f,1.51f,1.03f,.19f,.1f,dark);
            Plate(0,3.685f,-.1f,1.56f,.31f,1.83f,.065f,armor);
            Plate(0,3.73f,-1.035f,.43f,.35f,.32f,.065f,trim);
            void Lens(float x,float y,float z,float r,int color){
                var p=new Vector3(x,y,z);
                Tube(p,p-Vector3.forward*.065f,r,dark,16);
                Tube(p-Vector3.forward*.065f,p-Vector3.forward*.078f,r*.72f,color,16);
            }
            Lens(0,3.73f,-1.18f,.136f,iron);
            Lens(.023f,3.75f,-1.26f,.04f,rim);
            Lens(.535f,3.69f,-1.01f,.066f,lamp);
            // Flank contour from the front lower edge over the roof to the rear.
            var outline=new Vector2[]{
                new(-1.22f,2.51f),new(-1.22f,2.78f),new(-1.06f,3.08f),
                new(-.956f,3.275f),new(-.7f,3.755f),new(-.5f,3.91f),
                new(.91f,3.91f),new(1.15f,3.67f),new(1.15f,2.72f),
                new(.93f,2.43f),new(-1.09f,2.43f)};
            foreach(int side in new[]{-1,1}){
                Vector3 Skin(int k,float x,float inset=0){
                    var q=Vector2.Lerp(outline[k],new Vector2(0,3.16f),inset);
                    return new Vector3(side*x,q.y,q.x);
                }
                for(int k=0;k<outline.Length;k++){
                    int j=(k+1)%outline.Length;
                    int paint=k==2?red:k<7?armor:plate;
                    var a=Skin(k,.69f);var b=Skin(j,.69f);
                    var c=Skin(j,1.02f);var d=Skin(k,1.02f);
                    var e=Skin(k,1.09f,.081f);var f=Skin(j,1.09f,.081f);
                    var outer=new Vector3(1.09f*side,3.16f,0);
                    var inner=new Vector3(.69f*side,3.16f,0);
                    if(side<0){(a,b)=(b,a);(c,d)=(d,c);(e,f)=(f,e);}
                    Face(a,b,c,d,paint);
                    Face(d,c,f,e,k==2?red:k<7?rim:trim);
                    Face(e,f,outer,outer,plate);
                    Face(b,a,inner,inner,iron);
                }
                float x=side*.87f;
                Plate(x,3.928f,.49f,.32f,.046f,.74f,.02f,armor);
                Plate(x,3.928f,-.24f,.32f,.046f,.65f,.02f,armor);
                foreach(float z in new[]{-.48f,.02f,.19f,.79f})
                    Tube(new Vector3(x,3.95f,z),new Vector3(x,3.97f,z),.033f,dark,8);
                Plate(side*1.099f,3.2f,.72f,.57f,.6f,.046f,.065f,armor,90);
                Plate(side*1.04f,2.42f,-.09f,1.08f,1.02f,.19f,.19f,trim,90);
                Plate(side*1.15f,2.225f,-.31f,.43f,.39f,.045f,.055f,armor,90);
                void Pivot(float start,float end,float radius,int col){
                    Tube(new Vector3(side*start,3.08f,-.13f),new Vector3(side*end,3.08f,-.13f),radius,col,20);
                }
                Pivot(1.08f,1.17f,.434f,dark);
                Pivot(1.17f,1.265f,.395f,0x705649);
                Pivot(1.265f,1.29f,.351f,armor);
                Pivot(1.29f,1.33f,.197f,trim);
                for(int k=0;k<8;k++){
                    var p=new Vector3(side*1.29f,3.08f+.272f*Mathf.Cos(k*.785398f),-.13f+.272f*Mathf.Sin(k*.785398f));
                    Tube(p,p+Vector3.right*(side*.026f),.032f,dark,6);
                }
                // Paired return cables loop below the rear service cover.
                for(int k=0;k<2;k++){
                    float cx=(1.04f+.093f*k)*side;
                    var prev=new Vector3(cx,2.73f,.88f);
                    for(int n=0;n<=12;n++){
                        float t=n*Mathf.PI/12;
                        var next=new Vector3(cx,2.31f-.31f*Mathf.Sin(t),.59f+.29f*Mathf.Cos(t));
                        Tube(prev,next,n==6 || n==0 || n==12 ? .064f : .049f,n==6 || n==12?armor:dark,8);
                        prev=next;
                    }
                }
                float bx=.364f*side;
                Plate(bx,3.025f,-.98f,.638f,.796f,.54f,.071f,trim);
                Plate(bx,3.04f,-1.27f,.56f,.71f,.055f,.054f,armor);
                Vector3 Bore(float distance)=>new Vector3(bx,3.14f-distance*.12f,-1.29f-distance);
                void BandAt(float a,float b,float r,int col)=>Tube(Bore(a),Bore(b),r,col,12);
                BandAt(0,1.36f,.126f,armor);
                BandAt(0,.147f,.207f,iron);
                BandAt(.147f,.185f,.17f,rim);
                BandAt(.49f,.61f,.151f,trim);
                BandAt(.59f,.621f,.153f,steel);
                BandAt(1.28f,1.695f,.176f,plate);
                BandAt(1.695f,1.72f,.177f,rim);
                BandAt(1.72f,1.725f,.116f,0x0b1018);
                foreach(float t in new[]{1.37f,1.51f}){
                    var p=Bore(t);
                    Plate(p.x+side*.17f,p.y,p.z,.053f,.17f,.022f,.019f,dark,90);
                }
                var below=Vector3.down*.31f;
                Tube(Bore(0)+below,Bore(.67f)+below,.068f,iron,10);
                Tube(Bore(.5f)+below,Bore(.64f)+below,.087f,armor,10);
            }
        }
        TurretHead();
        var head=Bake("A06 / Taret 01",yard);
        head.position=new Vector3(-11,0,-36);
        for(int i=1;i<3;i++){
            var copy=Instantiate(head,yard);
            copy.name="A06 / Taret 0"+(i+1);
            copy.position=new Vector3(-11+5*i,0,-36);
        }

        // A14. Layered basalt outcrops. The broken horizontal joints follow each pillar's lean.
        void Valley(int side,bool rear=false){
            var random=new System.Random(1410+side);
            float Pick(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
            int[] tones={0x333442,0x434655,0x363a49,0x4c4e5b,0x292c38};
            void Column(float x,float z,float bottom,float height,float radius,float lean){
                int n=random.Next(5,8);
                float phase=Pick(0,1),tilt=Pick(-.16f,.16f);
                var axis=new Vector3(lean,height,Pick(-.1f,.1f)*height);
                var root=new Vector3(x,bottom,z);
                var radial=new Vector3[n];
                for(int k=0;k<n;k++){
                    float a=phase+2*Mathf.PI*(k+Pick(-.12f,.12f))/n;
                    radial[k]=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*radius*Pick(.84f,1.09f);
                }
                var prev=new Vector3[n];
                for(int k=0;k<n;k++)prev[k]=root+radial[k]*1.08f;
                void Course(float t,float width,float jitter,int color){
                    var row=new Vector3[n];
                    for(int k=0;k<n;k++){
                        var v=radial[k];
                        row[k]=root+t*axis+width*v+Vector3.up*(tilt*v.x+Pick(-jitter,jitter)*radius);
                    }
                    for(int k=0;k<n;k++){
                        int j=(k+1)%n;
                        Face(prev[k],row[k],row[j],prev[j],color==0?tones[random.Next(tones.Length)]:color);
                    }
                    prev=row;
                }
                int cuts=Mathf.Clamp((int)(height/3.2f),0,3);
                for(int seam=1;seam<=cuts;seam++){
                    float t=(seam+Pick(-.15f,.15f))/(cuts+1);
                    Course(t-.024f,1,.12f,0);
                    Course(t,.87f,.064f,0x202331);
                    Course(t+.018f,.96f,.07f,0x363745);
                }
                Course(.94f,.93f,.055f,0);
                Course(1,.78f,.026f,0x646878);
                for(int k=0;k<n;k++)
                    Face(root+axis,prev[(k+1)%n],prev[k],root+axis,0x85858b);
            }
            for(int k=0;k<30;k++){
                float z=-29.6f-k*1.74f;
                float crest=8.6f+2.24f*Mathf.Sin(k*.52f+side)+1.18f*Mathf.Cos(k*1.27f);
                float lean=side*.91f*Mathf.Sin(k*.48f);
                Column(side*19.95f,z,-3.3f,crest+5.37f,Pick(1.68f,2.14f),lean);
                Column(side*17.93f,z-.68f,-3.3f,crest+Pick(.3f,3.3f),Pick(1.24f,1.56f),lean*.62f);
                // Leave room behind the guard post.
                if(!rear && side>0 && z> -48 && z< -33)continue;
                float ground=rear?-2:Mathf.Clamp((z+54)*.25f,-2,0);
                Column(side*16.57f,z,ground-.51f,Pick(1.65f,4.26f),Pick(.86f,1.29f),side*.32f);
                for(int j=0;j<3;j++)
                    Column(side*Pick(15.06f,16.11f),z-j*.57f,ground-.28f,Pick(.59f,1.51f),Pick(.37f,.77f),side*.13f);
            }
            var cliff=Bake("A14 / Bazalt "+side,yard);
            if(rear){
                cliff.position=new Vector3(55,0,-59.7f);
                cliff.rotation=Quaternion.Euler(0,90,0);
            }
            cliff.gameObject.AddComponent<MeshCollider>().sharedMesh=cliff.GetComponent<MeshFilter>().sharedMesh;
        }
        Valley(-1);
        Valley(1);
        Valley(1,true);
        // A15. Fixed masonry, kept forward of the sliding lock and independent of its travel.
        void Entrance(){
            const int cast=0x86898a, edge=0x989895, seam=0x50565e;
            void Pin(float x,float y,float z){
                var p=new Vector3(x,y,z);
                Tube(p,p-Vector3.forward*.029f,.068f,seam,8);
                Tube(p,p-Vector3.forward*.036f,.042f,iron,8);
            }
            foreach(int sign in new[]{-1,1}){
                float x=sign*6.04f;
                // Three courses and a splayed toe over the existing structural pier.
                for(int j=0;j<3;j++){
                    Plate(x,3.97f+j*2.36f,-9.14f,1.22f,2.336f,1.17f,.059f,j==1?0x797d81:cast);
                    Pin(x-sign*.34f,3.27f+j*2.36f,-9.724f);
                }
                Plate(x,.89f,-9.65f,1.25f,1.8f,1.72f,.067f,cast);
                Plate(x,2.29f,-9.12f,1.23f,1.04f,1.14f,.036f,cast);
                Vector3 a=new Vector3(x-.614f,1.78f,-10.51f),b=new Vector3(x-.614f,2.81f,-9.73f);
                Vector3 across=Vector3.right*1.228f;
                Face(a,b,b+across,a+across,edge);
                Face(a,a+Vector3.forward*.92f,b+Vector3.forward*.14f,b,cast);
                Face(b+across,b+across+Vector3.forward*.14f,a+across+Vector3.forward*.92f,a+across,cast);
                Plate(sign*5.07f,3,-8.78f,.764f,6,1.54f,.055f,cast);
                Plate(sign*5.07f,.48f,-9.27f,.81f,.96f,.95f,.068f,edge);
                foreach(float offset in new[]{-.226f,.23f})
                    Plate(sign*(4.35f+offset),3,-9.165f,.092f,5.98f,.155f,.021f,steel);
                Plate(sign*4.35f,3.09f,-9.125f,.27f,5.59f,.024f,.012f,iron);
                Plate(sign*3.85f,8.03f,-8.61f,3.11f,2.54f,1.21f,.045f,cast);
                foreach(float px in new[]{1.17f,3.96f,5.04f})
                    foreach(float py in new[]{7.56f,8.69f})Pin(sign*px,py,-9.219f);
                Plate(sign*4.21f,9.07f,-9.36f,.28f,.54f,.34f,.053f,trim);
                Pin(sign*4.21f,8.92f,-9.534f);
                // Sockets and slats of the two recessed fan housings.
                float fx=sign*2.64f;
                Plate(fx,8.05f,-9.264f,1.57f,1.57f,.188f,.146f,trim);
                var p=new Vector3(fx,8.05f,-9.351f);
                Tube(p,p-Vector3.forward*.043f,.723f,steel,24);
                Tube(p,p-Vector3.forward*.071f,.661f,shadow,24);
                p.z-=.084f;
                for(int k=0;k<8;k++){
                    float angle=k*Mathf.PI/4;
                    var d=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);
                    var t=new Vector3(-d.y,d.x,0);
                    Face(p+d*.105f,p+d*.57f+t*.156f,p+d*.623f-t*.033f,p+d*.118f-t*.09f,0x57616c);
                }
                Tube(p,p-Vector3.forward*.081f,.16f,steel,12);
                for(int k=-4;k<=4;k++)
                    Plate(fx,8.05f+k*.131f,-9.478f,2*Mathf.Sqrt(.404f-k*k*.01716f),.021f,.029f,.006f,iron);
                foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})
                    Pin(fx+i*.624f,8.05f+j*.624f,-9.36f);
            }
            Plate(0,8.03f,-8.61f,4.56f,2.54f,1.21f,.04f,0x81858a);
            Plate(0,6.39f,-8.92f,11.03f,.775f,1.84f,.082f,cast);
            Plate(0,5.996f,-9.6f,8.12f,.071f,.35f,.018f,iron);
            for(int i=-2;i<=2;i++){
                Plate(i*2.738f,9.738f,-9.016f,2.71f,.851f,1.98f,.071f,i%2==0?edge:cast);
                Pin(i*2.738f+.87f,9.77f,-10.009f);
            }
            Plate(0,10.94f,-8.58f,10.13f,1.46f,.78f,.14f,iron);
            // Two clamped conduits end at the original interactive power socket.
            for(int k=0;k<2;k++){
                float u=.124f*k;
                var route=new[]{new Vector3(2.9f+u,7.31f,-9.31f),new Vector3(2.9f+u,6.92f,-9.9f),
                    new Vector3(3.06f+u,6.49f+u,-9.92f),new Vector3(4.83f+u,6.49f+u,-9.92f),
                    new Vector3(5+u,6.3f,-9.92f),new Vector3(5+u,5.78f,-9.64f),
                    new Vector3(5+u,1.8f-u,-9.64f),new Vector3(4.91f,1.61f-u,-9.64f),
                    new Vector3(4.619f,1.61f-u,-9.211f)};
                for(int j=1;j<route.Length;j++){
                    var overlap=(route[j]-route[j-1]).normalized*.023f;
                    Tube(route[j-1]-overlap,route[j]+overlap,.051f,trim,8);
                }
            }
            foreach(float y in new[]{2.24f,3.67f,5.12f})Plate(5.061f,y,-9.64f,.343f,.122f,.192f,.023f,iron);
            foreach(float x in new[]{3.47f,4.54f})Plate(x,6.554f,-9.92f,.129f,.338f,.17f,.019f,iron);
        }
        Entrance();
        Bake("A15 / Ana giriş",yard);
        // A16. A hollow bevel surrounds the recessed power receiver.
        void Receiver(){
            const int casing=0x526273, silver=0x84919c, contact=0xc37c48;
            const float x=4.35f,y=1.55f;
            Plate(x,y,-9.22f,.68f,.68f,.146f,.071f,trim);
            Plate(x,y,-9.296f,.594f,.592f,.049f,.066f,casing);
            foreach(int s in new[]{-1,1}){
                Plate(x+s*.311f,y,-9.32f,.059f,.252f,.077f,.019f,steel);
                foreach(int t in new[]{-1,1}){
                    Plate(x+s*.284f,y+t*.104f,-9.32f,.086f,.045f,.076f,.011f,steel);
                    var screw=new Vector3(x+s*.271f,y+t*.267f,-9.317f);
                    Tube(screw,screw-Vector3.forward*.021f,.019f,shadow,8);
                    Tube(screw,screw-Vector3.forward*.024f,.011f,steel,6);
                    Plate(x+s*.151f,y+t*.15f,-9.351f,.069f,.057f,.048f,.008f,casing,0,45);
                }
            }
            for(int k=0;k<2;k++)Plate(x+.239f+k*.021f,y+.267f-k*.021f,-9.327f,.049f,.009f,.014f,.003f,iron,0,47);
            Vector3 Point(int i,float radius,float z){
                float a=i*Mathf.PI/16;
                return new Vector3(x+radius*Mathf.Cos(a),y+radius*Mathf.Sin(a),z);
            }
            void Bevel(float r,float z,float outer,float depth,int tint){
                for(int i=0;i<32;i++)
                    Face(Point(i,r,z),Point(i+1,r,z),Point(i+1,outer,depth),Point(i,outer,depth),tint);
            }
            Bevel(.043f,-9.326f,.051f,-9.363f,shadow);
            Bevel(.051f,-9.363f,.113f,-9.363f,trim);
            Bevel(.113f,-9.363f,.151f,-9.351f,iron);
            Bevel(.151f,-9.351f,.163f,-9.397f,shadow);
            Bevel(.163f,-9.397f,.181f,-9.403f,silver);
            Bevel(.181f,-9.403f,.205f,-9.319f,casing);
            Tube(new Vector3(x,y,-9.321f),new Vector3(x,y,-9.327f),.044f,0x060f18,24);
            for(int k=0;k<3;k++){
                var p=Quaternion.Euler(0,0,k*120)*Vector3.up*.104f;
                Plate(x+p.x,y+p.y,-9.377f,.064f,.092f,.044f,.008f,0x633d2b,0,k*120);
                Plate(x+p.x,y+p.y,-9.402f,.048f,.074f,.017f,.006f,contact,0,k*120);
            }
            Plate(x,y+.239f,-9.332f,.203f,.039f,.031f,.008f,shadow);
            Plate(x,y+.239f,-9.352f,.179f,.018f,.012f,.004f,0x235059);
            var receiver=Bake("A16 / Acil kilit güç prizi",yard);
            var properties=new MaterialPropertyBlock();
            properties.SetVector("_Socket",new Vector4(x,y,.239f,1));
            receiver.GetComponent<Renderer>().SetPropertyBlock(properties);
        }
        Receiver();

        // A15 side elevations. All heights are shared across the piers and service bays.
        void Facade(){
            const int cast=0x777e84, cap=0x888e91, inset=0x4c5662;
            void Stud(float x,float y,float z){
                var p=new Vector3(x,y,z);
                Tube(p,p-Vector3.forward*.026f,.062f,trim,8);
            }
            for(int side=-1;side<=1;side+=2){
                for(int bay=0;bay<4;bay++){
                    float bx=side*(8.5f+5*bay),pier=bx+side*2.5f;
                    // Continuous cast courses on both sides of the lock, keyed into the piers.
                    Plate(bx,2.55f,-8.086f,3.81f,4.94f,.204f,.01f,trim);
                    for(int row=0;row<2;row++){
                        float h=row==0?1.955f:3.982f;
                        float face=row==0?-8.396f:-8.36f;
                        float split=((bay+row)%2==0?.57f:-.57f)*side;
                        for(int part=0;part<2;part++){
                            float left=part==0?-1.903f:split+.014f;
                            float right=part==0?split-.014f:1.903f;
                            float mid=bx+(left+right)*.5f;
                            Plate(mid,h,face+.16f,right-left,1.996f,.32f,.046f,
                                (part+row+bay)%2==0?cast:0x717980);
                            foreach(float offset in new[]{left+.205f,right-.205f}){
                                Stud(bx+offset,h+.69f,face-.002f);
                                Stud(bx+offset,h-.69f,face-.002f);
                            }
                        }
                    }
                    Plate(bx,.451f,-8.29f,3.81f,.902f,.82f,.053f,inset);
                    Plate(bx,.912f,-8.446f,3.81f,.116f,.496f,.035f,cast);
                    // Steel cleats tie the upper band into both ends of each bay.
                    foreach(int end in new[]{-1,1}){
                        float x=bx+end*1.49f;
                        Plate(x,4.875f,-8.46f,.217f,.395f,.266f,.034f,trim);
                        Stud(x,4.82f,-8.595f);
                    }
                    Plate(bx,5.29f,-8.4f,3.78f,.58f,.87f,.036f,cap);
                    Plate(bx,6.68f,-8.12f,3.78f,2.22f,.31f,.037f,iron);
                    Plate(bx,8.51f,-8.18f,3.78f,1.46f,.42f,.062f,cast);
                    Plate(bx,10.45f,-8.24f,3.78f,2.39f,.54f,.04f,cap);
                    Plate(bx,13.04f,-8.17f,3.78f,2.83f,.39f,.05f,inset);
                    Plate(bx,15.76f,-8.23f,3.78f,2.62f,.51f,.045f,cast);
                    Plate(bx,17.55f,-8.55f,5.01f,.88f,1.57f,.083f,cap);
                    // Return the duct ends into the massive columns and bolt the saddles to the wall.
                    for(int j=0;j<2;j++){
                        float py=6.19f+j*.91f,r=j==0?.264f:.162f;
                        Tube(new Vector3(bx-1.98f,py,-8.68f),new Vector3(bx+1.98f,py,-8.68f),r,j==0?trim:0x674d44,12);
                        foreach(int k in new[]{-1,1}){
                            Vector3 m=new Vector3(bx+k*1.28f,py,-8.68f);
                            Plate(m.x,py,-8.36f,.25f,.69f,.53f,.038f,trim);
                            Tube(m-Vector3.right*.073f,m+Vector3.right*.073f,r+.046f,steel,12);
                        }
                    }
                    // Louvers sit inside the same recessed cassette, with a continuous lower sill.
                    Plate(bx,13.03f,-8.411f,3.06f,1.93f,.23f,.144f,trim);
                    Plate(bx,13.03f,-8.534f,2.83f,1.69f,.06f,.09f,shadow);
                    for(int k=-3;k<=3;k++)Plate(bx,13.03f+k*.217f,-8.619f,2.74f,.112f,.21f,.032f,inset);
                    Plate(bx,12.05f,-8.51f,3.17f,.14f,.64f,.029f,steel);
                    foreach(int k in new[]{-1,1}){
                        Stud(bx+k*1.43f,8.55f,-8.394f);
                        Stud(bx+k*1.43f,11.17f,-8.515f);
                        Stud(bx+k*1.43f,16.23f,-8.491f);
                    }
                    Plate(pier,2.41f,-9.16f,1.57f,4.8f,1.38f,.21f,inset);
                    Plate(pier,.63f,-9.55f,1.65f,1.25f,1.27f,.12f,cast);
                    for(int j=0;j<4;j++)
                        Plate(pier,6.47f+j*3.34f,-9.29f,1.29f,3.314f,.55f,.055f,j%2==0?cast:inset);
                    Plate(pier,17.89f,-9.26f,1.4f,1.19f,.85f,.058f,cap);
                }
                Plate(side*6,14.31f,-9.24f,1.23f,8.31f,.57f,.066f,inset);
            }
            // Tie the shoulders into the central header without a second floating trim kit.
            for(int j=0;j<3;j++){
                float x=(j-1)*3.57f;
                Plate(x,14.31f,-8.21f,3.55f,5.28f,.52f,.072f,cast);
                Plate(x,17.49f,-8.68f,3.55f,1.04f,1.45f,.071f,cap);
                foreach(int k in new[]{-1,1})Stud(x+k*1.32f,16.41f,-8.477f);
            }
            Plate(0,18.56f,-8.29f,12.04f,1.07f,.92f,.073f,inset);
        }
        Facade();
        Bake("A15 / Cephe ve servis kanalları",yard);
        // A04. Eight-sided contours share the mitred corners across the canopy and lookout.
        Vector3[] Rim(float x,float y,float z,float w,float d,float c){
            return new[]{
                new Vector3(x-w+c,y,z-d),new Vector3(x+w-c,y,z-d),
                new Vector3(x+w,y,z-d+c),new Vector3(x+w,y,z+d-c),
                new Vector3(x+w-c,y,z+d),new Vector3(x-w+c,y,z+d),
                new Vector3(x-w,y,z+d-c),new Vector3(x-w,y,z-d+c)};
        }
        void Band(Vector3[] lo,Vector3[] hi,int col,bool straps=false){
            for(int i=0;i<8;i++){
                int j=(i+1)%8;
                Face(lo[i],hi[i],hi[j],lo[j],col);
                if(!straps || i%2!=0)continue;
                for(int k=0;k<4;k++){
                    float t=.07f+.286f*k;
                    Vector3 a=Vector3.Lerp(lo[i],lo[j],t),b=Vector3.Lerp(hi[i],hi[j],t);
                    Tube(a,b,.15f,trim,4);
                    Tube(b,b+Vector3.up*.085f,.076f,steel,8);
                }
            }
        }
        Vector3[] Eave(float y,float grow)=>Rim(11.5f,y,-41,3.82f+grow,4.55f+grow,.38f+grow*.55f);
        Band(Eave(3.37f,0),Eave(3.37f,.81f),shadow);
        Band(Eave(3.37f,.81f),Eave(3.57f,.81f),iron);
        Band(Eave(3.57f,.81f),Eave(4.16f,.1f),0x455366,true);
        Vector3[] Cabin(float y,float grow)=>Rim(11.12f,y,-41.45f,1.97f+grow,2.13f+grow,.69f);
        Band(Cabin(4.63f,0),Cabin(5.76f,0),0x354354);
        Band(Cabin(5.76f,0),Cabin(5.85f,.055f),steel);
        var sill=Cabin(5.85f,.055f);
        var brow=Cabin(6.85f,.24f);
        Band(sill,brow,0x090f19);
        for(int i=0;i<8;i++){
            Tube(sill[i],brow[i],.088f,trim,6);
            Tube(brow[i],brow[(i+1)%8],.076f,steel,6);
            Tube(sill[i],sill[(i+1)%8],.06f,iron,6);
        }
        Band(brow,Cabin(6.93f,.4f),shadow);
        Band(Cabin(6.93f,.4f),Cabin(7.18f,.4f),trim);
        Band(Cabin(7.18f,.4f),Cabin(7.18f,0),steel);
        var roof=Cabin(7.18f,0);
        for(int i=1;i<7;i+=2)Face(roof[0],roof[i],roof[i+1],roof[i+2],0x485461);
        for(int i=0;i<3;i++){
            var a=new Vector3(i==2?10:12+i*.38f,7.18f,i==2?-40:-42);
            Tube(a,a+Vector3.up*.12f,.31f,iron,8);
            Tube(a,a+Vector3.up*.54f,.145f,trim,8);
            if(i<2)Tube(a,a+Vector3.up*(2.55f-i),.045f,steel,8);
            else Tube(a+Vector3.up*.53f,a+Vector3.up*.62f,.27f,steel,8);
        }
        for(int i=0;i<2;i++){
            float z=-44.86f+i*.36f;
            Vector3[] path={new Vector3(7.9f,.76f,z),new Vector3(6.88f,.76f,z),
                new Vector3(6.62f,1.02f,z),new Vector3(6.62f,4.96f,z),
                new Vector3(6.9f,5.24f,z),new Vector3(8.68f,5.24f,z),new Vector3(8.68f,4.66f,z)};
            for(int k=1;k<path.Length;k++){
                Vector3 overlap=(path[k]-path[k-1]).normalized*.06f;
                Tube(path[k-1]-overlap,path[k]+overlap,.132f,trim,10);
            }
            foreach(float y in new[]{1.35f,3.13f,4.72f}){
                Tube(new Vector3(6.62f,y,z),new Vector3(6.62f,y+.12f,z),.17f,iron);
                Plate(7.21f,y+.06f,z,1.09f,.095f,.12f,.02f,iron);
            }
        }
        Cable(new Vector3(12,7.58f,-42),new Vector3(14.8f,6.1f,-24),1.96f,.061f);
        Tube(new Vector3(14.8f,0,-24),new Vector3(14.8f,6.36f,-24),.14f,iron);
        Cable(new Vector3(14.8f,6.1f,-24),new Vector3(11,9.65f,-9.16f),1.63f,.057f);
        // Turret swivel, barrel shrouds and paired optical sensors.
        for(int i=0;i<3;i++){
            float x=-11+i*5;
            // A06 fixed collar and anchors, clear of the rotating assembly.
            Tube(new Vector3(x,1.36f,-36),new Vector3(x,1.48f,-36),1.27f,iron,16);
            Tube(new Vector3(x,1.49f,-36),new Vector3(x,1.61f,-36),1.19f,shadow,16);
            for(int k=0;k<16;k++){
                float a=(k+.5f)*Mathf.PI/8;
                var pin=new Vector3(x+1.204f*Mathf.Cos(a),1.48f,-36+1.204f*Mathf.Sin(a));
                Tube(pin,pin+Vector3.up*.047f,.044f,steel,6);
            }
            foreach(int side in new[]{-1,1}){
                float foot=x+side*.855f;
                Plate(foot,.69f,-36,.33f,1.35f,2.17f,.083f,iron);
                Plate(foot,.16f,-36,.45f,.31f,2.26f,.066f,trim);
                foreach(int face in new[]{-1,1}){
                    float z=-36+face*1.094f;
                    Plate(foot,.84f,z,.18f,.89f,.043f,.043f,trim);
                    Plate(foot,1.06f,z,.18f,.113f,.051f,.011f,0x8e3830);
                    foreach(float y in new[]{.49f,1.19f})
                        Tube(new Vector3(foot,y,z),new Vector3(foot,y,z+face*.048f),.048f,steel,6);
                }
            }
            if(i==2){
                // Keep the interactive block visible through the three readout slots.
                Plate(.069f,1.33f,-36,1.09f,.86f,.105f,.088f,iron,-90);
                Plate(.139f,1.37f,-36,.91f,.29f,.046f,.033f,shadow,-90);
                foreach(int side in new[]{-1,1}){
                    Plate(.144f,1.37f,-36+side*.41f,.095f,.67f,.067f,.024f,trim,-90);
                    Plate(.153f,1.37f,-36+side*.13f,.031f,.61f,.055f,.01f,iron,-90);
                    Plate(.147f,1.37f+side*.30f,-36,.79f,.074f,.066f,.019f,trim,-90);
                    Cable(new Vector3(.075f,.99f,-36+side*.28f),new Vector3(.079f,.57f,-36+side*.18f),.11f,.032f);
                }
                Plate(.176f,1.37f,-36,.43f,.051f,.025f,.01f,cold,-90);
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
            Panel("wall_panel",14.74f,2.23f,-41+side*2.68f,2.42f,3.58f,90);
            for(int j=0;j<4;j++){
                float z=-64+j*5;
                float y=Mathf.Clamp((z+54)*.25f,-2,0);
                float x=-4+side*3.55f;
                Block("Pist kenarı",x,y+.13f,z,.49f,.31f,.94f,Black,2,false);
                Block("Pist ışığı",x,y+.3f,z,.22f,.04f,.51f,j==1&&side<0?0x50372b:0xe59545,3,false);
            }
            for(int j=0;j<3;j++){
                float z=-29+j*5;
                Panel("trim",side*8,.69f,z-.96f,1.19f,1.04f);
                Panel("jbox",side*7.3f,.72f,z,.74f,.8f,side*90);
            }
        }
        Panel("jbox",13.52f,.58f,-42.26f,.72f,.65f,90);

        for(int j=0;j<3;j++){
            float z=-37.94f-j*.86f;
            Block("Sigorta kanalı",14.55f,2.83f,z,.25f,2.45f,.15f,Iron,2,false);
        }
        Block("Kablo tavası",14.36f,3.49f,-41,.36f,.28f,7.9f,Black,2,false);
        Panel("wall_band",14.21f,3.48f,-41,7.9f,.29f,90);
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
        // Faceted guard monument around the existing plaza collision core. Replaced by GroundWalk.Statue.cs.
        if(!StatueReady){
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
        }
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
        // Tavana gömülü kablo kanalı kapıdan önce bir kutuda biter.
        for(int i=0;i<7;i++){
            float z=i-7.5f,x=-(z+8)*.25f;
            Plate(x,4.352f,z,.66f,.075f,.97f,.02f,trim);
            Plate(x,4.31f,z,.36f,.026f,.80f,.008f,shadow);
        }
        Plate(-1.76f,4.30f,-.96f,.92f,.20f,.24f,.05f,steel);
        // Borular yan duvardan çıkar, tavan köşesini izler ve mühürden önce tavana girer.
        void Run(Vector3[] path,float radius,int color){
            Vector3 last=path[0];
            for(int i=1;i<path.Length-1;i++){
                Vector3 p=path[i],a=p+(path[i-1]-p).normalized*.21f,b=p+(path[i+1]-p).normalized*.21f;
                Tube(last,a,radius,color,10);
                last=a;
                for(int k=1;k<=5;k++){
                    float t=k/5f;
                    var q=(1-t)*(1-t)*a+2*t*(1-t)*p+t*t*b;
                    Tube(last,q,radius,color,10);
                    last=q;
                }
            }
            Tube(last,path[path.Length-1],radius,color,10);
        }
        foreach(int side in new[]{-1,1}){
            Vector3 Lane(float z,float inset)=>new Vector3(-(z+8)*.25f+side*(3.47f-inset),4.07f,z);
            for(int j=0;j<2;j++){
                float inset=j*.225f,radius=j==0?.088f:.062f;
                float from=-7.25f+j*.34f,to=-1.22f-j*.30f;
                Vector3 a=Lane(from,inset),b=Lane(to,inset),wall=a+Vector3.right*(side*(.30f+inset));
                Run(new[]{wall,a,b,b+Vector3.up*.33f},radius,j==0?rust:trim);
                // Duvar ve tavan flanşları
                Plate(wall.x-side*.03f,wall.y,wall.z,.36f,.36f,.07f,.075f,steel,-14.036f+side*90);
                Tube(b+Vector3.up*.235f,b+Vector3.up*.31f,radius+.085f,steel,12);
                Tube(b+Vector3.up*.20f,b+Vector3.up*.24f,radius+.036f,iron,12);
            }
            // Askı kelepçeleri iki boruyu birlikte tavana bağlar.
            for(int j=0;j<4;j++){
                float z=-6.35f+j*1.42f;
                Vector3 a=Lane(z,0),b=Lane(z,.225f);
                Vector3 along=new Vector3(-.25f,0,1).normalized*.036f;
                Tube(a-along,a+along,.112f,steel,10);
                Tube(b-along,b+along,.085f,steel,10);
                Plate((a.x+b.x)*.5f,4.225f,z,.46f,.05f,.085f,.014f,iron);
                Tube(new Vector3((a.x+b.x)*.5f,4.23f,z),new Vector3((a.x+b.x)*.5f,4.40f,z),.027f,steel,6);
            }
        }
        Bake("Karantina • Geçiş ve meydan",yard);
        // Mühür kanadı ve tabelalar: GroundWalk.Locks.cs
        // Broken pavement radiates from the landing feet. Keep the exit and hatch landing pad flat.
        void Touchdown(){
            var r=new System.Random(903);
            Vector3 center=new Vector3(-4,-1.967f,-70);
            for(int i=0;i<26;i++){
                float angle=(i+(float)r.NextDouble()*.45f)*Mathf.PI/13;
                var dir=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                var tangent=Vector3.Cross(dir,Vector3.up);
                Vector3 prev=center+dir*1.21f;
                for(int k=1;k<=5;k++){
                    var next=center+dir*(1.21f+k*.36f)+tangent*r.Next(-12,13)*.01f;
                    var width=tangent*(.052f-k*.008f);
                    Face(prev-width,prev+width,next+width,next-width,0x161923);
                    if(k==3 && dir.z<.57f){
                        var p=next+dir*.15f;
                        Plate(p.x,p.y+.023f,p.z,.26f+.01f*r.Next(37),.13f,.35f,.047f,
                            i%3==0?0x747378:0x454857,angle*Mathf.Rad2Deg,r.Next(-22,23));
                        Tube(p,p+Vector3.up*.093f,.078f,0x313540,6);
                    }
                    prev=next;
                }
            }
            foreach(int side in new[]{-1,1})for(int j=0;j<8;j++){
                float z=-30.5f+j*3;
                Plate(side*15.78f,1,z,2.97f,1.99f,.31f,.066f,0x656970,90);
                Plate(side*15.77f,1.94f,z,2.98f,.18f,.46f,.035f,trim,90);
                Plate(side*15.59f,1,z-1.41f,.19f,2.06f,.26f,.048f,iron,90);
            }
        }
        Touchdown();
        Bake("Pist / Darbe ve çevre duvarları",yard);
        // A09. The stationary seal is a hollow octagon, independent of the launch door.
        void PodFrame(){
            const int alloy=0x606d79, edge=0x81909d, skin=0x455262;
            Vector3[] LoopAt(float w,float h,float cut,float z){
                Vector3 P(float x,float y)=>new Vector3(-4+x,-.46f+y,z);
                return new[]{P(-w,-h+cut),P(-w,h-cut),P(-w+cut,h),P(w-cut,h),
                    P(w,h-cut),P(w,-h+cut),P(w-cut,-h),P(-w+cut,-h)};
            }
            void Bridge(Vector3[] a,Vector3[] b,int color){
                for(int i=0;i<8;i++){
                    int j=(i+1)%8;
                    Face(a[i],a[j],b[j],b[i],color);
                }
            }
            var throat=LoopAt(1.17f,1.49f,.24f,-68.83f);
            var lip=LoopAt(1.17f,1.49f,.24f,-68.24f);
            Bridge(throat,lip,shadow);
            Bridge(lip,LoopAt(1.24f,1.55f,.26f,-68.22f),iron);
            Bridge(LoopAt(1.24f,1.55f,.26f,-68.22f),LoopAt(1.32f,1.65f,.29f,-68.22f),edge);
            Bridge(LoopAt(1.32f,1.65f,.29f,-68.22f),LoopAt(1.62f,1.82f,.47f,-68.41f),alloy);
            Bridge(LoopAt(1.62f,1.82f,.47f,-68.41f),LoopAt(1.62f,1.82f,.47f,-71.53f),skin);
            Bridge(LoopAt(1.32f,1.65f,.29f,-68.84f),throat,trim);
            Plate(-4,-.46f,-71.53f,3.24f,3.64f,.13f,.47f,skin);
            Plate(-4,-.48f,-71.14f,2.24f,2.68f,.145f,.31f,trim);
            Plate(-4,1.39f,-70,1.48f,.105f,1.68f,.05f,alloy);
            for(int s=-1;s<=1;s+=2){
                float x=-4+s*1.63f;
                Plate(x,-.37f,-70,1.55f,2.34f,.14f,.29f,trim,90);
                Plate(x+s*.075f,-.37f,-70,1.38f,2.17f,.066f,.27f,skin,90);
                Plate(x+s*.12f,.46f,-70,.52f,.14f,.025f,.03f,0x8b3835,90,-15);
                Plate(-4+s*.93f,1.393f,-70,.43f,.09f,2.76f,.035f,alloy);
                foreach(float z in new[]{-71.04f,-68.96f}){
                    Plate(x,-.29f,z,.72f,2.18f,.125f,.166f,alloy,90);
                    Plate(x+s*.05f,-1.23f,z,.66f,.74f,.24f,.105f,skin,90);
                    var ankle=new Vector3(x+s*.25f,-1.87f,z);
                    Tube(new Vector3(x,-1.29f,z),ankle,.107f,steel);
                    Tube(new Vector3(x,-1.29f,z),Vector3.Lerp(new Vector3(x,-1.29f,z),ankle,.55f),.143f,iron);
                    Plate(ankle.x,-1.94f,z,.51f,.12f,.56f,.048f,alloy);
                    Tube(ankle-Vector3.forward*.155f,ankle+Vector3.forward*.155f,.107f,trim);
                }
                float jamb=-4+1.423f*s;
                Plate(jamb,.27f,-68.324f,.273f,.54f,.166f,.059f,shadow);
                foreach(float y in new[]{.17f,.37f}){
                    var p=new Vector3(jamb,y,-68.251f);
                    Tube(p,p+Vector3.forward*.102f,.091f,steel);
                    Tube(p,p+Vector3.forward*.115f,.059f,shadow);
                }
                foreach(float y in new[]{-1.23f,.31f}){
                    Plate(-4+s*1.23f,y,-68.19f,.21f,.29f,.126f,.037f,steel);
                    Plate(-4+s*1.23f,y,-68.115f,.113f,.166f,.043f,.016f,shadow);
                    Plate(-4+s*1.242f,y,-68.853f,.061f,.205f,.046f,.022f,0x89dc83);
                }
            }
        }
        PodFrame();
        Bake("A09 / Kapsül",yard);
        // A10. A separate solid backing, rail pairs and amber pins travel with the hatch.
        Plate(-4,-.46f,-68.55f,2.43f,3.04f,.24f,.22f,iron);
        Plate(-4,-.46f,-68.411f,2.25f,2.86f,.083f,.23f,trim);
        foreach(int s in new[]{-1,1}){
            float rail=-4+s*.752f;
            foreach(int offset in new[]{-1,1}){
                float x=rail+.068f*offset;
                Tube(new Vector3(x,-1.84f,-68.778f),new Vector3(x,.91f,-68.778f),.034f,steel,8);
            }
            Plate(rail,-.46f,-68.818f,.272f,.348f,.105f,.042f,trim);
            Plate(rail,-.46f,-68.88f,.147f,.17f,.051f,.023f,shadow);
            Plate(rail+s*.155f,-.46f,-68.922f,.365f,.066f,.052f,.014f,lamp);
        }
        Bake("A10 / Ayrılma kapağı",hatch);
        // A11. Wrecks use local coordinates, nose toward -Z.
        void Dropship(int version,float x,float y,float z,float yaw,float size){
            const int hull=0x536171, ashPlate=0x737e88, glass=0x172330, soot=0x111620, band=0x8c393e;
            Vector3[] Section(float depth,float width,float floor,float roof,float cut,float dx=0){
                Vector3 P(float u,float v)=>new Vector3(u+dx,v,depth);
                return new[]{P(-width,floor+cut),P(-width,roof-cut),P(-width+cut,roof),P(width-cut,roof),
                    P(width,roof-cut),P(width,floor+cut),P(width-cut,floor),P(-width+cut,floor)};
            }
            void Join(Vector3[] a,Vector3[] b,int color){
                for(int i=0;i<8;i++){
                    int j=(i+1)%8;
                    Face(a[i],b[i],b[j],a[j],i==6?iron:color);
                }
            }
            var nose=Section(-3.03f,.36f,.28f,.84f,.13f,.095f);
            nose[1]+=new Vector3(.11f,-.09f,.16f);
            var chin=Section(-2.53f,.67f,.08f,1.18f,.23f);
            var cabin=Section(-1.29f,1,.02f,1.52f,.24f);
            var front=Section(-.98f,1.16f,0,1.96f,.29f);
            var rear=Section(1.45f,1.12f,0,1.89f,.27f);
            var end=Section(2.72f,.77f,.24f,1.58f,.16f);
            for(int i=1;i<7;i+=2){
                Face(nose[0],nose[i],nose[i+1],nose[i+2],hull);
                Face(end[i+2],end[i+1],end[i],end[0],iron);
            }
            Join(nose,chin,ashPlate);Join(chin,cabin,hull);Join(cabin,front,trim);
            Join(front,Section(-.76f,1.16f,0,1.96f,.29f),ashPlate);
            Join(Section(-.76f,1.16f,0,1.96f,.29f),rear,iron);
            Join(rear,end,hull);
            var wind=Section(-2.56f,.48f,.92f,1.27f,.12f);
            var brow=Section(-1.53f,.68f,1.18f,1.935f,.13f);
            Join(wind,brow,glass);
            Join(brow,Section(-.97f,.73f,1.24f,1.99f,.14f),hull);
            for(int i=0;i<5;i++){
                Tube(wind[i],brow[i],.039f,ashPlate,6);
                Tube(wind[i],wind[i+1],.038f,trim,6);
                Tube(brow[i],brow[i+1],.044f,steel,6);
            }
            Tube((wind[2]+wind[3])*.5f,(brow[2]+brow[3])*.5f,.044f,trim,6);
            Plate(0,1.967f,.16f,1.78f,.1f,2.13f,.045f,hull);
            Plate(0,2.023f,-.37f,1.76f,.019f,.39f,.009f,band);
            for(int k=0;k<6;k++)Plate(0,2.03f,.52f+k*.1f,.64f,.042f,.057f,.012f,iron);
            foreach(int s in new[]{-1,1}){
                // Recessed cargo compartment, exposed hoops and hanging conduits.
                Plate(s*1.16f,.86f,-.08f,1.27f,1.09f,.06f,.12f,soot,90);
                foreach(float u in new[]{-.75f,.57f})
                    Plate(s*1.22f,.91f,u,.21f,1.29f,.23f,.063f,hull,90);
                for(int k=0;k<4;k++){
                    float u=-.57f+k*.29f;
                    Tube(new Vector3(s*1.22f,.31f,u),new Vector3(s*1.22f,1.33f,u+.08f),.034f,trim,6);
                }
                Plate(s*1.17f,.27f,-.06f,1.61f,.23f,.55f,.085f,hull,90);
                Cable(new Vector3(s*1.28f,1.33f,.22f),new Vector3(s*1.47f,.33f,-.52f),.46f,.023f);
                // Short swept wings with a kinked skin and an exposed spar bay.
                bool broken=s==(version==1?-1:1);
                Vector3 Wing(float u,float v,float h)=>new Vector3(s*u,h,v+.19f*u);
                void Skin(float a,float b,float ha,float hb,float wa,float wb,int tint){
                    var p=Wing(a,-wa,ha);var q=Wing(a,wa,ha);
                    var r=Wing(b,wb,hb);var t=Wing(b,-wb,hb);
                    if(s<0){(p,q)=(q,p);(r,t)=(t,r);}
                    var down=Vector3.down*.155f;
                    Face(p,q,r,t,tint);Face(t+down,r+down,q+down,p+down,trim);
                    Face(p,t,t+down,p+down,hull);Face(q,q+down,r+down,r,hull);
                    Face(t,r,r+down,t+down,iron);Face(p,p+down,q+down,q,iron);
                }
                Skin(.83f,1.89f,1.68f,1.62f,.94f,.78f,hull);
                Skin(1.9f,2.59f,1.62f,1.49f,.78f,.67f,ashPlate);
                float tip=broken?1.86f:1.09f;
                if(broken){
                    for(int k=-1;k<=1;k++)
                        Tube(Wing(2.51f,.47f*k,1.39f),Wing(3.22f,.37f*k,1.61f),.055f,trim,4);
                    Cable(Wing(2.5f,-.32f,1.43f),Wing(3,-.34f,1.01f),.12f,.02f);
                }else Skin(2.59f,3.19f,1.49f,1.03f,.67f,.54f,hull);
                if(!broken || version!=2)Skin(3.18f,3.97f,broken?1.67f:1.03f,tip,.54f,.41f,hull);
                float mx=s*1.04f;
                Plate(mx,1.56f,2.03f,1.04f,.96f,1.75f,.19f,hull);
                Plate(mx,1.56f,1.14f,.94f,.83f,.084f,.15f,soot);
                for(int k=-3;k<=3;k++)Plate(mx+.104f*k,1.56f,1.085f,.043f,.58f,.05f,.019f,trim);
                Tube(new Vector3(mx,1.55f,2.84f),new Vector3(mx,1.55f,3.31f),.42f,trim,12);
                Tube(new Vector3(mx,1.55f,3.31f),new Vector3(mx,1.55f,3.34f),.33f,soot,12);
                float fin=broken && version!=0?.55f:1.27f;
                Plate(mx+s*.18f,1.97f+fin*.44f,2.53f,.14f,fin,.83f,.055f,hull,0,-s*19);
                Plate(s*1.69f,1.44f,2.58f,broken?.61f:1.32f,.109f,.68f,.04f,trim,-s*12,-s*8);
            }
            var body=Bake("A11 / Nakliye "+(version+1),yard);
            body.position=new Vector3(x,y,z);
            body.rotation=Quaternion.Euler(version==0?10:3,yaw,version==1?8:-7);
            body.localScale=Vector3.one*size;
            var bounds=body.gameObject.AddComponent<BoxCollider>();
            bounds.size=new Vector3(2.55f,1.94f,5.8f);bounds.center=Vector3.up*.86f;
        }
        Dropship(0,7,-.6f,-56,149,1.33f);
        Dropship(1,-11,.04f,-43,-43,.83f);
        Dropship(2,10,.05f,-21,36,.69f);
        // A12. One reusable barrier in local metres, aligned to the existing cover colliders.
        void Cover(){
            const int concrete=0x858486, chip=0xada398, rebar=0x6b4539;
            Plate(0,.155f,0,2.6f,.31f,.83f,.062f,0x696970);
            Plate(0,.376f,0,2.52f,.23f,.48f,.039f,concrete);
            Plate(.278f,.602f,0,1.98f,.245f,.269f,.018f,trim);
            Plate(.31f,.851f,0,1.934f,.302f,.475f,.04f,concrete);
            Plate(1.119f,.63f,0,.36f,.74f,.5f,.075f,0x747479);
            foreach(int side in new[]{-1,1}){
                Plate(.121f,.506f,side*.162f,1.863f,.049f,.092f,.012f,steel);
                Plate(.225f,.69f,side*.162f,1.703f,.043f,.092f,.012f,iron);
                Plate(.702f,.373f,side*.242f,.21f,.22f,.016f,.005f,0x883c40);
                Plate(.702f,.319f,side*.331f,.21f,.019f,.177f,.005f,0x873c41);
                foreach(float u in new[]{-.4f,.65f}){
                    Plate(u,.59f,side*.168f,.044f,.17f,.069f,.008f,trim);
                    foreach(float v in new[]{.39f,.848f})
                        Tube(new Vector3(u,v,side*.234f),new Vector3(u,v,side*.253f),.029f,iron,8);
                }
            }
            foreach(float u in new[]{-.84f,.94f}){
                Plate(u,.163f,0,.222f,.326f,1.1f,.026f,concrete);
                foreach(int side in new[]{-1,1}){
                    Vector3 a=new Vector3(u,.317f,side*.54f),b=new Vector3(u,.45f,side*.21f);
                    Tube(a,b,.138f,concrete,4);
                }
            }
            for(int k=0;k<6;k++){
                float u=-1.17f+k*.098f,h=.402f+.097f*k;
                Plate(u,h*.5f,0,.124f,h,.455f,.041f,k%2==0?0x757476:concrete);
                Tube(new Vector3(u,h-.014f,-.207f),new Vector3(u,h+.018f,.21f),.055f,chip,6);
            }
            for(int k=0;k<3;k++){
                var a=new Vector3(-1.14f+k*.236f,.39f+.235f*k,.077f-k*.078f);
                var b=a+new Vector3(-.06f,.147f,0);
                Tube(a,b,.021f,rebar,6);
                Tube(b,b+new Vector3(k==2?-.19f:.027f,k==2?-.032f:.126f,.022f),.021f,rebar,6);
            }
            var template=Bake("A12 / Mevzi",yard);
            for(int j=0;j<yardCover.Count;j++){
                var obj=j==0?template:Instantiate(template,yard);
                var box=yardCover[j];
                obj.position=new Vector3(box.position.x,0,box.position.z);
                obj.rotation=box.rotation;
                obj.localScale=new Vector3(1,box.localScale.y,1);
            }
            yardCover.Clear();
        }
        Cover();
        // A13. Local +X points away from the runway after placement.
        void BrokenMast(){
            Plate(0,.064f,0,1.47f,.128f,1.37f,.035f,trim);
            Plate(0,.349f,0,.82f,.53f,.82f,.055f,0x535e68);
            Vector3 Post(float t)=>new Vector3(t<1.7f?0:t<2.53f?-.34f*(t-1.7f):-.235f+(t-2.53f)*.408f,t,0);
            Vector3 Corner(int i,float h)=>Post(h)+new Vector3(i==0||i==3?-.245f:.245f,0,i<2?-.245f:.245f);
            for(int i=0;i<4;i++){
                var p=Corner(i,0)*2.24f;
                Tube(p,p+Vector3.up*.19f,.071f,steel,6);
                Tube(p+Vector3.up*.13f,Corner(i,.57f),.085f,trim,4);
                float[] levels={.55f,1.13f,1.7f,2.39f,2.63f,3.22f,3.81f,4.40f,4.99f,5.58f,6.17f,6.62f+.091f*i};
                for(int k=0;k<levels.Length-1;k++){
                    int j=(i+1)%4;
                    float h=levels[k],next=levels[k+1];
                    var a=Corner(i,h);var b=Corner(j,h);
                    Tube(a,b,.034f,trim,4);
                    if(k==3){
                        Cable(a,Corner(j,next),.092f,.016f);
                        Tube(a,Corner(i,h+.069f),.038f,0xab6947,4);
                        continue;
                    }
                    Tube(a,Corner(i,next),.061f,0x667480,4);
                    if(k<levels.Length-2)Tube(a,Corner(j,next),.031f,trim,4);
                }
            }
            foreach(float h in new[]{4.47f,5.72f}){
                var p=Post(h)+new Vector3(-.56f,0,0);
                Tube(p,Post(h),.049f,steel);
                Plate(p.x,h,0,.265f,.7f,.38f,.034f,iron,0,-22);
                for(int k=-4;k<=4;k++)
                    Plate(p.x+k*.026f,h+k*.063f,.205f,.219f,.042f,.038f,.012f,steel,0,-22);
                Cable(p-Vector3.up*.29f,Post(h-.41f),.235f,.018f);
            }
            var box=Post(3.61f)+new Vector3(.43f,0,0);
            Plate(box.x,box.y,0,.39f,.7f,.39f,.057f,trim,0,-22);
            Plate(box.x,box.y,.21f,.27f,.55f,.066f,.024f,steel,0,-22);
            var aerial=Post(5.31f)+Vector3.right*.67f;
            Tube(Post(5.31f),aerial,.061f,trim);
            var tilt=new Vector3(.21f,.55f,0);
            Tube(aerial-tilt,aerial+tilt,.024f,steel);
            Tube(aerial-tilt*.19f,aerial+tilt*.19f,.058f,trim);
            for(int j=0;j<2;j++){
                var last=box+new Vector3(.1f*j,-.26f,.13f);
                var start=last;
                for(int k=1;k<=16;k++){
                    float t=k/16f;
                    var next=Vector3.Lerp(start,aerial-Vector3.right*.2f,t)
                        -Vector3.up*((1.63f+j*.81f)*4*t*(1-t));
                    Tube(last,next,.024f,shadow,6);
                    last=next;
                }
            }
            var mast=Bake("A13 / Haberleşme direği",yard);
            mast.position=new Vector3(-9.8f,0,-26);
            mast.rotation=Quaternion.Euler(0,158,0);
        }
        BrokenMast();
        // A03 kilidi ve kanatları: GroundWalk.Locks.cs
    }
    void BuildBattlefield(){
        var sky=eye.GetComponent<Skybox>();
        if(!sky)sky=eye.gameObject.AddComponent<Skybox>();
        var night=Resources.Load<Shader>("VeyraNight");
        if(night && night.isSupported){
            sky.material=surfaces[-2]=new Material(night);
            surfaces[-2].SetTexture("_Clouds",Resources.Load<Texture2D>("YardKit/A20"));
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
        for(int j=0;j<7;j++){
            float x=j%2==0?5.2f:-10.3f;
            float z=-48+j*4.65f;
            if(j==1 || j==3)continue;
            float h=.56f+.21f*rng.Next(4);
            float turn=rng.Next(-35,36);
            var cover=Block("Kırık mevzi",x,h*.5f,z,2.6f,h,1.1f,Ash,1);
            cover.Rotate(0,turn,0);
            cover.GetComponent<Renderer>().enabled=false;
            yardCover.Add(cover);
            for(int k=0;k<4;k++)rng.Next(-23,23); // Keep the shrapnel placement stable.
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
        // Wraparound slit with collision glass. Leave the central entrance clear.
        foreach(int side in new[]{-1,1}){
            float z=-41+side*4.25f, wing=-41+side*3;
            Block("Lintel",11.5f,3.52f,z,7.5f,1.34f,.54f,Ash,1);
            Block("Lintel",8,3.52f,wing,.42f,1.34f,3,Ash,1);
            Block("Frame",8,2,-41+side*1.55f,.5f,4,.24f,Black);
            Block("Post",8,2,z,.37f,4,.44f,Iron);
            Block("Glass",11.5f,2.08f,z,7.5f,1.6f,.12f,Black).GetComponent<Renderer>().enabled=false;
            Block("Glass",8,2.08f,wing,.12f,1.6f,3,Black).GetComponent<Renderer>().enabled=false;
            foreach(float y in new[]{1.32f,2.84f}){
                Block("Trim",11.5f,y,z,7.5f,.12f,.59f,Iron,2,false);
                Block("Trim",8,y,wing,.56f,.12f,3,Iron,2,false);
            }
            for(int j=0;j<4;j++){
                float x=8.6875f+1.875f*j;
                Block("Concrete",x,.65f,z,1.857f,1.3f,.56f,0x85888a-j*0x030303,1);
                Block("Foot",x,.24f,z,1.862f,.48f,.86f,Ash,1);
                Block("Parapet",x,4.86f,-41+side*4.81f,1.863f,.42f,.37f,Ash,1,false);
                Block("Parapet",11.5f+side*3.77f,4.86f,-44.45f+2.3f*j,.4f,.42f,2.28f,Ash,1,false);
                foreach(int k in new[]{-1,1})
                    Block("Tie",x+k*.64f,1.04f,z+side*.284f,.077f,.077f,.02f,Iron,2,false);
            }
            Block("Concrete",8,.65f,wing,.48f,1.3f,3,Ash,1);
            Block("Foot",8,.24f,wing,.8f,.48f,3,Ash,1);
        }
        Block("Lintel",8,3.74f,-41,.52f,1,3.1f,Ash,1);
        beacon=Block("A04 / Beacon",10,8,-40,.36f,.42f,.36f,0xc0f3ff,3,false);
        Block("Sehpa",13.94f,.47f,-41,1,.94f,4,Black);
        power=Block("Şebeke",13.64f,.91f,-44.05f,.13f,.53f,.53f,Blue,3,false);
        console=routeArt.YardProjection();
        gun=routeArt.PostWeapon();
        for(int i=0;i<3;i++){
            float x=-11+i*5;
            Block("Savunma kaidesi",x,.8f,-36,2,1.6f,2,Ash,1);
            Block("Taret",x,2.73f,-36,2.14f,2.28f,2.24f,Iron).GetComponent<Renderer>().enabled=false;
            foreach(int side in new[]{-1,1})
                Block("Devre dışı",x+side*.364f,3.04f,-38.05f,.31f,.31f,1.92f,Black).GetComponent<Renderer>().enabled=false;
        }
        scanner=Block("Taret tanısı",.05f,1.37f,-36,.15f,.64f,.84f,Orange,3,false);
        switchBox=new GameObject("A16 / Hedef").transform;
        switchBox.SetParent(yard,false);
        switchBox.position=new Vector3(4.35f,1.55f,-9.327f);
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
        hatch.GetComponent<Renderer>().enabled=false;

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
    // Elektrik atışı bu uzaklıktan bağlantıya ulaşır.
    internal const float ElectricReach=8;
    // Uzakta dar, yakında geniş nişan payı. Bağlantının hemen önündeki kasa ya da çerçeve engel sayılmaz.
    bool Wired(Transform t,float range){
        if(!t || !t.gameObject.activeInHierarchy)return false;
        Vector3 delta=t.position-eye.transform.position;
        float distance=delta.magnitude;
        if(distance>range || Vector3.Dot(eye.transform.forward,delta/distance)<Mathf.Lerp(.66f,.95f,distance/ElectricReach))return false;
        return !Physics.Raycast(eye.transform.position,delta/distance,out var hit,distance-.05f,PortPlayer.WorldMask,QueryTriggerInteraction.Ignore)
            || hit.transform==t || (hit.point-t.position).sqrMagnitude<.36f;
    }
    // Açılış dersleri: önce Öz, sonra çift zıplama, sonra atılma, en son kulübe. Hepsi sırayla, arada kısa nefes.
    Guide lesson=Guide.None;
    int lessonStep=-1;
    float lessonRest,lessonAt,gunAt=-99;
    bool powerTold;
    const string TowerGoal="Kule 03  /  Kulübeye git ve içine bak";
    void TickLessons(Vector3 pos){
        lesson=Guide.None;
        if(outside!=Outside.Crater && outside!=Outside.Gate)return;
        if(lessonStep<0){
            bool healed=!well.gameObject.activeSelf;
            if(!healed && pos.z< -46.5f)return;
            lessonStep=0;lessonAt=-1;
            lessonRest=Time.time+(healed?1.7f:.4f);
            if(outside==Outside.Crater)outside=Outside.Gate;
            HelmetHud.SetObjectiveSilent("Zırh iticilerini dene");
        }
        if(Time.time<lessonRest)return;
        if(lessonStep<2){
            bool done=lessonStep==0?player.AirJumpsDone>0:player.DashesDone>1;
            // Yapmayan oyuncu takılıp kalmaz, ders rapor beklenirken yeniden çıkar.
            if(done || (lessonAt>=0 && Time.time-lessonAt>16)){
                lessonRest=Time.time+(lessonAt<0?0:1.3f);
                lessonStep++;lessonAt=-1;
                return;
            }
            if(lessonAt<0)lessonAt=Time.time;
            lesson=lessonStep==0?Guide.Jump:Guide.Dash;
            return;
        }
        To(Outside.Guard,TowerGoal);
    }
    // Taret tanısı ekranın ortasında yazılır, bitince rapor kendiliğinden gider.
    public const float ScanDuration=6.4f;
    public float TurretScan => outside==Outside.Relay?reportAge:-1;
    public enum Guide { None, Essence, Tower, Weapon, Power, Log, Turret, Switch, Jump, Dash, Map }
    public Guide YardGuide(out Vector3 target){
        target=Vector3.zero;
        if(NeedsMap && !MapOpen){
            target=routeArt.PanelPoint;
            return Guide.Map;
        }
        if(InPod || LeavingPod || GuardLog || outside==Outside.Done || MapOpen)return Guide.None;
        var pos=transform.position;
        float distance=Vector3.Distance(pos,new Vector3(11.8f,1,-41));
        // Kalan hareket dersi, merkezin cevabı ya da kapının açılışı beklenirken yeniden çıkar.
        if(outside==Outside.Transmission || outside==Outside.Opening){
            if(player.AirJumpsDone==0)return Guide.Jump;
            if(player.DashesDone<2)return Guide.Dash;
        }
        if(lesson!=Guide.None)return lesson;
        if(outside<=Outside.Gate && player.currentHealth<PortPlayer.MAX_HEALTH && well.gameObject.activeSelf &&
           pos.z< -49 && Vector3.Distance(pos,well.position)<8.5f){
            target=well.position+Vector3.up*.24f;
            return Guide.Essence;
        }
        if(outside==Outside.Guard){
            if(distance>5.8f){
                target=new Vector3(7.5f,2.5f,-41);
                return Guide.Tower;
            }
            target=gun.position;
            return Guide.Weapon;
        }
        if(outside==Outside.Power){
            // Pompalı yeni alındı. Önce onu görsün, enerji dersi sonra gelsin.
            if(!powerTold)return Guide.None;
            target=power.position;return Guide.Power;
        }
        if(outside==Outside.Log){target=console.position;return Guide.Log;}
        if(outside==Outside.Turrets){target=scanner.position;return Guide.Turret;}
        if(outside==Outside.Unlock){target=switchBox.position;return Guide.Switch;}
        return Guide.None;
    }
    string YardHint(){
        if(outside==Outside.Hatch)return fuse<0?"[ E ]   Kapsül kapağını ayır":null;
        if(outside==Outside.Log && See(console))return "[ E ]   Nöbet raporunu oku";
        if(outside==Outside.Turrets && See(scanner))return "[ E ]   Taret hattını tara";
        if((outside==Outside.Power && powerTold && Wired(power,ElectricReach)) || (outside==Outside.Unlock && Wired(switchBox,ElectricReach)))
            return "[ 1 ] Tabanca  /  Sağ tuşu basılı tut ve bırak";
        if(outside<Outside.Unlock && See(switchBox,3.6f))return outside<=Outside.Power?"Kule 03 çevrimdışı":"Yetki bekleniyor";
        return null;
    }
    bool YardElectric(ref Vector3 target){
        if(outside==Outside.Done)return false;
        Transform socket=outside==Outside.Power?power:outside==Outside.Unlock?switchBox:null;
        if(!Wired(socket,ElectricReach)){
            if(Wired(socket,24))HelmetHud.Notice("BAĞLANTI UZAKTA   /   BİRAZ YAKLAŞ",1.6f);
            return true;
        }
        target=socket.position;
        if(socket==power)power.GetComponent<Renderer>().sharedMaterial=FinishYard(Green,3);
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
            Cue(steelHit,entry.position,.45f);
        }
        return true;
    }
    void SkipYard(bool warp){
        if(outside==Outside.Done)return;
        scoreComplete=true;consoleSound.Stop();wakeScore.Stop();holdScore.Stop();
        if(!horizonScore.isPlaying)horizonScore.Play();
        GuardLog=false;outside=Outside.Done;launch=-1;fuse=-1;
        hatch.gameObject.SetActive(false);gun.gameObject.SetActive(false);
        HideGate();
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
            if(Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)){
                BootTime=BootDuration;
            }else if(!podAudioPaused && Time.timeScale>0){
                float previous=BootTime;
                BootTime+=Time.unscaledDeltaTime;
                int key=HelmetHud.BootKey(previous,BootTime);
                if(key>=0 && podKeys[key%podKeys.Length])
                    consoleSound.PlayOneShot(podKeys[key%podKeys.Length]);
            }
            if(BootTime<BootDuration)return;
            consoleSound.Stop();
            Cue(receiveSignal,pos,.33f);
            outside=Outside.Hatch;
            titleStart=Time.time;
            HelmetHud.Leader("Hayattasın. Güzel. Fener kulesi kuzeyde. Yolun açık değil. Kendin aç.");
            return;
        }
        ShakeView();
        if(outside==Outside.Hatch){
            if(use && fuse<0){fuse=0;Cue(podVent,hatchStart,.9f);Cue(strike,pos,.3f);}
            if(fuse>=0)TickFuse();
            return;
        }
        if(LeavingPod && pos.z> -67.9f && player.body.isGrounded){
            drewPistol=true;
            player.ChangeState(PortPlayer.State.PISTOL);
            player.PlayEquip();
        }
        if(launch>=0)TickHatch();
        if(well.gameObject.activeSelf && Mathf.Abs(pos.x+4)<2 && Mathf.Abs(pos.z+51)<1.1f){
            player.currentHealth=PortPlayer.MAX_HEALTH;
            essencePipe.SetPropertyBlock(null);
            Shader.SetGlobalFloat("_YardSpillLive",0);
            well.gameObject.SetActive(false);Cue(receiveSignal,pos,.31f);
            HelmetHud.Notice("ÖZ   /   SAĞLIK YENİLENDİ",2.2f);
        }
        TickLessons(pos);
        if(outside==Outside.Gate && (pos.z> -13 || (pos.x>6 && pos.z> -46 && pos.z< -36))){
            To(Outside.Guard,TowerGoal);
            Cue(steelHit,entry.position,.48f);
        }
        if(outside==Outside.Guard && OnWeapon(gun)){
            gun.gameObject.SetActive(false);
            player.GiveWeapon(PortPlayer.State.SHOTGUN,24);
            To(Outside.Power,"");
            gunAt=Time.time;
        }else if(outside==Outside.Power && !powerTold){
            if(Time.time<gunAt+3.4f)return;
            powerTold=true;
            HelmetHud.SetObjectiveSilent("Tabancayla mavi bağlantıya güç ver");
        }else if(outside==Outside.Log && use && See(console)){
            GuardLog=true;player.CancelWindup();
        }else if(outside==Outside.Turrets && use && See(scanner)){
            scanner.GetComponent<Renderer>().sharedMaterial=FinishYard(Green,3);
            Cue(ping,pos);
            reportAge=0;
            To(Outside.Relay,"Taret hattı  /  Tanı sonucu alınıyor");
        }else if(outside==Outside.Relay){
            reportAge+=Time.deltaTime;
            if(reportAge<ScanDuration)return;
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
            TickOuterGate();
        }else if(outside==Outside.ApproachSeal){
            sealAge+=Time.deltaTime;
            if(sealAge<.65f || Mathf.Abs(pos.x-closed.x)>3.65f || pos.z<closed.z-2.65f)return;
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
        Shader.SetGlobalFloat("_YardSpillLive",0);
        ReleaseMenu();
        if(globe)Destroy(globe);
        foreach(var mesh in yardMeshes)if(mesh)Destroy(mesh);
        foreach(var m in surfaces.Values)if(m)Destroy(m);
        foreach(var o in lockAssets)if(o)Destroy(o);
    }
}
