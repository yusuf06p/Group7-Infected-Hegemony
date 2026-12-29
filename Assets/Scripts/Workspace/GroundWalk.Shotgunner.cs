using Hegemony.Port;
using UnityEngine;

public partial class GroundWalk {
    // Pompalı askerlerin dış saha, taret hattı ve ana haldeki yerleri.
    static readonly bool shotgunnerPreview=true;
    bool yardPair,gatePair,hallPair;
    void TickShotgunnerPreview(){
        var p=transform.position;
        if(outside>=Outside.Power && outside!=Outside.Done){
            if(!yardPair && p.x<8 && p.z< -34){
                yardPair=true;
                PostShotgunner(new Vector3(2,0,-41));
                PostShotgunner(new Vector3(-2,0,-44));
            }
            if(!gatePair && p.z> -32 && p.z< -22){
                gatePair=true;
                PostShotgunner(new Vector3(-4,0,-18));
                PostShotgunner(new Vector3(4,0,-20));
            }
        }
        if(!hallPair && outside==Outside.Done && p.z>39 && p.z<48 && Mathf.Abs(p.x)<14){
            hallPair=true;
            PostShotgunner(new Vector3(-8,0,52));
            PostShotgunner(new Vector3(8,0,51));
        }
    }
    bool PostShotgunner(Vector3 point,bool visible=false){
        var cap=PortData.Root.soldier.cap;
        for(int i=0;i<9;i++){
            int k=(4+i)%9;
            var probe=point+new Vector3(k%3-1,0,k/3-1)*1.45f;
            if(!Physics.Raycast(probe+Vector3.up*1.6f,Vector3.down,out var hit,4f,PortPlayer.WorldMask,QueryTriggerInteraction.Ignore)
                || hit.normal.y<.9f || Vector3.Distance(hit.point,transform.position)<2.4f)continue;
            var feet=hit.point+Vector3.up*.045f;
            if(visible && Physics.Linecast(eye.transform.position,feet+Vector3.up,PortPlayer.WorldMask,QueryTriggerInteraction.Ignore))continue;
            if(Physics.CheckCapsule(feet+Vector3.up*cap.radius,feet+Vector3.up*(cap.height-cap.radius),
                cap.radius,~0,QueryTriggerInteraction.Ignore))continue;
            var go=new GameObject("Pompalı asker");
            go.transform.position=feet+Vector3.up*(cap.height*.5f-cap.y);
            go.transform.forward=Vector3.ProjectOnPlane(transform.position-feet,Vector3.up).normalized;
            go.AddComponent<PortSoldier>().ArmShotgun();
            encounter.StartCombat();
            return true;
        }
        return false;
    }
}
