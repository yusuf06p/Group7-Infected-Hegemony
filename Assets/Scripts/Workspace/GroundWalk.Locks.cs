using System.Collections.Generic;
using UnityEngine;
using Hegemony.Port;

// Dış kapının dönen kilidi ve iki yana açılması, karantina mührü ve tabelaları,
// kapsül kapağının basınçla fırlaması. Çizim ölçüleri Resources/Gates/A03.txt ve MUHUR.txt içinde.
public partial class GroundWalk
{
    readonly List<Object> lockAssets=new List<Object>();
    Transform gateRoot;
    readonly Transform[] gateHalves=new Transform[2],gateDogs=new Transform[2],gateRotor=new Transform[2],gateTeeth=new Transform[8];
    Material gatePaint;
    Vector3 gateHub;
    AudioClip podVent,podBlast,hatchClang,lockTurn,gateSlide;
    PuffCloud puffs;

    // Dış kapının açılış zamanları (saniye)
    const float GateTime=5.3f, ClawsOut=.35f, TurnStart=.85f, TurnEnd=2.25f, DogsOut=2.6f, SlideStart=2.8f;
    const float RotorTurn=67.5f;    // rotorun kesiği pençelerin arasından başlar, bu dönüşle dikişe oturur

    void BuildLocks(){
        podVent=Resources.Load<AudioClip>("Port/snd/PodVent");
        podBlast=Resources.Load<AudioClip>("Port/snd/PodBlast");
        hatchClang=Resources.Load<AudioClip>("Port/snd/HatchClang");
        lockTurn=Resources.Load<AudioClip>("Port/snd/LockTurn");
        gateSlide=Resources.Load<AudioClip>("Port/snd/GateSlide");
        puffs=PuffCloud.Create(yard);
        BuildOuterGate();
        BuildSeal();
        FinishRooms();
    }
    Material LockPaint(string texture,float pocket){
        var shader=Resources.Load<Shader>("Gates/YardGate");
        var image=Resources.Load<Texture2D>("Gates/"+texture);
        if(!shader || !image)return null;
        var m=new Material(shader){mainTexture=image};
        m.SetFloat("_Pocket",pocket);
        lockAssets.Add(m);
        return m;
    }
    const float GateScale=.0108f;           // m / px
    Transform GatePart(string table,char group,string label){
        var s=new PaintedGate.Sheet{scale=GateScale,map=new Vector4(431.7f,857,864,1152),
            origin=new Vector3(doorStart.x,0,doorStart.z)};
        s.Relief(table,group,0);
        return PaintedGate.Bake(label,s,gatePaint,gateRoot,lockAssets);
    }
    void BuildOuterGate(){
        var table=Resources.Load<TextAsset>("Gates/A03");
        gatePaint=LockPaint("GateA03",4.03f);
        if(!table || !gatePaint)return;
        surfaces[-603]=gatePaint;           // kule gücü ve kilit ışığı bu listeden dağıtılıyor
        entry.GetComponent<Renderer>().forceRenderingOff=true;
        gateRoot=new GameObject("A03 / Kayar kapı").transform;
        gateRoot.SetParent(yard,false);
        gateHub=new Vector3(doorStart.x,(857-576.7f)*GateScale,0);
        for(int i=0;i<2;i++){
            gateHalves[i]=GatePart(table.text,i==0?'A':'B',"A03 / Kanat "+(i+1));
            gateRotor[i]=GatePart(table.text,i==0?'C':'D',"A03 / Rotor "+(i+1));
            gateDogs[i]=GatePart(table.text,i==0?'P':'Q',"A03 / Sürgü "+(i+1));
            // Kapı kapalıyken etkileşim eski kutuda kalır. Kanat kutuları açılırken devreye girer.
            var box=gateHalves[i].gameObject.AddComponent<BoxCollider>();
            box.center=new Vector3(doorStart.x+(i*2-1)*2f,3.02f,doorStart.z);
            box.size=new Vector3(3.98f,6.04f,.52f);
            box.enabled=false;
        }
        for(int i=0;i<8;i++)gateTeeth[i]=GatePart(table.text,(char)('0'+i),"A03 / Pençe "+i);
    }
    static float Ease(float from,float to,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,t));

    // Rotor açısı: kısa bir geri yaylanma, ağır dönüş, yerine otururken küçük bir vuruş.
    internal static float RotorAngle(float t){
        float k=Mathf.InverseLerp(TurnStart,TurnEnd,t);
        float back=-3.2f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(k/.16f));
        float settle=t>TurnEnd?1.5f*Mathf.Exp(-(t-TurnEnd)*16)*Mathf.Sin((t-TurnEnd)*46):0;
        return RotorTurn*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.13f,1,k))+back+settle;
    }
    internal static float GateSlide(float t){
        float k=Mathf.InverseLerp(SlideStart,GateTime,t);
        return 4.07f*k*k*(3-2*k);
    }
    // 112,5 derece yönündeki yarım dönüş sonunda sol kanatta kalır.
    internal static int ClawSide(int i)=>Mathf.Cos((45*i-112.5f)*Mathf.Deg2Rad)>0?0:1;

    void PoseGate(float t){
        float claws=Ease(ClawsOut,TurnStart-.08f,t),slide=GateSlide(t);
        var turn=Quaternion.Euler(0,0,RotorAngle(t));
        System.Func<int,Vector3> Side=side=>Vector3.right*((side*2-1)*slide);
        for(int i=0;i<2;i++){
            gateHalves[i].position=Side(i);
            gateDogs[i].position=Side(i)+Vector3.right*((i*2-1)*.17f*Ease(TurnEnd+.05f,DogsOut,t));
            gateRotor[i].rotation=turn;
            gateRotor[i].position=gateHub-turn*gateHub+Side(i);
        }
        for(int i=0;i<8;i++){
            // Pençeler önce yuvadan öne çıkar, dönüş bitince yeni yerlerinde geri basar.
            float raise=claws*(1-.75f*Ease(TurnEnd,TurnEnd+.16f,t));
            gateTeeth[i].rotation=turn;
            gateTeeth[i].position=gateHub-turn*gateHub+Side(ClawSide(i))+Vector3.back*(.10f*raise);
        }
    }
    void TickOuterGate(){
        float before=lift*GateTime;
        lift=Mathf.Min(1,lift+Time.deltaTime/GateTime);
        float t=lift*GateTime;
        System.Func<float,bool> At=moment=>before<moment && t>=moment;
        surfaces[-501].SetFloat("_Unlock",Mathf.SmoothStep(0,1,t/.48f));
        Vector3 hub=new Vector3(doorStart.x,gateHub.y,doorStart.z-.5f);
        if(gateRoot){
            gatePaint.SetFloat("_Unlock",Ease(TurnEnd-.1f,TurnEnd+.12f,t));
            PoseGate(t);
        }
        if(At(ClawsOut)){Cue(steelHit,hub,.5f);Kick(.25f);}
        if(At(TurnStart))Cue(lockTurn,hub,.95f);
        if(At(TurnEnd)){Cue(steelHit,hub,.9f);Kick(.55f);}
        if(At(DogsOut)){
            Cue(podVent,hub,.55f);
            // Dikiş boyunca eşitlenen basınç
            for(int i=0;i<46;i++){
                float y=.15f+i*.128f;
                float side=i%2*2-1;
                puffs.Add(new Vector3(doorStart.x+side*.04f,y,doorStart.z-.42f),
                    new Vector3(side*Random.Range(.5f,1.9f),Random.Range(-.15f,.5f),-Random.Range(.5f,1.7f)),
                    .16f,.95f,Random.Range(.7f,1.35f),new Color(.70f,.80f,.88f,.42f),2.6f,-.15f);
            }
        }
        if(At(SlideStart)){
            Cue(gateSlide,hub,.95f);
            foreach(var half in gateHalves)if(half)half.GetComponent<BoxCollider>().enabled=true;
            // Kapatılmış collider ClosestPoint'te sıfır mesafe verir. Kutuyu kapatmak yerine yukarı alıyoruz.
            var box=entry.GetComponent<BoxCollider>();
            if(box)box.center=Vector3.up*30;
        }
        if(At(GateTime-.12f)){Cue(steelHit,hub,.7f);Kick(.35f);}
        if(lift>=1){
            HideGate();
            To(Outside.ApproachSeal,"Karantina kapısına yaklaş");
        }
    }
    void HideGate(){
        entry.gameObject.SetActive(false);
        if(gateRoot)gateRoot.gameObject.SetActive(false);
    }

    // ---- karantina mührü ve ışıklı tabelalar
    void BuildSeal(){
        var table=Resources.Load<TextAsset>("Gates/MUHUR");
        var paint=LockPaint("GateMUHUR",0);
        if(!table || !paint)return;
        surfaces[-604]=paint;
        foreach(var r in seal.GetComponentsInChildren<Renderer>(true))r.forceRenderingOff=true;
        var leaf=new PaintedGate.Sheet{scale=1/108f,map=new Vector4(432,526,864,640),origin=new Vector3(closed.x,0,closed.z)};
        for(int face=0;face<2;face++){
            leaf.front=face==0?Vector3.back:Vector3.forward;
            leaf.right=face==0?Vector3.right:Vector3.left;
            leaf.level=face==0?1:.72f;
            leaf.Relief(table.text,'S',0);
        }
        PaintedGate.Bake("Karantina • Mühür",leaf,paint,seal,lockAssets);

        // Eski küp harflerin önüne oturan ışıklı tabela, iki dezenfeksiyon kemerinin iki yüzünde.
        var zone=FindAnyObjectByType<DeconZone>();
        if(!zone || !zone.structure)return;
        var signs=new PaintedGate.Sheet{scale=.0096f,map=new Vector4(432,582,864,640),level=.62f};
        foreach(float z in new[]{2f,38f})for(int face=0;face<2;face++){
            signs.front=face==0?Vector3.back:Vector3.forward;
            signs.right=face==0?Vector3.right:Vector3.left;
            signs.origin=new Vector3(-2,4.93f,z)+signs.front*.36f;
            signs.Relief(table.text,'T',0);
        }
        PaintedGate.Bake("Karantina • Tabelalar",signs,paint,zone.structure,lockAssets);
    }

    // ---- kapsül kapağı
    internal struct HatchFlight
    {
        public Vector3 pos;
        public Vector3 vel;
        public float pitch,yaw,roll,spin,yawRate,rollRate,tilt,rest,restPitch,rock,fall;
        public int hits;
        public bool settled;

        public static HatchFlight Launch(Vector3 from)=>new HatchFlight{
            pos=from,vel=new Vector3(-2.3f,3.7f,11.2f),spin=410,yawRate=-34,rollRate=26,rest=-1};
        public static float Ground(float z)=>Mathf.Clamp((z+54)*.25f,-2,0);
        public Quaternion Rotation=>Quaternion.Euler(-14.036f*tilt,0,0)*Quaternion.Euler(0,yaw,0)*Quaternion.Euler(pitch,0,roll);
        // Merkezin zemine göre en düşük yüksekliği: sekiz köşenin her biri kendi altındaki eğime bakar.
        float Floor(){
            var r=Rotation;
            float y=-99;
            for(int i=0;i<8;i++){
                var c=r*new Vector3(((i&1)*2-1)*1.17f,((i&2)-1)*1.49f,((i&4)/2-1)*.17f);
                y=Mathf.Max(y,Ground(pos.z+c.z)-c.y);
            }
            return y;
        }
        // Çarpma olursa şiddetini, olmazsa sıfır döndürür. Sabit adımla çağrılır, sonuç her makinede aynıdır.
        public float Step(float dt){
            if(settled)return 0;
            if(rest>=0){
                // Yere yattıktan sonra kısa kayma ve sönen sallanma
                rest+=dt;
                vel*=Mathf.Exp(-5.5f*dt);
                pos+=vel*dt;
                tilt=Mathf.MoveTowards(tilt,1,dt*7);
                yaw+=yawRate*dt;yawRate*=Mathf.Exp(-5*dt);
                float k=Mathf.Clamp01(rest/fall);
                pitch=Mathf.Lerp(rock,restPitch,k*k)+(k>=1?6.5f*Mathf.Exp(-(rest-fall)*7)*Mathf.Abs(Mathf.Sin((rest-fall)*17)):0);
                roll=Mathf.MoveTowards(roll,0,dt*160);
                pos.y=Floor()-.012f;
                float hit=rest-dt<fall && rest>=fall?.55f:0;
                if(rest>fall+1)settled=true;
                return hit;
            }
            vel.y-=13.5f*dt;
            pos+=vel*dt;
            pitch+=spin*dt;yaw+=yawRate*dt;roll+=rollRate*dt;
            float floor=Floor();
            if(pos.y>=floor || vel.y>0 && hits>0)return 0;
            pos.y=floor;
            float force=Mathf.Clamp01(-vel.y/7f+.25f);
            hits++;
            vel=new Vector3(vel.x*.72f,Mathf.Max(1.1f,-vel.y*.36f+1.2f),vel.z*.50f);
            spin*=.62f;yawRate*=-.8f;rollRate*=-.7f;
            if(hits>=3){
                rest=0;rock=pitch;
                restPitch=90+180*Mathf.Round((pitch+spin*.10f-90)/180);
                fall=.12f+.36f*Mathf.Abs(restPitch-rock)/90;   // dik düştüyse devrilmesi daha uzun sürer
                vel.y=0;vel.z=Mathf.Min(vel.z,1.6f);
            }
            return force;
        }
    }
    const float FuseTime=.68f;
    float fuse=-1,flightDebt,trail;
    HatchFlight hatchFlight;
    float shake;
    void Kick(float amount){shake=Mathf.Max(shake,amount);}
    void ShakeView(){
        if(shake<=0)return;
        shake=Mathf.Max(0,shake-Time.deltaTime*(1.1f+shake*1.6f));
        float t=Time.time*31,k=shake*shake*3.4f;
        eye.transform.localRotation*=Quaternion.Euler(
            (Mathf.PerlinNoise(t,3.1f)-.5f)*2.4f*k,(Mathf.PerlinNoise(7.7f,t)-.5f)*2*k,(Mathf.PerlinNoise(t,t*.4f)-.5f)*2.6f*k);
    }
    Vector3 HatchRim(float turn,out Vector3 outward){
        outward=new Vector3(Mathf.Cos(turn),Mathf.Sin(turn),0);
        return hatchStart+new Vector3(Mathf.Clamp(outward.x*1.75f,-1.2f,1.2f),Mathf.Clamp(outward.y*2.1f,-1.52f,1.52f),.10f);
    }
    // Cıvatalar atar, conta boşalır, kapak yuvasında titreyip birkaç santim çıkar.
    void TickFuse(){
        float before=fuse;
        fuse+=Time.deltaTime;
        float k=Mathf.Clamp01(fuse/FuseTime);
        hatch.position=hatchStart+new Vector3(Mathf.Sin(fuse*173)*.006f,Mathf.Sin(fuse*211)*.007f,.035f*k)*(k*k*1.2f+.15f);
        foreach(float pop in new[]{.06f,.20f,.33f,.45f})if(before<pop && fuse>=pop){
            Kick(.16f+pop*.4f);
            int corner=Mathf.RoundToInt(pop*8);
            for(int i=0;i<9;i++){
                var p=HatchRim((corner*90+45)*Mathf.Deg2Rad,out var o);
                puffs.Add(p,o*Random.Range(.4f,1.6f)+Vector3.back*Random.Range(.6f,1.8f)+Random.insideUnitSphere*.4f,
                    .05f,.42f,Random.Range(.25f,.6f),new Color(.78f,.87f,.93f,.5f),3,0);
            }
        }
        for(int i=0;i<2;i++){
            var p=HatchRim(Random.value*Mathf.PI*2,out var o);
            puffs.Add(p,Vector3.back*(.5f+k*2.2f)-o*.5f,.03f,.30f+.3f*k,.32f,new Color(.8f,.9f,.95f,.30f+.25f*k),2.5f,0);
        }
        if(fuse<FuseTime)return;
        fuse=-1;launch=0;flightDebt=0;trail=0;
        hatchFlight=HatchFlight.Launch(hatchStart+Vector3.forward*.06f);
        StartCoroutine(VentPod());
        hatch.GetComponent<Collider>().enabled=false;
        Cue(podBlast,transform.position+Vector3.forward,1);
        Cue(ventBreak,hatchStart,.4f);
        oldWake=wakeScore.volume;oldHold=holdScore.volume;
        scoreBlend=0;horizonScore.Play();
        Kick(1);HelmetHud.Hit(.65f);
        To(Outside.Crater,"Bölgeyi incele");
        // Patlama parıltısı, çerçeveden dışarı basınç halkası, kopan cıvatalar
        for(int i=0;i<5;i++)
            puffs.Add(hatchStart+new Vector3(Random.Range(-.7f,.7f),Random.Range(-1,1),.25f),Vector3.forward*4,.7f,2.6f,.13f+.02f*i,new Color(1,.86f,.62f,.85f),1,0,1);
        for(int i=0;i<84;i++){
            var p=HatchRim(i*Mathf.PI*2/84,out var o);
            puffs.Add(p,o*Random.Range(2.2f,6.4f)+Vector3.forward*Random.Range(3,10.5f),Random.Range(.12f,.25f),Random.Range(.9f,1.9f),
                Random.Range(.5f,1.45f),new Color(.66f,.75f,.82f,.46f),3.4f,-.35f);
        }
        for(int i=0;i<54;i++){
            var p=HatchRim(Random.value*Mathf.PI*2,out var o);
            puffs.Add(p,o*Random.Range(.5f,4)+Vector3.forward*Random.Range(5,15)+Vector3.up*Random.Range(0,3),.035f,.012f,
                Random.Range(.35f,1.1f),new Color(1,Random.Range(.5f,.8f),.22f,1),.5f,9,1);
        }
        for(int i=0;i<12;i++){
            var p=HatchRim(i*Mathf.PI/6,out var o);
            puffs.Add(p,o*2.4f+new Vector3(0,Random.Range(1,3.5f),Random.Range(6,12)),.075f,.075f,1.3f,new Color(.13f,.16f,.21f,1),.2f,12,2);
        }
    }
    void Dust(Vector3 at,float force){
        for(int i=0;i<22;i++){
            float a=i*Mathf.PI/11;
            puffs.Add(at+new Vector3(Mathf.Cos(a)*.9f,.06f,Mathf.Sin(a)*.8f),
                new Vector3(Mathf.Cos(a),Random.Range(.05f,.5f),Mathf.Sin(a))*(1.2f+2.6f*force),.2f,1.05f+force*.5f,Random.Range(.6f,1.3f),
                new Color(.40f,.42f,.47f,.40f),2.6f,-.1f);
        }
        for(int i=0;i<(int)(30*force);i++){
            var v=Random.insideUnitSphere*3.4f;v.y=Mathf.Abs(v.y)+.8f;v.z+=2.4f;
            puffs.Add(at+Vector3.up*.05f,v,.03f,.01f,Random.Range(.25f,.7f),new Color(1,.72f,.3f,1),.4f,9,1);
        }
    }
    void TickHatch(){
        launch+=Time.deltaTime;
        flightDebt+=Mathf.Min(Time.deltaTime,.1f);
        const float step=1/120f;
        while(flightDebt>=step){
            flightDebt-=step;
            float force=hatchFlight.Step(step);
            if(force>0){
                var at=hatchFlight.pos;at.y=HatchFlight.Ground(at.z);
                Cue(hatchClang,at,.35f+.65f*force);
                Dust(at,force);
                Kick(.18f+.3f*force);
            }
        }
        hatch.position=hatchFlight.pos;
        hatch.rotation=hatchFlight.Rotation;
        trail+=Time.deltaTime;
        while(trail>.022f && hatchFlight.hits<2){
            trail-=.022f;
            puffs.Add(hatchFlight.pos+Random.insideUnitSphere*.7f,hatchFlight.vel*.14f+Random.insideUnitSphere*.5f,.2f,.95f,Random.Range(.45f,.95f),
                new Color(.55f,.62f,.70f,.27f),1.6f,-.3f);
        }
        // Boş çerçeveden bir süre daha buhar sızar.
        if(launch<2.6f && Random.value<Time.deltaTime*26*(1-launch/2.6f)){
            var p=HatchRim(Random.value*Mathf.PI*2,out var o);
            puffs.Add(p,Vector3.forward*Random.Range(.4f,1.6f)+Vector3.up*.3f,.10f,.8f,1.1f,new Color(.7f,.79f,.85f,.30f),1.8f,-.35f);
        }
        if(hatchFlight.settled)launch=-1;
    }
}

