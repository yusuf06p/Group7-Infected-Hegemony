using UnityEngine;
using Hegemony.Port;

// R17: Sadakat Salonu'nun güney kepengi.
// Kepenk bomba atar alınmadan içeriden açılmaz. Yemekhane tarafından gelen, kartı ve gücü olan oyuncu açabilir.
internal sealed partial class HallKit
{
    void LoyaltyRoute(GroundWalk walk,Transform art){
        if(!GameObject.Find("/R17  Sadakat"))return;
        // Kepenk: 4 × 3 m. Açılınca duvarın içine, lentonun arkasına kalkar.
        foreach(int side in new[]{0,180}){
            At(new Vector3(-23,0,66),side);
            Part(0,1.5f,.05f,3.98f,2.98f,.1f,Navy);
            for(int i=0;i<5;i++){
                float y=.33f+i*.585f;
                Part(0,y,.115f,3.9f,.52f,.08f,i%2==0?Steel:0x374559,.05f);
                Part(0,y-.27f,.13f,3.9f,.035f,.05f,Ink);
            }
            foreach(int s in new[]{-1,1}){
                Part(s*1.86f,1.5f,.15f,.2f,2.9f,.06f,Edge,.03f);
                foreach(float y in new[]{.3f,1.5f,2.7f})Bolt(s*1.86f,y,.185f,.035f);
            }
            Part(0,1.5f,.165f,1.5f,.5f,.05f,Claret,.06f);
        }
        walk.hallLeaf=Flush("R17 • Güney kepengi",art).transform;
        Renderer Lamps(string name,int color){
            foreach(int side in new[]{0,180}){
                At(new Vector3(-23,0,66),side);
                Part(0,1.5f,.2f,1.2f,.09f,.03f,color,glow:true);
            }
            var r=Flush(name,art);
            r.transform.SetParent(walk.hallLeaf,true);
            return r;
        }
        walk.hallShut=Lamps("Kepenk kilitli",0xff912a);
        walk.hallFree=Lamps("Kepenk açık",0x78ff90);
        walk.hallFree.enabled=false;
        var block=new GameObject("Tören",typeof(BoxCollider));
        block.transform.SetParent(art,true);
        block.transform.position=new Vector3(-23,1.5f,66);
        walk.hallGate=block.GetComponent<BoxCollider>();
        walk.hallGate.size=new Vector3(4,3,.4f);
        System.Array.Resize(ref walk.doors,walk.doors.Length+1);
        walk.doors[walk.doors.Length-1]=walk.hallGate;
    }
}

public partial class GroundWalk
{
    internal Transform hallLeaf;
    internal Renderer hallShut,hallFree;
    internal BoxCollider hallGate;
    bool hallOpen;
    bool RouteReady => yellowTaken && shutterPowered;
    bool FromMess => transform.position.z<66;

    string HallHint(){
        if(HasLauncher || (RouteReady && FromMess))return "[ E ]   Kepengi aç";
        return RouteReady?"Önce batıdaki depodan bomba atarı al":"Sadakat Salonu kilitli";
    }
    bool UseHall(){
        if(HasLauncher || (RouteReady && FromMess))OpenHall();
        else HelmetHud.Notice(HallHint());
        return true;
    }
    void OpenHall(){
        if(hallOpen || !hallGate)return;
        hallOpen=true;
        hallShut.enabled=false;hallFree.enabled=true;
        Cue(steelHit,hallGate.transform.position,.5f);
    }
    void TickRoute(Vector3 pos){
        if(!hallLeaf)return;
        if(HasLauncher)OpenHall();
        if(hallOpen && hallLeaf.position.y<2.86f){
            hallLeaf.position+=Vector3.up*Mathf.Min(3.4f*Time.deltaTime,2.86f-hallLeaf.position.y);
            // Alttan geçilecek kadar kalkınca çarpışma kapanır.
            if(hallLeaf.position.y>2.1f && hallGate.gameObject.activeSelf)hallGate.gameObject.SetActive(false);
        }
    }
}
