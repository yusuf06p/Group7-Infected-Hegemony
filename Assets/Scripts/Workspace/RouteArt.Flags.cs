using Hegemony.Port;
using UnityEngine;

public sealed partial class RouteArt
{
    void InstallFlags(){
        var cloth=Resources.Load<Shader>("StandardCloth");
        var print=Resources.Load<Texture2D>("Propaganda/B01");
        if(!cloth || !print){Debug.LogWarning("B01: missing fabric or print");return;}
        var fabric=new Material(cloth){mainTexture=print};
        var steel=new Material(cloth);
        steel.SetVector("_Shape",new Vector4(1,1,-1,0));
        var iron=new Material(cloth);
        iron.SetVector("_Shape",new Vector4(1,1,-2,0));
        assets.Add(fabric);assets.Add(steel);assets.Add(iron);
        var grid=FlagGrid();
        assets.Add(grid);
        var props=new MaterialPropertyBlock();
        int count=0;

        void Mount(string room,Vector3 center,float yaw,float width,float height,bool outside=false,float? footY=null){
            var rotation=Quaternion.Euler(0,yaw,0);
            var root=new GameObject("B01 • "+room).transform;
            root.SetParent(art,false);
            root.SetPositionAndRotation(center,rotation);
            void Bar(Vector3 at,Vector3 size){
                var bar=new GameObject("Askı",typeof(MeshFilter),typeof(MeshRenderer));
                bar.transform.SetParent(root,false);
                bar.transform.localPosition=at;
                bar.transform.localScale=size;
                bar.GetComponent<MeshFilter>().sharedMesh=PortFX.SplashCube;
                bar.GetComponent<MeshRenderer>().sharedMaterial=steel;
            }
            var flag=new GameObject("Kumaş",typeof(MeshFilter),typeof(MeshRenderer));
            flag.transform.SetParent(root,false);
            flag.transform.localScale=new Vector3(width,height,1);
            flag.GetComponent<MeshFilter>().sharedMesh=grid;
            var r=flag.GetComponent<MeshRenderer>();
            r.sharedMaterial=fabric;
            props.SetVector("_Shape",new Vector4(width,height,outside?1:0,++count*2.4f));
            r.SetPropertyBlock(props);
            float thick=Mathf.Clamp(width*.038f,.044f,.16f);
            if(footY.HasValue){
                // Freestanding mast on the steel cap of the quarantine barrier.
                float foot=footY.Value-center.y, top=height*.5f+.22f;
                Mast(root,new Vector3(-width*.5f,foot,0),top-foot,thick*.5f,height,-foot,true,0);
            }else if(outside){
                float pole=height+.46f;
                Mast(root,new Vector3(-width*.5f,-pole*.5f,0),pole,thick*.5f,height,pole*.5f,false,1.38f);
            }else{
                Bar(new Vector3(0,height*.5f,0),new Vector3(width+thick*3,thick,thick));
                foreach(int side in new[]{-1,1})
                    Bar(new Vector3(side*width*.48f,height*.5f,.085f),new Vector3(thick*1.35f,thick*1.4f,.18f));
            }
        }
        void Mast(Transform root,Vector3 at,float tall,float r,float cloth,float flagAt,bool footing,float arm){
            var go=new GameObject("Direk",typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(root,false);
            go.transform.localPosition=at;
            var mesh=MastMesh(tall,r,cloth,flagAt,footing,arm);
            assets.Add(mesh);
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial=iron;
        }
        Mount("R17 • Ortaklık",new Vector3(-16.56f,4.53f,75),90,2.84f,4.98f);
        Mount("Kule 03",new Vector3(14.63f,2.15f,-42.68f),90,.91f,1.65f);
        Mount("R4 • Amir",new Vector3(19.51f,2.13f,27.48f),0,.96f,1.76f);
        Mount("R14 • Müdürlük",new Vector3(29,5.68f,103.51f),0,.87f,1.56f);
        foreach(int side in new[]{-1,1}){
            Mount("R8 • Ana hol",new Vector3(side*5.45f,8.74f,67.43f),0,3.12f,8.32f);
            Mount("R8 • Yan galeri",new Vector3(side*13.43f,8.82f,54),side*90,3.4f,7.12f);
            Mount("Tesis cephesi",new Vector3(side*11+2.52f,13,-10.76f),0,5.04f,3.78f,true);
        }
        // Keep the approach clear and the tallest pair level with the monument's shoulders.
        foreach(int side in new[]{-1,1}){
            for(int row=0;row<3;row++){
                float width=row==1?3.6f:2.8f;
                float y=row==1?7.1f:5.45f;
                var center=new Vector3(side*8+width*.5f,y,-24+5*row);
                Mount("Ana giriş • Anıt",center,0,width,width*.75f,true,1.5725f);
            }
        }
        // Meydanın iki sıra direği. Gri yer tutucuların yerinde durur, çarpışmaları kalır.
        var yardRow=new System.Collections.Generic.List<Vector3>();
        foreach(var scene in gameObject.scene.GetRootGameObjects())
            foreach(var r in scene.GetComponentsInChildren<MeshRenderer>(true)){
                if(r.name!="Blok")continue;
                Vector3 p=r.transform.position,size=r.transform.lossyScale;
                if(p.z< -30 || p.z> -11 || Mathf.Abs(p.x)<6.9f || Mathf.Abs(p.x)>8)continue;
                bool shaft=size.x<.25f && size.z<.25f && size.y>5;
                bool blank=Mathf.Abs(size.x-1.6f)<.05f && Mathf.Abs(size.y-1)<.05f && p.y>5;
                if(!shaft && !blank)continue;
                r.forceRenderingOff=true;
                if(shaft)yardRow.Add(new Vector3(p.x,0,p.z));
            }
        foreach(var p in yardRow)
            Mount("Meydan sırası",p+new Vector3(1.02f,5.02f,0),0,2.04f,1.53f,true,0);
    }

    // Bayrak direği: kaide, bilezikler, makara ipi ve armadaki ok başı. uv.x malzeme tonunu seçer.
    // Ölçüler metre, başlangıç direğin dibi. flagAt: kumaşın ortası.
    static Mesh MastMesh(float tall,float r,float cloth,float flagAt,bool footing,float arm){
        const float Steel=0,Dark=.25f,Bright=.5f,Red=.75f,Mid=1;
        var points=new System.Collections.Generic.List<Vector3>();
        var tones=new System.Collections.Generic.List<Vector2>();
        var faces=new System.Collections.Generic.List<int>();
        void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float tone){
            int k=points.Count;
            points.Add(a);points.Add(b);points.Add(c);points.Add(d);
            for(int i=0;i<4;i++)tones.Add(new Vector2(tone,0));
            faces.Add(k);faces.Add(k+1);faces.Add(k+2);faces.Add(k);faces.Add(k+2);faces.Add(k+3);
        }
        void Drum(float y0,float y1,float r0,float r1,float tone,int n=8,float x=0,float z=0,bool caps=true){
            for(int i=0;i<n;i++){
                float a=(i+.5f)*2*Mathf.PI/n,b=(i+1.5f)*2*Mathf.PI/n;
                Vector3 A=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)),B=new Vector3(Mathf.Cos(b),0,Mathf.Sin(b)),o=new Vector3(x,0,z);
                Vector3 up0=Vector3.up*y0,up1=Vector3.up*y1;
                Face(o+A*r0+up0,o+A*r1+up1,o+B*r1+up1,o+B*r0+up0,tone);
                if(!caps)continue;
                Face(o+up1,o+B*r1+up1,o+A*r1+up1,o+up1,tone);
                Face(o+up0,o+A*r0+up0,o+B*r0+up0,o+up0,tone);
            }
        }
        void Box(Vector3 c,Vector3 s,float tone,float turn=0){
            var q=Quaternion.Euler(0,turn,0);
            Vector3 P(int x,int y,int z)=>c+q*new Vector3(x*s.x*.5f,y*s.y*.5f,z*s.z*.5f);
            Face(P(-1,-1,-1),P(-1,1,-1),P(1,1,-1),P(1,-1,-1),tone);
            Face(P(1,-1,1),P(1,1,1),P(-1,1,1),P(-1,-1,1),tone);
            Face(P(-1,-1,1),P(-1,1,1),P(-1,1,-1),P(-1,-1,-1),tone);
            Face(P(1,-1,-1),P(1,1,-1),P(1,1,1),P(1,-1,1),tone);
            Face(P(-1,1,-1),P(-1,1,1),P(1,1,1),P(1,1,-1),tone);
            Face(P(-1,-1,1),P(-1,-1,-1),P(1,-1,-1),P(1,-1,1),tone);
        }
        float tip=r*.72f;
        float Radius(float y)=>Mathf.Lerp(r,tip,y/tall);
        Drum(0,tall,r,tip,Steel);
        if(footing){
            // Cıvatalı plaka, basamaklı kaide ve dört destek kanadı
            Box(new Vector3(0,.03f,0),new Vector3(.62f,.06f,.62f),Dark);
            for(int i=0;i<4;i++){
                float a=(i*90+45)*Mathf.Deg2Rad;
                Drum(.06f,.105f,.036f,.036f,Bright,6,Mathf.Cos(a)*.355f,Mathf.Sin(a)*.355f);
                var q=Quaternion.Euler(0,i*90,0);
                Vector3 f=q*Vector3.forward,s=q*Vector3.right*.018f;
                Vector3 low=f*.27f+Vector3.up*.17f,rise=f*r+Vector3.up*.66f,root=f*r+Vector3.up*.17f;
                Face(low+s,rise+s,root+s,low+s,Mid);Face(low-s,root-s,rise-s,low-s,Mid);
                Face(low-s,rise-s,rise+s,low+s,Mid);
            }
            Drum(.06f,.17f,.27f,.24f,Mid);
            Drum(.17f,.72f,r*1.62f,r*1.42f,Dark);
            Drum(.72f,.79f,r*1.8f,r*1.8f,Bright);
            Drum(.98f,1.10f,Radius(1)*1.16f,Radius(1)*1.16f,Red);
            // İp köşebendi
            Box(new Vector3(0,1.42f,-Radius(1.4f)-.03f),new Vector3(.03f,.05f,.06f),Dark);
            Box(new Vector3(0,1.42f,-Radius(1.4f)-.065f),new Vector3(.035f,.24f,.03f),Bright);
        }
        // Parça ekleri
        for(float y=footing?2.1f:.6f;y<tall-.5f;y+=1.65f)Drum(y,y+.075f,Radius(y)*1.28f,Radius(y)*1.28f,Mid);
        // Makara ipi ve kumaşı tutan iki kelepçe
        float line=r+.035f,from=footing?1.42f:.12f;
        Box(new Vector3(0,(from+tall)*.5f,-line),new Vector3(.013f,tall-from,.013f),Dark);
        foreach(int side in new[]{-1,1}){
            float y=flagAt+side*cloth*.46f;
            Drum(y-.05f,y+.05f,Radius(y)*1.45f,Radius(y)*1.45f,Dark);
            Box(new Vector3(Radius(y)*1.5f,y,0),new Vector3(.09f,.05f,.045f),Bright);
        }
        // Tepe: makara başlığı ve armadaki ok
        Drum(tall-.06f,tall+.05f,tip*1.9f,tip*1.9f,Dark);
        Box(new Vector3(0,tall-.02f,-line),new Vector3(.045f,.09f,.06f),Bright);
        Drum(tall+.05f,tall+.13f,tip*1.35f,tip*.8f,Bright);
        float k0=tall+.13f,w=Mathf.Max(.085f,r*1.7f);
        Box(new Vector3(0,k0+.07f,0),new Vector3(w*.42f,.14f,w*.42f),Dark);
        Drum(k0+.12f,k0+.17f,w*.45f,w*1.25f,Bright,4);
        Drum(k0+.17f,k0+.17f+w*3.6f,w*1.25f,.004f,Bright,4);
        if(arm>0){
            // Cepheden çıkan iki kol: duvar plakası, boru ve çapraz destek
            foreach(int side in new[]{-1,1}){
                float y=flagAt+side*cloth*.48f;
                Box(new Vector3(0,y,arm*.5f),new Vector3(r*1.3f,r*1.3f,arm),Steel);
                Box(new Vector3(0,y,arm-.03f),new Vector3(.42f,.42f,.06f),Dark);
                foreach(int bx in new[]{-1,1})foreach(int by in new[]{-1,1})
                    Box(new Vector3(bx*.15f,y+by*.15f,arm-.075f),Vector3.one*.05f,Bright);
                Vector3 a=new Vector3(0,y-.42f,arm-.04f),b=new Vector3(0,y,arm*.45f),s=Vector3.right*r*.4f,t=Vector3.up*r*.7f;
                Face(a-s,b-s,b+s,a+s,Mid);Face(a-s-t,a+s-t,b+s-t,b-s-t,Mid);
                Face(a-s,a-s-t,b-s-t,b-s,Mid);Face(a+s,b+s,b+s-t,a+s-t,Mid);
                Drum(y-.09f,y+.09f,r*1.5f,r*1.5f,Dark);
            }
        }
        var mesh=new Mesh{name="B01 • Direk"};
        mesh.SetVertices(points);mesh.SetUVs(0,tones);mesh.SetTriangles(faces,0);
        mesh.RecalculateNormals();
        return mesh;
    }

    static Mesh FlagGrid(){
        const int nx=40,ny=24;
        var points=new Vector3[(nx+1)*(ny+1)];
        var uv=new Vector2[points.Length];
        var triangles=new int[nx*ny*6];
        int index=0;
        for(int y=0;y<=ny;y++)for(int x=0;x<=nx;x++){
            int i=y*(nx+1)+x;
            uv[i]=new Vector2(x/(float)nx,y/(float)ny);
            points[i]=new Vector3(uv[i].x-.5f,uv[i].y-.5f,0);
            if(x==nx || y==ny)continue;
            int above=i+nx+1;
            triangles[index++]=i;triangles[index++]=above;triangles[index++]=above+1;
            triangles[index++]=i;triangles[index++]=above+1;triangles[index++]=i+1;
        }
        var mesh=new Mesh{name="B01 • Dokuma",vertices=points,uv=uv,triangles=triangles};
        mesh.bounds=new Bounds(Vector3.zero,new Vector3(1.2f,1.25f,1.8f));
        return mesh;
    }
}
