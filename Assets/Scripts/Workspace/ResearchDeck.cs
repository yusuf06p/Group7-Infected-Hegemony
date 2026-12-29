using UnityEngine;
using System.Collections.Generic;

public sealed partial class RouteArt
{
    internal void InstallDeck(GroundWalk owner){
        var root=new GameObject("02 • Araştırma").transform;
        root.SetParent(art,true);
        var shell=art.Find("R15 • Transfer platformu");
        if(shell)Instantiate(shell,root,true).position+=Vector3.up*GroundWalk.Deck;
        Sign("02 / ARAŞTIRMA",new Vector3(0,GroundWalk.Deck+2.326f,75.24f),0,2.68f,cyan);
        Sign("KAPI ARKANDA",new Vector3(0,GroundWalk.Deck+1.66f,75.37f),0,2.4f,mint);
        HallKit.BuildResearch(owner,root,assets,this);
        DeckGlass();
        DeckSigns();
        DeckMess();
        DeckHatches();
        deckRoute=Plane("02 • Dağıtım hologramı",null,GroundWalk.Lab(2)+Vector3.up*3.58f,180,3.5f,2.89f,9);
        LevelThree();
        planPanel=Plane("01 • Kat planı",null,GroundWalk.PlanPoint,180,2.1f,1.74f,9);
        ProjectionFan(planPanel,false);
        consoles.Add(planPanel);
    }
    // Steril girişten derin asansöre bakan sabit cam.
    void DeckGlass(){
        var a=new Canvas(96,96);
        a.Box(0,0,96,96,C(0x9fd8ea,30));
        for(int y=0;y<96;y++){
            int x=(y*2/3+14)%96;
            a.Box(x,y,11,1,C(0xe4fbff,46));a.Box(x+15,y,3,1,C(0xe4fbff,58));
        }
        a.Box(0,0,96,1,C(0xd8f6ff,120));a.Box(0,95,96,1,C(0xd8f6ff,90));
        var pane=Finish(a);
        for(int i=0;i<5;i++)
            Plane("01 • Gözlem camı",pane,GroundWalk.Lab(1)+new Vector3(8,2.42f,(i-2)*3.12f),90,3f,3.08f);
    }
    void DeckSigns(){
        var red=C(0xff5a3c);
        var lift=GroundWalk.Lab(10)+HallKit.DeepLift;
        Sign("10 / DERİN ASANSÖR",lift+new Vector3(-.36f,3.72f,0),90,2.9f,red);
        Sign("SEVİYE 3 GEREKLİ",lift+new Vector3(-.36f,.66f,0),90,2.1f,red);
        Sign("STERİL BÖLGE",GroundWalk.Lab(1)+new Vector3(0,3.62f,2.72f),180,2.1f,mint);
        var hub=GroundWalk.Lab(2);
        Sign("HAT 1",hub+new Vector3(-7.7f,4.32f,0),-90,1.1f,cyan);
        Sign("HAT 2",hub+new Vector3(7.7f,4.32f,0),90,1.1f,cyan);
        Sign("HAT 2 / SOĞUTMA",hub+new Vector3(-7.52f,2.55f,-5),-90,2.5f,cyan);
        Sign("HAT 1 / FENER",hub+new Vector3(7.52f,2.55f,5),90,2.3f,cyan);
        Sign("SEVİYE 3 GEREKLİ",GroundWalk.Lab(9)+new Vector3(0,4.24f,-8.24f),0,2.0f,red);
        // Duvara iliştirilmiş kâğıtlar. İsteğe bağlı okunur.
        foreach(var note in GroundWalk.Papers){
            var a=new Canvas(40,54);
            a.Box(0,0,40,54,C(0xd9cfae));a.Box(0,0,40,7,C(0x8a2f28));a.Outline(0,0,40,54,C(0x6d6247));
            for(int j=0;j<9;j++)a.Box(5,12+j*4,note.id==5 && j==8?14:30-(j*7+note.id*3)%11,1,C(0x4a4534));
            if(note.id==5){a.Outline(17,38,18,10,C(0xa8322a));a.Box(20,42,12,2,C(0xa8322a));}      // ret damgası
            a.Box(18,1,4,4,C(0xc9d4da));
            Lit(Plane("Kâğıt "+note.id,Finish(a),note.at,note.yaw,.50f,.675f));
        }
        // Bu kata özel beş afiş. Zemin kattakiler burada kullanılmaz.
        void Print(string id,int lab,float x,float z,float yaw,float y,float height){
            var file=Resources.Load<TextAsset>("Port/KP/"+id);
            if(!file){Debug.LogWarning("Eksik afiş: "+id);return;}
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
            tex.LoadImage(file.bytes);
            Resources.UnloadAsset(file);
            tex.filterMode=FilterMode.Point;tex.wrapMode=TextureWrapMode.Clamp;assets.Add(tex);
            Lit(Plane("Afiş "+id,tex,GroundWalk.Lab(lab)+new Vector3(x,y,z),yaw,height*tex.width/tex.height,height));
        }
        Print("K1",1,-7.70f,1.9f,-90,2.95f,2.9f);       // TEMİZ EL
        Print("K2",2,5.05f,-7.70f,180,3.35f,2.75f);     // KAYDET
        Print("K3",3,5.05f,-7.70f,180,3.24f,3.0f);      // HER DAMLA
        Print("K4",6,-2.45f,-7.70f,180,2.85f,3.3f);        // BİR BEDEN
        Print("K5",9,7.70f,0,90,2.85f,3.3f);            // TEK MERKEZ
    }
    // Girişteki plan ekranı. Alınınca vizöre geçer ve kapanır.
    Transform planPanel;
    internal void TakePlan(){
        if(!planPanel)return;
        consoles.Remove(planPanel);
        planPanel.gameObject.SetActive(false);
    }
    // Seviye 3 kartı: zemin kattaki yeşil 01 ve sarı 02 kartının kırmızı eşi.
    Transform levelThree;
    Vector3 cardHome;
    void LevelThree(){
        var red=C(0xff3b30);
        var card=new Canvas(56,36);
        card.Box(1,1,54,34,C(0x8a1512));card.Outline(1,1,54,34,red);
        card.Box(2,3,52,7,red);card.Box(3,13,50,20,C(0x2c0807));
        card.Text(6,17,"03",C(0xffd9d2),2);
        for(int i=0;i<6;i++)card.Box(33+i*3,16,1,12,red);
        cardHome=GroundWalk.Lab(6)+Vector3.up*1.62f;
        levelThree=Plane("Kart 03",Finish(card),cardHome,180,.74f,.475f);
        consoles.Add(levelThree);
    }
    internal void TakeLevelThree(){
        if(!levelThree)return;
        consoles.Remove(levelThree);
        levelThree.gameObject.SetActive(false);
    }
    // Basılı kâğıt kendi ışımaz, odanın ışığını alır.
    void Lit(Transform t){
        var shader=Resources.Load<Shader>("DeckGloss");
        if(!shader || !shader.isSupported)return;
        var r=t.GetComponent<Renderer>();
        var m=new Material(shader);assets.Add(m);
        m.mainTexture=r.sharedMaterial.mainTexture;m.SetFloat("_Print",1);
        r.sharedMaterial=m;
    }
    Transform deckRoute;
    readonly List<Transform> consoles=new List<Transform>();
    Texture2D deckMap;
    internal Texture DeckMap=>deckMap;
    // Oda ve güç planı. Yön hiç değişmez: yukarısı kata girerken baktığın taraf. Tab da aynı resmi açar.
    internal void RefreshDeck(bool lab,bool pump,int target,string clue,bool[] ready){
        if(deckMap){assets.Remove(deckMap);Object.Destroy(deckMap);}
        deckMap=DeckPlan(lab,pump,target,clue,ready);
        if(deckRoute)deckRoute.GetComponent<Renderer>().sharedMaterial.mainTexture=deckMap;
        if(planPanel)planPanel.GetComponent<Renderer>().sharedMaterial.mainTexture=deckMap;
    }
    // Duvar ekranları: başlık, üç satır ve küçük bir çizim.
    internal void DeckScreen(int kind,Vector3 p,float yaw,float width){
        string[][] all={
            new[]{"STERİL GEÇİŞ","MASKENİ TAK","KEMERLERİN ALTINDAN GEÇ","ELLERİNİ DUVARA SÜRME"},
            new[]{"YEDEK ELEKTRİK","ELEKTRİK HER ODAYA YETMİYOR","BİR HAT TEK ODAYI ÇALIŞTIRIR","AÇILAN KAPI KAPANMAZ"},
            new[]{"186. KOPYA","GERÇEK ÖZ GİBİ GÖRÜNÜYOR","AMA BEDENİ KORUMUYOR","KULLANILMASI YASAK"},
            new[]{"KIZIL SOLGUNLUK","SON HASTA İYİLEŞTİ","AMA DOSYALAR KAPATILMADI","YENİ BİRİM  ÖZ VERİM TAKİBİ"},
            new[]{"SOĞUTMA","FENER SOĞUTMASIZ ÇALIŞMAZ","1  ÇEKİRDEĞİ YUVAYA TAK","2  HÜCREYE ELEKTRİK VER"},
            new[]{"ÖZ AKTARIMI","İSTİLADAN BERİ AKSIYOR","SON SEVKİYAT KALKMADI","HAZNELER KORUNUYOR"},
            new[]{"KAHYA","FENER KAPALI","NEDENİ BULUNMADAN ONAY YOK","KAYITLAR ARŞİVDE"},
            new[]{"FENER","BAĞLANTI YOK","SON SİNYAL  03.58","KUMANDA KAPALI"},
            new[]{"DERİN ASANSÖR","İNDİĞİ KAT PLANDA YOK","SEVİYE 3 GEREKLİ",""}
        };
        var line=all[kind];
        bool bad=kind==7 || kind==8;
        var hue=bad?C(0xff5a3c):cyan;
        var a=new Canvas(236,126);
        a.Box(0,0,236,126,C(0x03141f,226));a.Outline(0,0,236,126,dim);a.Box(0,0,236,3,hue);
        a.Text(10,11,line[0],hue,2);a.Box(10,30,216,1,dim);
        for(int j=1;j<4;j++)a.Text(10,72+j*13-13,line[j],j==3?hue:white);
        // Çizim alanı
        int graph=kind==0 || kind==3?2:kind==2 || kind==5?1:kind==6?3:kind==8?4:0;
        for(int x=0;x<216;x+=2){
            float u=x/216f;
            if(graph==0){int h=4+(x*37+kind*11)%22;if(x%6==0)a.Box(10+x,64-h,4,h,x%30==0?hue:dim);}
            if(graph==1){
                float w=Mathf.Sin(u*22);
                int y0=48+Mathf.RoundToInt(w*12),y1=48-Mathf.RoundToInt(w*12);
                if(x%8==0)a.Box(10+x,Mathf.Min(y0,y1),1,Mathf.Abs(y1-y0),dim);
                a.Box(10+x,y0,2,2,hue);a.Box(10+x,y1,2,2,x>132 && kind==2?C(0xff5a3c):mint);
            }
            if(graph==3)a.Box(10+x,48+Mathf.RoundToInt(Mathf.Sin(u*60)*13*Mathf.Exp(-Mathf.Abs(u-.5f)*5)),2,2,hue);
            if(graph==4 && x%12<7)a.Box(10+x,46,2,8,hue);
        }
        if(graph==2)for(int n=0;n<6;n++){
            int x=26+n*34;var body=n==5 && kind==3?hue:mint;
            a.Box(x,36,7,7,body);a.Box(x-3,45,13,12,body);a.Box(x-1,57,3,8,body);a.Box(x+5,57,3,8,body);
        }
        a.Box(10,112,216,1,dim);for(int j=0;j<18;j++)a.Box(10+j*12,117,8,3,(j*5+kind)%4==0?hue:dim);
        Plane("Ekran • "+line[0],Finish(a),p,yaw,width,width*126/236,bad?10:9);
    }
    internal void TickDeck(Transform eye){
        if(levelThree)levelThree.position=cardHome+Vector3.up*(.04f*Mathf.Sin(Time.time*2.2f));
        foreach(var t in consoles){
            var look=t.position-eye.position;look.y=0;
            if(look.sqrMagnitude>.04f && look.sqrMagnitude<400)t.rotation=Quaternion.LookRotation(look);
        }
        if(!deckRoute)return;
        var way=deckRoute.position-eye.position;way.y=0;
        if(way.sqrMagnitude>.04f)deckRoute.rotation=Quaternion.LookRotation(way);
    }
    static readonly string[] deckNames={"","GİRİŞ","DAĞITIM","ÖZ LAB","SOĞUTMA","AVLU","SENTEZ","ARŞİV","KAHYA","FENER","ASANSÖR"};
    Texture2D DeckPlan(bool lab,bool pump,int target,string clue,bool[] ready){
        bool local=ready[0];
        var a=new Canvas(300,248);
        var off=C(0x35525f);var live=C(0xc8fbff);var alarm=C(0xff5a3c);
        a.Box(0,0,300,248,C(0x03141f,222));a.Outline(0,0,300,248,dim);
        a.Box(0,0,4,248,cyan);
        a.Text(12,7,"ARAŞTIRMA KATI",cyan);
        if(target>0)a.Text(198,7,"GİDİLECEK  "+target.ToString("00"),mint);
        a.Box(12,18,276,1,dim);
        // Odanın sol üst köşesi
        void Cell(int i,out int x,out int y){
            int col=2-Mathf.RoundToInt(GroundWalk.Grid[i].x/16),row=Mathf.RoundToInt((GroundWalk.Grid[i].y-28)/16);
            x=15+col*70;y=26+row*40;
        }
        // Hat I tek çizgi, Hat II çift çizgi: renk görmeyen de ayırır.
        void Wire(int[] stops,bool on,bool twin,int shift){
            var ink=on?live:off;
            for(int j=1;j<stops.Length;j++){
                Cell(stops[j-1],out int x0,out int y0);Cell(stops[j],out int x1,out int y1);
                x0+=30+shift;x1+=30+shift;y0+=14+shift;y1+=14+shift;
                for(int n=0;n<(twin?2:1);n++){
                    int d=n*4,w=twin?1:2;
                    a.Box(Mathf.Min(x0,x1)+(y0==y1?0:d),Mathf.Min(y0,y1)+(y0==y1?d:0),Mathf.Abs(x1-x0)+w,Mathf.Abs(y1-y0)+w,ink);
                }
            }
        }
        for(int pass=0;pass<2;pass++){       // canlı hat her zaman üstte kalır
            if(lab==(pass==1))Wire(new[]{2,3},lab,false,-7);
            if(lab!=(pass==1))Wire(new[]{2,1,10,9},!lab,false,-7);
            if(pump==(pass==1))Wire(new[]{2,5,4},pump,true,5);
            if(pump!=(pass==1))Wire(new[]{2,7},!pump,true,5);
        }
        for(int i=1;i<=10;i++){
            Cell(i,out int x,out int y);
            bool fed=i==2 || (i==3?lab:i==4?pump||local:i==7||i==8?!pump:i==9 && !lab);
            bool end=i==3 || i==4 || i==7 || i==9;
            var ink=i==10?alarm:fed?live:end?off:dim;
            a.Box(x,y,60,28,C(0x062332));a.Outline(x,y,60,28,ink);
            if(i==target)a.Outline(x-2,y-2,64,32,mint);
            a.Text(x+4,y+4,i.ToString("00"),i==10?alarm:white);
            if(end)a.Box(x+48,y+5,8,5,fed?mint:C(0x203a45));      // elektrik lambası
            a.Text(x+4,y+17,deckNames[i],i==10?alarm:fed?live:C(0x7fb2bd));
        }
        a.Box(12,146,276,1,dim);
        void Line(int y,bool twin,string name,string one,string two,bool first){
            a.Box(12,y+2,16,twin?1:2,live);if(twin)a.Box(12,y+6,16,1,live);
            a.Text(34,y,name,white);
            for(int k=0;k<2;k++){
                bool on=first==(k==0);int x=86+k*104;
                if(on)a.Box(x-4,y-3,98,13,C(0x0f5a68));
                a.Text(x,y,k==0?one:two,on?live:C(0x5f8794));
            }
        }
        Line(153,false,"HAT 1","LABORATUVAR","FENER",lab);
        Line(168,true,"HAT 2","SOĞUTMA","ARŞİV",pump);
        a.Box(12,184,276,1,dim);
        a.Text(12,190,"FENERİ AÇMAK İÇİN",white);
        for(int k=0;k<3;k++){
            int x=12+k*94;var ink=ready[k]?mint:alarm;
            a.Outline(x,202,9,9,ink);if(ready[k])a.Box(x+2,204,5,5,mint);
            a.Text(x+14,203,k==0?"SOĞUTMA":k==1?"SEVİYE 3":"KAHYA",ink);
        }
        a.Box(12,215,276,1,dim);
        var parts=clue.Split('.');
        for(int k=0,n=0;k<parts.Length;k++)if(parts[k].Trim()!="")a.Text(12,221+13*n++,parts[k].Trim(),n==1?white:mint);
        return Finish(a);
    }
    internal void DeckLabel(int id,Vector3 p,float yaw,bool console){
        string name=id.ToString("00")+" / "+GroundWalk.Labs[id].ToUpper(new System.Globalization.CultureInfo("tr-TR")).Replace('Â','A');
        if(!console){Sign(name,p,yaw,3.2f,cyan);return;}
        // Tek ekran, oyuncuya döner. Dört yüzlü eski hâli köşelerde birbirini kesiyordu.
        var a=new Canvas(132,52);
        a.Box(0,0,132,52,C(0x03141f,205));a.Outline(0,0,132,52,dim);
        a.Box(0,0,3,52,cyan);a.Text(9,7,name,white);a.Box(9,18,114,1,dim);
        for(int j=0;j<4;j++){a.Box(9,24+j*6,84-(j*29+id*17)%46,2,j==id%4?cyan:dim);a.Box(116,24+j*6,7,2,j==id%3?mint:dim);}
        var screen=Plane("Konsol "+id.ToString("00"),Finish(a),p,yaw,2.0f,.788f,9);
        ProjectionFan(screen,false);
        consoles.Add(screen);
    }
}

