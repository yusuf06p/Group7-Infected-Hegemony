using UnityEngine;
using Hegemony.Port;

internal sealed partial class HallKit
{
    const int Frost=0xb6d6e8;
    internal void ColdRoom(GroundWalk walk,Transform art){
        var room=GameObject.Find("/R10  Soğuk depo");
        if(!room)return;
        material.SetFloat("_Cold",1);
        foreach(Transform block in room.transform){
            if(block.position.y<0 && block.TryGetComponent<Renderer>(out var r)){
                var deck=new Material(material);
                deck.SetFloat("_Cold",2);
                assets.Add(deck);
                r.sharedMaterial=deck;
            }
        }
        var fittings=GameObject.Find("Donanım");
        if(fittings)foreach(Transform block in fittings.transform){
            var p=block.position;
            if(p.z!=41 || (p.x!=22 && p.x!=28) || Mathf.Abs(p.y-.275f)>.01f)continue;
            block.GetComponent<Renderer>().forceRenderingOff=true;
            At(new Vector3(p.x,0,41),0);
            Part(0,.475f,0,1,.143f,2,Edge,.032f);
            Part(0,.538f,0,.92f,.035f,1.965f,Frost,.014f);
            Part(0,.22f,0,.61f,.36f,1.43f,Navy,.047f);
            for(int s=-1;s<=1;s+=2){
                Part(s*.338f,.214f,0,.081f,.379f,1.58f,Steel);
                Part(s*.501f,.46f,0,.028f,.036f,1.37f,Ice,glow:true);
                Part(0,.06f,s*.68f,.91f,.109f,.208f,Steel,.024f);
                Part(0,.48f,s*1.01f,.52f,.062f,.038f,Ink);
            }
        }
        for(int side=0;side<4;side++){
            bool end=side<2;
            for(int j=0;j<(end?10:8);j++){
                if(side==0 && (j==4 || j==5))continue;
                var pos=end?new Vector3(20.5f+j,0,side==0?45.75f:38.25f)
                           :new Vector3(side==2?20.25f:29.75f,0,38.5f+j);
                At(pos,side==0?0:side==1?180:side==2?-90:90);
                Part(0,2,.021f,1,4,.04f,Ink);
                Part(0,.23f,.058f,.989f,.44f,.071f,Navy);
                Part(0,.51f,.072f,.993f,.09f,.093f,Edge);
                for(int k=0;k<2;k++){
                    Part(0,1.223f+1.343f*k,.065f,.963f,1.311f,.078f,j%4==1?Grey:White,.062f);
                    Bolt(-.382f,.691f+1.343f*k,.113f,.032f);
                    Bolt(.382f,1.76f+1.343f*k,.113f,.032f);
                }
                Part(0,3.36f,.073f,.99f,.169f,.093f,Steel);
                Part(0,3.722f,.065f,.95f,.47f,.081f,Navy,.046f);
                if(j%3==0){
                    Part(0,3.715f,.115f,.77f,.074f,.024f,Frost,glow:true);
                    for(int k=0;k<6;k++)Part(-.3f+.12f*k,3.593f,.115f,.08f,.076f,.032f,Ink);
                }
            }
        }
        At(new Vector3(25,0,45.75f),0);
        Part(0,3.51f,.04f,2,1,.07f,Navy);
        Flush("R10 • İzole paneller ve sedyeler",art);
        At(new Vector3(25,4,42),0,-90);
        Part(0,0,.037f,9.49f,7.49f,.066f,Ink);
        for(int j=-2;j<=2;j++){
            Part(j*1.84f,0,.097f,1.72f,7.44f,.092f,Steel);
            for(int k=-1;k<=1;k++)
                Part(j*1.84f,k*2.44f,.16f,1.56f,2.31f,.087f,Navy,.09f);
            if(j%2!=0){
                Part(j*1.84f,0,.24f,.46f,5.58f,.11f,Edge,.05f);
                for(int k=-1;k<=1;k++)
                    Part(j*1.84f,k*1.81f,.31f,.26f,1.64f,.046f,Frost,glow:true);
            }
        }
        for(int i=-1;i<=1;i++){
            var a=new Vector3(25+i*.297f,3.652f,38.42f);
            Tube(a,a+Vector3.forward*7.04f,.114f,i==0?Grey:Edge);
            for(int j=0;j<4;j++)Tube(a+Vector3.forward*(.5f+2*j),a+Vector3.forward*(.6f+2*j),.149f,Steel);
        }
        var roof=Flush("R10 • Soğuk hat",art);
        int index=walk.roofs.Length;
        System.Array.Resize(ref walk.roofs,index+1);walk.roofs[index]=roof;
        Cooler(walk,art);
    }

