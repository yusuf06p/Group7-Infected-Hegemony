using UnityEngine;

internal sealed partial class HallKit
{
    const int Brass=0xbf8035, Honey=0xffbe58;

    void Refinery(GroundWalk walk,Transform art){
        var room=GameObject.Find("R09  Arıtma");
        if(!room)return;
        walk.roomLighting=material;
        material.SetFloat("_Supply",0);
        var deck=Resources.Load<Shader>("RefineryDeck");
        if(deck)foreach(Transform slab in room.transform){
            if(slab.position.y>0 || !slab.TryGetComponent<Renderer>(out var r))continue;
            var mat=new Material(deck);
            walk.deckLighting=mat;
            assets.Add(mat);
            r.sharedMaterial=mat;
        }
        // Each bay spans two metres. Leave the lower three metres open at doors.
        for(int side=0;side<4;side++){
            bool alongZ=side<2;
            for(int i=0;i<(alongZ?8:10);i++){
                float t=(alongZ?47:15)+i*2;
                var pos=alongZ?new Vector3(side==0?14.25f:33.75f,0,t)
                              :new Vector3(t,0,side==2?46.25f:61.75f);
                At(pos,alongZ?(side==0?-90:90):(side==2?180:0));
                bool opening=side==0 && (t==55 || t==57) || side==2 && t==25 ||
                             side==3 && (t==27 || t==29);
                Part(0,opening?5.5f:4,.014f,2,opening?5:8,.026f,Ink);
                if(!opening){
                    Part(0,.22f,.065f,1.98f,.42f,.10f,Navy,.025f);
                    Part(0,.45f,.064f,1.97f,.05f,.086f,Brass);
                    Part(0,.73f,.055f,1.88f,.39f,.08f,Steel,.06f);
                    for(int v=-6;v<=6;v++)
                        Part(.13f*v,.73f,.103f,.067f,.25f,.023f,Ink,.011f);
                    Part(0,1.96f,.056f,1.88f,1.94f,.074f,Grey,.085f);
                    for(int s=-1;s<=1;s+=2){
                        Part(s*.463f,1.97f,.104f,.907f,1.86f,.04f,White,.06f);
                        Bolt(s*.79f,1.18f,.132f);
                        Bolt(s*.79f,2.74f,.132f);
                    }
                    if(i%3==1){
                        Part(0,2,.144f,.127f,1.98f,.058f,Steel);
                        Part(0,2,.181f,.038f,1.86f,.024f,Ice,glow:true);
                    }
                }
                Part(0,3.16f,.086f,1.99f,.28f,.15f,Navy);
                Part(0,3.15f,.168f,1.73f,.044f,.022f,opening?Honey:Edge,glow:opening);
                Part(0,5.73f,.056f,1.91f,4.73f,.055f,Navy,.055f);
                for(int j=0;j<3;j++){
                    float y=3.63f+.37f*j;
                    Part(0,y,.196f,2,j==1?.27f:.14f,.21f,j==1?Brass:Edge);
                    Part(0,y+.045f,.305f,2,.028f,.014f,j==1?0xe5ae62:Grey);
                }
                Part(.74f,4,.31f,.14f,1.33f,.126f,Steel,.035f);
                Bolt(.74f,3.45f,.39f);
                Bolt(.74f,4.55f,.39f);
                Part(0,5.84f,.109f,1.78f,2.03f,.09f,Steel,.1f);
                Part(0,5.84f,.164f,1.68f,1.92f,.051f,i%3==0?Grey:Navy,.08f);
                if(i%3!=0)Beam(-.81f,4.92f,.81f,6.76f,.217f,.095f,.07f,Steel);
                Part(0,7.32f,.13f,1.97f,.56f,.21f,Steel,.045f);
            }
        }
        Flush("R9 • Servis duvarları",art);
        // Inverted local XY plane, positive depth projects down from the roof.
        At(new Vector3(24,8,54),0,-90);
        Part(0,0,.055f,19.5f,15.5f,.1f,Ink);
        for(int i=-2;i<=2;i++){
            float x=i*4;
            for(int j=0;j<4;j++){
                float y=-5.7f+j*3.8f;
                Part(x,y,.135f,3.41f,3.74f,.08f,Navy,.075f);
                for(int s=-1;s<=1;s+=2)
                    Part(x+s*1.38f,y,.205f,.44f,3.66f,.14f,Steel,.035f);
                if(i%2!=0){
                    Part(x,y,.277f,.66f,3.28f,.33f,Ink,.08f);
                    Part(x,y,.452f,.48f,3.05f,.07f,Edge,.045f);
                    for(int s=-1;s<=1;s+=2)
                        Part(x+s*.102f,y,.497f,.137f,2.86f,.038f,0xbcf2ff,glow:true);
                }
            }
        }
        for(int j=-2;j<=2;j++)
            Part(0,j*3.78f,.62f,19.55f,.19f,1.08f,Steel);
        foreach(float z in new[]{50f,59f}){
            Vector3 left=new Vector3(14.25f,6.55f,z);
            Tube(left,left+Vector3.right*19.5f,.203f,Steel);
            Tube(left+Vector3.down*.32f,left+new Vector3(19.5f,-.32f,0),.071f,Brass);
            for(int n=0;n<10;n++){
                var p=left+Vector3.right*(.75f+2*n);
                Tube(p,p+Vector3.right*.115f,.25f,Navy);
                Tube(p,p+Vector3.up*1.4f,.051f,Edge);
            }
            foreach(float x in new[]{18f,30f}){
                var foot=new Vector3(x,3.47f,z);
                Tube(foot,foot+Vector3.up*3.08f,.14f,Edge);
                foreach(float h in new[]{.08f,.3f,2.42f,2.62f})
                    Tube(foot+Vector3.up*h,foot+Vector3.up*(h+.104f),.208f,Navy);
                Tube(foot+Vector3.up*.46f,foot+Vector3.up*.61f,.151f,Brass);
            }
        }
        var roof=Flush("R9 • Üst kolektör ve servis ışıkları",art);
        int index=walk.roofs.Length;
        System.Array.Resize(ref walk.roofs,index+1);
        walk.roofs[index]=roof;
    }

    void Tube(Vector3 from,Vector3 to,float radius,int color){
        origin=(from+to)*.5f;
        rotation=Quaternion.FromToRotation(Vector3.forward,to-from);
        Part(0,0,0,radius*2,radius*2,(to-from).magnitude,color,sides:12);
    }
}
