using UnityEngine;

// Kule 03 ve arşivin enerji hücreleri ile arşivin elektrikli kapısı.
// Etkileşim eski hedeflerde kalır (Şebeke ve Priz), burada yalnız görünüş ve hareket var.
internal sealed partial class HallKit
{
    public static void Cells(GroundWalk walk,Transform art,System.Collections.Generic.List<Object> owned){
        var shader=Resources.Load<Shader>("HallKit");
        if(!shader)return;
        new HallKit(shader,owned).BuildCells(walk,art);
    }
    void BuildCells(GroundWalk walk,Transform art){
        if(walk.TowerPower){
            var p=walk.TowerPower.position;
            // Target stays on the exposed glass, in front of the cabinet collision.
            var face=p+Vector3.right*.21f;
            At(new Vector3(face.x,0,p.z),90);
            Part(0,.08f,-.415f,1.21f,.16f,.94f,Ink,.035f);
            Part(0,.83f,-.456f,1.12f,1.38f,.75f,Navy,.055f);
            Part(0,1.54f,-.44f,1.17f,.092f,.84f,Steel,.038f);
            Part(0,.88f,-.056f,.72f,1.21f,.066f,Ink,.06f);
            for(int i=0;i<3;i++)Part(0,.206f+i*.053f,-.057f,.56f,.025f,.068f,Edge);
            for(int s=-1;s<=1;s+=2){
                Part(s*.451f,.83f,-.052f,.131f,1.31f,.128f,Steel,.03f);
                Part(s*.451f,1.23f,.016f,.078f,.24f,.018f,Ochre);
                foreach(float y in new[]{.26f,1.418f})Bolt(s*.451f,y,.019f,.037f);
                // Feed conduits into the existing overhead cable tray.
                float u=s*.16f;
                Part(u,2.47f,-.51f,.095f,1.81f,.095f,Ink);
                foreach(float y in new[]{1.62f,2.37f,3.29f})
                    Part(u,y,-.51f,.14f,.081f,.14f,Edge);
            }
            var shell=Flush("Kule 03 • Köşe güç ünitesi",art);
            var box=shell.gameObject.AddComponent<BoxCollider>();
            box.center=new Vector3(face.x+.376f,.79f,p.z);
            box.size=new Vector3(.912f,1.58f,1.17f);
            walk.towerCell=Cell(face,90,art);
        }
        if(walk.ArchivePower){
            var p=walk.ArchivePower.position;
            walk.archiveCell=Cell(new Vector3(p.x,p.y,15.68f),0,art);
            // Besleme borusu hücreden kapının üst kasasına gider.
            At(new Vector3(p.x,0,15.75f),0);
            Beam(0,p.y+.5f,0,3.12f,.06f,.085f,.085f,Steel);
            Beam(.04f,3.12f,24-p.x,3.12f,.06f,.085f,.085f,Steel);
            foreach(float y in new[]{2.3f,2.85f})Part(0,y,.06f,.17f,.055f,.12f,Ink);
            Flush("Arşiv • Besleme hattı",art);
        }
        if(walk.ArchiveDoor)ArchiveLeaves(walk,art);
    }
    // Tabancayla doldurulan enerji hücresi. A16'nın malzemeleri, ayrı bir gövde:
    // iki pirinç elektrot, aralarında bakır sargılı cam hücre ve altı dolum kademesi.
    GroundWalk.EnergyCell Cell(Vector3 pos,float yaw,Transform art){
        At(pos,yaw);
        Part(0,0,0,.5f,1,.12f,Steel,.1f);
        Part(0,0,.07f,.4f,.9f,.04f,Edge,.075f);
        Part(0,0,.1f,.31f,.8f,.04f,Ink,.05f);
        for(int s=-1;s<=1;s+=2){
            // Uç yatağı, seramik boğumlar ve hücreye bakan elektrot
            Part(0,s*.375f,.15f,.29f,.15f,.16f,Steel,.035f);
            Part(0,s*.29f,.17f,.25f,.045f,.2f,White,.02f);
            Part(0,s*.255f,.17f,.19f,.035f,.15f,Grey,.015f);
            Part(0,s*.228f,.17f,.13f,.03f,.11f,Brass,.01f);
            // Yan kafes çubukları
            Part(s*.145f,0,.2f,.035f,.62f,.05f,Edge,.01f);
            foreach(float y in new[]{-.14f,0,.14f})Part(s*.145f,y,.215f,.05f,.04f,.07f,Steel);
            for(int v=-1;v<=1;v+=2)Bolt(s*.17f,v*.4f,.1f,.027f);
        }
        Part(0,0,.125f,.18f,.43f,.03f,Navy,.02f);
        foreach(float y in new[]{-.17f,-.102f,-.034f,.034f,.102f,.17f})Part(0,y,.16f,.17f,.05f,.06f,0x1b2a3b,.015f);
        // Yıldırım işareti, tabancanın hedefi
        Beam(.035f,.425f,-.02f,.372f,.24f,.022f,.014f,Honey,true);
        Beam(-.02f,.372f,.025f,.372f,.24f,.022f,.014f,Honey,true);
        Beam(.025f,.372f,-.03f,.32f,.24f,.022f,.014f,Honey,true);
        Flush("Enerji hücresi • Gövde",art);
        var fill=new Renderer[6];
        for(int i=0;i<6;i++){
            Part(0,-.17f+i*.068f,.195f,.165f,.048f,.03f,Ice,.012f,glow:true);
            fill[i]=Flush("Enerji hücresi • Kademe "+(i+1),art);
            fill[i].enabled=false;
        }
        Part(0,-.375f,.24f,.17f,.035f,.02f,Honey,glow:true);
        var off=Flush("Enerji hücresi • Bekliyor",art);
        Part(0,-.375f,.24f,.17f,.035f,.02f,Green,glow:true);
        for(int s=-1;s<=1;s+=2)Part(s*.145f,0,.23f,.014f,.6f,.014f,Ice,glow:true);
        var on=Flush("Enerji hücresi • Dolu",art);
        on.enabled=false;
        return new GroundWalk.EnergyCell(fill,off,on);
    }
    void ArchiveLeaves(GroundWalk walk,Transform art){
        At(new Vector3(25,0,16),0);
        // Güney yüzündeki kasa. Geçiş genişliği 2 m kalır.
        for(int s=-1;s<=1;s+=2){
            Part(s*1.1f,1.53f,.29f,.2f,3.06f,.09f,Steel,.03f);
            Part(s*1.1f,1.53f,.345f,.09f,2.8f,.03f,Navy,.02f);
            foreach(float y in new[]{.35f,1.5f,2.7f})Bolt(s*1.1f,y,.37f,.03f);
        }
        Part(0,3.03f,.29f,2.4f,.09f,.1f,Steel,.02f);
        Flush("Arşiv • Kapı kasası",art);
        for(int side=0;side<2;side++){
            int s=side==0?-1:1;
            At(Vector3.zero,0);
            Part(s*.5f,1.5f,0,.99f,2.98f,.24f,Ink);
            for(int j=0;j<3;j++){
                Part(s*.5f,j+.5f,0,.95f,.94f,.32f,Steel,.085f);
                Part(s*.5f,j+.5f,0,.84f,.82f,.36f,Navy,.065f);
            }
            Part(s*.76f,1.5f,0,.1f,2.9f,.4f,Edge);
            Part(s*.045f,1.5f,0,.05f,2.9f,.38f,Edge);
            // Kilit dili ve tutamağı iki kanadı ortada birleştirir.
            Part(s*.2f,1.36f,0,.36f,.3f,.42f,Steel,.05f);
            Part(s*.2f,1.36f,0,.19f,.075f,.45f,Honey,glow:true);
            var leaf=Flush("Arşiv • Kapı kanadı",art).transform;
            leaf.position=new Vector3(25,0,16);
            walk.archiveLeaves[side]=leaf;
        }
        walk.ArchiveDoor.GetComponent<Renderer>().forceRenderingOff=true;
    }
}

