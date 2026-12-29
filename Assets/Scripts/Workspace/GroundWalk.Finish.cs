using UnityEngine;
using Hegemony.Port;

// Biten alanların son rötuşu: geçiş kaplamaları ve karantina koridorunun duvar çarpışması.
public partial class GroundWalk
{
    void FinishRooms(){
        var trim=new GameObject("Kat 00 • Geçiş kaplamaları").transform;
        HallKit.Trim(trim,lockAssets);
        CorridorWalls();
        BuildSwitches();
        BuildSolids();
        BuildArena();
    }
    // Koridorun kaplaması eski duvarın 0,8 m önünde. Kutular kaplamanın en çıkıntılı dikmesine hizalı.
    // Mimari kökünde dururlar, PortFX mermi izini yine görünen kaplamaya koyar.
    void CorridorWalls(){
        var zone=FindAnyObjectByType<DeconZone>();
        if(!zone || !zone.structure)return;
        const float face=2.72f,outer=4.1f,top=5.6f;
        void Solid(float x0,float x1,float z0,float z1){
            var box=zone.structure.gameObject.AddComponent<BoxCollider>();
            var s=zone.structure.lossyScale;
            box.center=zone.structure.InverseTransformPoint(new Vector3((x0+x1)/2,top/2,(z0+z1)/2));
            box.size=new Vector3((x1-x0)/s.x,top/s.y,(z1-z0)/s.z);
        }
        Solid(-2-outer,-2-face,.62f,39.7f);
        Solid(-2+face,-2+outer,.62f,22);        // bakım geçidi z 22–24 açık
        Solid(-2+face,-2+outer,24,39.7f);
        foreach(float z in new[]{2f,38f})       // dezenfeksiyon kemerlerinin ayakları
            for(int s=-1;s<=1;s+=2)
                Solid(Mathf.Min(-2+s*2.31f,-2+s*face),Mathf.Max(-2+s*2.31f,-2+s*face),z-.42f,z+.42f);
    }
}
