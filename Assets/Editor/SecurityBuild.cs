using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.Rendering;
using System.IO;

public static class SecurityBuild {
    const string path="Assets/R3/";
    const string steel="45606a",pale="b8b6a7",edge="243c49",black="111e29",brass="e1a047",ice="aff5ff",red="ff2d19";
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
    static string[] font={"8:7557557","3:7117117","G:7445757","Ü:5055557","V:5555552","F:7446444","O:7555557","U:5555557","Ğ:2074577","Z:7112447","1:2622227","D:6555556","C:3444443","H:5557555","P:6556444","İ:2072227","Ş:7471722","0:7555557","2:7117447","R:6556655","K:5566655","A:2575555","N:5577755","T:7222222","I:7222227","B:6556556","M:5775555","Y:5552222","E:7446447","S:7447117","L:4444447","X:5522255"};
    static void Type(string str,Vector3 center,Vector3 across,float size,string col,int a=255){
        foreach(var pair in str.Select((v,i)=>(v,i))){
            string f=font.FirstOrDefault(t=>t[0]==pair.v);if(f==null)continue;
            for(int j=0;j<7;j++)for(int k=0;k<3;k++)if(((f[j+2]-48)&(4>>k))!=0){
                var p=center+across*((pair.i*4+k-str.Length*2+1)*size)+Vector3.up*((3-j)*size);
                Box(p.x,p.y,p.z,across.x==0?.012f:size*1.01f,size*1.01f,across.z==0?.012f:size*1.01f,col,a);
            }
        }
    }

