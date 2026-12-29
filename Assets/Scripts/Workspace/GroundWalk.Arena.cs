using UnityEngine;
using Hegemony.Port;
using System.Collections.Generic;

// E10: sarı kart alındıktan sonra rıhtımı dolduran pusu.
// E12: boss başlayınca ana halin üç açık geçidini kapatan kepenkler. Final temizlenince kalkarlar.
internal sealed partial class HallKit
{
    public static void Arena(GroundWalk walk,Transform art,List<Object> owned){
        var shader=Resources.Load<Shader>("HallKit");
        if(shader)new HallKit(shader,owned).BuildArena(walk,art);
    }
    void BuildArena(GroundWalk walk,Transform art){
        walk.arenaGates.Add(ArenaGate("Batı",new Vector3(-14,0,56),90,3.98f,3,art));
        walk.arenaGates.Add(ArenaGate("Doğu",new Vector3(14,0,56),90,3.98f,3,art));
        walk.arenaGates.Add(ArenaGate("Güney",new Vector3(-2,0,40),0,2.38f,3.58f,art));
    }
    GroundWalk.ArenaGate ArenaGate(string name,Vector3 pos,float yaw,float w,float h,Transform art){
        foreach(int side in new[]{0,180}){
            At(pos,yaw+side);
            Part(0,h*.5f,.04f,w,h-.02f,.08f,Ink);
            int rows=Mathf.RoundToInt(h/.6f);
            for(int i=0;i<rows;i++){
                float y=(i+.5f)*h/rows;
                Part(0,y,.095f,w-.1f,h/rows-.06f,.07f,i%2==0?Navy:Steel,.045f);
            }
            foreach(int s in new[]{-1,1}){
                Part(s*(w*.5f-.12f),h*.5f,.13f,.2f,h-.1f,.05f,Edge,.03f);
                foreach(float y in new[]{.3f,h*.5f,h-.3f})Bolt(s*(w*.5f-.12f),y,.165f,.035f);
            }
            Part(0,h*.5f,.145f,w*.42f,.52f,.04f,Claret,.06f);
            Part(0,.07f,.14f,w-.5f,.1f,.05f,Yellow);
        }
        var leaf=Flush("Arena • "+name+" kepenk",art).transform;
        Renderer Lamp(string label,int color){
            foreach(int side in new[]{0,180}){
                At(pos,yaw+side);
                Part(0,h*.5f,.175f,w*.32f,.1f,.03f,color,glow:true);
            }
            var r=Flush("Arena • "+name+" • "+label,art);
            r.transform.SetParent(leaf,true);
            return r;
        }
        var shut=Lamp("Kilitli",0xff4a32);
        var free=Lamp("Açık",0x78ff90);
        var block=new GameObject("Arena • "+name,typeof(BoxCollider));
        block.transform.SetParent(art,true);
        block.transform.position=pos+Vector3.up*h*.5f;
        block.transform.rotation=Quaternion.Euler(0,yaw,0);
        var box=block.GetComponent<BoxCollider>();
        box.size=new Vector3(w,h,.36f);
        return new GroundWalk.ArenaGate(leaf,shut,free,box,h-.03f);
    }
}

public partial class GroundWalk
{
    internal sealed class ArenaGate
    {
        readonly Transform leaf;
        readonly Renderer shut,free;
        readonly BoxCollider block;
        readonly float lift;
        float raised=1;       // 1 lentonun arkasında, 0 yerde
        public Vector3 Place => block.transform.position;
        public bool Closed => block.gameObject.activeSelf;
        public ArenaGate(Transform leaf,Renderer shut,Renderer free,BoxCollider block,float lift){
            this.leaf=leaf;this.shut=shut;this.free=free;this.block=block;this.lift=lift;
            free.enabled=false;
            block.gameObject.SetActive(false);
            leaf.gameObject.SetActive(false);
            leaf.position=Vector3.up*lift;
        }
        // Kepenk yere değdiği karede doğru döner.
        public bool Tick(bool down,bool cleared,float dt){
            float goal=down?0:1;
            if(raised==goal)return false;
            if(!leaf.gameObject.activeSelf)leaf.gameObject.SetActive(true);
            if(shut.enabled==cleared){shut.enabled=!cleared;free.enabled=cleared;}
            raised=Mathf.MoveTowards(raised,goal,dt/(down?.42f:1.3f));
            // Düşerken hızlanır, kalkarken sabit gider.
            leaf.position=Vector3.up*lift*(down?1-(1-raised)*(1-raised):raised);
            bool solid=down?raised<.8f:raised<.6f;
            if(block.gameObject.activeSelf!=solid)block.gameObject.SetActive(solid);
            if(raised==1)leaf.gameObject.SetActive(false);
            return down && raised==0;
        }
    }
    internal readonly List<ArenaGate> arenaGates=new List<ArenaGate>();
    bool arenaSealed,arenaOpened;
    // Rıhtım
    readonly List<IPortDamageable> dock=new List<IPortDamageable>();
    int dockGroup;
    float dockAge;
    bool dockCleared;

