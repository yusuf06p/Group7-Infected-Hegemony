using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// M03 / M04 erişim kapıları: Banana görselinin boyası 3D parçaların ön yüzünde aynen durur.
// Parça tablosu Resources/Gates/M03.txt ve M04.txt, doku Resources/Gates/GateM03.png ve GateM04.png
// (sol yarı: görsel, sağ yarı: üstteki parçaların boyası silinmiş alt katman).
//
// Kapı görseldeki orana iner, açıklığın kalanı duvarla kapanır. Kapı nesnesi, çarpışması,
// kart denetimi ve SetActive(false) ile açılma GroundWalk'ta olduğu gibi kalır.
internal static partial class PaintedGate
{
    // Görselde kapı ağzı: x 202..664, y 305 (üst) .. 1000 (zemin). Kasa: y 141, yarı genişlik 346 / 368.
    const float MidX=433, FloorY=1000, LeafTop=305, ClearHalf=231, FrameTop=141;

    // ---- yalnızca veri üretir, Unity nesnesi kullanmaz (Unity dışında da sınanabilir)
    internal sealed class Sheet
    {
        public readonly List<Vector3> points=new List<Vector3>();
        public readonly List<Vector2> uv=new List<Vector2>();
        public readonly List<Color32> tint=new List<Color32>();
        public readonly List<int> faces=new List<int>();
        public float scale, level=1;            // m / px, ışık seviyesi
        public bool cold;
        public Vector4 map;                     // doluysa: orta x, zemin y, görsel genişliği ve yüksekliği (px)
        public Vector3 origin, right=new Vector3(1,0,0), front=new Vector3(0,0,-1);
        float half;                             // F parçaları duvar yüzünden, L parçaları orta düzlemden başlar
        bool under;

        void Put(float x,float y,float z,float u,float v,Color32 c,bool solid,float shade){
            if(map.w>0){
                points.Add(origin+right*((x-map.x)*scale)+Vector3.up*((map.y-y)*scale)+front*z);
                uv.Add(solid?new Vector2(-1,0):new Vector2((under?.5f:0)+u/(2*map.z),1-v/map.w));
                c.a=(byte)Mathf.Clamp(255*shade*level,0,255);
                tint.Add(c);
                return;
            }
            if(cold){
                points.Add(origin+right*((x-480)/310f)+Vector3.up*((1120-y)*3/860)+front*z);
                uv.Add(solid?new Vector2(-1,0):new Vector2(u/960,1-v/1280));
                c.a=(byte)Mathf.Clamp(255*shade*level,0,255);
                tint.Add(c);
                return;
            }
            points.Add(origin+right*((x-MidX)*scale)+new Vector3(0,(FloorY-y)*scale,0)+front*z);
            uv.Add(solid?new Vector2(-1,0):new Vector2((under?.5f:0)+u/1728f,1-v/1152f));
            c.a=(byte)Mathf.Clamp(255*shade*level,0,255);
            tint.Add(c);
        }
        void Quad(){int n=points.Count-4;faces.Add(n);faces.Add(n+1);faces.Add(n+2);faces.Add(n);faces.Add(n+2);faces.Add(n+3);}