public partial class GroundWalk
{
    internal sealed class EnergyCell
    {
        readonly Renderer[] fill;
        readonly Renderer off,on;
        float charge;
        public EnergyCell(Renderer[] fill,Renderer off,Renderer on){this.fill=fill;this.off=off;this.on=on;}
        // Kademeler alttan yukarı dolar. Son kademede bir kez doğru döner.
        public bool Tick(bool live,float dt){
            if(!live || charge>=1)return false;
            charge=Mathf.Min(1,charge+dt/.36f);
            for(int i=0;i<fill.Length;i++)fill[i].enabled=charge*fill.Length>=i+.999f;
            if(charge<1)return false;
            off.enabled=false;on.enabled=true;
            return true;
        }
    }
    internal EnergyCell towerCell,archiveCell;
    internal readonly Transform[] archiveLeaves=new Transform[2];
    internal Transform TowerPower => power;
    internal Transform ArchivePower { get; private set; }
    internal Transform ArchiveDoor { get; private set; }
    float leafTravel;

    void BuildSwitches(){
        foreach(var entry in circuits)if(entry.Value==Circuit.Archive)ArchivePower=entry.Key;
        foreach(var d in doors)if(d.name=="Güç")ArchiveDoor=d.transform;
        // Hedef kapının hemen sağındaki açık duvara taşınır.
        if(ArchivePower)ArchivePower.position=new Vector3(26.62f,1.5f,15.45f);
        HallKit.Cells(this,new GameObject("Kat 00 • Enerji hücreleri").transform,lockAssets);
        // Çizim kurulduysa yalnız bloğun görüntüsü kapanır.
        if(towerCell!=null)power.GetComponent<Renderer>().forceRenderingOff=true;
        if(archiveCell!=null && ArchivePower.TryGetComponent<Renderer>(out var old))old.forceRenderingOff=true;
    }
    void TickSwitches(float dt){
        if(towerCell!=null && towerCell.Tick(outside>Outside.Power,dt) && outside==Outside.Log)
            Cue(nightOn,power.position,.35f);
        if(archiveCell!=null && archiveCell.Tick(powerRestored,dt)){
            Cue(nightOn,ArchivePower.position,.4f);
            Cue(gateSlide,new Vector3(25,1.5f,16),.4f);
        }
        // Kanatlar yan duvarların içine girer. Çarpışma, elektrik verildiği anda kalkmıştır.
        if(!powerRestored || leafTravel>=1 || !archiveLeaves[0])return;
        leafTravel=Mathf.Min(1,leafTravel+dt/.75f);
        float open=Mathf.SmoothStep(0,1.02f,leafTravel);
        archiveLeaves[0].position=new Vector3(25-open,0,16);
        archiveLeaves[1].position=new Vector3(25+open,0,16);
    }
}