internal sealed partial class HallKit
{
    internal static void BuildResearch(GroundWalk owner,Transform root,List<Object> assets,RouteArt labels){
        var gloss=Resources.Load<Shader>("DeckGloss");
        if(!gloss || !gloss.isSupported)gloss=Resources.Load<Shader>("HallKit");
        new HallKit(gloss,assets).Research(owner,root,labels);
    }
    internal static readonly Vector3 DeepLift=new Vector3(2.4f,0,4.9f);      // 10. odanın ortasına göre kabin ağzı
    delegate void Mass(Vector3 p,Vector3 size,int color,bool glow=false);
    // 01: arındırma kemerleri, dolaplar ve derin asansöre bakan cam.
    void SterileEntry(Vector3 p,Mass solid){
        foreach(float z in new[]{2.6f,-1.6f}){
            foreach(int s in new[]{-1,1}){
                solid(p+new Vector3(s*2.75f,1.75f,z),new Vector3(.62f,3.5f,.84f),White);
                At(p+new Vector3(s*2.75f,0,z),s*90);           // iç yüz geçide bakar
                Part(0,1.75f,.33f,.56f,3.2f,.06f,Navy,.05f);
                Part(0,1.75f,.37f,.12f,2.9f,.03f,Ice,glow:true);
                for(int j=0;j<5;j++)Part(0,.62f+j*.56f,.385f,.36f,.07f,.05f,Steel);
                Part(0,.09f,.02f,.98f,.18f,.80f,Steel,.03f);
            }
            solid(p+new Vector3(0,3.68f,z),new Vector3(6.12f,.42f,.84f),White);
            At(p+new Vector3(0,0,z),0);
            Part(0,3.45f,0,4.7f,.05f,.30f,Ice,glow:true);
            for(int j=-3;j<=3;j++)Part(j*.7f,3.42f,0,.12f,.12f,.62f,Navy);
        }
        At(p,0);
        foreach(int s in new[]{-1,1}){
            Part(s*2.1f,.014f,0,.10f,.012f,15.6f,Ice,glow:true);
            for(int j=-6;j<=6;j++)Part(s*2.33f,.013f,j*1.2f,.26f,.012f,.5f,Navy);
        }
        // Batı duvarı: tulum dolapları. Afişin iki yanında kalır.
        foreach(float z in new[]{-5.3f,5.6f}){
            solid(p+new Vector3(-7.25f,1.2f,z),new Vector3(1.1f,2.4f,3.6f),Steel);
            At(p+new Vector3(-6.70f,0,z),-90);
            for(int j=-1;j<=1;j++){
                Part(j*1.18f,1.2f,.03f,1.08f,2.2f,.07f,White,.06f);
                Part(j*1.18f,1.62f,.08f,.74f,.86f,.03f,Navy,.05f);
                Part(j*1.18f,2.16f,.08f,.40f,.05f,.03f,Ice,glow:true);
                Part(j*1.18f+.40f,1.05f,.10f,.06f,.34f,.06f,Steel);
                for(int k=0;k<3;k++)Part(j*1.18f,.36f+k*.10f,.08f,.62f,.04f,.03f,Navy);
            }
        }
        // Kat planı ekranının ayağı
        var stand=GroundWalk.PlanPoint-Vector3.up*(GroundWalk.PlanPoint.y-p.y);
        solid(stand+Vector3.up*.42f,new Vector3(.9f,.84f,.5f),Navy);
        At(stand,0);
        Part(0,.86f,0,1.1f,.08f,.62f,White,.03f);
        Part(0,.915f,0,.74f,.03f,.16f,Ice,glow:true);
        foreach(int f in new[]{0,180}){At(stand,f);Part(0,.45f,.26f,.6f,.4f,.03f,Steel,.05f);Part(0,.45f,.285f,.3f,.04f,.02f,Ice,glow:true);}
        // Oturma sırası
        solid(p+new Vector3(-6.6f,.44f,.9f),new Vector3(.62f,.12f,4.2f),White);
        foreach(int s in new[]{-1,1})solid(p+new Vector3(-6.6f,.19f,.9f+s*1.6f),new Vector3(.4f,.38f,.22f),Navy);
    }
    void DeepWindow(GroundWalk owner,Transform root,Vector3 p,Mass solid){
        var wall=p+Vector3.right*8;
        solid(wall+Vector3.up*.42f,new Vector3(.36f,.84f,16),White);
        solid(wall+Vector3.up*4.52f,new Vector3(.36f,1.12f,16),White);
        for(int j=0;j<6;j++)solid(wall+new Vector3(0,2.4f,(j-2.5f)*3.12f),new Vector3(.34f,3.2f,.16f),Steel);
        foreach(int s in new[]{-1,1})solid(wall+new Vector3(0,2.4f,s*7.94f),new Vector3(.36f,3.2f,.16f),White);
        var pane=root.gameObject.AddComponent<BoxCollider>();
        pane.center=wall+Vector3.up*2.4f;pane.size=new Vector3(.14f,3.3f,16);
        foreach(int s in new[]{-1,1}){
            At(wall,s*90);
            Part(0,.86f,.12f,15.7f,.10f,.26f,Edge,.02f);
            Part(0,3.98f,.17f,15.7f,.08f,.06f,Ice,glow:true);
            Part(0,.26f,.2f,15.7f,.36f,.06f,Navy);
        }
    }
    // 10: kattan görünen ama en son varılan kabin. Kilit rengi görevle değişir.
    // Asansör kanadı: iki yüzü de aynı. Orta dikişte dişli kilit, göz hizasında ışıklı aralık, altta ikaz şeridi.
    void LiftLeaf(int k){
        int s=k==0?1:-1;                                 // dikişin olduğu yan
        Part(0,1.56f,0,2.01f,3.14f,.16f,Ink);
        foreach(int face in new[]{0,180}){
            At(Vector3.zero,face);
            int e=face==0?s:-s;
            Part(0,1.60f,.09f,1.90f,2.92f,.05f,Steel,.10f);
            Part(-e*.10f,2.30f,.13f,1.50f,1.10f,.06f,White,.18f);
            Part(-e*.10f,2.30f,.165f,1.22f,.16f,.02f,Ink);
            Part(-e*.10f,2.30f,.178f,1.10f,.07f,.02f,Ice,glow:true);
            Part(-e*.10f,1.10f,.13f,1.50f,1.02f,.06f,Navy,.18f);
            for(int j=-2;j<=2;j++)Part(-e*.10f,1.10f+j*.16f,.165f,1.12f,.045f,.03f,Edge);
            Part(0,.28f,.13f,1.90f,.36f,.05f,Ink);
            for(int j=-3;j<=3;j++)Part(j*.27f,.28f,.16f,.11f,.34f,.02f,Yellow,0,-28);
            Part(e*.86f,1.62f,.13f,.24f,2.86f,.08f,White,.05f);
            for(int j=0;j<5;j++){Part(e*.94f,.62f+j*.52f,.17f,.16f,.22f,.06f,Steel,.03f);Bolt(e*.80f,.62f+j*.52f,.18f,.03f);}
            Part(e*.86f,1.62f,.185f,.05f,.62f,.02f,Yellow,glow:true);
            foreach(float y in new[]{.55f,1.68f,2.92f})foreach(int m in new[]{-1,1})Bolt(m*.82f-e*.10f,y,.12f,.035f);
        }
        At(Vector3.zero,0);
    }
    // Kabinin içi. Zemin katta kurulur, Kat 02 aynı kabuğu kopyalar.
    void LiftTrim(Vector3 c){
        for(int j=0;j<4;j++){
            At(c,90*j);
            // Köşe direkleri ve kılavuz raylar
            Part(-3.22f,2,-3.22f,.42f,4,.42f,White,.08f);Part(-3.22f,2,-2.985f,.12f,3.2f,.04f,Ice,glow:true);
            Part(-2.86f,2,-3.34f,.10f,4,.14f,Steel);
            if(j==2)continue;
            Part(0,1.06f,-3.20f,5.0f,.075f,.075f,Edge);Part(0,.98f,-3.20f,5.0f,.03f,.05f,Yellow);
            for(int k=-2;k<=2;k++)Part(k*1.15f,1.02f,-3.30f,.07f,.16f,.22f,Steel);
            for(int k=-7;k<=7;k++)Part(k*.36f,.283f,-3.385f,.12f,.30f,.02f,Yellow,0,-30);
        }
        // Kapının iç çerçevesi
        At(c,180);
        foreach(int s in new[]{-1,1}){
            Part(s*2.12f,1.6f,-3.34f,.26f,3.2f,.34f,White,.05f);Part(s*2.02f,1.6f,-3.15f,.05f,2.7f,.03f,0x3dff7a,glow:true);
            for(int k=0;k<4;k++)Bolt(s*2.19f,.5f+k*.75f,-3.15f,.035f);
        }
        Part(0,3.30f,-3.32f,4.5f,.34f,.36f,Ink,.06f);
        for(int k=-6;k<=6;k++)Part(k*.33f,3.30f,-3.13f,.13f,.26f,.02f,Yellow,0,-30);
        // Kumanda panosu: kapının yanında
        At(c,90);
        Part(2.45f,1.42f,-3.24f,.78f,1.16f,.20f,Navy,.08f);Part(2.45f,1.42f,-3.12f,.66f,1.02f,.03f,Steel,.05f);
        Part(2.45f,1.72f,-3.10f,.52f,.30f,.02f,0x0c2c38,glow:true);
        foreach(int m in new[]{-1,1})Part(2.45f+m*.045f,1.74f,-3.085f,.16f,.035f,.01f,Ice,0,m*-42,glow:true);
        for(int k=0;k<3;k++){Part(2.30f,1.42f-k*.17f,-3.10f,.12f,.12f,.04f,k==0?0x3dff7a:Edge,glow:k==0,sides:12);Part(2.56f,1.42f-k*.17f,-3.10f,.24f,.03f,.02f,White);}
        // Tavan lambası: iç içe halkalar
        At(c,0);
        Can(0,3.78f,0,1.62f,.14f,Navy,false,20);Can(0,3.70f,0,1.44f,.08f,Steel,false,20);Can(0,3.655f,0,1.26f,.05f,Pale,true,20);
        Can(0,3.63f,0,.98f,.06f,Navy,false,20);Can(0,3.59f,0,.34f,.06f,Pale,true,12);
        for(int k=0;k<8;k++){float a=k*Mathf.PI/4;Can(1.53f*Mathf.Cos(a),3.68f,1.53f*Mathf.Sin(a),.05f,.08f,Edge,false,6);}
        // Yerde çıkışı gösteren oklar
        At(c,0,90);
        for(int k=0;k<3;k++)foreach(int m in new[]{-1,1})Beam(m*.52f,-.62f-k*.52f,0,-1.02f-k*.52f,.062f,.13f,.02f,k==2?0x3dff7a:Ice,true);
        At(c,0);
    }
    // Derin asansörün ağır ağzı: pistonlar, civata çemberi, ikaz şeridi
    void DeepTrim(){
        foreach(int s in new[]{-1,1}){
            Can(s*2.62f,1.9f,.34f,.13f,3.7f,Steel,false,10);Can(s*2.62f,2.7f,.34f,.09f,2.0f,Edge,false,10);
            foreach(float y in new[]{.35f,1.9f,3.4f})Can(s*2.62f,y,.34f,.18f,.16f,Brass,false,10);
            for(int j=-3;j<=3;j++)Part(s*.93f+j*.24f,.34f,.225f,.10f,.36f,.02f,Yellow,0,-28);
            Part(s*1.62f,2.62f,.225f,.34f,.60f,.04f,Ink,.05f);
            for(int j=0;j<3;j++)Part(s*1.62f,2.44f+j*.18f,.25f,.24f,.05f,.02f,0xff5834,glow:true);
        }
        for(int k=0;k<12;k++){float a=k*Mathf.PI/6;Bolt(.62f*Mathf.Cos(a),1.72f+.62f*Mathf.Sin(a),.33f,.05f);}
        for(int j=-7;j<=7;j++)Part(j*.33f,3.62f,.32f,.13f,.42f,.02f,j%2==0?Yellow:Ink,0,-28);
    }
    void DeepCabin(GroundWalk owner,Transform root,Vector3 p,Mass solid){
        var mouth=p+DeepLift;
        solid(mouth+new Vector3(2.15f,2.2f,0),new Vector3(4.2f,4.4f,5.2f),Navy);
        void Face()=>At(mouth,90);
        Face();
        Part(0,2.2f,-.02f,5.2f,4.4f,.10f,Steel,.05f);
        foreach(int s in new[]{-1,1}){
            Part(s*2.2f,2.0f,.12f,.62f,3.9f,.36f,White,.06f);
            Part(s*.93f,1.62f,.10f,1.80f,3.1f,.12f,Navy,.05f);
            Part(s*.93f,1.62f,.18f,1.52f,2.8f,.05f,Steel,.08f);
            for(int j=-2;j<=2;j++)Part(s*.93f,.62f+(j+2)*.5f,.215f,1.2f,.06f,.03f,Navy);
        }
        Part(0,3.62f,.14f,5.0f,.62f,.34f,Ink,.06f);
        Part(0,1.72f,.24f,1.0f,1.0f,.16f,Ink,sides:6);
        Part(0,1.72f,.33f,.74f,.74f,.06f,Steel,sides:6);
        for(int j=-6;j<=6;j++)Part(j*.36f,.03f,.72f,.18f,.03f,.7f,Yellow,0,0);
        DeepTrim();
        Flush("10 • Derin kabin",root);
        for(int k=0;k<2;k++){
            int hue=k==0?0xff5834:Ice;
            Face();
            Part(0,1.72f,.375f,.44f,.44f,.05f,hue,glow:true,sides:6);
            foreach(int s in new[]{-1,1}){
                Part(s*2.2f,2.0f,.32f,.10f,3.3f,.04f,hue,glow:true);
                Part(s*.93f,3.22f,.19f,1.7f,.06f,.05f,hue,glow:true);
            }
            owner.deepLock[k]=Flush(k==0?"10 • Kırmızı kilit":"10 • Açık kilit",root);
        }
        owner.deepLock[1].enabled=false;
    }
    // 02: iki kat yüksek galeri. Yerdeki dört yol hologramdaki dört alıcının aynısıdır.
    void Gallery(GroundWalk owner,Transform root,Vector3 p,Mass solid){
        for(int n=0;n<4;n++){
            var q=Quaternion.Euler(0,n*90,0);
            Vector3 Size(float w,float h,float d)=>n%2==0?new Vector3(w,h,d):new Vector3(d,h,w);
            solid(p+q*Vector3.forward*8+Vector3.up*7.1f,Size(16,4.2f,.32f),White);
            solid(p+q*Vector3.forward*7.2f+Vector3.up*5.08f,Size(n%2==0?16:12.8f,.22f,1.6f),Steel);
            At(p+q*Vector3.forward*8,n*90);
            for(int j=-3;j<=3;j++){
                Part(j*2.2f,7.1f,.22f,.18f,4.2f,.16f,Edge);
                if(j<3)Part(j*2.2f+1.1f,7.05f,.2f,1.6f,2.3f,.08f,j%2==0?Navy:Steel,.10f);
                if(j<3)Part(j*2.2f+1.1f,8.55f,.22f,1.5f,.10f,.05f,Ice,glow:true);
            }
            // Üst yürüyüş yolunun korkuluğu
            Part(0,6.12f,1.52f,12.9f,.09f,.09f,Edge);
            Part(0,5.70f,1.52f,12.9f,.05f,.06f,Steel);
            for(int j=-4;j<=4;j++)Part(j*1.58f,5.64f,1.52f,.08f,.96f,.08f,Steel);
            Part(0,4.94f,1.58f,12.7f,.10f,.10f,Ice,glow:true);
            foreach(int s in new[]{-1,1}){
                Beam(s*4.13f,3.6f,s*4.13f,4.95f,.34f,.22f,.26f,Steel);
                Beam(s*6.13f,3.6f,s*6.13f,4.95f,.34f,.22f,.26f,Steel);
            }
        }
        // Tavandan inen ana besleme kolonu ve hologram halkası
        Vector3 top=p+Vector3.up*9;
        Tube(top,top-Vector3.up*2.9f,.34f,Navy);
        Tube(top-Vector3.up*2.7f,top-Vector3.up*3.0f,.72f,Steel);
        Tube(top-Vector3.up*3.0f,top-Vector3.up*3.06f,.58f,Ink);
        for(int j=0;j<6;j++){
            var side=Quaternion.Euler(0,j*60,0)*Vector3.forward*.44f;
            Tube(top+side,top+side-Vector3.up*2.7f,.05f,j%2==0?Edge:Steel);
        }
        At(p,0);
        foreach(int s in new[]{-1,1})Part(s*4.4f,8.9f,0,.62f,.12f,11,White,glow:true);
        Flush("02 • Galeri",root);

        // A: laboratuvar, B: soğutma, C: Fener, D: arşiv. Hat II çift şerit.
        Vector3[][] ways={
            new[]{new Vector3(-1,0,.9f),new Vector3(-8,0,.9f)},
            new[]{new Vector3(-.6f,0,-.6f),new Vector3(-.6f,0,-5),new Vector3(-7.55f,0,-5),new Vector3(-7.55f,8.6f,-5)},
            new[]{new Vector3(.6f,0,.6f),new Vector3(.6f,0,5),new Vector3(7.55f,0,5),new Vector3(7.55f,8.6f,5)},
            new[]{new Vector3(1,0,-.9f),new Vector3(8,0,-.9f)}
        };
        for(int pass=0;pass<2;pass++){
            for(int k=0;k<4;k++){
                bool twin=k==1 || k==3;
                for(int j=1;j<ways[k].Length;j++){
                    Vector3 a=ways[k][j-1],b=ways[k][j],mid=p+(a+b)*.5f,len=b-a;
                    float length=len.magnitude;
                    At(mid,0);
                    if(len.y>.1f){                            // duvarda yükselen kanal
                        float into=Mathf.Sign(a.x);
                        if(pass==0)Part(into*.12f,0,0,.24f,length,.56f,Ink);
                        else foreach(int s in new[]{-1,1})if(twin || s>0)
                            Part(-into*.012f,0,twin?s*.13f:0,.03f,length,twin?.07f:.12f,Ice,glow:true);
                        continue;
                    }
                    bool east=Mathf.Abs(len.x)>.1f;
                    float over=pass==0?.46f:.10f;
                    if(pass==0)Part(0,.012f,0,east?length+over:.46f,.016f,east?.46f:length+over,Ink);
                    else foreach(int s in new[]{-1,1})if(twin || s>0){
                        float d=twin?s*.12f:0,w=twin?.06f:.12f;
                        Part(east?0:d,.026f,east?-d:0,east?length+over:w,.012f,east?w:length+over,Ice,glow:true);
                    }
                }
                if(pass==1)owner.deckLines[k]=Flush("02 • Hat "+"ABCD"[k],root);
            }
            if(pass==0)Flush("02 • Hat kanalları",root);
        }
    }
    void Research(GroundWalk owner,Transform root,RouteArt labels){
        deckRoot=root;
        void Solid(Vector3 p,Vector3 size,int color,bool glow=false){
            At(p,0);
            Part(0,0,0,size.x,size.y,size.z,color,glow:glow);
            var collider=root.gameObject.AddComponent<BoxCollider>();
            collider.center=p;collider.size=size;
        }
        Vector3 cabin=new Vector3(0,GroundWalk.Deck,72);
        Solid(cabin-Vector3.up*.12f,new Vector3(8,.24f,8),Steel);
        Solid(cabin+Vector3.up*4.1f,new Vector3(8,.2f,8),Ink);
        Solid(cabin+new Vector3(0,2,3.78f),new Vector3(8,4,.4f),Navy);
        foreach(int s in new[]{-1,1}){
            Solid(cabin+new Vector3(s*3.77f,2,0),new Vector3(.4f,4,8),Navy);
            Solid(cabin+new Vector3(s*3,2,-3.7f),new Vector3(2,4,.4f),Navy);
        }
        Flush("Cabine 02",root);
        for(int k=0;k<2;k++){
            At(Vector3.zero,0);
            LiftLeaf(k);
            owner.leaves[k]=Flush("Transfer kapısı",root).transform;
            owner.leaves[k].position=new Vector3((k*2-1)*3.06f,0,68.84f);
        }
        for(int i=1;i<=10;i++){
            var p=GroundWalk.Lab(i);
            Solid(p-Vector3.up*.12f,new Vector3(16,.24f,16),i==5?Steel:Grey);
            float high=i==2?4:0;             // 02 iki kat yüksek
            if(i!=5)Solid(p+Vector3.up*(5.1f+high),new Vector3(16,.2f,16),Navy);else YardRoof(p,Solid);
            At(p,0);
            for(int n=-3;n<=3;n++){
                Part(n*2,.002f,0,.03f,.004f,16,Steel);
                Part(0,.002f,n*2,16,.004f,.03f,Steel);
                if(i!=5)Part(n*2,4.94f+high,0,n%2==0?.13f:.48f,.12f,15.6f,n%2==0?Ice:Steel,glow:n%2==0);
            }
            if(i>1){
                Solid(p+Vector3.up*.52f,new Vector3(2,1.04f,1),Navy);
                At(p,0);
                Part(0,1.07f,0,2.14f,.10f,1.12f,Steel,.04f);
                Part(0,1.13f,0,1.72f,.035f,.29f,Ice,glow:true);
                if(i==6)CardCradle(p);else labels.DeckLabel(i,p+Vector3.up*1.72f,i==5?0:180,true);
            }
            foreach(int s in new[]{-1,1}){
                if(i==5 || i==9){
                    foreach(int z in new[]{-1,1})Barricade(p+new Vector3(s*3,0,z*3),i==9,Solid);
                }
            }
            for(int n=0;n<4;n++){
                var q=Quaternion.Euler(0,n*90,0);
                var mid=p+q*Vector3.forward*8;
                int other=0;
                for(int j=1;j<=10;j++)if((GroundWalk.Lab(j)-(mid*2-p)).sqrMagnitude<.1f)other=j;
                if(other>0 && other<i)continue;
                bool exit=i==1 && n==0;
                int gate=other==i+1?other:i==2 && other==5?0:i==2 && other==7?1:-1;
                bool pass=exit || gate>=0;
                Vector3 Size(float width,float h,float d)=>n%2==0?new Vector3(width,h,d):new Vector3(d,h,width);
                if(pass){
                    foreach(int s in new[]{-1,1})Solid(mid+q*new Vector3(s*5,2.5f,0),Size(6,5,.32f),White);
                    Solid(mid+Vector3.up*4.05f,Size(4,1.9f,.32f),White);
                    if(!exit){
                        labels.DeckLabel(other,mid-q*Vector3.forward*.22f+Vector3.up*3.63f,n*90,false);
                        labels.DeckLabel(i,mid+q*Vector3.forward*.22f+Vector3.up*3.63f,n*90+180,false);
                    }
                    if(!exit && gate!=2 && gate!=6){
                        Flush("Secteur "+i,root);
                        At(mid,n*90);
                        Part(0,1.55f,0,4,3.1f,.18f,Navy);
                        foreach(int s in new[]{-1,1})Part(0,1.55f,s*.1f,3.86f,.11f,.03f,0xff5834,glow:true);
                        var door=Flush("Verrou "+gate,root).gameObject;
                        var hit=door.AddComponent<BoxCollider>();hit.center=mid+Vector3.up*1.55f;hit.size=Size(4,3.1f,.18f);
                        owner.labDoors[gate]=door;
                    }
                }else if(i==1 && other==10){DeepWindow(owner,root,p,Solid);continue;}
                else Solid(mid+Vector3.up*2.5f,Size(16,5,.32f),White);
                At(mid,n*90);
                // Duvar sacları iki yüzde de görünür. Afiş ve ekranların arkasında kalır.
                for(int j=0;j<8;j++){
                    float x=(j-3.5f)*2;
                    if(pass && Mathf.Abs(x)<2)continue;
                    if(Mathf.Abs(x)<2)x*=1.06f;
                    int k=(j*5+n*3+i)%6;
                    Part(x,3.02f,0,1.66f,2.62f,.366f,k%2==0?Grey:0xb4c5d1,.10f);
                    if(k==1 || k==4)for(int r=0;r<5;r++)Part(x,3.72f+r*.10f,0,1.1f,.05f,.384f,Navy);
                    if(k==2){Part(x,3.95f,0,1.3f,.07f,.384f,Ice,glow:true);Part(x,2.1f,0,.5f,.34f,.40f,Steel,.04f);}
                }
                foreach(int s in new[]{-1,1}){
                    Part(s*5,.3f,0,6,.6f,.39f,Steel);
                    Part(s*5,1.28f,0,6,.12f,.37f,i==5?Yellow:Navy);
                    for(int j=0;j<3;j++)Part(s*(2.13f+j*2),2.5f,0,.18f,5,.4f,Edge);
                    if(!pass || exit)Part(s*2.14f,2,0,.055f,2.5f,.43f,Ice,glow:true);
                    if(i!=5)Part(s*5.1f,.66f,0,5.6f,.035f,.40f,Ice,glow:true);        // mavi süpürgelik, odanın elektriğiyle yanar
                }
                if(pass && !exit)frames.Add(new Vector4(mid.x,mid.y,mid.z,(gate==2 || gate==6?0:gate+1)*4+n));
                if(!pass && (i==3 || i==6 || i==10))AmberInlay();
            }
            if(i==1)SterileEntry(p,Solid);
            Flush("02 / "+GroundWalk.Labs[i],root);
            if(i==2)Gallery(owner,root,p,Solid);
            FillRoom(i,p,labels);
            if(i==10)DeepCabin(owner,root,p,Solid);
        }
        GateFrames(owner,root);
        Power(owner,root);
    }
}

