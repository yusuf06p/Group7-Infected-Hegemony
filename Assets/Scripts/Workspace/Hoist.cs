using UnityEngine;
using Hegemony.Port;

public partial class GroundWalk
{
    enum CranePhase { Locked, Ready, Lowering, Seated }
    CranePhase crane;
    internal Transform sheave,curtain,brakeArm;
    internal readonly Transform[] ropes=new Transform[4];
    internal Renderer brakeCore,driveCore;
    float craneTime,brakeBlink,raiseTime;
    const float LowerSeconds=8f;
    internal void ConnectCrane(Renderer core,Vector3 p,bool brake){
        var control=new GameObject(brake?"Vinç freni":"Vinç motoru").transform;
        control.SetParent(core.transform.parent,false);
        control.position=p;
        circuits.Add(control,brake?Circuit.Brake:Circuit.Bridge);
        sockets.Add(control);
        core.enabled=false;
        if(brake)brakeCore=core;else driveCore=core;
    }
    string HoistHint(){
        if(!curtain || transform.position.z<62 || transform.position.z>70)return null;
        var socket=TargetSocket();
        if(!socket)return null;
        var device=circuits[socket];
        if(device!=Circuit.Brake && device!=Circuit.Bridge)return null;
        if(crane==CranePhase.Seated)return "Köprü kilitlendi";
        if(crane==CranePhase.Lowering)return "Köprü iniyor";
        if(device==Circuit.Brake && crane==CranePhase.Ready)return "Fren serbest";
        string name=device==Circuit.Brake?"Vinç freni":"Vinç motoru";
        return name+"  /  "+(player.currentState==PortPlayer.State.PISTOL?"Sağ tık basılı tut ve bırak":"Tabancayı seç");
    }
    void FeedHoist(Circuit device){
        if(!curtain || crane==CranePhase.Lowering || crane==CranePhase.Seated)return;
        if(device==Circuit.Brake){
            if(crane!=CranePhase.Locked)return;
            crane=CranePhase.Ready;brakeBlink=0;
            brakeCore.enabled=true;
            brakeArm.localRotation=Quaternion.Euler(0,0,48);
            if(!testing){
                Cue(steelHit,brakeArm.position,.75f);
                HelmetHud.SetObjectiveSilent("Vinç motoruna enerji ver");
            }
        }else if(crane==CranePhase.Locked){
            brakeBlink=1.6f;
            if(!testing){
                Cue(steelHit,new Vector3(23,1.45f,68),.65f);
                HelmetHud.Notice("Fren kilitli");
            }
        }else{
            crane=CranePhase.Lowering;
            driveCore.enabled=true;
            if(!testing){
                HelmetHud.SetObjectiveSilent("Köprü inene kadar dayan");
                Cue(scrape,sheave.position,.65f);
            }
        }
    }
    void TickHoist(float dt){
        if(!curtain)return;
        if(crane==CranePhase.Seated){
            if(raiseTime<.85f){
                raiseTime=Mathf.Min(.85f,raiseTime+dt);
                float lift=Mathf.SmoothStep(0,3.48f,raiseTime/.85f);
                curtain.position=new Vector3(28,lift,69.68f);
                curtain.localScale=new Vector3(1,1-lift/3.85f,1);
            }
            return;
        }
        if(brakeBlink>0){
            brakeBlink=Mathf.Max(0,brakeBlink-dt);
            brakeCore.enabled=brakeBlink>0 && Mathf.Repeat(brakeBlink,.4f)>.18f;
        }
        if(crane!=CranePhase.Lowering)return;
        float before=craneTime;
        craneTime=Mathf.Min(LowerSeconds,craneTime+dt);
        float f=Mathf.SmoothStep(0,1,craneTime/LowerSeconds);
        float y=Mathf.Lerp(4.91f,-.11f,f);
        bridge.position=new Vector3(26,y,72);
        sheave.localRotation=Quaternion.Euler(0,0,1080*f);
        foreach(var rope in ropes){
            var scale=rope.localScale;
            scale.y=5.42f-y-.225f;
            rope.localScale=scale;
        }
        if(!testing){
            // Önce menfez sarsılır, sonra kırılır, yaratık içinden atlar.
            HatchDrop(0,before,.8f,30.6f,68.2f);
            HatchDrop(1,before,3.6f,25.4f,63.3f);
            if(before<4 && craneTime>=4)Cue(scrape,sheave.position,.52f);
        }
        if(craneTime<LowerSeconds)return;
        crane=CranePhase.Seated;
        if(!testing){
            Cue(steelHit,bridge.position,.92f);
            HelmetHud.SetObjectiveSilent("Köprüden sevkiyat rıhtımına geç");
        }
    }
    void HatchDrop(int hatch,float before,float at,float x,float z){
        bool Pass(float t)=>before<t && craneTime>=t;
        float warn=Mathf.Max(.02f,at-.75f);
        if(Pass(warn)){
            routeArt.ShakeHatch(hatch,at-warn);
            Cue(rattles[hatch%2],routeArt.HatchPoint(hatch),.95f);
        }
        if(Pass(at)){
            routeArt.BreakHatch(hatch);
            Cue(ventBreak,routeArt.HatchPoint(hatch),1);
        }
        if(Pass(at+.1f)){encounter.StartCombat();SpawnVisitor(x,routeArt.HatchPoint(hatch).y-.85f,z);}
    }
    bool CheckHoistSequence(){
        if(!curtain || bridge.position.y<=0)return false;
        FeedHoist(Circuit.Bridge);
        if(crane!=CranePhase.Locked)return false;
        FeedHoist(Circuit.Brake);FeedHoist(Circuit.Bridge);TickHoist(4);
        if(!Mathf.Approximately(bridge.position.y,2.4f))return false;
        FeedHoist(Circuit.Bridge);TickHoist(4);TickHoist(1);
        return crane==CranePhase.Seated && curtain.position.y>3 && bridge.position.y<0;
    }
}