        public void Relief(string table,char group,float wallHalf){
            float deep=map.w>0?1:scale*695/3;   // derinlik kapının boyuyla orantılı
            half=group=='F'?wallHalf:0;
            foreach(var raw in table.Split('\n')){
                string line=raw.Trim();
                if(line.Length==0 || line[0]=='#' || line[0]!=group)continue;
                var f=line.Split('|');
                float z=half+N(f[2])*deep, b=N(f[4]);
                under=f[5]=="1";
                Color32 side=Hex(f[6]), rim=Hex(f[7]);
                var p=new List<Vector2>();
                foreach(var pair in f[8].Split(' ')){
                    var xy=pair.Split(',');
                    p.Add(new Vector2(N(xy[0]),N(xy[1])));
                }
                if(f[3]=="cyl"){Rod(p[0],p[1],b,z,deep);continue;}
                float t=N(f[3]);
                Block(p,z,t<0?0:z-t*deep,b,side,rim);
            }
        }
        void Block(List<Vector2> p,float z,float back,float bevel,Color32 side,Color32 rim){
            if(Area(p)<0)p.Reverse();
            int n=p.Count;
            var face=Inset(p,bevel);
            float edge=z-bevel*scale*.9f;
            int first=points.Count;
            foreach(var q in face)Put(q.x,q.y,z,q.x,q.y,Color.white,false,1);
            foreach(int i in Ears(face))faces.Add(first+i);
            for(int i=0;i<n;i++){
                int j=(i+1)%n;
                if(bevel>0){
                    // Düz kenarda pahın boyası görselden gelir. Eğik kenarda pikseller tırtıklanmasın diye düz ton.
                    Vector2 d=p[j]-p[i];
                    bool solid=Mathf.Abs(d.x)>2 && Mathf.Abs(d.y)>2;
                    Color32 c=solid?rim:(Color32)Color.white;
                    Put(face[i].x,face[i].y,z,face[i].x,face[i].y,c,solid,1);
                    Put(p[i].x,p[i].y,edge,p[i].x,p[i].y,c,solid,1);
                    Put(p[j].x,p[j].y,edge,p[j].x,p[j].y,c,solid,1);
                    Put(face[j].x,face[j].y,z,face[j].x,face[j].y,c,solid,1);
                    Quad();
                }
                Put(p[i].x,p[i].y,edge,0,0,side,true,.86f);
                Put(p[i].x,p[i].y,back,0,0,side,true,.48f);
                Put(p[j].x,p[j].y,back,0,0,side,true,.48f);
                Put(p[j].x,p[j].y,edge,0,0,side,true,.86f);
                Quad();
            }
        }
        void Rod(Vector2 a,Vector2 b,float r,float z,float deep){
            Vector2 d=(b-a).normalized, s=new Vector2(-d.y,d.x);
            const int K=8;
            for(int i=0;i<K;i++){
                float t0=Mathf.PI*i/K,t1=Mathf.PI*(i+1)/K;
                Vector2 o0=s*(Mathf.Cos(t0)*r),o1=s*(Mathf.Cos(t1)*r);
                float z0=z-.06f*deep+Mathf.Sin(t0)*r*scale*1.4f,z1=z-.06f*deep+Mathf.Sin(t1)*r*scale*1.4f;
                foreach(var q in new[]{new Vector3(a.x+o0.x,a.y+o0.y,z0),new Vector3(b.x+o0.x,b.y+o0.y,z0),
                    new Vector3(b.x+o1.x,b.y+o1.y,z1),new Vector3(a.x+o1.x,a.y+o1.y,z1)})
                    Put(q.x,q.y,q.z,q.x,q.y,Color.white,false,1);
                Quad();
            }
        }
        static float N(string s)=>float.Parse(s,CultureInfo.InvariantCulture);
        static Color32 Hex(string s){
            int v=int.Parse(s,NumberStyles.HexNumber,CultureInfo.InvariantCulture);
            return new Color32((byte)(v>>16),(byte)(v>>8),(byte)v,255);
        }
        static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
        static float Area(List<Vector2> p){
            float s=0;
            for(int i=0;i<p.Count;i++)s+=Cross(p[i],p[(i+1)%p.Count]);
            return s;
        }
        static List<Vector2> Inset(List<Vector2> p,float b){
            var r=new List<Vector2>();
            int n=p.Count;
            for(int i=0;i<n;i++){
                Vector2 e=(p[i]-p[(i+n-1)%n]).normalized,f=(p[(i+1)%n]-p[i]).normalized;
                Vector2 m=new Vector2(-e.y-f.y,e.x+f.x);
                r.Add(p[i]+m*(2*b/Mathf.Max(.5f,m.sqrMagnitude)));
            }
            return r;
        }
        static List<int> Ears(List<Vector2> p){
            var left=new List<int>();var tris=new List<int>();
            for(int i=0;i<p.Count;i++)left.Add(i);
            int guard=p.Count*p.Count+8;
            while(left.Count>3 && guard-->0){
                int n=left.Count;
                bool cut=false;
                for(int i=0;i<n && !cut;i++){
                    int a=left[(i+n-1)%n],b=left[i],c=left[(i+1)%n];
                    if(Cross(p[b]-p[a],p[c]-p[b])<=1e-4f)continue;
                    bool inside=false;
                    foreach(int k in left){
                        if(k==a || k==b || k==c)continue;
                        if(Cross(p[b]-p[a],p[k]-p[a])>=0 && Cross(p[c]-p[b],p[k]-p[b])>=0 && Cross(p[a]-p[c],p[k]-p[c])>=0){inside=true;break;}
                    }
                    if(inside)continue;
                    tris.Add(a);tris.Add(b);tris.Add(c);
                    left.RemoveAt(i);cut=true;
                }
                if(!cut)left.RemoveAt(0);       // doğrusal köşe
            }
            if(left.Count==3)tris.AddRange(left);
            return tris;
        }

