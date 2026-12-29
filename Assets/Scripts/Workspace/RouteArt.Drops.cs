using System.Collections.Generic;
using UnityEngine;
using Hegemony.Port;

// Düşmandan düşen eşyalar. Simgeler haritadaki kaynaklarla aynı: Öz kehribar, zırh mavi.
public sealed partial class RouteArt
{
    sealed class Falling { public Supply item; public Vector3 speed; public float floor,born; public bool rested,gun; }
    readonly List<Falling> drops=new List<Falling>();
    readonly Texture2D[] supplyIcons=new Texture2D[4];
    readonly AudioClip[] takeClips=new AudioClip[3];
    AudioSource takeSound;
    const int MaxDrops=24;

    void OnEnable(){Loot.Dropped+=SpawnDrop;Loot.GunLeft+=SpawnGun;}
    void OnDisable(){Loot.Dropped-=SpawnDrop;Loot.GunLeft-=SpawnGun;}

    int Room(int kind){
        var p=walk.player;
        return kind==0?PortPlayer.MAX_HEALTH-Mathf.FloorToInt(p.currentHealth):
            kind==1?PortPlayer.MAX_ARMOR-Mathf.FloorToInt(p.currentArmor):p.MaxAmmo(kind)-p.Ammo(kind);
    }
    // Dolu kaynağa ait eşya yerde kalır, sonra dönüp alınabilir.
    bool TryTake(Supply item){
        if(item.kind>1 && !walk.player.Owns(item.kind))return false;
        int gain=Mathf.Min(item.amount,Room(item.kind));
        if(gain<=0)return false;
        if(item.kind==0)walk.player.Heal(gain,0);
        else if(item.kind==1)walk.player.Heal(0,gain);
        else walk.player.AddAmmo((PortPlayer.State)item.kind,gain);
        HelmetHud.Notice(item.title+"  +"+gain,1.2f);
        TakeCue(Mathf.Min(item.kind,2));
        item.icon.gameObject.SetActive(false);
        return true;
    }
    void TakeCue(int k){
        if(!takeSound){
            takeSound=gameObject.AddComponent<AudioSource>();
            takeSound.playOnAwake=false;takeSound.spatialBlend=0;
        }
        if(!takeClips[k])takeClips[k]=Resources.Load<AudioClip>("Port/snd/"+(k==0?"OzInject":k==1?"ArmorRenew":"PickAmmo"));
        if(takeClips[k])takeSound.PlayOneShot(takeClips[k],k==0?.62f:k==1?.55f:.6f);
    }