internal sealed partial class HallKit
{
    internal void Hoist(GroundWalk w,Transform art){
        foreach(var r in w.bridge.GetComponentsInChildren<Renderer>())r.forceRenderingOff=true;
        At(w.bridge.position,0);
        Part(0,-.016f,0,3.99f,.183f,3.99f,Ink);
        for(int s=-1;s<=1;s+=2){
            Part(s*1.917f,.09f,0,.154f,.04f,3.99f,Brass);
            Part(s*1.998f,-.023f,0,.011f,.061f,3.97f,Steel);
            Part(0,.09f,s*1.946f,3.67f,.04f,.095f,Edge);
            for(int j=-1;j<=1;j++){
                Part(s*1.91f,.111f,j*1.1f,.11f,.004f,.54f,Honey);
                Part(j*1.39f,-.006f,1.996f*s,.091f,.144f,.019f,Edge);
            }
        }
        for(int i=-16;i<=16;i++){
            float width=i%8==0?.061f:.022f;
            Part(.112f*i,.091f,0,width,.034f,3.8f,i%8==0?Edge:Steel);
            Part(0,.088f,.117f*i,3.65f,.03f,width,i%8==0?Edge:Navy);
        }
        int k=0;
        for(int s=-1;s<=1;s+=2)for(int t=-1;t<=1;t+=2){
            float x=1.83f*s,z=1.83f*t;
            At(w.bridge.position,0);
            Part(x,.116f,z,.253f,.208f,.213f,Steel,.041f);
            Part(x,.195f,z,.142f,.106f,.146f,Grey,.035f);
            Bolt(x,.138f,z+.115f,.042f);
        }
        Flush("M13 • Izgaralı platform",w.bridge);
        for(int t=-1;t<=1;t+=2){
            float z=72+1.83f*t;
            At(new Vector3(26,0,z),0);
            Part(0,5.768f,0,5.82f,.347f,.22f,Steel);
            for(int s=-1;s<=1;s+=2){
                Part(0,5.77f+s*.166f,0,5.9f,.049f,.36f,Edge);
                Part(s*2.6f,5.89f,0,.198f,.22f,.47f,Navy);
                float x=s*1.83f;
                for(int j=-6;j<=6;j++)
                    Part(x,5.457f,j*.048f,j%6==0?.51f:.392f,j%6==0?.51f:.392f,.043f,
                        j%6==0?Edge:Steel,sides:16);
                Part(x,5.617f,.359f,.295f,.55f,.096f,White,.062f);
                Bolt(x,5.455f,.426f,.079f);
            }
        }
        At(new Vector3(26,5.432f,70.17f),0);
        Part(.739f,0,0,.814f,.398f,.39f,Brass,.079f);
        for(int j=0;j<4;j++)Part(.41f+j*.195f,0,0,.036f,.434f,.436f,j==1?Steel:Honey,.013f);
        Part(.758f,-.231f,0,.873f,.043f,.47f,Steel);
        Part(.74f,0,.218f,.327f,.18f,.039f,Brass,.018f);
        Flush("M13 • Tamburlar ve motor",art);
        At(Vector3.zero,0);
        Part(0,0,0,.644f,.644f,.105f,Steel,sides:24);
        Part(0,0,.061f,.514f,.514f,.041f,Ink,sides:24);
        for(int j=0;j<20;j++){
            float a=j*Mathf.PI/10;
            Part(.33f*Mathf.Cos(a),.33f*Mathf.Sin(a),0,.071f,.062f,.092f,Edge,.009f,j*18);
            if(j<4)Part(0,0,.09f,.535f,.037f,.036f,Edge,0,j*45);
        }
        Bolt(0,0,.129f,.107f);
        w.sheave=Flush("M13 • Fren dişlisi",art).transform;
        w.sheave.position=new Vector3(26,5.438f,69.93f);
        Part(0,-.144f,0,.076f,.345f,.084f,Grey,.016f,-17);
        Bolt(.039f,0,.052f);
        w.brakeArm=Flush("M13 • Mandal",art).transform;
        w.brakeArm.position=new Vector3(26.018f,5.879f,69.77f);
        for(int s=-1;s<=1;s+=2)for(int t=-1;t<=1;t+=2){
            Tube(Vector3.zero,Vector3.down,.021f,Edge);
            var rope=Flush("M13 • Çelik halat",art).transform;
            rope.position=new Vector3(26+1.83f*s,5.42f,72+1.83f*t);
            rope.localScale=new Vector3(1,.285f,1);
            w.ropes[k++]=rope;
        }
        for(int i=0;i<2;i++){
            var p=new Vector3(22.47f,1.455f,66.83f+i*1.24f);
            At(p,-90);
            Part(0,0,-.097f,.93f,1.07f,.224f,Navy,.057f);
            for(int j=0;j<=i;j++)Part((j-i*.5f)*.23f,.459f,.035f,.172f,.045f,.032f,Honey,glow:true);
            Flush("M13 • Kontrol kasası",art);
            w.ConnectCrane(SocketHousing(p,-90,art),p+Vector3.right*.279f,i==0);
        }
        FillingShell(w,art);
    }
}

