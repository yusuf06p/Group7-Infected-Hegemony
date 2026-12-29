using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;

class PixelImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith("Assets/")) return;
        var importer=(TextureImporter)assetImporter;
        importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.npotScale=TextureImporterNPOTScale.None;
        bool atriumFloor=assetPath=="Assets/Resources/R8M09E.png";
        importer.filterMode=atriumFloor?FilterMode.Trilinear:FilterMode.Point;
        importer.wrapMode=atriumFloor?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
        if(atriumFloor)importer.anisoLevel=8;
        importer.maxTextureSize=4096;
        importer.mipmapEnabled=atriumFloor;
        importer.isReadable=assetPath.Contains("Guard_")||assetPath.Contains("Alien_");
        importer.sRGBTexture=!assetPath.Contains("Height");
    }
}

public static class DeckBuilder
{
    const string ScenePath="Assets/Scenes/Koridor.unity";
    static Vector3 Read3(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    static Vector3 Flip(Vector3 p)=>new Vector3(p.x,p.y,-p.z);
    class Group
    {
        public List<Vector3> vertices=new(), normals=new(), local=new(), localNormals=new();
        public List<Color32> colors=new();
        public List<Vector2> uv=new();
        public List<int> indices=new();
        public void Append(BinaryReader r)
        {
            int count=r.ReadInt32(), indexCount=r.ReadInt32(),offset=vertices.Count;
            var matrix=new Matrix4x4(Read3(r),Read3(r),Read3(r),Read3(r));
            matrix.m33=1;
            var normalMatrix=matrix.inverse.transpose;
            for(int i=0;i<count;i++){
                var p=Read3(r);local.Add(p);vertices.Add(Flip(matrix.MultiplyPoint3x4(p)));
            }
            for(int i=0;i<count;i++){
                var n=Read3(r);localNormals.Add(n);normals.Add(Flip(normalMatrix.MultiplyVector(n)).normalized);
            }
            for(int i=0;i<count;i++) colors.Add(new Color(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle()));
            for(int i=0;i<count;i++) uv.Add(new Vector2(r.ReadSingle(),1-r.ReadSingle()));
            for(int i=0;i<(indexCount==0?count:indexCount);i++)indices.Add(offset+(indexCount==0?i:r.ReadInt32()));
        }
        public void Save(int kind,Transform parent,Shader shader)
        {
            string name=new[]{"Donanım","Tavan ve kanallar","Döşeme","Panel A","Panel B","Panel C"}[kind];
            var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetColors(colors);
            mesh.SetUVs(0,uv);mesh.SetUVs(1,local);mesh.SetUVs(2,localNormals);
            mesh.SetTriangles(indices,0);
            string path="Assets/Deck/Module"+kind;
            AssetDatabase.CreateAsset(mesh,path+".asset");
            var mat=new Material(shader);
            mat.SetFloat("_Kind",kind);
            if(kind>=2) mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Deck/"+(kind==2?"Floor":"Height"+kind)+".png");
            AssetDatabase.CreateAsset(mat,path+".mat");
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(parent);
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial=mat;
            Debug.Log(name+" : "+vertices.Count);
        }
    }
    [MenuItem("Hegemony/Koridoru yeniden kur")]
    public static void Create()
    {
        var shader=Shader.Find("Hegemony/Servis");

        if(ShaderUtil.ShaderHasError(shader)) throw new Exception("Servis shader derleme hatası");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var root=new GameObject("Servis koridoru");
        var groups=new Dictionary<int,Group>();
        using(var r=new BinaryReader(File.OpenRead("Assets/Editor/Deck.bytes"))){
            while(r.BaseStream.Position<r.BaseStream.Length){
                int kind=r.ReadInt32();
                if(!groups.ContainsKey(kind))groups[kind]=new Group();
                groups[kind].Append(r);
            }
        }
        foreach(var item in groups)item.Value.Save(item.Key,root.transform,shader);
        var door=new Material(shader); door.SetFloat("_Kind",-1); AssetDatabase.CreateAsset(door,"Assets/Deck/Door.mat");
        foreach(int z in new[]{0,32}){
            var cap=GameObject.CreatePrimitive(PrimitiveType.Cube);
            cap.name="Basınç kapısı";cap.transform.SetParent(root.transform);
            cap.transform.position=new Vector3(0,2,z);cap.transform.localScale=new Vector3(4.6f,4,.3f);
            cap.GetComponent<MeshRenderer>().sharedMaterial=door;
        }
        foreach(int side in new[]{-1,1}){
            var wall=root.AddComponent<BoxCollider>();wall.center=new Vector3(side*2.1f,2,16);wall.size=new Vector3(.5f,4,32);
        }
        var floor=root.AddComponent<BoxCollider>();floor.center=new Vector3(0,-.1f,16);floor.size=new Vector3(5,.2f,32);
        var player=new GameObject("Oyuncu",typeof(CharacterController));
        player.transform.position=new Vector3(0,0,1.5f);
        var cc=player.GetComponent<CharacterController>();
        cc.radius=.32f;cc.height=1.8f;cc.center=Vector3.up*.9f;cc.skinWidth=.025f;
        var cam=new GameObject("Kamera",typeof(Camera),typeof(AudioListener),typeof(DeckOverlay));
        cam.tag="MainCamera";cam.transform.SetParent(player.transform,false);cam.transform.localPosition=Vector3.up*1.62f;
        var eye=cam.GetComponent<Camera>();eye.fieldOfView=72;eye.nearClipPlane=.04f;
        eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=new Color(.015f,.025f,.04f);
        player.AddComponent<CorridorTrial>();
        player.AddComponent<PlasmaGun>();
        Enemy("Guard",new Vector3(.65f,0,10));
        Enemy("Alien",new Vector3(-.65f,0,20.5f));
        EditorSceneManager.SaveScene(scene,ScenePath);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;
        AssetDatabase.SaveAssets();
    }
    static void Enemy(string id,Vector3 at){
        var go=new GameObject(id,typeof(SpriteRenderer),typeof(EnemyView));
        go.transform.position=at;
        go.GetComponent<EnemyView>().actor=id;
    }
    public static void Make(){Create(); Build();} public static void Build(){
        var report=BuildPipeline.BuildPlayer(new[]{ScenePath},"../Windows/InfectedHegemony.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception(report.summary.result.ToString());
    }
}