// Laboratuvar eşyaları. Yerel eksen: x sağ, y yukarı, z bakan kişiye doğru. Dönüşler 90 derecenin katıdır.
internal sealed partial class HallKit
{
    Transform deckRoot;
    void Guard(float x,float y,float z,float w,float h,float d){
        var c=deckRoot.gameObject.AddComponent<BoxCollider>();
        c.center=origin+rotation*new Vector3(x,y,-z);
        var s=rotation*new Vector3(w,h,d);
        c.size=new Vector3(Mathf.Abs(s.x),Mathf.Abs(s.y),Mathf.Abs(s.z));
    }
    void Can(float x,float y,float z,float r,float h,int color,bool lit=false,int sides=10){
        var o=origin;var q=rotation;
        origin=o+q*new Vector3(x,y,-z);rotation=q*Quaternion.Euler(90,0,0);
        Part(0,0,0,r*2,r*2,h,color,glow:lit,sides:sides);
        origin=o;rotation=q;
    }
    const int Glass=0x4f8ea3, Dark=0x0c2c38, Pale=0xd9f6ff;
    void Vials(float x,float y,float z,int n,int color,int empty=0){
        Part(x,y+.02f,z,n*.075f+.05f,.04f,.12f,Steel);
        for(int j=0;j<n;j++){
            float at=x+(j-(n-1)*.5f)*.075f;
            bool none=empty>0 && j%empty==0;
            Can(at,y+.10f,z,.024f,.15f,none?Glass:color,!none,8);
            Can(at,y+.185f,z,.027f,.025f,White,false,8);
        }
    }
    void Scope(float x,float y,float z){
        Part(x,y+.03f,z,.22f,.06f,.30f,Ink,.02f);
        Part(x,y+.20f,z-.10f,.07f,.34f,.08f,White,.02f);
        Part(x,y+.13f,z+.03f,.18f,.025f,.17f,Steel);
        Part(x,y+.147f,z+.03f,.07f,.012f,.07f,Pale,glow:true);
        Can(x,y+.27f,z+.03f,.035f,.20f,Navy);
        Can(x,y+.38f,z+.02f,.045f,.05f,White);
        Part(x+.07f,y+.20f,z-.10f,.05f,.06f,.06f,Edge);
    }
    void Monitor(float x,float y,float z,int seed){
        Part(x,y+.02f,z,.26f,.04f,.18f,Ink);
        Part(x,y+.12f,z-.02f,.05f,.18f,.04f,Steel);
        Part(x,y+.36f,z,.62f,.40f,.05f,Ink,.02f);
        Part(x,y+.36f,z+.03f,.56f,.34f,.012f,Dark,glow:true);
        for(int j=0;j<5;j++)Part(x-.05f-.012f*((j*7+seed)%6),y+.48f-j*.055f,z+.04f,.18f+.04f*((j*5+seed)%5),.016f,.008f,j==seed%5?0x68ffd3:Ice,glow:true);
        Part(x+.20f,y+.30f,z+.04f,.09f,.13f,.008f,seed%3==0?0xff5a3c:Ice,glow:true);
        Part(x,y+.02f,z+.24f,.46f,.03f,.15f,Navy);
    }
    void Spinner(float x,float y,float z){           // santrifüj
        Can(x,y+.13f,z,.21f,.26f,White,false,14);
        Can(x,y+.28f,z,.18f,.05f,Grey,false,14);
        Can(x,y+.31f,z,.05f,.03f,Navy);
        Part(x,y+.11f,z+.21f,.16f,.08f,.03f,Ink);
        Part(x,y+.12f,z+.23f,.10f,.02f,.01f,0x68ffd3,glow:true);
    }
    void Flasks(float x,float y,float z,int color){
        for(int j=0;j<3;j++){
            float at=x+(j-1)*.17f,r=.055f+.012f*j;
            Can(at,y+.06f,z+(j%2)*.08f,r,.12f,color,true);
            Can(at,y+.15f,z+(j%2)*.08f,r*.8f,.06f,Glass);
            Can(at,y+.21f,z+(j%2)*.08f,r*.36f,.09f,Pale);
        }
    }
    // Tezgâh. Ölçü yarım metrelik parçalar yerine 0,9 metrelik dolaplardan kurulur.
    void Bench(Vector3 p,float yaw,int cells,int seed,bool shelf=true){
        At(p,yaw);
        float len=cells*.9f;
        Guard(0,.48f,0,len+.06f,.96f,.86f);
        Part(0,.06f,-.03f,len-.08f,.12f,.70f,Ink);
        Part(0,.93f,0,len+.06f,.07f,.88f,White,.02f);
        Part(0,.885f,.41f,len,.022f,.03f,Ice,glow:true);
        for(int j=0;j<cells;j++){
            float x=(j-(cells-1)*.5f)*.9f;
            Part(x,.50f,-.02f,.86f,.76f,.76f,Steel,.02f);
            if((j+seed)%3==0)for(int k=0;k<3;k++){
                Part(x,.26f+k*.235f,.37f,.78f,.205f,.03f,White,.025f);
                Part(x,.31f+k*.235f,.395f,.26f,.024f,.03f,Navy);
            }else foreach(int s in new[]{-1,1}){
                Part(x+s*.20f,.49f,.37f,.37f,.67f,.03f,White,.03f);
                Part(x+s*.05f,.62f,.395f,.025f,.20f,.03f,Navy);
            }
            switch((j+seed)%5){
            case 0:Monitor(x,.965f,-.10f,seed+j);break;
            case 1:Scope(x-.16f,.965f,.05f);Vials(x+.20f,.965f,.10f,4,Honey,3);break;
            case 2:Spinner(x-.10f,.965f,0);Part(x+.27f,1.0f,.14f,.24f,.06f,.30f,Pale);break;
            case 3:Vials(x-.12f,.965f,.12f,6,Honey);Vials(x-.12f,.965f,-.06f,6,Honey,2);Part(x+.27f,.985f,.05f,.18f,.03f,.26f,Navy);break;
            default:Flasks(x-.05f,.965f,.02f,0x7fe3d8);Part(x+.29f,1.05f,-.02f,.16f,.18f,.20f,Grey,.02f);break;
            }
        }
        if(!shelf)return;
        foreach(int s in new[]{-1,1})Part(s*(len*.5f-.04f),1.42f,-.36f,.05f,.92f,.08f,Steel);
        foreach(float y in new[]{1.52f,1.86f}){
            Part(0,y,-.29f,len,.035f,.26f,Steel);
            for(int j=0;j<cells*4;j++){
                if((j*7+seed)%5==0)continue;
                float x=-len*.5f+.14f+j*.225f,r=.045f+.01f*((j+seed)%3);
                if((j+seed)%4==1)Part(x,y+.09f,-.29f,.17f,.15f,.18f,j%2==0?White:Grey,.01f);
                else{Can(x,y+.085f,-.29f,r,.13f,(j+seed)%7==2?0x7fe3d8:Glass,(j+seed)%7==2,8);Can(x,y+.17f,-.29f,r*.55f,.04f,White,false,8);}
            }
        }
        Part(0,1.49f,-.17f,len-.12f,.02f,.03f,Pale,glow:true);
    }
    // Adada iki sıra sırt sırta durur.
    void Island(Vector3 p,float yaw,int cells,int seed){
        var back=Quaternion.Euler(0,yaw,0)*Vector3.forward*.44f;
        Bench(p-back,yaw,cells,seed);
        Bench(p+back,yaw+180,cells,seed+2,false);
    }
    void Fridge(Vector3 p,float yaw,int seed,int liquid=Honey){
        At(p,yaw);
        Guard(0,1.18f,0,1.24f,2.36f,.78f);
        Part(0,1.18f,-.04f,1.22f,2.34f,.70f,White,.04f);
        Part(0,.13f,.33f,1.10f,.20f,.05f,Navy);
        for(int j=-4;j<=4;j++)Part(j*.115f,.13f,.36f,.05f,.13f,.02f,Ink);
        Part(0,1.26f,.31f,1.06f,1.86f,.04f,Dark,glow:true);
        for(int r=0;r<5;r++){
            float y=.42f+r*.35f;
            Part(0,y,.35f,1.04f,.025f,.08f,Steel);
            for(int j=0;j<7;j++){
                if((r*5+j*3+seed)%4==0)continue;
                float x=(j-3)*.14f;
                Can(x,y+.10f,.355f,.035f,.15f,liquid,true,8);
                Can(x,y+.19f,.355f,.038f,.03f,White,false,8);
            }
        }
        foreach(int s in new[]{-1,1})Part(s*.555f,1.26f,.36f,.07f,1.94f,.09f,Steel,.01f);
        foreach(float y in new[]{.31f,2.21f})Part(0,y,.36f,1.16f,.07f,.09f,Steel,.01f);
        Part(.46f,1.26f,.43f,.04f,.52f,.05f,Edge);
        Part(-.30f,2.285f,.33f,.30f,.05f,.03f,0x68ffd3,glow:true);
    }
    void Rack(Vector3 p,float yaw,int seed,bool dead=false){
        At(p,yaw);
        Guard(0,1.22f,0,.94f,2.44f,.92f);
        Part(0,1.22f,0,.92f,2.42f,.86f,Navy,.03f);
        Part(0,1.24f,.42f,.80f,2.22f,.05f,Ink);
        for(int r=0;r<9;r++){
            float y=.30f+r*.235f;
            Part(0,y,.455f,.74f,.19f,.03f,r%4==2?Steel:0x1b2838,.01f);
            for(int j=0;j<6;j++){
                int k=(r*7+j*5+seed)%9;
                Part(-.29f+j*.075f,y+.03f,.475f,.036f,.036f,.012f,dead?0x24404c:k==0?0xff5a3c:k<4?0x68ffd3:Ice,glow:!dead);
            }
            for(int j=0;j<4;j++)Part(.20f,y-.05f+j*.034f,.473f,.20f,.012f,.012f,Edge);
        }
        foreach(int s in new[]{-1,1})Part(s*.43f,1.24f,.46f,.05f,2.3f,.06f,Steel);
    }
    // Numune yatağı: boş, üstünde tarama halkası.
    void Cot(Vector3 p,float yaw,bool scan=true){
        At(p,yaw);
        Guard(0,.45f,0,1.0f,.9f,2.3f);
        Part(0,.10f,0,.70f,.12f,1.9f,Ink,.03f);
        Part(0,.38f,0,.42f,.46f,1.3f,Steel,.05f);
        Part(0,.66f,0,.94f,.12f,2.24f,Navy,.03f);
        Part(0,.76f,.02f,.80f,.11f,2.06f,White,.03f);
        Part(0,.85f,-.84f,.56f,.09f,.32f,Pale,.03f);
        foreach(int s in new[]{-1,1}){
            Part(s*.46f,.92f,.15f,.03f,.03f,1.2f,Edge);
            for(int j=-1;j<=1;j++)Part(s*.46f,.82f,.15f+j*.55f,.03f,.20f,.03f,Edge);
        }
        foreach(float z in new[]{-.35f,.45f})Part(0,.83f,z,.84f,.03f,.10f,Navy);   // kayışlar
        if(!scan)return;
        foreach(int s in new[]{-1,1})Part(s*.62f,1.05f,-.30f,.16f,2.1f,.30f,White,.03f);
        Part(0,2.02f,-.30f,1.40f,.20f,.30f,White,.04f);
        Part(0,1.90f,-.30f,1.06f,.04f,.12f,Ice,glow:true);
        foreach(int s in new[]{-1,1})Part(s*.53f,1.35f,-.30f,.03f,.9f,.10f,Ice,glow:true);
    }
    void Bottles(Vector3 p,float yaw,int n=3){       // basınçlı gaz tüpleri
        At(p,yaw);
        Guard(0,.85f,0,n*.36f+.1f,1.7f,.46f);
        for(int j=0;j<n;j++){
            float x=(j-(n-1)*.5f)*.36f;
            Can(x,.76f,0,.15f,1.42f,j%3==0?White:j%3==1?Steel:0x2f6f7e,false,12);
            Can(x,1.52f,0,.09f,.14f,Edge);Can(x,1.62f,0,.045f,.10f,Navy);
            Can(x,1.18f,0,.155f,.10f,j%3==1?Yellow:Navy,false,12);
            Part(x+.05f,1.62f,.05f,.10f,.05f,.05f,Edge);
        }
        foreach(float y in new[]{.55f,1.0f})Part(0,y,.17f,n*.36f+.06f,.05f,.04f,Ink);
        Part(0,.04f,0,n*.36f+.1f,.08f,.46f,Navy);
    }
    void Trolley(Vector3 p,float yaw,int seed){
        At(p,yaw);
        Guard(0,.48f,0,1.02f,.96f,.56f);
        foreach(float y in new[]{.24f,.58f,.92f}){Part(0,y,0,1.0f,.035f,.54f,Steel,.01f);Part(0,y+.05f,.26f,1.0f,.05f,.02f,Edge);}
        foreach(int s in new[]{-1,1})foreach(int k in new[]{-1,1}){
            Part(s*.47f,.52f,k*.24f,.03f,.86f,.03f,Edge);Can(s*.47f,.05f,k*.24f,.05f,.06f,Ink);
        }
        Vials(-.24f,.94f,.08f,5,Honey,seed%3+2);Part(.24f,1.0f,0,.30f,.13f,.30f,White,.02f);
        Part(-.2f,.69f,0,.40f,.18f,.36f,Grey,.02f);Flasks(.22f,.60f,0,0x7fe3d8);
        Part(.05f,.34f,0,.62f,.16f,.38f,Navy,.02f);
    }
    void Stool(Vector3 p,bool fallen=false){
        At(p,0);
        if(fallen){Part(0,.17f,0,.34f,.34f,.07f,Navy,sides:12);At(p,90);Part(.0f,.16f,0,.05f,.05f,.01f,Edge);At(p+Vector3.forward*.28f,0);Part(0,.17f,0,.05f,.05f,.5f,Edge,sides:8);Part(0,.17f,-.26f,.40f,.40f,.04f,Steel,sides:5);return;}
        Can(0,.62f,0,.19f,.08f,Navy,false,12);Can(0,.32f,0,.028f,.54f,Edge);Can(0,.04f,0,.22f,.05f,Steel,false,5);
    }
    void Crate(Vector3 p,float yaw,float w,float h,float d,int seed){
        At(p,yaw);
        Guard(0,h*.5f,0,w,h,d);
        Part(0,h*.5f,0,w,h,d,seed%2==0?White:Grey,.04f);
        foreach(int s in new[]{-1,1})Part(s*(w*.5f-.10f),h*.5f,0,.09f,h+.02f,d+.03f,Steel);
        Part(0,h*.55f,d*.5f+.01f,w*.44f,h*.34f,.03f,Navy,.02f);
        Part(0,h*.55f,d*.5f+.03f,w*.30f,.035f,.012f,seed%3==0?Yellow:Ice,glow:true);
        Part(0,h+.01f,0,w*.7f,.03f,d*.7f,Steel,.02f);
    }
    void Waste(Vector3 p){
        At(p,0);Guard(0,.36f,0,.5f,.72f,.5f);
        Can(0,.34f,0,.24f,.66f,Yellow,false,14);Can(0,.70f,0,.26f,.08f,Ink,false,14);
        Can(0,.36f,0,.245f,.10f,Ink,false,14);
    }
    // Çeker ocak: camlı kabin, içinde kısık ışık ve düzenek.
    void Hood(Vector3 p,float yaw,int seed){
        At(p,yaw);
        Guard(0,1.25f,0,2.04f,2.5f,.92f);
        Part(0,.45f,-.02f,2.0f,.88f,.84f,Steel,.03f);
        foreach(int s in new[]{-1,1}){Part(s*.5f,.47f,.42f,.92f,.72f,.03f,White,.03f);Part(s*.12f,.6f,.45f,.03f,.2f,.03f,Navy);Part(s*.96f,1.62f,0,.10f,1.46f,.86f,White,.02f);}
        Part(0,.93f,0,2.02f,.08f,.90f,White,.02f);
        Part(0,1.62f,-.40f,1.86f,1.40f,.05f,Dark,glow:true);
        Part(0,2.36f,0,2.02f,.28f,.88f,White,.04f);
        Part(0,2.20f,.10f,1.70f,.04f,.10f,Pale,glow:true);
        Part(0,1.98f,.41f,1.84f,.40f,.03f,Glass,.01f);
        Part(0,1.77f,.43f,1.84f,.04f,.04f,Edge);
        Part(.70f,2.36f,.45f,.26f,.09f,.02f,0x68ffd3,glow:true);
        Flasks(-.45f,.97f,-.05f,seed%2==0?Honey:0x7fe3d8);Vials(.18f,.97f,.05f,5,Honey,2);
        Can(.62f,1.10f,-.08f,.13f,.24f,Pale);Can(.62f,1.32f,-.08f,.05f,.20f,Glass);
        foreach(int s in new[]{-1,1})Part(-.45f+s*.22f,1.32f,-.16f,.02f,.76f,.02f,Edge);
        Can(0,2.95f,-.1f,.20f,.95f,Steel,false,12);
    }
    void Pump(Vector3 p,float yaw,int seed){
        At(p,yaw);
        Guard(0,.95f,0,2.9f,1.9f,1.35f);
        Part(0,.12f,0,2.9f,.24f,1.3f,Ink,.05f);
        foreach(int s in new[]{-1,1})Part(s*.85f,.42f,0,.24f,.50f,1.1f,Steel,.05f);
        var o=origin;var q=rotation;
        void Barrel(float x,float r,float len,int color,bool lit=false){
            origin=o+q*new Vector3(x,1.06f,0);rotation=q*Quaternion.Euler(0,90,0);
            Part(0,0,0,r*2,r*2,len,color,glow:lit,sides:18);
        }
        Barrel(0,.56f,2.0f,White);Barrel(-1.08f,.62f,.16f,Steel);Barrel(1.08f,.62f,.16f,Steel);
        foreach(float x in new[]{-.6f,0f,.6f})Barrel(x,.585f,.10f,Navy);
        Barrel(.32f,.575f,.05f,Ice,true);Barrel(1.24f,.34f,.22f,Navy);
        origin=o;rotation=q;
        Can(-.55f,2.55f,0,.17f,1.9f,Edge,false,12);Can(.55f,2.55f,0,.17f,1.9f,Edge,false,12);
        Can(-.55f,1.72f,0,.24f,.10f,Steel,false,12);Can(.55f,1.72f,0,.24f,.10f,Steel,false,12);
        Part(0,1.12f,.62f,.52f,.40f,.10f,Navy,.05f);
        Part(-.10f,1.14f,.68f,.18f,.18f,.03f,Pale,glow:true,sides:12);Part(-.07f,1.17f,.70f,.09f,.015f,.01f,Ink,0,40);
        Part(.14f,1.18f,.68f,.10f,.05f,.02f,0x68ffd3,glow:true);Part(.14f,1.08f,.68f,.10f,.05f,.02f,seed%2==0?Ice:0xff5a3c,glow:true);
    }
    // Arşiv rafı: iki yüzünde kayıt kutuları.
    void Shelf(Vector3 p,float yaw,float len,int seed){
        At(p,yaw);
        Guard(0,1.35f,0,len,2.7f,.72f);
        Part(0,1.35f,0,len-.06f,2.6f,.10f,Navy);
        foreach(int s in new[]{-1,1})Part(s*len*.5f,1.35f,0,.09f,2.72f,.74f,Steel);
        for(int r=0;r<5;r++){
            float y=.14f+r*.62f;
            Part(0,y,0,len,.06f,.72f,Steel);
            if(r==4)break;
            int n=Mathf.FloorToInt((len-.2f)/.27f);
            foreach(int s in new[]{-1,1})for(int j=0;j<n;j++){
                int k=(j*11+r*5+seed+(s>0?3:0))%13;
                if(k==0 || k==7)continue;
                float x=(j-(n-1)*.5f)*.27f,h=.40f+.03f*(k%3);
                Part(x,y+.03f+h*.5f,s*.20f,.24f,h,.28f,k%4==0?Grey:k%4==1?0x5c7185:k%4==2?White:0x3b5063,.01f);
                Part(x,y+.12f,s*.345f,.12f,.05f,.012f,k==5?0xff5a3c:k%5==1?Ice:Pale,glow:true);
            }
        }
        Part(0,2.73f,0,len+.1f,.08f,.80f,White,.02f);
    }
    // Operatör masası: eğik tuş paneli ve üç ekran.
    void Desk(Vector3 p,float yaw,int seed){
        At(p,yaw);
        Guard(0,.6f,0,3.0f,1.2f,1.0f);
        Part(0,.44f,-.05f,2.9f,.86f,.80f,Navy,.05f);
        Part(0,.92f,.04f,3.0f,.10f,1.0f,White,.03f);
        for(int j=-6;j<=6;j++)for(int k=0;k<3;k++)Part(j*.17f,.985f,.12f+k*.11f,.12f,.03f,.08f,(j*3+k+seed)%7==0?Ice:Steel,glow:(j*3+k+seed)%7==0);
        Part(0,.46f,.37f,2.5f,.50f,.04f,Steel,.05f);Part(0,.74f,.40f,2.4f,.025f,.02f,Ice,glow:true);
        for(int j=-1;j<=1;j++)Monitor(j*.90f,.97f,-.25f,seed+j+4);
    }
    // Tavan hatları: iki kalın kanal ve askıları.
    void Ducts(Vector3 p,bool alongX,float high,int color){
        var dir=alongX?Vector3.right:Vector3.forward;var side=alongX?Vector3.forward:Vector3.right;
        foreach(int s in new[]{-1,1}){
            var c=p+side*(s*5.9f)+Vector3.up*high;
            Tube(c-dir*7.8f,c+dir*7.8f,.27f,color);
            Tube(c-dir*7.8f+side*(s*-.46f),c+dir*7.8f+side*(s*-.46f),.09f,s>0?0x2f6f7e:Edge);
            for(int j=-3;j<=3;j++){Tube(c+dir*(j*2.3f-.05f),c+dir*(j*2.3f+.05f),.32f,Steel);Tube(c+dir*(j*2.3f),c+dir*(j*2.3f)+Vector3.up*.6f,.03f,Edge);}
        }
    }
    // Göğüs hizası siper: zırhlı panel, tutamak, ikaz şeridi.
    void Barricade(Vector3 p,bool indoor,Mass solid){
        solid(p+Vector3.up*.66f,new Vector3(2.5f,1.32f,1.35f),Steel);
        foreach(int f in new[]{0,180}){
            At(p,f);
            foreach(int s in new[]{-1,1}){
                Part(s*.62f,.70f,.70f,1.10f,.86f,.08f,White,.10f);
                Part(s*.62f,.72f,.75f,.62f,.36f,.04f,Navy,.05f);
                Part(s*1.18f,.66f,.62f,.16f,1.30f,.22f,Edge,.02f);
                for(int k=-1;k<=1;k+=2)Bolt(s*.62f+k*.42f,1.02f,.75f,.035f);
            }
            for(int j=0;j<8;j++)Part((j-3.5f)*.28f,.15f,.70f,.13f,.13f,.05f,j%2==0?Yellow:Ink,0,18);
            Part(0,1.20f,.70f,2.0f,.05f,.05f,indoor?Ice:Yellow,glow:indoor);
        }
        At(p,0);
        Part(0,1.36f,0,2.62f,.09f,1.46f,indoor?White:Grey,.02f);
        foreach(int s in new[]{-1,1})Part(s*.7f,1.43f,0,.5f,.05f,.12f,Navy);
    }
    // Seviye 3 kartının durduğu yuva.
    void CardCradle(Vector3 p){
        At(p,0);
        Part(0,1.17f,0,1.15f,.08f,.70f,Ink,.02f);
        foreach(int s in new[]{-1,1}){
            Part(s*.50f,1.34f,0,.07f,.32f,.30f,White,.02f);
            Part(s*.455f,1.36f,0,.02f,.22f,.18f,0xff5834,glow:true);
            Part(0,1.215f,s*.30f,1.0f,.02f,.04f,0xff5834,glow:true);
        }
    }
    // Konsolun altındaki platform ve duvara giden kablo kanalları.
    void ConsoleBase(Vector3 p,int seed){
        At(p,0);
        Part(0,.02f,0,4.6f,.04f,3.6f,Navy);
        foreach(int s in new[]{-1,1}){
            Part(0,.045f,s*1.72f,4.4f,.012f,.07f,Ice,glow:true);Part(s*2.22f,.045f,0,.07f,.012f,3.4f,Ice,glow:true);
            float x=s*(1.3f+.2f*(seed%3)),z=s*4.9f;
            for(int k=0;k<3;k++)Part(x+k*.16f,.03f,z,.09f,.04f,6.2f,k==1?0x2f6f7e:Ink);
            Part(x+.16f,.05f,z,.62f,.05f,.22f,Steel);Part(x+.16f,.05f,z+s*2.2f,.62f,.05f,.22f,Steel);
        }
    }
    void FillRoom(int i,Vector3 p,RouteArt art){
        if(i>2)ConsoleBase(p,i);
        Vector3 V(float x,float z)=>p+new Vector3(x,0,z);
        void Screen(int kind,float x,float z,float yaw,float y=2.75f,float w=2.5f)=>art.DeckScreen(kind,V(x,z)+Vector3.up*y,yaw,w);
        if(i!=5 && i!=2)Ducts(p,i==4 || i==7,4.45f,i==4?0x5f8ca0:Grey);
        switch(i){
        case 1:
            Trolley(V(5.6f,6.9f),0,1);Cot(V(5.4f,-4.6f),90,false);Bottles(V(5.4f,-7.3f),180);
            Waste(V(-4.4f,-7.2f));Waste(V(4.0f,7.2f));Crate(V(-5.0f,7.2f),0,1.2f,.8f,.8f,2);
            Screen(0,-5.05f,-7.70f,180);
            break;
        case 2:
            Bench(V(-5.0f,7.28f),0,4,1);Fridge(V(-7.3f,3.6f),-90,2);Trolley(V(-3.6f,3.5f),90,0);
            Bench(V(5.0f,7.28f),0,4,3);Stool(V(4.4f,6.45f));Stool(V(-5.4f,6.4f));
            Rack(V(7.3f,-4.0f),90,1);Rack(V(7.3f,-5.0f),90,5);Rack(V(7.3f,-6.0f),90,3);
            Bench(V(5.0f,-7.28f),180,3,2);Stool(V(4.6f,-6.3f),true);
            Desk(V(-4.9f,-7.1f),180,1);Bottles(V(-7.3f,-6.9f),-90,2);Waste(V(7.2f,3.1f));
            Screen(1,-5.0f,-7.70f,180,3.0f,2.8f);
            break;
        case 3:
            Island(V(-4.6f,4.4f),90,4,0);Island(V(-4.6f,-4.4f),90,4,2);
            Island(V(4.4f,4.8f),90,3,3);Island(V(4.4f,-4.8f),90,3,1);
            Fridge(V(-7.3f,-1.4f),-90,1);Fridge(V(-7.3f,0),-90,3);Fridge(V(-7.3f,1.4f),-90,6);
            Hood(V(-1.4f,7.25f),0,0);Hood(V(1.4f,7.25f),0,1);
            Cot(V(7.0f,5.0f),0);Cot(V(7.0f,-5.4f),180);
            Stool(V(-3.1f,5.2f));Stool(V(-3.2f,-3.6f),true);Stool(V(3.0f,-5.4f));Stool(V(3.0f,4.2f));
            Waste(V(-7.2f,-7.2f));Bottles(V(-7.3f,6.9f),-90);Trolley(V(-1.9f,-3.6f),0,2);
            Screen(2,-5.05f,7.70f,0);Screen(3,-5.05f,-7.70f,180);
            break;
        case 4:
            Pump(V(-6.7f,4.6f),-90,0);Pump(V(-6.7f,0),-90,1);Pump(V(-6.7f,-4.6f),-90,2);
            Pump(V(0,-6.8f),180,3);Pump(V(4.6f,-6.8f),180,4);
            Bottles(V(5.0f,7.3f),0,4);Bottles(V(7.3f,5.4f),90,4);Rack(V(7.3f,-3.4f),90,2);
            Crate(V(3.8f,4.0f),0,1.4f,1.1f,1.0f,1);Crate(V(-3.4f,7.1f),0,1.3f,.9f,.9f,2);
            Bench(V(-4.4f,-2.2f),90,2,4,false);
            Screen(4,5.05f,7.70f,0,3.1f);
            break;
        case 5:
            Crate(V(-6.4f,6.2f),90,2.2f,1.6f,1.4f,0);Crate(V(-6.5f,4.2f),0,1.3f,1.0f,1.2f,1);Crate(V(6.3f,-6.3f),0,2.4f,1.7f,1.4f,3);
            Crate(V(6.6f,-4.6f),0,1.2f,.9f,1.0f,2);Crate(V(6.4f,6.4f),0,1.6f,1.2f,1.4f,4);Bottles(V(-7.2f,-6.8f),-90,4);
            foreach(int sx in new[]{-1,1})foreach(int sz in new[]{-1,1}){          // ışık direkleri
                At(V(sx*4.9f,sz*1.0f+sz*4.6f),0);Guard(0,2,0,.3f,4,.3f);
                Can(0,2.1f,0,.09f,4.2f,Steel);Can(0,.10f,0,.26f,.20f,Navy,false,8);
                Part(-sx*.34f,4.2f,0,.9f,.12f,.24f,White,.02f);Part(-sx*.42f,4.12f,0,.6f,.03f,.16f,Pale,glow:true);
            }
            for(int k=-1;k<=1;k++){                                         // atış denemesi hedefleri
                At(V(k*1.7f,-7.1f),180);Guard(0,.95f,0,.8f,1.9f,.24f);
                Part(0,.05f,0,.8f,.10f,.5f,Navy);Part(0,.5f,0,.08f,.9f,.08f,Steel);
                Part(0,1.30f,.02f,.62f,.86f,.08f,White,.16f);Part(0,1.86f,.02f,.32f,.32f,.08f,White,sides:10);
                Part(0,1.34f,.07f,.28f,.28f,.02f,0xff5a3c,glow:true,sides:12);Part(0,1.34f,.085f,.14f,.14f,.02f,White,sides:12);
            }
            break;
        case 6:
            Hood(V(-5.4f,-7.25f),180,0);Bench(V(-7.28f,5.0f),-90,3,3);Fridge(V(-7.3f,-3.6f),-90,4);
            Desk(V(5.6f,7.0f),0,2);Stool(V(5.2f,5.9f));Island(V(-4.0f,-3.9f),0,2,3);
            Cot(V(-4.6f,3.9f),0);Trolley(V(3.4f,2.9f),0,1);Waste(V(-7.2f,7.2f));
            Rack(V(3.2f,-7.2f),180,3);
            Screen(5,-5.05f,7.70f,0);
            break;
        case 7:
            foreach(int sz in new[]{-1,1}){
                Shelf(V(-5.4f,sz*4.8f),90,4.0f,sz+3);Shelf(V(-3.0f,sz*4.8f),90,4.0f,sz+6);
                Shelf(V(3.0f,sz*4.8f),90,4.0f,sz+9);Shelf(V(5.4f,sz*4.8f),90,4.0f,sz+12);
            }
            Rack(V(-1.2f,7.2f),0,1);Rack(V(-.2f,7.2f),0,4);Rack(V(.8f,7.2f),0,6);
            Trolley(V(1.7f,-3.6f),90,2);Crate(V(-7.2f,-3.0f),90,1.0f,.7f,.7f,1);
            break;
        case 8:
            foreach(int s in new[]{-1,1})for(int k=0;k<3;k++){
                Rack(V(7.2f,s*(3.2f+k*1.05f)),90,k+s+2);
                if(s<0)Rack(V(-7.2f,s*(3.2f+k*1.05f)),-90,k+6);
            }
            Desk(V(-3.2f,-3.9f),180,3);Desk(V(3.2f,-3.9f),180,5);Bench(V(-7.28f,5.2f),-90,2,0);
            foreach(int s in new[]{-1,1}){                                  // işlem kolonları
                At(V(s*4.6f,4.4f),0);Guard(0,2.5f,0,1.3f,5,1.3f);
                Can(0,2.5f,0,.62f,5,Navy,false,8);
                for(int r=0;r<9;r++)Can(0,.45f+r*.5f,0,.65f,.05f,r%3==0?Ice:Steel,r%3==0,8);
            }
            Screen(6,0,-7.70f,180,3.0f,4.4f);
            break;
        case 9:
            Desk(V(-4.6f,7.1f),0,1);Desk(V(0,7.1f),0,3);Desk(V(4.6f,7.1f),0,6);
            Rack(V(7.3f,5.4f),90,2);Rack(V(7.3f,-5.0f),90,4,true);Rack(V(7.3f,-6.0f),90,4,true);
            Bottles(V(-7.3f,-6.2f),-90,3);Crate(V(-7.0f,6.0f),90,1.4f,1.0f,1.0f,3);
            Screen(7,0,7.70f,0,3.35f,4.4f);
            break;
        case 10:
            Crate(V(-5.6f,-6.9f),0,1.8f,1.2f,1.1f,0);Crate(V(-3.4f,-7.0f),0,1.2f,.8f,.9f,1);Crate(V(-5.8f,6.6f),0,1.6f,1.2f,1.2f,3);
            Fridge(V(.4f,-7.3f),180,1);Fridge(V(1.8f,-7.3f),180,4);Fridge(V(3.2f,-7.3f),180,2);Trolley(V(-2.8f,6.8f),0,1);
            Screen(8,-5.05f,-7.70f,180,3.1f);
            break;
        }
        Wreckage(i,p);
        Flush("Donatı "+i.ToString("00"),deckRoot);
        if(i==6){OzTank(V(5.7f,-1.4f),90,1.95f);OzTank(V(5.7f,-5.3f),90,1.2f);}
        if(i==3)return;
        if(i==10)OzTank(V(5.7f,-5.4f),180,.9f);
    }
    // Zemin kattaki arıtıcının aynısı. Doluluk odadan odaya değişir.
    Material tankGlass;
    void OzTank(Vector3 p,float yaw,float fill){
        var shader=Resources.Load<Shader>("PurifierGlass");
        if(!shader)return;
        if(!tankGlass){tankGlass=new Material(shader);assets.Add(tankGlass);}
        var tank=new GameObject("Öz haznesi").transform;
        tank.SetParent(deckRoot,false);
        TankFrame(false);
        Flush("Emaye ve çelik",tank);
        TankWindow(false,tankGlass,tank,fill);
        tank.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));
        var c=deckRoot.gameObject.AddComponent<BoxCollider>();c.center=p+Vector3.up*1.75f;c.size=new Vector3(2.4f,3.5f,2.4f);
    }
}