internal sealed partial class HallKit
{
    void FillingShell(GroundWalk walk,Transform art){
        var room=GameObject.Find("/R11  Dolum");
        var shader=Resources.Load<Shader>("RefineryDeck");
        if(room && shader){
            var metal=new Material(shader);
            metal.SetFloat("_Supply",.71f);
            metal.SetFloat("_Filling",1);
            assets.Add(metal);
            foreach(Transform slab in room.transform)
                if(slab.position.y<0 && slab.TryGetComponent<Renderer>(out var r))r.sharedMaterial=metal;
        }
        for(int side=0;side<4;side++){
            bool longWall=side<2;
            for(int j=0;j<(longWall?9:6);j++){
                float t=(longWall?63:23)+2*j;
                Vector3 pos=longWall?new Vector3(side==0?22.25f:33.75f,0,t)
                                    :new Vector3(t,0,side==2?62.25f:79.75f);
                At(pos,side==0?-90:side==1?90:side==2?180:0);
                float sill=side==1 && t==67?2.6f:!longWall && (t==27 || t==29)?3:0;
                Part(0,3+sill*.5f,.019f,2,6-sill,.035f,Ink);
                if(sill==0){
                    Part(0,.347f,.052f,1.97f,.661f,.063f,Navy,.037f);
                    Part(0,.637f,.091f,1.958f,.058f,.033f,Brass);
                    Part(0,1.873f,.05f,1.96f,2.27f,.062f,Steel,.068f);
                    for(int s=-1;s<=1;s+=2){
                        Part(.474f*s,1.57f,.091f,.917f,1.56f,.055f,j%3==1?Grey:White,.049f);
                        Bolt(.813f*s,2.196f,.138f,.034f);
                        Bolt(.813f*s,.955f,.138f,.034f);
                    }
                    Part(0,2.673f,.104f,1.794f,.453f,.099f,Navy,.054f);
                    for(int k=-5;k<=5;k++)Part(k*.143f,2.673f,.165f,.093f,.251f,.029f,Ink);
                }
                Part(0,3.216f,.075f,1.99f,.236f,.112f,Steel);
                Part(0,3.209f,.143f,1.79f,.043f,.03f,sill>0?Honey:Edge,glow:sill>0);
                Part(0,4.651f,.069f,1.943f,2.464f,.102f,Navy,.085f);
                for(int k=0;k<3;k++){
                    Part(0,3.61f+k*.259f,.196f,2,.169f,.18f,k==1?Brass:Edge);
                    Part(0,3.653f+k*.259f,.291f,2,.022f,.018f,k==1?0xe5b262:Grey);
                }
                Part(.795f,3.878f,.298f,.125f,1.027f,.078f,Steel,.016f);
                Beam(-.87f,4.391f,.87f,5.77f,.158f,.127f,.119f,Steel);
                Beam(.87f,4.391f,-.87f,5.77f,.158f,.127f,.119f,Steel);
                if(j%2==1)Part(0,5.61f,.243f,1.467f,.068f,.092f,Ice,glow:true);
            }
        }
        for(int j=0;j<2;j++){
            float x=j==0?23.14f:30.9f;
            float width=j==0?1.72f:5.64f;
            foreach(float z in new[]{69.884f,74.116f}){
                At(new Vector3(x,0,z),0);
                for(int k=0;k<3;k++)
                    Part(0,.397f+k*.32f,0,width,.061f,.076f,k==2?Brass:Steel);
                int bays=j==0?1:4;
                for(int k=0;k<=bays;k++)
                    Part((k/(float)bays-.5f)*(width-.116f),.541f,0,.089f,1.076f,.092f,Edge);
                Part(0,.083f,0,width,.163f,.155f,Navy);
            }
        }
        var rails=Flush("R11 • Servis hattı ve parapetler",art);
        foreach(float z in new[]{69.884f,74.116f})
            for(int j=0;j<2;j++){
                var rail=rails.gameObject.AddComponent<BoxCollider>();
                rail.center=new Vector3(j==0?23.14f:30.9f,.54f,z);
                rail.size=new Vector3(j==0?1.72f:5.64f,1.08f,.112f);
            }
        At(new Vector3(28,6,71),0,-90);
        Part(0,0,.016f,11.52f,17.5f,.029f,Ink);
        for(int j=0;j<9;j++){
            float y=-7.68f+j*1.92f;
            for(int s=-1;s<=1;s+=2){
                Part(s*2.82f,y,.044f,5.56f,1.859f,.042f,Navy,.061f);
                if(Mathf.Abs(y-1)<3)continue;
                Part(s*2.81f,y,.115f,3.65f,.31f,.129f,Steel,.044f);
                Part(s*2.81f,y,.191f,3.38f,.118f,.032f,0xd2e9ff,glow:true);
            }
        }
        var roof=Flush("R11 • Servis aydınlatması",art);
        int index=walk.roofs.Length;
        System.Array.Resize(ref walk.roofs,index+1);walk.roofs[index]=roof;
        // A real grille covers the entire approach while the load is suspended.
        At(new Vector3(28,0,69.68f),0);
        Part(0,3.91f,0,11.52f,.191f,.266f,Steel);
        for(int s=-1;s<=1;s+=2){
            Part(s*5.641f,1.92f,0,.131f,3.845f,.215f,Edge);
            Part(s*5.641f,4.98f,0,.131f,2.04f,.215f,Steel);
        }
        Flush("M13 • Izgara rayı",art);
        At(Vector3.zero,0);
        for(int j=-18;j<=18;j++)
            Part(j*.317f,1.925f,0,.028f,3.85f,.036f,Steel);
        for(int j=0;j<=3;j++)
            Part(0,.08f+j*1.235f,0,11.55f,.078f,.081f,j==0?Brass:Navy);
        for(int j=-9;j<=9;j++)
            Part(j*.595f,1.312f,.052f,.265f,.054f,.028f,Honey,glow:true);
        var grille=Flush("M13 • Yük güvenlik ızgarası",art);
        grille.transform.position=new Vector3(28,0,69.68f);
        var barrier=grille.gameObject.AddComponent<BoxCollider>();
        // Çarpışma tavana kadar sürer. Çift zıplama köprü bulmacasının üstünden aşamaz.
        barrier.center=Vector3.up*3f;
        barrier.size=new Vector3(11.6f,6f,.123f);
        walk.curtain=grille.transform;
    }
}