// Tek çizim çağrısıyla kameraya dönük piksel duman, kıvılcım ve kırıntı.
public sealed class PuffCloud : MonoBehaviour
{
    struct Bit{public Vector3 p,v;public float a,b,age,life,drag,fall,kind,seed;public Color c;}
    readonly List<Bit> bits=new List<Bit>();
    readonly List<Vector3> points=new List<Vector3>();
    readonly List<Vector4> uv=new List<Vector4>();
    readonly List<Color> tint=new List<Color>();
    readonly List<int> faces=new List<int>();
    Mesh mesh;Material mat;MeshRenderer view;

    public static PuffCloud Create(Transform parent){
        var go=new GameObject("Basınç ve kıvılcım",typeof(MeshFilter),typeof(MeshRenderer));
        go.transform.SetParent(parent,false);
        var cloud=go.AddComponent<PuffCloud>();
        cloud.mesh=new Mesh{name="Basınç",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        cloud.mesh.MarkDynamic();
        go.GetComponent<MeshFilter>().sharedMesh=cloud.mesh;
        cloud.view=go.GetComponent<MeshRenderer>();
        var shader=Resources.Load<Shader>("Gates/Puff");
        if(shader)cloud.view.sharedMaterial=cloud.mat=new Material(shader);
        cloud.view.enabled=false;
        return cloud;
    }
    // kind: 0 duman, 1 kendi ışığı olan kıvılcım, 2 katı kırıntı. fall: yerçekimi (eksi değer yükselir)
    public void Add(Vector3 at,Vector3 velocity,float from,float to,float life,Color color,float drag,float fall,float kind=0){
        if(!mat || bits.Count>=700)return;
        bits.Add(new Bit{p=at,v=velocity,a=from,b=to,life=life,c=color,drag=drag,fall=fall,kind=kind,seed=Random.value*50});
    }
    void LateUpdate(){
        if(bits.Count==0){
            if(view.enabled){view.enabled=false;mesh.Clear();}
            return;
        }
        var cam=Camera.main;
        if(!cam)return;
        float dt=Time.deltaTime;
        points.Clear();uv.Clear();tint.Clear();faces.Clear();
        Vector3 x=cam.transform.right,y=cam.transform.up;
        for(int i=bits.Count-1;i>=0;i--){
            var b=bits[i];
            b.age+=dt;
            if(b.age>=b.life){bits[i]=bits[bits.Count-1];bits.RemoveAt(bits.Count-1);continue;}
            b.v*=Mathf.Exp(-b.drag*dt);b.v.y-=b.fall*dt;b.p+=b.v*dt;
            if(b.kind>.5f && b.fall>0){
                float floor=GroundWalk.HatchFlight.Ground(b.p.z)+.02f;
                if(b.p.y<floor){b.p.y=floor;b.v=new Vector3(b.v.x*.6f,Mathf.Abs(b.v.y)*.35f,b.v.z*.6f);}
            }
            bits[i]=b;
            float t=b.age/b.life,size=Mathf.Lerp(b.a,b.b,1-(1-t)*(1-t));
            int n=points.Count;
            Vector3 u=x*size,w=y*size;
            if(b.kind>.5f && b.kind<1.5f && b.b<.1f){
                // Kıvılcım hızı boyunca uzar.
                var streak=b.v*.022f;
                w=streak.sqrMagnitude>size*size?streak:w;
                u=Vector3.Cross(w.normalized,cam.transform.forward).normalized*size;
            }
            points.Add(b.p-u-w);points.Add(b.p+u-w);points.Add(b.p+u+w);points.Add(b.p-u+w);
            uv.Add(new Vector4(0,0,b.seed,b.kind));uv.Add(new Vector4(1,0,b.seed,b.kind));
            uv.Add(new Vector4(1,1,b.seed,b.kind));uv.Add(new Vector4(0,1,b.seed,b.kind));
            var c=b.c;c.a*=Mathf.Min(1,t*9)*(b.kind>1.5f?1:1-t*t);
            for(int j=0;j<4;j++)tint.Add(c);
            faces.Add(n);faces.Add(n+1);faces.Add(n+2);faces.Add(n);faces.Add(n+2);faces.Add(n+3);
        }
        mesh.Clear();
        mesh.SetVertices(points);mesh.SetUVs(0,uv);mesh.SetColors(tint);mesh.SetTriangles(faces,0);
        mesh.RecalculateBounds();
        view.enabled=points.Count>0;
    }
    void OnDestroy(){if(mesh)Destroy(mesh);if(mat)Destroy(mat);}
}
