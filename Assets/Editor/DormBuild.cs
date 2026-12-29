using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.Rendering;
using System.IO;

public static class DormBuild {
    const string path="Assets/R5/";
    const string steel="536469",pale="c6bca1",edge="29383b",black="101822",brass="e1a047",ice="aff5ff",red="ff2d19";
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
    static string[] font={"5:7447117","6:7447557","7:7112222","4:5557111","9:7557117","Ö:5075557","8:7557557","3:7117117","G:7445757","Ü:5055557","V:5555552","F:7446444","O:7555557","U:5555557","Ğ:2074577","Z:7112447","1:2622227","D:6555556","C:3444443","H:5557555","P:6556444","İ:2072227","Ş:7471722","0:7555557","2:7117447","R:6556655","K:5566655","A:2575555","N:5577755","T:7222222","I:7222227","B:6556556","M:5775555","Y:5552222","E:7446447","S:7447117","L:4444447","X:5522255"};
    static void Type(string str,Vector3 center,Vector3 across,float size,string col,int a=255){
        foreach(var pair in str.Select((v,i)=>(v,i))){
            string f=font.FirstOrDefault(t=>t[0]==pair.v);if(f==null)continue;
            for(int j=0;j<7;j++)for(int k=0;k<3;k++)if(((f[j+2]-48)&(4>>k))!=0){
                var p=center+across*((pair.i*4+k-str.Length*2+1)*size)+Vector3.up*((3-j)*size);
                Box(p.x,p.y,p.z,across.x==0?.012f:size*1.01f,size*1.01f,across.z==0?.012f:size*1.01f,col,a);
            }
        }
    }

    const string amber="ffae43", rust="963529",blue="395559",slate="1d2937";
    static void Solid(float x,float y,float z,float w,float h,float d){
        var b=root.gameObject.AddComponent<BoxCollider>();b.center=new Vector3(x,y,z);b.size=new Vector3(w,h,d);
    }

