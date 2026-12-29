using UnityEngine;

// Ana haldeki şaft sahnede 8 x 8 m. Burada ağzı daraltılır, açılan yer aynı zemin karosuyla kapanır.
internal static class HallKitShaft
{
    public const float Half=2.7f;      // 5,4 x 5,4 m
    public static void Fit(Transform hall){
        var centre=new Vector3(0,0,56);
        float k=Half/4;
        Transform slab=null;
        foreach(Transform t in hall){
            var d=t.position-centre;
            if(t.name=="Zemin" && Mathf.Abs(t.position.y+.125f)<.01f && t.GetComponent<Collider>())slab=t;
            bool rail=t.name=="Blok" && Mathf.Abs(d.y-.5f)<.01f && Mathf.Abs(t.localScale.y-1)<.01f;
            bool liner=t.name=="Zemin" && t.localScale.y>7 && d.y<-3;
            bool bottom=t.name=="Blok" && d.y<-7;
            if((!rail && !liner && !bottom) || Mathf.Max(Mathf.Abs(d.x),Mathf.Abs(d.z))>4.3f)continue;
            // Kalınlık aynı kalır, uzun kenar ve merkeze uzaklık küçülür.
            var s=t.localScale;
            if(s.x>4)s.x*=k;
            if(s.z>4)s.z*=k;
            t.localScale=s;
            d.x=d.x==0?0:Mathf.Sign(d.x)*(Mathf.Abs(d.x)-(Mathf.Abs(d.x)>1?4-Half:0));
            d.z=d.z==0?0:Mathf.Sign(d.z)*(Mathf.Abs(d.z)-(Mathf.Abs(d.z)>1?4-Half:0));
            t.position=centre+d;
        }
        if(!slab)return;
        float wide=4-Half,mid=(4+Half)*.5f;
        for(int i=0;i<4;i++){
            bool side=i<2;
            float sign=i%2==0?-1:1;
            var add=Object.Instantiate(slab.gameObject,hall).transform;
            add.name="Şaft kenarı";
            add.position=centre+new Vector3(side?sign*mid:0,-.125f,side?0:sign*mid);
            add.localScale=side?new Vector3(wide,.25f,8):new Vector3(Half*2,.25f,wide);
        }
        Physics.SyncTransforms();
    }
}

internal sealed partial class HallKit
{
    // Kuyruktaki parçaları merkeze doğru yatayda sıkıştırır.
    void Pinch(Vector3 centre,float k){
        for(int i=0;i<points.Count;i++){
            var p=points[i];
            p.x=centre.x+(p.x-centre.x)*k;
            p.z=centre.z+(p.z-centre.z)*k;
            points[i]=p;
        }
    }
}
