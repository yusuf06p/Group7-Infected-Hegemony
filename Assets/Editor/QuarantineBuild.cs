using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.Rendering;
using System.IO;

public static class QuarantineBuild {
    const string path="Assets/R2/";
    const string steel="586779",pale="99a5ab",edge="344050",black="19212c",brass="e1a047",ice="aff5ff",red="ff2d19";
    static List<Vector3> points=new(),dims=new();
    static List<Vector2> uv=new();
    static List<int> indices=new();
    static List<Color32> colors=new();
    static Transform root;
    static Material metal;
    static T Save<T>(T item,string file) where T:Object{
        var old=AssetDatabase.LoadAssetAtPath<T>(path+file);
        if(!old){AssetDatabase.CreateAsset(item,path+file);return item;}
        EditorUtility.CopySerialized(item,old);EditorUtility.SetDirty(old);Object.DestroyImmediate(item);return old;
    }
    static MeshRenderer Put(Transform parent,string label,Mesh mesh,Material mat){
        var o=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
        o.transform.SetParent(parent,false);
        o.GetComponent<MeshFilter>().sharedMesh=mesh;
        var r=o.GetComponent<MeshRenderer>();r.sharedMaterial=mat;return r;
    }
    static void Box(float x,float y,float z,float w,float h,float d,string tint,int tag=255,Quaternion? rot=null){
        ColorUtility.TryParseHtmlString("#"+tint,out var paint);
        Color32 c=paint;c.a=(byte)tag;
        var q=rot??Quaternion.identity;
        Vector3 center=new Vector3(x,y,z);
        var X=q*Vector3.right*w*.5f;var Y=q*Vector3.up*h*.5f;var Z=q*Vector3.forward*d*.5f;
        void Face(Vector3 n,Vector3 a,Vector3 b){
            int k=points.Count;
            points.Add(center+n-a-b);points.Add(center+n+a-b);points.Add(center+n+a+b);points.Add(center+n-a+b);
            indices.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
            uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up});
            for(int j=0;j<4;j++){dims.Add(new Vector3(a.magnitude*2,b.magnitude*2,0));colors.Add(c);}
        }
        Face(X,Y,Z);Face(-X,Z,Y);Face(Y,Z,X);Face(-Y,X,Z);Face(Z,X,Y);Face(-Z,Y,X);
    }
    static Renderer Finish(string name,Transform parent=null){
        var m=new Mesh{indexFormat=IndexFormat.UInt32,name=name};
        m.SetVertices(points);m.SetColors(colors);m.SetUVs(0,uv);m.SetUVs(1,dims);m.SetTriangles(indices,0);m.RecalculateNormals();
        points.Clear();colors.Clear();indices.Clear();dims.Clear();uv.Clear();
        return Put(parent?parent:root,name,Save(m,name+".asset"),metal);
    }
    static string[] font={"İ:2072227","Ş:7471722","0:7555557","2:7117447","R:6556655","K:5566655","A:2575555","N:5577755","T:7222222","I:7222227","B:6556556","M:5775555","Y:5552222","E:7446447","S:7447117","L:4444447","X:5522255"};
    static void Type(string str,Vector3 center,Vector3 across,float size,string col,int a=255){
        foreach(var pair in str.Select((v,i)=>(v,i))){
            string f=font.FirstOrDefault(t=>t[0]==pair.v);if(f==null)continue;
            for(int j=0;j<7;j++)for(int k=0;k<3;k++)if(((f[j+2]-48)&(4>>k))!=0){
                var p=center+across*((pair.i*4+k-str.Length*2+1)*size)+Vector3.up*((3-j)*size);
                Box(p.x,p.y,p.z,across.x==0?.012f:size*1.01f,size*1.01f,across.z==0?.012f:size*1.01f,col,a);
            }
        }
    }
    static void Kit(){
        for(int kind=0;kind<=5;kind++){
            var src=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Deck/Module"+kind+".asset");
            var m=Object.Instantiate(src);
            var v=m.vertices;var tr=m.triangles;
            List<int> keep=new();
            for(int i=0;i<tr.Length;i+=3){
                var p=(v[tr[i]]+v[tr[i+1]]+v[tr[i+2]])/3;
                int bay=Mathf.Clamp(Mathf.FloorToInt(p.z/4),0,7);
                if(kind<3 && p.y>.14f)continue;
                if(kind>=3 && !UsePanel(p.x,bay))continue;
                keep.Add(tr[i]);keep.Add(tr[i+1]);keep.Add(tr[i+2]);
            }
            if(keep.Count==0){Object.DestroyImmediate(m);continue;}
            for(int j=0;j<v.Length;j++){
                var p=v[j];
                p.x=kind<3?p.x*.71f:Mathf.Sign(p.x)*(1.55f+(Mathf.Abs(p.x)-1.85f)*.42f);
                p.z+=8;if(kind<3)p.y+=.028f;
                v[j]=p;
            }
            var used=keep.Distinct().ToArray();
            int[] map=new int[v.Length];
            for(int j=0;j<used.Length;j++)map[used[j]]=j;
            var normals=src.normals;var colors=src.colors32;var uv=src.uv;
            var uv1=new List<Vector3>();var uv2=new List<Vector3>();
            src.GetUVs(1,uv1);src.GetUVs(2,uv2);
            m.Clear(false);
            m.vertices=used.Select(j=>v[j]).ToArray();
            m.normals=used.Select(j=>normals[j]).ToArray();
            m.colors32=used.Select(j=>colors[j]).ToArray();
            m.uv=used.Select(j=>uv[j]).ToArray();
            m.SetUVs(1,used.Select(j=>uv1[j]).ToArray());
            m.SetUVs(2,used.Select(j=>uv2[j]).ToArray());
            m.triangles=keep.Select(j=>map[j]).ToArray();m.RecalculateBounds();
            var mat=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Deck/Module"+kind+".mat"));
            mat.shader=metal.shader;
            Put(root,src.name,Save(m,"Kit"+kind+".asset"),Save(mat,"Kit"+kind+".mat"));
        }
    }
    static bool UsePanel(float side,int bay)=>side<0?(bay==1||bay==3||bay==6):(bay==2||bay==4||bay==5);
    static void Bay(int i){
        float z=10+4*i;
        Box(0,3.96f,z,3.5f,.1f,4,black);
        Box(0,3.8f,z,1.35f,.22f,3.97f,edge);
        bool broken=i==2||i==5;
        for(int k=0;k<4;k++){
            float at=z-1.5f+k;
            if(!broken || k==0||k==3){
                Box(0,3.66f,at,1.23f,.12f,.975f,steel);
                Box(0,3.59f,at,.95f,.035f,.71f,edge);
                for(int j=-3;j<=3;j++)Box(0,3.568f,at+j*.082f,.67f,.024f,.044f,black);
            }
        }
        foreach(int s in new[]{-1,1}){
            Box(.69f*s,3.64f,z,.11f,.18f,4,black);
            Box(1.17f*s,3.73f,z,.8f,.35f,4,edge);
            Box(1.14f*s,3.51f,z,.42f,.14f,3.26f,black);
            for(int j=-1;j<=1;j++){
                Box(1.14f*s,3.435f,z+j*.94f,.24f,.05f,.84f,steel);
                Box(1.14f*s,3.402f,z+j*.94f,.158f,.036f,.77f,ice,0);
            }
            Box(s*1.47f,3.4f,z,.32f,.46f,4,steel,255,Quaternion.Euler(0,0,45));
            if(!UsePanel(s,i)){
                if(s==1&&i==3)Plate(s,21,2,true);
                else Plate(s,z,4,false);
            }
            float post=z-1.86f;
            Box(s*1.55f,1.94f,post,.2f,3.86f,.22f,edge);
            Box(s*1.44f,1.86f,post,.05f,2.82f,.13f,black);
            Box(s*1.404f,2.74f,post,.04f,.41f,.102f,red,50);
            Box(s*1.42f,.41f,post,.12f,.67f,.28f,steel);
            Box(s*1.35f,.54f,post,.033f,.127f,.25f,brass,200);
        }
        Box(0,3.42f,z-1.86f,3.18f,.24f,.26f,edge);
        Box(0,3.28f,z-1.86f,.84f,.07f,.14f,red,50);
        Box(0,.071f,z,.29f,.024f,4,black);
        for(int j=0;j<42;j++)Box(0,.088f,z-1.95f+j*.095f,.25f,.013f,.048f,steel);
        foreach(int s in new[]{-1,1})Box(s*.151f,.086f,z,.023f,.018f,4,pale);
        if(broken)Cable(z,i==2?1:-1);
        Finish("Sektör "+(i+1));
    }
    static void Plate(int s,float z,float length,bool small){
        Box(s*1.701f,1.8f,z,.085f,3.6f,length,black);
        for(int j=0;j<(small?1:2);j++){
            float c=z+(small?0:j*2-1);
            Box(1.642f*s,1.84f,c,.122f,2.7f,1.94f,steel);
            Box(1.57f*s,1.9f,c,.065f,2.16f,1.84f,pale);
            Box(1.53f*s,1.26f,c,.031f,.19f,1.83f,"ac492e");
            Box(1.53f*s,1.067f,c,.026f,.043f,1.83f,black);
            foreach(int k in new[]{-1,1}){
                Box(s*1.525f,1.93f,c+.78f*k,.03f,1.86f,.044f,edge);
                for(int b=0;b<5;b++)Box(s*1.496f,1.47f+b*.32f,c+k*.78f,.036f,.048f,.049f,black);
            }
            if(j==0)Type("R2",new Vector3(s*1.52f,2.13f,c),Vector3.back*s,.103f,edge);
            else{
                Box(s*1.49f,2.05f,c,.094f,.82f,1.29f,edge);
                for(int b=0;b<10;b++)Box(s*1.43f,1.73f+.07f*b,c,.04f,.04f,1.12f,black);
                Box(s*1.414f,2.34f,c+.48f,.038f,.044f,.088f,ice,110);
            }
        }
        Box(s*1.595f,.29f,z,.22f,.52f,length,edge);
        Box(s*1.46f,.36f,z,.07f,.093f,length,black);
        Box(s*1.556f,3.18f,z,.23f,.15f,length,black);
    }
    static void Cable(float z,int sign){
        for(int k=0;k<4;k++){
            Vector3 P(float t)=>new Vector3(sign*((t-.5f)*(.7f+.12f*k)+.14f*Mathf.Sin(t*5+k)),3.77f-(.81f+.14f*k)*Mathf.Sin(Mathf.PI*t),z-1.17f+2.34f*t+.08f*k);
            for(int i=0;i<22;i++){
                var p=P(i/22f);var q=P((i+1)/22f);var mid=(p+q)/2;
                float r=k==1?.07f:.045f;
                Box(mid.x,mid.y,mid.z,r,r,(p-q).magnitude+.012f,i==5||i==15?steel:k==1?"a74223":k==2?"2b394c":"13191f",255,Quaternion.LookRotation(q-p));
            }
        }
    }
    static GameObject Arch(float z,Material vapor){
        var a=new GameObject("Sis • "+z);
        a.transform.SetParent(root,false);a.transform.position=new Vector3(0,1.64f,z);
        Box(0,3.27f,z,3.2f,.35f,.63f,steel);
        Box(0,3.074f,z,3.06f,.11f,.47f,black);
        foreach(int s in new[]{-1,1}){
            Box(0,3.29f,z+s*.325f,2.46f,.294f,.038f,black);
            Type("KARANTİNA",new Vector3(0,3.29f,z+s*.351f),Vector3.left*s,.032f,ice,110);
            Box(s*1.47f,1.59f,z,.27f,3.18f,.57f,edge);
            Box(s*1.30f,1.79f,z,.12f,2.58f,.39f,pale);
            Box(s*1.225f,1.79f,z,.052f,2.28f,.21f,black);
            Box(s*1.187f,1.79f,z,.042f,2.13f,.077f,ice,110);
            for(int j=0;j<4;j++)Box(s*1.3f,.737f+j*.68f,z,.23f,.073f,.54f,edge);
            Box(s*1.355f,.275f,z,.43f,.49f,.62f,black);
            Box(0,.109f,z+s*.335f,2.34f,.024f,.152f,brass,200);
        }
        for(int j=-2;j<=2;j++){
            float x=j*.47f;
            Box(x,3,z,.24f,.11f,.26f,steel);
            Box(x,2.918f,z,.149f,.084f,.14f,black);
            Box(x,2.864f,z,.094f,.036f,.092f,ice,110);
            for(int side=0;side<2;side++){
                var o=GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(o.GetComponent<Collider>());o.transform.SetParent(a.transform,false);
                o.transform.localPosition=new Vector3(x,-.16f,0);
                o.transform.localRotation=Quaternion.Euler(0,side*90,0);
                o.transform.localScale=new Vector3(1.24f,2.78f,1);
                o.GetComponent<Renderer>().sharedMaterial=vapor;
            }
        }
        Finish("Dezenfeksiyon "+z);return a;
    }
    static Renderer Door(Transform door,string tint,string label){
        float w=door.localScale.x, h=door.localScale.y,d=door.localScale.z;
        bool side=d>w;
        float span=side?d:w;
        foreach(int s in new[]{-1,1}){
            for(int j=0;j<2;j++){
                float x=(j-.5f)*span*.5f;
                Box(x,0,s*.264f,span*.5f-.024f,2.96f,.06f,edge);
                Box(x,0,s*.303f,span*.46f,2.61f,.06f,steel);
                Box(x,.06f,s*.354f,span*.435f,1.73f,.057f,black);
                Box(x,.06f,s*.392f,span*.40f,1.59f,.035f,edge);
                Box(x,-.46f,s*.425f,span*.39f,.197f,.03f,tint,110);
                Box(x,-1.09f,s*.36f,span*.43f,.19f,.04f,brass,200);
                Box(x*.14f,.12f,s*.42f,.053f,1.24f,.026f,tint,110);
            }
            Box(0,1.2f,s*.41f,span*.74f,.39f,.064f,black);
            Type(label,new Vector3(0,1.2f,s*.455f),Vector3.left*s,.041f,tint,110);
        }
        var r=Finish("Kapı "+label,door);
        r.transform.localRotation=Quaternion.Euler(0,side?90:0,0);
        r.transform.localScale=new Vector3(1/span,1/h,2);
        return r;
    }
    public static void Bake(){
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/ZeminKat.unity");
        var walk=Object.FindAnyObjectByType<GroundWalk>();
        var old=Object.FindAnyObjectByType<DeconZone>();
        if(old){
            foreach(var r in old.trim)if(r)Object.DestroyImmediate(r.gameObject);
            Object.DestroyImmediate(old.gameObject);
        }
        var zone=new GameObject("R02 • Karantina sistemi").AddComponent<DeconZone>();
        zone.walk=walk;
        root=new GameObject("Karantina • Mimari").transform;root.SetParent(zone.transform);zone.structure=root;
        metal=Save(new Material(Shader.Find("Hegemony/R2")),"Metal.mat");metal.SetFloat("_Kind",8);EditorUtility.SetDirty(metal);
        var vapor=Save(new Material(Shader.Find("Hegemony/Decon")),"Mist.mat");
        Kit();for(int j=0;j<8;j++)Bay(j);
        zone.arches=new[]{Arch(10,vapor),Arch(38,vapor)};
        var list=new List<Renderer>();
        foreach(var d in walk.doors){
            if(d.name=="Mühür")list.Add(Door(d.transform,red,"KARANTİNA"));
            if(d.name=="Yeşil")list.Add(Door(d.transform,"1fff29","YEŞİL"));
            if(d.name=="Bakım")list.Add(Door(d.transform,brass,"BAKIM"));
        }
        zone.trim=list.ToArray();
        zone.indicators=walk.markers.Where(t=>Mathf.Abs(t.position.x)<1.8f && t.position.z>8 && t.position.z<40).Select(t=>t.GetComponent<Renderer>()).ToArray();
        foreach(float z in new[]{8.31f,39.69f}){
            Box(0,3.53f,z,3.52f,1,.15f,edge);
            Box(0,3.37f,z,2.9f,.28f,.23f,black);
            for(int s=-1;s<=1;s+=2)Box(s*1.48f,3.51f,z,.18f,.76f,.27f,steel);
        }
        foreach(int j in new[]{0,1,2}){
            if(j==0)Box(1.675f,3.47f,23,.17f,.92f,2,edge);
            Box(1.562f,3.21f+j*.22f,23,.11f,.14f,1.93f,steel);
        }
        Finish("Eşikler ve barikat");
        foreach(var r in GameObject.Find("Donanım").GetComponentsInChildren<MeshRenderer>()){
            var p=r.transform.position;
            if(Mathf.Abs(Mathf.Abs(p.x)-1.67f)<.01f&&p.z>=12&&p.z<=38)r.enabled=false;
        }
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        StudioBuilder.Build();
    }
}