    static void Bunk(float x,float z,int index){
        string blanket=new[]{"465f5c","784b3d","4c5650","425564","786044"}[index];
        Box(x,.246f,z,1.31f,.411f,2.91f,edge);
        foreach(int s in new[]{-1,1}){
            for(int j=-1;j<=1;j++){
                Box(x+s*.656f,.24f,z+j*.93f,.064f,.324f,.874f,steel);
                Box(x+s*.699f,.286f,z+j*.93f,.042f,.063f,.267f,black);
            }
            foreach(int k in new[]{-1,1}){
                Box(x+s*.656f,1.311f,z+k*1.414f,.102f,2.59f,.128f,steel);
                for(int j=0;j<3;j++)Box(x+s*.656f,.4f+j*1.117f,z+k*1.414f,.129f,.11f,.16f,black);
            }
        }
        for(int level=0;level<2;level++){
            float y=.47f+level*1.12f;
            Box(x,y,z,1.398f,.139f,2.975f,black);
            Box(x,y+.079f,z,1.361f,.064f,2.933f,steel);
            Box(x,y+.194f,z,1.266f,.177f,2.632f,"bcb6a0",140);
            Box(x,y+.25f,z-.351f,1.29f,.148f,1.936f,blanket,140);
            Box(x,y+.35f,z+.94f,.863f,.162f,.516f,"d2c8aa",140,Quaternion.Euler(0,level*9-index*3,0));
            for(int i=0;i<7;i++){
                float at=z-1.244f+i*.252f;
                Box(x,y+.33f,at,1.247f,.036f+.03f*Mathf.Sin(i*2+index),.202f,blanket,140,Quaternion.Euler(0,Mathf.Sin(i*1.7f)*4,0));
            }
            Box(x,y+.346f,z+.548f,1.27f,.078f,.166f,"918c72",140);
            Box(x,y+.365f,z-1.015f,1.273f,.055f,.098f,rust,140);
            Box(x,y+.48f,z+1.383f,1.29f,.837f,.113f,blue);
            Box(x,y+.66f,z+1.309f,.899f,.191f,.061f,black);
            Box(x,y+.662f,z+1.264f,.731f,.085f,.049f,"ffc776",110);
            Box(x,y+.464f,z-1.443f,1.276f,.7f,.102f,edge);
            Box(x,y+.461f,z-1.512f,1.094f,.565f,.043f,blue);
            for(int j=0;j<5;j++)Box(x-.274f,y+.324f+.064f*j,z-1.548f,.331f,.042f,.036f,black);
            Type((index*2+level+1).ToString("00"),new Vector3(x+.236f,y+.451f,z-1.549f),Vector3.right,.044f,pale,125);
            Type((index*2+level+1).ToString("00"),new Vector3(x,y+.465f,z+1.46f),Vector3.left,.049f,pale,125);
        }
        foreach(int s in new[]{-1,1}){
            for(int j=0;j<2;j++)Box(x+s*.653f,2.12f+j*.22f,z+.43f,.069f,.068f,1.92f,steel);
            Box(x+s*.653f,2.002f,z-.54f,.066f,.71f,.071f,edge);
        }
        for(int j=0;j<2;j++)Box(x+.715f,1.184f,z-1.285f+j*.569f,.072f,2.175f,.074f,steel);
        for(int j=0;j<6;j++)Box(x+.737f,.33f+.334f*j,z-1,.083f,.061f,.54f,pale);
        if(index==2||index==4){
            for(int j=0;j<9;j++)Box(x-.684f+.027f*Mathf.Sin(j*1.8f),1.678f,z+.217f+j*.12f,.059f,1.409f+j*.017f,.129f,j%2==0?blue:edge,140);
        }
        Finish("Ranza "+(index+1));
    }
    static void Wall(Vector3 at,Vector3 along,float length,int count){
        var inside=Vector3.Cross(Vector3.up,along);
        void W(float u,float y,float a,float w,float h,float d,string c){
            var p=at+along*u+inside*a;
            Box(p.x,y,p.z,along.x==0?d:w,h,along.x==0?w:d,c);
        }
        float step=length/count;
        for(int k=0;k<count;k++){
            float m=(k+.5f)*step;
            W(m,1.75f,.022f,step,3.5f,.055f,black);
            W(m,1.57f,.061f,step-.042f,2.97f,.074f,blue);
            W(m,2.18f,.118f,step-.083f,1.74f,.074f,"acaa91");
            W(m,1.443f,.169f,step-.08f,.174f,.038f,rust);
            W(m,1.236f,.096f,step,.08f,.099f,black);
            W(m,.197f,.12f,step,.268f,.141f,edge);
            W(m,3.193f,.137f,step,.28f,.241f,edge);
            W(m,3.217f,.267f,step,.073f,.071f,steel);
            W(k*step+.042f,1.71f,.164f,.085f,3.38f,.105f,steel);
            foreach(int s in new[]{-1,1})for(int b=0;b<3;b++)W(m+s*(step/2-.142f),1.7f+b*.58f,.168f,.042f,.048f,.05f,black);
        }
    }
    static void Room(){
        Wall(new Vector3(4.25f,0,8.25f),Vector3.forward,7.5f,4);
        Wall(new Vector3(4.25f,0,15.75f),Vector3.right,1.75f,1);
        Wall(new Vector3(8,0,15.75f),Vector3.right,9.75f,5);
        Wall(new Vector3(17.75f,0,15.75f),Vector3.back,4.75f,3);
        Wall(new Vector3(17.75f,0,9),Vector3.back,4.75f,3);
        Wall(new Vector3(17.75f,0,4.25f),Vector3.left,11.5f,6);
        Wall(new Vector3(6.25f,0,4.25f),Vector3.forward,4,2);
        Wall(new Vector3(6.25f,0,8.25f),Vector3.left,2,1);
        Wall(new Vector3(6.25f,0,15.75f),Vector3.forward,2.5f,2);
        Wall(new Vector3(7.75f,0,18.25f),Vector3.back,2.5f,2);
        Box(7,3.25f,15.818f,2.53f,.52f,.281f,edge);
        Box(7,2.939f,15.664f,1.93f,.373f,.087f,black);
        Type("GÜVENLİK",new Vector3(7,2.944f,15.612f),Vector3.right,.031f,ice,110);
        Box(17.62f,3.038f,10,.296f,.946f,2.25f,black);
        Type("ARŞİV",new Vector3(17.463f,2.836f,10),Vector3.back,.052f,amber,110);
        foreach(int s in new[]{-1,1}){
            Box(17.55f,1.49f,10+s*1.054f,.4f,3.07f,.21f,edge);
            Box(17.334f,1.6f,10+s*1.054f,.043f,1.89f,.055f,amber,110);
            Box(7+1.051f*s,1.49f,15.73f,.22f,3.03f,.26f,steel);
            Box(7+s*.55f,3.26f,17,.122f,.11f,2.44f,ice,110);
        }
        Box(7,3.425f,17,1.61f,.11f,2.5f,edge);
        void Slab(float x,float z,float w,float d){
            Box(x,.004f,z,w,.02f,d,"485158",180);
            Box(x,3.462f,z,w,.11f,d,edge);
        }
        Slab(11,12,13.55f,7.54f);Slab(12,6.24f,11.55f,3.98f);Slab(7,17,1.5f,2.46f);
        foreach(float z in new[]{9.12f,10.88f}){
            Box(12,.019f,z,11.46f,.008f,.072f,"c0a462");
            for(int i=0;i<35;i++)Box(6.45f+i*.321f,.023f,z+.098f,.107f,.013f,.047f,black);
        }
        for(int j=0;j<3;j++)foreach(int s in new[]{-1,1})
            Box(16.7f-j*.354f,.028f,10+s*.162f,.078f,.014f,.398f,brass,255,Quaternion.Euler(0,-s*36,0));
        foreach(float z in new[]{5.48f,7.84f,10,12.17f,14.59f}){
            float x=z<8?12:11;
            float span=z<8?11.29f:13.27f;
            Box(x,3.32f,z,span,.23f,.177f,black);
            Box(x,3.174f,z,span,.076f,.267f,steel);
            foreach(int s in new[]{-1,1})Box(x,3.314f,z+s*.231f,span,.103f,.11f,s==1?rust:steel);
        }
        foreach(float x in new[]{8.18f,13.31f}){
            foreach(float z in new[]{5.93f,10,14.09f}){
                Box(x,3.115f,z,.852f,.249f,2.128f,black);
                Box(x,2.99f,z,.764f,.089f,1.966f,steel);
                for(int i=-1;i<=1;i++)Box(x+i*.211f,2.915f,z,.126f,.067f,1.829f,z==10?ice:"ffd496",z==10?90:110);
                for(int i=-2;i<=2;i++)Box(x,2.863f,z+i*.36f,.751f,.055f,.046f,edge);
            }
        }
        Box(10.62f,3.187f,10,2.34f,.337f,1.571f,black);
        foreach(int k in new[]{-1,1}){
            Box(10.62f,2.991f,10+k*.749f,2.42f,.111f,.093f,brass,200);
            Box(10.62f+1.149f*k,2.991f,10,.121f,.11f,1.5f,steel);
        }
        Finish("Koğuş • kabuk ve geçit");
        for(int j=0;j<16;j++)Box(9.608f+.135f*j,2.969f,10,.081f,.078f,1.375f,steel);
        Box(10.62f,2.923f,10,2.17f,.054f,.084f,edge);
    }
    static void Poster(){
        const float x=8.33f;
        Box(x,1.862f,4.511f,2.441f,2.756f,.144f,black);
        Box(x,1.862f,4.603f,2.319f,2.636f,.049f,pale);
        Box(x,1.862f,4.64f,2.244f,2.56f,.034f,"982b1e");
        for(int i=-4;i<=4;i++)Box(x+i*.105f,2.355f,4.667f,.066f,1.41f,.019f,"d74a27",255,Quaternion.Euler(0,0,-i*13));
        for(int i=-10;i<=10;i++)Box(x,2.348f+i*.053f,4.693f,Mathf.Sqrt(116-i*i)*.104f,.062f,.018f,"ffcb77",125);
        // Stepped industrial skyline and central beacon.
        for(int i=-8;i<=8;i++){
            float h=i==0?1.18f:i%3==0?.48f:.24f+.056f*(8-Mathf.Abs(i));
            Box(x+i*.126f,1.587f+h/2,4.723f,.132f,h,.021f,black);
        }
        Box(x,2.646f,4.756f,.315f,.216f,.041f,black);
        Box(x,2.689f,4.788f,.217f,.055f,.032f,red,110);
        Box(x,1.137f,4.717f,2.245f,.978f,.04f,"1e1b22");
        Type("SADAKAT",new Vector3(x,1.354f,4.75f),Vector3.left,.057f,"ffda95",125);
        Type("YAŞAMDIR",new Vector3(x,.914f,4.75f),Vector3.left,.049f,"ffe4ad",125);
        for(int s=-1;s<=1;s+=2){
            Box(x+s*.125f,2.263f,4.768f,.111f,.751f,.031f,black,255,Quaternion.Euler(0,0,s*9));
            Box(x+s*.483f,2.698f,4.784f,.638f,.055f,.024f,pale,110,Quaternion.Euler(0,0,s*6));
        }
        Finish("P1 • Sadakat");
    }
    static void Details(){
        foreach(float x in new[]{9.06f,9.84f,12.26f,13.04f,13.82f,14.6f}){
            Box(x,1.327f,15.23f,.759f,2.644f,.669f,edge);
            Box(x,1.354f,14.87f,.704f,2.466f,.083f,blue);
            for(int j=0;j<6;j++)Box(x,1.732f+j*.073f,14.814f,.46f,.038f,.039f,black);
            Box(x,2.314f,14.817f,.368f,.135f,.034f,pale);
            Box(x+.219f,1.24f,14.769f,.073f,.267f,.118f,black);
            Box(x+.218f,1.44f,14.777f,.06f,.062f,.042f,brass);
            Box(x,.439f,14.811f,.572f,.164f,.047f,edge);
            Solid(x,1.32f,15.203f,.759f,2.64f,.764f);
        }
        Box(13.817f,.551f,4.82f,2.74f,1.093f,.767f,edge);
        Box(13.817f,1.07f,4.82f,2.836f,.153f,.8f,pale);
        Solid(13.817f,.55f,4.82f,2.81f,1.12f,.81f);
        Box(13.47f,1.952f,4.534f,1.715f,1.451f,.18f,black);
        Box(13.47f,1.967f,4.643f,1.58f,1.298f,.05f,"859fa1",135);
        Box(13.47f,2.733f,4.753f,1.65f,.083f,.215f,ice,110);
        Box(13.45f,1.157f,4.856f,1.024f,.043f,.464f,steel);
        Box(13.45f,1.173f,4.856f,.831f,.039f,.364f,black);
        Box(13.45f,1.323f,4.595f,.083f,.33f,.088f,steel);
        Box(13.45f,1.474f,4.719f,.089f,.076f,.301f,steel);
        Box(14.851f,1.924f,4.633f,.987f,1.046f,.293f,slate);
        Box(14.851f,1.931f,4.802f,.859f,.892f,.052f,"163739",125);
        Type("NÖRA",new Vector3(14.851f,2.205f,4.839f),Vector3.left,.041f,"79f7cd",110);
        for(int j=0;j<6;j++)Box(14.929f,1.972f-j*.075f,4.854f,.537f-j%3*.109f,.023f,.028f,"73deb3",110);
        Box(14.56f,1.597f,4.89f,.332f,.332f,.027f,"ffe298",125,Quaternion.Euler(0,0,9));
        for(int j=0;j<4;j++)Box(14.56f,1.652f-j*.046f,4.91f,.218f,.012f,.018f,black,255,Quaternion.Euler(0,0,9));
        Finish("Dolaplar ve N7 • NÖRA");
        Box(6.419f,.847f,13.106f,.406f,.049f,.488f,"c1ac8a");
        Box(6.419f,.881f,13.106f,.418f,.023f,.492f,"ffeac7",125);
        Box(6.46f,.903f,13.212f,.112f,.012f,.191f,rust);
        for(int j=0;j<5;j++)Box(6.26f+.039f*j,.898f,13.109f,.019f,.011f,.334f,steel);
        Box(6.458f,.827f,13.689f,.178f,.14f,.565f,edge);
        Box(6.458f,1.093f,13.689f,.056f,.409f,.523f,"fce3bd",125);
        Box(6.499f,1.112f,13.69f,.034f,.342f,.457f,"7a99a2",125);
        for(int i=-1;i<=1;i++){
            float h=i==0?.193f:.098f;
            Box(6.53f,.946f+h*.5f,13.69f+i*.136f,.039f,h,.124f,i==0?rust:blue,125);
            Box(6.536f,.986f+h,13.69f+i*.136f,.037f,.105f,.085f,"efbc87",125);
            Box(6.562f,1.038f+h,13.69f+i*.136f,.031f,.042f,.1f,edge);
        }
        Finish("N2 • Deniz ve S2 aile fotoğrafı");
    }
    public static void Bake(){
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/ZeminKat.unity");
        var walk=Object.FindAnyObjectByType<GroundWalk>();
        var old=Object.FindAnyObjectByType<Dormitory>();
        if(old)Object.DestroyImmediate(old.gameObject);
        root=new GameObject("R05 • Personel koğuşu").transform;
        var room=root.gameObject.AddComponent<Dormitory>();
        walk.dorm=room;room.walk=walk;
        metal=Save(new Material(Shader.Find("Hegemony/Dorm")),"Koğuş.mat");
        Room();room.grate=Finish("T4 • Menfez").transform;
        Bunk(6,13,0);Bunk(11,13,1);Bunk(16,13,2);Bunk(11,6,3);Bunk(16,6,4);
        Poster();Details();
        room.panels=root.GetComponentsInChildren<MeshRenderer>();
        bool Within(Renderer r){
            var p=r.transform.position;
            return p.x>4&&p.x<18&&p.z>4&&p.z<16;
        }
        room.blocks=GameObject.Find("Donanım").GetComponentsInChildren<MeshRenderer>().Where(Within).ToArray();
        room.markers=GameObject.Find("İşaretler").GetComponentsInChildren<MeshRenderer>().Where(Within).ToArray();
        foreach(var r in room.blocks)r.enabled=false;
        foreach(var r in room.markers)r.enabled=false;
        foreach(var r in room.blocks){
            var c=r.GetComponent<BoxCollider>();
            if(c){c.size=new Vector3(1,2.61f/1.8f,1);c.center=Vector3.up*.225f;}
        }
        EditorUtility.SetDirty(walk);EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        StudioBuilder.Build();
    }
}