        // ---- kapının iki yanındaki duvar. R8M09C atlasındaki ana hal modülünün sıraları ile hizalı.
        public void Wall(float x0,float x1,float height,float depth,bool mirror){
            float w=x1-x0;
            if(w<.04f)return;
            Slab(x0,756,x1,756-height*756/6.25f,depth+.004f,0,600,206,760,226,.55f,height);
            if(w<.9f){
                // Dar boşluk: tek çelik dikme
                Slab(x0,756,x1,0,depth+.10f,0,100,0,154,756,1,height);
                return;
            }
            int l=mirror?870:168,r=mirror?1174:473;
            float pad=.05f,a=x0+pad,b=x1-pad;
            Slab(x0,756,x1,721,depth+.16f,0,l,723,r,754,1,height);
            Slab(a,719,b,529,depth+.118f,.09f,l,529,r,719,1,height);
            Slab(x0,527,x1,443,depth+.03f,0,l,443,r,527,.9f,height);
            float mid=(a+b)/2,vent=Mathf.Min(1.05f,w*.6f)/2;
            int v=mirror?940:232;
            Slab(mid-vent,515,mid+vent,454,depth+.075f,.03f,v,454,v+171,515,1.1f,height);
            Slab(a,441,b,232,depth+.118f,.09f,l,232,r,441,1,height);
            Slab(x0,231,x1,201,depth+.14f,0,l,203,r,230,1,height);
        }
        // Yükseklikler atlas satırı olarak verilir (756 zemin, 0 = 6,25 m).
        void Slab(float x0,float low,float x1,float high,float z,float cut,float u0,float v0,float u1,float v1,float shade,float height){
            float y0=(756-low)*6.25f/756,y1=(756-high)*6.25f/756;
            if(y0>=height-.02f)return;
            if(y1>height){v0=Mathf.Lerp(v1,v0,(height-y0)/(y1-y0));y1=height;}
            var rim=new[]{new Vector2(x0+cut,y0),new Vector2(x1-cut,y0),new Vector2(x1,y0+cut),new Vector2(x1,y1-cut),
                new Vector2(x1-cut,y1),new Vector2(x0+cut,y1),new Vector2(x0,y1-cut),new Vector2(x0,y0+cut)};
            int first=points.Count;
            for(int ring=0;ring<2;ring++)foreach(var q in rim){
                points.Add(origin+right*q.x+new Vector3(0,q.y,0)+front*(ring==0?z:z-.13f));
                uv.Add(new Vector2(Mathf.Lerp(u0,u1,(q.x-x0)/(x1-x0))/1344,1-Mathf.Lerp(v1,v0,(q.y-y0)/(y1-y0))/756));
                tint.Add(new Color32((byte)Mathf.Clamp(255*shade*level*(ring==0?1:.4f),0,255),0,0,255));
            }
            for(int j=1;j<7;j++){faces.Add(first);faces.Add(first+j);faces.Add(first+j+1);}
            for(int j=0;j<8;j++){
                int k=(j+1)%8;
                faces.Add(first+j);faces.Add(first+j+8);faces.Add(first+k);
                faces.Add(first+k);faces.Add(first+j+8);faces.Add(first+k+8);
            }
        }
    }
    // Kapı ağzının yüksekliği. Kasa üstte açıklığı biraz aşabilir, tavanı aşamaz.
    internal static float LeafHeight(float width,float height){
        const float total=(FloorY-FrameTop)/(FloorY-LeafTop);
        if(height>4)return height/total;        // yeşil: kasa 4,5 m açıklığın içinde
        if(width<3)return height/total;         // depo: 3,1 m tavanın altında
        return height;                          // sarı ana kapı: 3 m kapı, başlık duvara biner
    }