    const string amber="ffae43", rust="95352b",blue="215062",slate="1d2937";
    static void Solid(float x,float y,float z,float w,float h,float d){
        var b=root.gameObject.AddComponent<BoxCollider>();b.center=new Vector3(x,y,z);b.size=new Vector3(w,h,d);
    }
    // Wall coordinates advance to the viewer's right on every side.
    static void Wall(Vector3 origin,Vector3 right,int count,float length,int side){
        Vector3 inside=Vector3.Cross(Vector3.up,right);
        void W(float u,float y,float depth,float w,float h,float d,string col,int tag=255){
            var p=origin+right*u+inside*depth;
            Box(p.x,y,p.z,right.x==0?d:w,h,right.x==0?w:d,col,tag);
        }
        float step=length/count;
        for(int j=0;j<count;j++){
            float u=step*(j+.5f);
            W(u,2,.025f,step,4,.06f,black);
            W(u,1.88f,.08f,step-.055f,3.42f,.095f,blue);
            W(u,2.36f,.137f,step-.142f,1.86f,.065f,pale);
            W(u,1.48f,.18f,step-.15f,.155f,.041f,rust);
            W(u,1.31f,.16f,step-.1f,.063f,.055f,black);
            W(u,.64f,.145f,step-.18f,.84f,.045f,edge);
            W(u,.145f,.14f,step,.26f,.18f,black);
            W(u,3.66f,.17f,step,.43f,.27f,edge);
            for(int k=0;k<3;k++)W(u,3.53f+k*.108f,.32f,step,.06f,.09f,k==1?rust:steel);
            foreach(int sign in new[]{-1,1}){
                W(u+sign*(step*.5f-.037f),1.9f,.151f,.075f,3.8f,.22f,steel);
                for(int a=0;a<4;a++)W(u+sign*(step*.5f-.176f),1.71f+.46f*a,.18f,.048f,.063f,.04f,black);
            }
            if((j+side)%3==0&&step>1.3f){
                W(u,2.57f,.2f,.98f,.72f,.12f,edge);
                for(int k=0;k<8;k++)W(u,2.3f+k*.075f,.27f,.86f,.042f,.048f,black);
            }
        }
    }
    static void Shell(){
        Box(8,.002f,23,11.52f,.024f,9.53f,"46515a",180);
        for(int i=0;i<2;i++){
            Box(8,.018f,22+i*2,11.45f,.006f,.072f,"b5a175");
            Box(7+(i==0?-1:1),.02f,20.18f,.068f,.008f,3.62f,"b5a175");
        }
        for(int j=0;j<3;j++)foreach(int s in new[]{-1,1})
            Box(7+s*.18f,.032f,19.55f+j*.36f,.46f,.009f,.089f,brass,255,Quaternion.Euler(0,-s*34,0));
        for(int j=0;j<12;j++)Box(8,.026f,24.41f+j*.039f,9,.015f,.022f,black);
        Wall(new Vector3(2.25f,0,27.75f),Vector3.right,6,11.5f,2);
        Wall(new Vector3(13.75f,0,18.25f),Vector3.left,3,5.75f,0);
        Wall(new Vector3(6,0,18.25f),Vector3.left,2,3.75f,1);
        Wall(new Vector3(2.25f,0,18.25f),Vector3.forward,2,3.75f,1);
        Wall(new Vector3(2.25f,0,24),Vector3.forward,2,3.75f,2);
        // transoms and ribs around the two passages
        Box(7,3.5f,18.33f,2.3f,1,.22f,edge);
        Box(7,3.26f,18.49f,2.03f,.41f,.12f,black);
        Type("KOĞUŞ",new Vector3(7,3.25f,18.56f),Vector3.left,.041f,amber,110);
        Box(7,2.995f,18.51f,1.57f,.068f,.16f,amber,110);
        Box(2.34f,3.5f,23,.27f,1,2.4f,steel);
        foreach(int k in new[]{-1,1}){
            Box(7+k*1.073f,1.51f,18.43f,.22f,3.02f,.33f,steel);
            Box(7+k*1.063f,1.83f,18.61f,.079f,1.74f,.048f,amber,110);
            Box(2.46f,1.5f,23+k*1.07f,.32f,3,.2f,edge);
            Box(2.64f,1.59f,23+k*1.07f,.05f,2.86f,.12f,brass,200);
        }
        for(int i=0;i<9;i++)Box(2.65f+(i%4)*.24f,.05f+i*.006f,22.2f+i*.19f,.2f+.08f*(i%3),.052f,.105f,i%3==0?rust:steel,255,Quaternion.Euler(0,31*i,0));
        Finish("Duvar ve döşeme");
        Box(8,3.96f,23,11.58f,.095f,9.55f,black);
        for(int j=0;j<6;j++)for(int k=0;k<5;k++){
            float x=3.21f+j*1.916f,z=19.21f+k*1.9f;
            Box(x,3.867f,z,1.87f,.11f,1.85f,steel);
            Box(x,3.796f,z,1.64f,.044f,1.59f,edge);
            if(j%2==0)for(int b=-4;b<=4;b++)Box(x,3.759f,z+b*.116f,.71f,.04f,.072f,black);
        }
        for(int i=0;i<3;i++)foreach(float z in new[]{20.6f,25.4f}){
            float x=4+i*4;
            Box(x,3.71f,z,2.88f,.31f,1.13f,black);
            Box(x,3.54f,z,2.69f,.12f,.94f,steel);
            for(int k=-1;k<=1;k++){
                Box(x,3.448f,z+k*.272f,2.46f,.076f,.206f,ice,i==0&&z<22?100:110);
                for(int l=-2;l<=2;l++)Box(x+l*.48f,3.389f,z+k*.272f,.046f,.062f,.23f,edge);
            }
        }
        foreach(float z in new[]{18.72f,22.96f,27.1f}){
            Box(8,3.68f,z,11.6f,.33f,.32f,edge);
            Box(8,3.48f,z,11.6f,.09f,.39f,black);
            Box(8,3.419f,z,11.6f,.052f,.092f,steel);
        }
        Finish("Tavan");
    }
    static void Window(){
        // Window sill, upper lintel and sides stay on the lobby side.
        Box(13.69f,3.52f,23,.165f,1.03f,9.6f,edge);
        Box(13.69f,.51f,24.5f,.19f,1.025f,5.12f,blue);
        foreach(float z in new[]{18.61f,21.5f,27.4f})Box(13.66f,1.78f,z,.209f,3.54f,z==21.5f?1.02f:.83f,steel);
        foreach(float y in new[]{1,3}){
            Box(13.55f,y,24.5f,.355f,.172f,5.16f,black);
            Box(13.368f,y,24.5f,.031f,.085f,5.08f,pale);
        }
        foreach(float z in new[]{22.05f,25.52f,26.95f})Box(13.58f,2,z,.268f,2.18f,.108f,edge);
        for(int i=0;i<5;i++){
            Box(13.554f,.55f,22.5f+i,.108f,.623f,.94f,edge);
            for(int k=0;k<4;k++)Box(13.481f,.42f+k*.089f,22.5f+i,.059f,.044f,.66f,black);
        }
        Box(13.52f,3.37f,24.5f,.27f,.43f,4.96f,black);
        Type("KAT AMİRİ",new Vector3(13.376f,3.37f,24.5f),Vector3.back,.047f,pale,110);
        Box(13.52f,3.33f,20,.36f,.47f,2.36f,black);
        Box(13.335f,3.29f,20,.051f,.111f,1.26f,red,95);
        foreach(float z in new[]{18.92f,21.08f})Box(13.46f,1.59f,z,.33f,3.18f,.18f,black);
        Box(13.409f,1.46f,21.52f,.33f,.73f,.42f,black);
        Box(13.211f,1.59f,21.52f,.105f,.23f,.31f,red,95);
        for(int i=0;i<3;i++)Box(13.206f,1.427f-i*.068f,21.52f,.101f,.045f,.26f,steel);
        Finish("Amir penceresi");
        foreach(int s in new[]{-1,1}){
            Box(13.697f,1.5f,20+s*.5f,.13f,2.99f,.983f,edge);
            Box(13.607f,1.58f,20+s*.52f,.066f,2.53f,.84f,steel);
            Box(13.55f,1.76f,20+s*.52f,.058f,1.63f,.7f,slate);
            Box(13.513f,1.52f,20+s*.52f,.029f,.18f,.714f,rust);
            Box(13.508f,.52f,20+s*.52f,.063f,.213f,.71f,brass,200);
            Box(13.502f,1.8f,20+s*.14f,.041f,.89f,.054f,red,110);
        }
    }
    static void Console(){
        // Camera wall. Screens share one material and channel IDs.
        Box(8.25f,2.19f,27.32f,6.03f,3.11f,.36f,black);
        for(int k=0;k<6;k++){
            float x=6.45f+(k%3)*1.8f,y=k<3?2.72f:1.62f;
            Box(x,y,27.093f,1.765f,1.078f,.27f,steel);
            Box(x,y,26.943f,1.671f,1.012f,.139f,slate);
            Box(x,y+.036f,26.862f,1.514f,.84f,.036f,black,k+1);
            for(int j=0;j<8;j++)Box(x-.69f+j*.075f,y-.445f,26.85f,.055f,.045f,.039f,j==1?amber:steel,j==1?110:255);
            Box(x+.65f,y-.439f,26.844f,.14f,.043f,.046f,k==2?red:ice,110);
            if(k==2)Type("SİNYAL YOK",new Vector3(x,y+.034f,26.83f),Vector3.right,.018f,amber,110);
        }
        Box(8.25f,3.426f,26.98f,5.65f,.29f,.24f,edge);
        Type("FENER   GÜVENLİK",new Vector3(8.25f,3.419f,26.85f),Vector3.right,.031f,pale,110);
        foreach(float x in new[]{5.35f,11.15f}){
            Box(x,1.87f,27,.315f,3.46f,.47f,edge);
            for(int b=0;b<19;b++)Box(x,1.04f+b*.124f,26.74f,.205f,.078f,.118f,b%5==0?amber:black,b%5==0?110:255);
        }
        Finish("Gözetim duvarı");
        Solid(8.25f,1.75f,27.27f,6.04f,3.5f,1.05f);
        Solid(8.14f,.54f,25.36f,4.99f,1.08f,1.14f);
        Solid(5.68f,.54f,25.67f,1.04f,1.08f,2.84f);
        Box(5.68f,.5f,25.67f,1,1,2.78f,blue);
        Box(5.68f,1.036f,25.67f,1.09f,.159f,2.92f,black);
        Box(5.68f,.57f,24.241f,.7f,.68f,.07f,steel);
        for(int k=0;k<9;k++)Box(5.68f,.31f+.066f*k,24.19f,.57f,.033f,.045f,black);
        Box(8.34f,.5f,25.36f,4.51f,1,1,edge);
        Box(8.34f,1.025f,25.36f,4.66f,.185f,1.22f,black);
        Box(8.34f,1.139f,25.36f,4.56f,.052f,1.18f,steel);
        for(int j=0;j<5;j++){
            float x=6.59f+.873f*j;
            Box(x,.53f,24.84f,.823f,.75f,.132f,steel);
            Box(x,.527f,24.76f,.701f,.588f,.055f,edge);
            Box(x,.76f,24.722f,.33f,.056f,.045f,black);
            for(int k=-2;k<=2;k++)Box(x+.102f*k,.464f,24.722f,.065f,.265f,.031f,black);
            Box(x,.991f,24.712f,.79f,.037f,.045f,j==2?amber:rust,j==2?110:255);
        }
        for(int j=-1;j<=1;j++){
            float x=8.326f+1.31f*j;
            Box(x,1.415f,25.6f,.235f,.54f,.173f,black);
            Box(x,1.655f,25.51f,1.192f,.766f,.265f,edge);
            Box(x,1.655f,25.352f,1.119f,.706f,.077f,black);
            Box(x,1.704f,25.295f,1.002f,.524f,.052f,black,j==0?7:j==1?5:4);
            for(int a=0;a<7;a++)Box(x-.439f+a*.101f,1.364f,25.29f,.07f,.041f,.075f,a%3==0?amber:steel,a%3==0?110:255);
            Box(x,1.206f,25.013f,1.054f,.096f,.452f,black);
            for(int row=0;row<4;row++)for(int col=0;col<13;col++){
                bool lit=col>=11&&row%2==0;
                Box(x-.449f+.075f*col,1.278f,24.87f+row*.093f,.061f,.053f,.067f,lit?amber:col%3==0?steel:edge,lit?110:255);
            }
        }
        Box(8.33f,.52f,24.685f,.71f,.46f,.066f,black);
        Type("08",new Vector3(8.33f,.526f,24.642f),Vector3.right,.044f,amber,110);
        for(int i=-1;i<=1;i++)Box(8.33f+.063f*i,.321f,24.643f,.034f,.019f,.014f,amber,110);
        Finish("L konsol • N8");
    }
    static void Props(){
        foreach(float x in new[]{3.12f,4.13f,5.14f,12.14f,13.03f}){
            Box(x,1.34f,19,.891f,2.68f,.826f,edge);
            Box(x,1.4f,19.437f,.789f,2.41f,.082f,blue);
            Box(x,2.222f,19.501f,.427f,.156f,.052f,pale);
            for(int i=0;i<5;i++)Box(x,1.66f+i*.081f,19.495f,.488f,.044f,.074f,black);
            Box(x-.258f,1.234f,19.543f,.064f,.303f,.105f,steel);
            Box(x-.246f,1.49f,19.534f,.069f,.054f,.055f,rust);
            Box(x,.32f,19.5f,.633f,.144f,.044f,black);
            Solid(x,1.34f,19,.89f,2.68f,.91f);
        }
        for(int j=0;j<3;j++){
            float x=8.837f+j*1.028f;
            Box(x,.34f,19.088f,.16f,.69f,.48f,steel);
            Box(x,.584f,19.175f,.969f,.174f,.874f,black);
            Box(x,1,18.812f,.982f,.89f,.161f,rust);
            Box(x,1.013f,18.939f,.854f,.683f,.111f,slate);
        }
        Solid(9.88f,.635f,19.106f,3,1.27f,.918f);
        Type("03",new Vector3(9.945f,2.463f,18.59f),Vector3.left,.162f,edge);
        Box(4.11f,1.84f,27.24f,1.62f,3.42f,.67f,edge);
        for(int k=0;k<13;k++){
            Box(4.11f,.371f+.24f*k,26.873f,1.45f,.21f,.1f,black);
            for(int j=0;j<9;j++)Box(3.557f+.138f*j,.37f+.24f*k,26.805f,.072f,.081f,.05f,j%4==0?amber:steel,j%4==0?110:255);
        }
        Solid(4.11f,1.84f,27.24f,1.62f,3.42f,.72f);
        Type("03",new Vector3(12.457f,2.378f,27.417f),Vector3.right,.127f,edge);
        // Chair on its side, five-spoke base and loose files off the main route.
        var q=Quaternion.Euler(0,32,90);
        void Chair(float x,float y,float z,float w,float h,float d,string tint){
            var p=new Vector3(10.974f,.466f,21.589f)+q*new Vector3(x,y,z);
            Box(p.x,p.y,p.z,w,h,d,tint,255,q);
        }
        Chair(0,0,0,.86f,.178f,.738f,slate);Chair(0,.477f,.313f,.824f,.853f,.173f,edge);
        Chair(0,.52f,.2f,.721f,.701f,.144f,rust);Chair(0,-.31f,0,.114f,.54f,.114f,steel);
        for(int i=0;i<5;i++){
            var a=q*Quaternion.Euler(0,i*72,0);
            var p=new Vector3(10.974f,.466f,21.589f)+q*Vector3.down*.567f+a*Vector3.forward*.215f;
            Box(p.x,p.y,p.z,.075f,.08f,.446f,black,255,a);
        }
        for(int k=0;k<6;k++)Box(9.51f+.396f*k,.038f+k*.003f,21.271f+.238f*(k%3),.23f,.006f,.348f,pale,255,Quaternion.Euler(0,47*k,0));
        // Ceiling-mounted camera aimed toward the breach
        Box(12.66f,3.458f,26,.117f,.714f,.118f,steel);
        Box(12.66f,3.086f,26,.42f,.362f,.714f,edge,255,Quaternion.Euler(14,66,0));
        Box(12.33f,2.993f,25.85f,.245f,.187f,.176f,black,255,Quaternion.Euler(14,66,0));
        Box(12.243f,3.036f,25.74f,.047f,.042f,.052f,red,95);
        Finish("Dolaplar • bekleme • kamera");
    }
    public static void Bake(){
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/ZeminKat.unity");
        var walk=Object.FindAnyObjectByType<GroundWalk>();
        var old=Object.FindAnyObjectByType<SecurityLobby>();
        if(old){
            if(old.officeSkin)Object.DestroyImmediate(old.officeSkin.gameObject);
            Object.DestroyImmediate(old.gameObject);
        }
        root=new GameObject("R03 • Güvenlik lobisi").transform;
        var lobby=root.gameObject.AddComponent<SecurityLobby>();
        lobby.walk=walk;walk.lobby=lobby;
        var mat=new Material(Shader.Find("Hegemony/Security"));
        mat.SetTexture("_Outside",AssetDatabase.LoadAssetAtPath<Texture2D>(path+"Meydan.png"));
        mat.SetTexture("_Hall",AssetDatabase.LoadAssetAtPath<Texture2D>(path+"Karantina.png"));
        metal=Save(mat,"Güvenlik.mat");
        Shell();Console();Props();Window();
        lobby.office=walk.doors.First(b=>b.name=="Arıza").transform;
        lobby.officeSkin=Finish("Ofis • arıza");
        lobby.officeSkin.transform.SetParent(lobby.office,true);
        lobby.panels=root.GetComponentsInChildren<MeshRenderer>();
        var markers=GameObject.Find("İşaretler").GetComponentsInChildren<MeshRenderer>();
        lobby.record=markers.First(r=>Vector3.Distance(r.transform.position,new Vector3(11,1.43f,27))<.1f);
        lobby.spawn=walk.markers.First(t=>Vector3.Distance(t.position,new Vector3(4,.475f,23))<.1f).GetComponent<Renderer>();
        var glass=Object.FindObjectsByType<BoxCollider>().First(b=>b.name=="Cam");
        lobby.glass=glass.GetComponent<Renderer>();
        lobby.glass.sharedMaterial=Save(new Material(Shader.Find("Hegemony/SecurityGlass")),"Cam.mat");
        EditorUtility.SetDirty(walk);EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        StudioBuilder.Build();
    }
}