    void Cooler(GroundWalk walk,Transform art){
        var basePos=new Vector3(21.86f,0,43.84f);
        At(basePos,180);
        Part(0,1.13f,0,2.15f,2.19f,.91f,Navy,.123f);
        Part(0,2.16f,0,2.19f,.277f,1.07f,White,.083f);
        Part(0,1.938f,.439f,1.91f,.145f,.139f,Ink,.023f);
        Part(0,.5f,.031f,2.2f,.548f,1.08f,White,.051f);
        Part(0,.5f,.581f,.43f,.52f,.049f,Grey,.029f);
        for(int s=-1;s<=1;s+=2){
            float x=s*.469f;
            At(basePos,180);
            Part(s*.996f,1.365f,.423f,.113f,1.19f,.225f,Steel,.035f);
            Part(s*.985f,.123f,0,.209f,.235f,1.148f,Steel,.026f);
            Part(s*.985f,.037f,0,.36f,.069f,1.226f,Edge);
            Part(x,1.938f,.521f,.188f,.039f,.034f,Ice,glow:true);
            Part(x,1.341f,.473f,.916f,1.01f,.157f,White,.044f);
            Part(x,1.341f,.561f,.857f,.857f,.095f,Edge,sides:24);
            Part(x,1.341f,.615f,.799f,.799f,.04f,Ink,sides:24);
            Part(x,1.341f,.722f,.158f,.158f,.105f,Grey,sides:12);
            Part(x*1.28f,.467f,.582f,.49f,.185f,.044f,Ink,.024f);
            for(int k=-1;k<=1;k++)Part(x*1.28f,.467f+k*.045f,.61f,.461f,.018f,.023f,Edge);
            for(int k=0;k<4;k++){
                float a=k*Mathf.PI/4;
                Part(x,1.341f,.736f,.8f,.019f,.021f,Edge,0,k*45);
                Bolt(x+.389f*(k<2?1:-1),1.341f+.435f*(k%2==0?1:-1),.566f,.024f);
            }
            Vector3 hub=basePos+new Vector3(-x,1.341f,.711f);
            for(int k=0;k<24;k++){
                float a=k*Mathf.PI/12;
                var dir=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
                var next=new Vector3(Mathf.Cos(a+Mathf.PI/12),Mathf.Sin(a+Mathf.PI/12),0);
                foreach(float r in new[]{.17f,.274f,.384f})Tube(hub+r*dir,hub+r*next,.009f,Edge);
            }
            foreach(float z in new[]{-.24f,.2f}){
                var a=basePos+new Vector3(s*1.03f,.86f,z);
                var b=a+new Vector3(s*.19f,.12f,0);
                var c=b+Vector3.up*.91f;
                Tube(a,b,.075f,Edge);Tube(b,c,.073f,z>0?Grey:Steel);
                Tube(c,a+Vector3.up*1.15f,.075f,Edge);
                foreach(float y in new[]{.05f,.41f,.82f})
                    Tube(b+Vector3.up*y,b+Vector3.up*(y+.054f),.095f,Navy);
            }
            At(basePos,180);
            for(int k=0;k<5;k++){
                float h=.043f+.102f*Mathf.Abs(Mathf.Sin(k*2.34f+s));
                Part(x-.24f+k*.112f,.844f-h/2,.591f,.032f,h,.038f,Frost,.014f);
                Part(x-.24f+k*.112f,.845f-h,.591f,.013f,h*.51f,.018f,Frost);
            }
        }
        var unit=Flush("M11B • Çift fanlı soğutucu",art);
        var box=unit.gameObject.AddComponent<BoxCollider>();
        box.center=basePos+new Vector3(0,1.15f,.103f);box.size=new Vector3(2.49f,2.3f,1.27f);
        for(int i=0;i<2;i++){
            At(Vector3.zero,0);
            for(int j=0;j<7;j++){
                float a=j*2*Mathf.PI/7;
                Part(.216f*Mathf.Cos(a),.216f*Mathf.Sin(a),0,.301f,.104f,.026f,Steel,.042f,j*360f/7+16);
            }
            var rotor=Flush("M11B • Rotor",art).transform;
            rotor.position=basePos+new Vector3(i==0?-.469f:.469f,1.341f,.666f);
            walk.rotors[i]=rotor;
        }
    }
}

public partial class GroundWalk
{
    internal readonly Transform[] rotors=new Transform[2];
    bool freezerAmbush;
    void TickColdRoom(float dt){
        if(!rotors[0])return;
        var p=transform.position;
        if(p.x<19 || p.x>31 || p.z<37 || p.z>50)return;
        rotors[0].Rotate(0,0,dt*154);
        rotors[1].Rotate(0,0,-dt*109);
        if(freezerAmbush || !chainBroken || p.z>=45.54f || p.z<38 || p.x<20 || p.x>30)return;
        freezerAmbush=true;
        var cap=PortData.Root.soldier.cap;
        var guard=new GameObject("E9 • Depo nöbetçisi");
        guard.transform.position=new Vector3(21.94f,-cap.y+cap.height*.5f,42.64f);
        guard.AddComponent<PortSoldier>().EmergeFromCover(23.74f);
        Cue(steelHit,guard.transform.position,.52f,.84f);
    }
}