    // ---- sahne
    public static bool Install(Transform door,bool yellow,Transform art,List<Object> owned){
        string id=yellow?"M04":"M03";
        var table=Resources.Load<TextAsset>("Gates/"+id);
        var paint=Resources.Load<Texture2D>("Gates/Gate"+id);
        var shader=Resources.Load<Shader>("Gates/PaintedGate");
        var wallShader=Resources.Load<Shader>("AtriumSurface");
        var wallPaint=Resources.Load<Texture2D>("R8M09C");
        if(!table || !paint || !shader || !wallShader || !wallPaint)return false;

        Vector3 size=door.lossyScale,foot=door.position-Vector3.up*(size.y/2);
        bool turned=size.z>size.x;
        float width=turned?size.z:size.x,height=size.y,thick=turned?size.x:size.z,half=thick/2;
        float leaf=LeafHeight(width,height),scale=leaf/(FloorY-LeafTop);
        float clear=ClearHalf*scale,outer=(yellow?368:346)*scale;

        foreach(var old in door.GetComponentsInChildren<Renderer>(true))old.forceRenderingOff=true;
        var gate=new Material(shader){mainTexture=paint};
        var lining=new Material(wallShader){mainTexture=wallPaint};
        owned.Add(gate);owned.Add(lining);

        // Kapı kanadının kendisi küçülür. Collider bu nesnede olduğu için etkileşim de onunla gelir.
        float leafWidth=2*clear;
        door.localScale=turned?new Vector3(thick,leaf,leafWidth):new Vector3(leafWidth,leaf,thick);
        door.position=foot+Vector3.up*(leaf/2);

        var wing=new Sheet{scale=scale};var frame=new Sheet{scale=scale};var wall=new Sheet{scale=scale};
        for(int face=0;face<2;face++){
            Vector3 front=(turned?Vector3.left:Vector3.back)*(face==0?1:-1);
            Vector3 view=foot+front;
            bool hall=Mathf.Abs(view.x)<14 && view.z>40 && view.z<68;
            foreach(var s in new[]{wing,frame,wall}){
                s.origin=foot;s.front=front;s.right=Vector3.Cross(front,Vector3.up);
                s.level=s==wall?(hall?1:.5f):hall?1:.66f;
            }
            wing.Relief(table.text,'L',half);
            frame.Relief(table.text,'F',half);
            float start=outer-.06f;
            if(!yellow && !hall && !turned){
                // Koridor yüzü: karantina duvarının kendi katmanları devam eder.
                CorridorSides(foot,start,width/2,height,half,art,owned);
                continue;
            }
            wall.Wall(start,width/2,height,half,false);
            wall.Wall(-width/2,-start,height,half,true);
        }
        string name=yellow?"M04 • ":"M03 • ";
        Bake(name+"Kanat",wing,gate,door,owned);
        Bake(name+"Kasa",frame,gate,art,owned);
        if(wall.points.Count>0)Bake(name+"Yan duvar",wall,lining,art,owned);

        // Kapı açılınca da duran çarpışmalar: iki yan duvar, kapı üstü, kasanın çıkıntısı
        float jut=thick+2*.5f*scale*695/3;
        for(int s=-1;s<=1;s+=2){
            float edge=Mathf.Max(width/2,clear+.05f);
            Solid(art,foot,turned,s*(clear+edge)/2,height/2,edge-clear,height,thick);
            Solid(art,foot,turned,s*(clear+outer)/2,leaf/2,outer-clear,leaf,jut);
        }
        if(height-leaf>.05f)Solid(art,foot,turned,0,(height+leaf)/2,2*clear,height-leaf,thick);
        return true;
    }
    static void Solid(Transform art,Vector3 foot,bool turned,float x,float y,float w,float h,float d){
        var go=new GameObject("Kapı yanı • Çarpışma");
        go.transform.SetParent(art.parent,false);   // art kuşbakışında kapanıyor, çarpışma kalmalı
        go.transform.position=foot+(turned?Vector3.forward:Vector3.right)*x+Vector3.up*y;
        go.AddComponent<BoxCollider>().size=turned?new Vector3(d,h,w):new Vector3(w,h,d);
    }
    internal static Transform Bake(string name,Sheet s,Material material,Transform parent,List<Object> owned){
        var mesh=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        mesh.SetVertices(s.points);mesh.SetUVs(0,s.uv);mesh.SetColors(s.tint);mesh.SetTriangles(s.faces,0);
        owned.Add(mesh);
        var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
        go.GetComponent<MeshFilter>().sharedMesh=mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial=material;
        go.transform.SetParent(parent,true);
        return go.transform;
    }
}