    void BuildArena(){
        HallKit.Arena(this,new GameObject("Kat 00 • Arena kepenkleri").transform,lockAssets);
    }
    bool AtArenaGate(){
        foreach(var gate in arenaGates)
            if(gate.Closed && (gate.Place-eye.transform.position).sqrMagnitude<9 &&
               Vector3.Dot(eye.transform.forward,(gate.Place-eye.transform.position).normalized)>.6f)return true;
        return false;
    }
    void ArenaSupplies(){
        // Kapılar kapalıyken oyuncu yan odalara dönemez. Her dalgada iki yana erzak düşer.
        Loot.Give(LootKind.Oz,new Vector3(-11.4f,.12f,59.4f));
        // Hangisi daha eksikse o iner.
        Loot.Give(player.currentArmor<=player.currentHealth?LootKind.Armor:LootKind.Oz,new Vector3(11.4f,.12f,52.6f));
        Loot.Give(LootKind.Shotgun,new Vector3(-11.4f,.12f,52.6f));
        if(player.Owns(3))Loot.Give(LootKind.Rifle,new Vector3(11.4f,.12f,59.4f));
    }
    void TickArena(Vector3 pos){
        // Oyuncu eşikten iyice içeri girmeden kapanmaz, kanadın altında kalamaz.
        if(finalStarted && !finalCleared && !arenaSealed && Mathf.Abs(pos.x)<11.8f && pos.z>42.6f && pos.z<65.6f){
            arenaSealed=true;
            HelmetHud.Notice("KÂHYA AI   /   Şaftta hareket var. Ana hal kilitlendi.",3f);
            foreach(var gate in arenaGates)Cue(gateSlide,gate.Place,.5f);
        }
        if(finalCleared && arenaSealed && !arenaOpened){
            arenaOpened=true;
            foreach(var gate in arenaGates)Cue(gateSlide,gate.Place,.45f);
        }
        if(arenaSealed)foreach(var gate in arenaGates)
            if(gate.Tick(!arenaOpened,arenaOpened,Time.deltaTime))Cue(steelHit,gate.Place,.62f);
        TickDock(pos);
    }

    void TickDock(Vector3 pos){
        if(dockCleared || !yellowTaken)return;
        if(dockGroup==0){
            // Sarı kartla merdivenden inmeye başlar başlamaz. KÂHYA'nın konuşması beklenmez.
            bool below=pos.x> -6 && pos.x<34 && pos.z>80 && pos.z<92.4f && pos.y>-.5f && pos.y<4.6f;
            if(!below)return;
            dockGroup=1;dockAge=0;
            if(PortGame.Instance)PortGame.Instance.StartCombat();
            // Hepsi konteynerlerin arkasında, merdivenden görünmeyen yerlerde doğar. Yaratıklar oyuncu aşağı varırken yetişir.
            DockFoe(pos,18,83.4f,.12f);DockFoe(pos,17,82,.12f);
            DockFoe(pos,15,82,.12f);
            DockFoe(pos,13,88.7f,0,guard:true);DockFoe(pos,12,89.9f,0,guard:true);
            Cue(ventBreak,new Vector3(18,3,83),.85f);
            HelmetHud.Notice("HAREKET ALGILANDI   /   RIHTIM",3f);
            HelmetHud.SetObjectiveSilent("Rıhtımdaki pusuyu temizle");
            return;
        }
        dockAge+=Time.deltaTime;
        dock.RemoveAll(t=>!(t as Component) || t.IsCorpse);
        if(dockGroup==1 && dockAge>2.5f && (dock.Count<=2 || dockAge>15)){
            dockGroup=2;
            DockFoe(pos,10,88.4f,.12f,native:true);DockFoe(pos,16,82.4f,.12f,native:true);DockFoe(pos,4,86.6f,.12f,native:true);
            DockFoe(pos,-3.8f,87,.12f);DockFoe(pos,12,81.8f,.12f);
            Cue(ventBreak,new Vector3(4,3,86),.8f);
            return;
        }
        if(dockGroup==2 && dock.Count==0){
            dockCleared=true;
            HelmetHud.Notice("RIHTIM TEMİZ",2.4f);
            DispatchGoal();
        }
    }
    void DockFoe(Vector3 pos,float x,float z,float y,bool guard=false,bool native=false){
        var p=new Vector3(x,y,z);
        if((pos-p).sqrMagnitude<14)p=new Vector3(-2.2f,y>1?4.17f:y,y>1?94:86.4f);
        var go=new GameObject(guard?"E10 • Asker":native?"E10 • Enfekte yerli":"E10 • Yaratık");
        if(guard){
            var cap=PortData.Root.soldier.cap;
            p.y=-cap.y+cap.height*.5f;
            go.transform.position=p;
            var soldier=go.AddComponent<PortSoldier>();
            if(shotgunnerPreview && x==12)soldier.ArmShotgun();
            soldier.AlertFinal();
            dock.Add(soldier);
            return;
        }
        go.transform.position=p;
        var c=go.AddComponent<PortCreature>();
        c.spawnOnStart=false;
        c.SpawnAtPosition(p);
        if(native)c.MakeWorker();
        dock.Add(c);
    }
}