    void SpawnDrop(LootKind kind,int amount,Vector3 at){
        if(!walk || !art)return;
        int k=(int)kind;
        string name=k==0?"ÖZ":k==1?"ZIRH":k==2?"POMPALI FİŞEĞİ":"TÜFEK MERMİSİ";
        var t=Plane("Düşen • "+name,SupplyIcon(k),at+Vector3.up*.95f,0,.52f,.364f);
        if(kind==LootKind.Oz){
            var glow=t.gameObject.AddComponent<Light>();
            glow.color=new Color(1,.49f,.06f);
            glow.range=2.25f;
            glow.intensity=1.1f;
            glow.shadows=LightShadows.None;
        }
        Toss(t,name,k,amount,at,at.y+.21f,false);
    }
    // Tüfek yatay durur ve yerden biraz yukarıda süzülür. Üstüne yürüyünce içindeki fişek alınır.
    void SpawnGun(int shells,Vector3 at){
        if(!walk || !art)return;
        const float length=1.12f;
        var t=Plane("Düşen • Pompalı tüfek",ShotgunnerArt.Weapon,at+Vector3.up*1.05f,0,length,length*56/192);
        Toss(t,"POMPALI TÜFEK",2,shells,at,at.y+.46f,true);
    }
    void Toss(Transform t,string name,int k,int amount,Vector3 at,float floor,bool gun){
        faces.Add(t);
        var item=new Supply {icon=t,title=name,kind=k,amount=amount};
        supplies.Add(item);
        // Oyuncuya doğru hafif savrulur, duvarın içine düşmez.
        Vector3 to=walk.transform.position-at;to.y=0;
        to=Quaternion.AngleAxis(Random.Range(-55f,55f),Vector3.up)*(to.sqrMagnitude>.01f?to.normalized:Vector3.forward);
        drops.Add(new Falling {item=item,speed=to*Random.Range(.9f,1.7f)+Vector3.up*3.1f,floor=floor,born=Time.time,gun=gun});
        if(drops.Count>MaxDrops)Remove(0);
    }
    void Remove(int i){
        var item=drops[i].item;
        drops.RemoveAt(i);supplies.Remove(item);
        if(!item.icon)return;
        faces.Remove(item.icon);
        assets.Remove(item.icon.GetComponent<Renderer>().sharedMaterial);
        Destroy(item.icon.GetComponent<Renderer>().sharedMaterial);
        Destroy(item.icon.gameObject);
    }
    void Update(){
        if(!walk || drops.Count==0 || walk.CombatBlocked)return;
        float dt=Time.deltaTime;
        Vector3 hand=walk.transform.position-Vector3.up*.7f;
        for(int i=drops.Count-1;i>=0;i--){
            var d=drops[i];var t=d.item.icon;
            if(!t || !t.gameObject.activeSelf){Remove(i);continue;}
            float age=Time.time-d.born;
            Vector3 to=hand-t.position;
            // İhtiyaç varsa yakındaki eşya oyuncuya çekilir.
            bool wanted=(d.item.kind<2 || walk.player.Owns(d.item.kind)) && Room(d.item.kind)>0;
            if(!d.gun && age>.45f && wanted && to.magnitude<2.3f){
                t.position+=Vector3.ClampMagnitude(to,9.5f*dt);
                d.rested=false;d.speed=Vector3.zero;
                continue;
            }
            if(d.rested){
                var p=t.position;p.y=d.floor+.045f*Mathf.Sin(age*3.1f);t.position=p;
                continue;
            }
            d.speed.y-=11*dt;
            Vector3 side=new Vector3(d.speed.x,0,d.speed.z)*dt;
            if(side.sqrMagnitude>0 && Physics.Raycast(t.position,side.normalized,side.magnitude+.28f,PortPlayer.WorldMask,QueryTriggerInteraction.Ignore))
                d.speed.x=d.speed.z=0;
            t.position+=d.speed*dt;
            if(t.position.y<=d.floor){
                var p=t.position;p.y=d.floor;t.position=p;
                if(d.speed.y<-2.2f)d.speed=new Vector3(d.speed.x*.4f,-d.speed.y*.32f,d.speed.z*.4f);
                else d.rested=true;
            }
        }
    }

    Texture2D SupplyIcon(int kind){
        if(supplyIcons[kind])return supplyIcons[kind];
        var a=new Canvas(40,28);
        var shell=C(0xff5142);var cap=C(0xebba71);
        if(kind==0){
            var oz=C(0xffa62e);
            a.Box(10,3,20,24,ink);a.Box(13,0,14,4,C(0x6b5a45));a.Box(12,6,16,16,C(0x7a4a17));
            a.Box(14,7,12,14,oz);a.Box(15,8,2,11,C(0xfff0c4));
            a.Box(10,11,20,5,ink);a.Box(18,8,4,11,ink);a.Box(15,12,10,3,oz);
            a.Box(12,24,16,1,C(0xffd27a));
        }else if(kind==1){
            // Göğüs plakası
            var steel=C(0x2f6fd0);var lit=C(0x7cc0ff);var deep=C(0x163a74);
            a.Box(7,2,26,20,ink);a.Box(10,21,20,4,ink);a.Box(14,24,12,3,ink);
            a.Box(9,4,8,16,steel);a.Box(23,4,8,16,steel);a.Box(16,8,8,14,steel);
            a.Box(12,19,16,3,steel);a.Box(15,22,10,3,steel);
            a.Box(9,4,8,2,lit);a.Box(23,4,8,2,lit);a.Box(9,4,2,12,lit);
            a.Box(17,8,6,3,deep);a.Box(18,12,4,6,lit);a.Box(12,14,4,1,deep);a.Box(24,14,4,1,deep);
        }else{
            bool rifle=kind==3;var c=rifle?cap:shell;
            a.Box(1,9,38,17,ink);a.Box(2,23,36,3,C(0x495264));
            for(int i=0;i<(rifle?6:4);i++){
                int x=3+i*(rifle?6:9),w=rifle?5:7;
                a.Box(x,4,w,14,C(0x465060));a.Box(x,6,w,4,c);a.Box(x+1,4,1,11,white);
                a.Box(x,16,w,2,cap);a.Box(x+1,rifle?1:3,w-2,rifle?4:1,c);
            }
            a.Box(3,20,34,2,c);a.Box(16,19,8,5,dim);
        }
        return supplyIcons[kind]=Finish(a);
    }
}
