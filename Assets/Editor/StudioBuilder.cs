using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.Collections.Generic;
using System.IO;
using Hegemony.Port;

public static class StudioBuilder{
    const string Map="Assets/Scenes/ZeminKat.unity", Combat="Assets/Scenes/KoridorTam.unity";
    [System.Serializable] public class Block{public string group,c,kind,name;public float x,y,z,w,h,d,angle;public bool solid;}
    [System.Serializable] public class Label{public string name;public float x,z;}
    [System.Serializable] public class Layout{public Block[] blocks;public Label[] labels;}
    [MenuItem("Hegemony/01  Zemin kat")]
    static void Ground(){if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(Map);}
    [MenuItem("Hegemony/02  Çatışma koridoru")]
    static void Trial(){if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(Combat);}
    public static void Setup(){
        if(!File.Exists(Combat))PortBuilder.Create();
        var scene=EditorSceneManager.OpenScene(Combat);
        if(!Object.FindFirstObjectByType<StudioRoute>())new GameObject("Sahne geçişi",typeof(StudioRoute));
        EditorSceneManager.SaveScene(scene,Combat);
        if(!File.Exists(Map))CreateMap();
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Map,true),new EditorBuildSettingsScene(Combat,true)};
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(Map);
        Build();
    }
    static void CreateMap(){
        var data=JsonUtility.FromJson<Layout>(File.ReadAllText("Assets/Editor/Zemin.json"));
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var groups=new Dictionary<string,Transform>();
        var mats=new Dictionary<string,Material>();
        var roofs=new List<Renderer>();var doors=new List<BoxCollider>();
        var marks=new List<Transform>();var rooms=new List<Transform>();
        var hero=new GameObject("Oyuncu",typeof(CharacterController));
        hero.transform.position=new Vector3(-4,1,-21);
        var walk=hero.AddComponent<GroundWalk>();
        hero.AddComponent<StudioRoute>().ground=true;
        var cam=new GameObject("Göz",typeof(Camera),typeof(AudioListener));cam.tag="MainCamera";
        cam.transform.SetParent(hero.transform,false);cam.transform.localPosition=Vector3.up*.77f;
        walk.eye=cam.GetComponent<Camera>();
        walk.player=hero.AddComponent<PortPlayer>();walk.player.cam=walk.eye;walk.player.enabled=false;
        var plan=new GameObject("Kuşbakışı",typeof(Camera));
        plan.transform.position=new Vector3(4,100,40);plan.transform.rotation=Quaternion.Euler(90,0,0);
        walk.plan=plan.GetComponent<Camera>();walk.plan.orthographic=true;walk.plan.orthographicSize=68;walk.plan.enabled=false;
        foreach(var eye in new[]{walk.eye,walk.plan}){
            eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=new Color(.08f,.11f,.15f);eye.nearClipPlane=.04f;
        }
        if(!AssetDatabase.IsValidFolder("Assets/Bloklar"))AssetDatabase.CreateFolder("Assets","Bloklar");
        var shader=Shader.Find("Hegemony/Blok");
        foreach(var b in data.blocks){
            if(!groups.ContainsKey(b.group))groups[b.group]=new GameObject(b.group).transform;
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name=!string.IsNullOrEmpty(b.name)?b.name:b.kind=="roof"?"Tavan":b.c=="444b54"?"Zemin":"Blok";
            var t=go.transform;t.SetParent(groups[b.group]);t.position=new Vector3(b.x,b.y,b.z);
            t.localScale=new Vector3(b.w,b.h,b.d);t.rotation=Quaternion.Euler(b.angle,0,0);
            if(!mats.ContainsKey(b.c)){
                var m=new Material(shader);ColorUtility.TryParseHtmlString("#"+b.c,out var color);m.SetColor("_Tint",color);
                AssetDatabase.CreateAsset(m,"Assets/Bloklar/B"+b.c+".mat");mats.Add(b.c,m);
            }
            var r=go.GetComponent<Renderer>();r.sharedMaterial=mats[b.c];
            if(!b.solid)Object.DestroyImmediate(go.GetComponent<BoxCollider>());
            if(b.kind=="roof")roofs.Add(r);
            if(b.kind=="door")doors.Add(go.GetComponent<BoxCollider>());
            if(b.kind=="bridge")walk.bridge=t;
            if(b.kind=="enemy")marks.Add(t);
            if(b.name=="Mühür")walk.seal=t;
        }
        foreach(var l in data.labels){
            var label=new GameObject(l.name).transform;label.SetParent(plan.transform);
            label.position=new Vector3(l.x,16,l.z);rooms.Add(label);
        }
        walk.rooms=rooms.ToArray();walk.markers=marks.ToArray();walk.roofs=roofs.ToArray();walk.doors=doors.ToArray();
        EditorSceneManager.SaveScene(scene,Map);
    }
    [MenuItem("Hegemony/03  Çalışma sürümünü derle")]
    public static void Build(){
        var report=BuildPipeline.BuildPlayer(new[]{Map,Combat},"../Calisma/InfectedHegemony.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Build failed");
    }
    // Dağıtım sürümü: yalnız oyun sahnesi, masaüstünde klasör ve ReadMe içeren zip.
    const string Final="Group7_Infected_Hegemony_Final_Build_2026-12-30",Flag="../_masaustu_derle.txt",Result="../_oyun_derleme_sonucu.txt";
    [MenuItem("Hegemony/04  Oyun sürümünü çıkar (zip)")]
    public static void Release(){
        File.WriteAllText(Result,"DERLENIYOR "+System.DateTime.Now);
        try{
            string desk=System.Environment.GetFolderPath(System.Environment.SpecialFolder.DesktopDirectory),Out=Path.Combine(desk,Final);
            Directory.CreateDirectory(Out);
            var report=BuildPipeline.BuildPlayer(new[]{Map},Out+"/InfectedHegemony.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
            var log=new System.Text.StringBuilder();
            foreach(var step in report.steps)foreach(var m in step.messages)
                if(m.type==LogType.Error || m.type==LogType.Exception)log.AppendLine(m.content);
            if(report.summary.result!=BuildResult.Succeeded){File.WriteAllText(Result,"HATA "+report.summary.result+"\n"+log);return;}
            File.Copy("ReadMe.txt",Path.Combine(Out,"ReadMe.txt"),true);
            string zip=Path.Combine(desk,Final+".zip");
            if(File.Exists(zip))File.Delete(zip);
            // Windows'un kendi tar aracı zip yazar. Bulunamazsa klasör yine hazırdır.
            string packed="zip yok";
            try{
                var tar=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("tar.exe","-a -c -f "+Final+".zip --exclude=*DoNotShip* --exclude=*BackUpThisFolder* "+Final){WorkingDirectory=desk,
                    UseShellExecute=false,CreateNoWindow=true});
                tar.WaitForExit(240000);
                packed=File.Exists(zip)?"zip hazir":"zip olmadi "+tar.ExitCode;
            }catch(System.Exception e){packed="zip olmadi "+e.Message;}
            File.WriteAllText(Result,"TAMAM "+System.DateTime.Now+"\nboyut "+report.summary.totalSize+"\nuyari "+report.summary.totalWarnings+"\n"+packed+"\n"+Out);
        }catch(System.Exception e){File.WriteAllText(Result,"HATA "+e);}
    }
    // UnityDeneme klasöründe _masaustu_derle.txt varsa bir kez derler, dosyanın adını değiştirir.
    [InitializeOnLoadMethod]
    static void Watch(){EditorApplication.update-=Order;EditorApplication.update+=Order;}
    static double nextLook;
    static void Order(){
        if(EditorApplication.timeSinceStartup<nextLook)return;
        nextLook=EditorApplication.timeSinceStartup+3;
        if(!File.Exists(Flag) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer)return;
        string done=Flag+".yapildi";
        if(File.Exists(done))File.Delete(done);
        File.Move(Flag,done);
        EditorApplication.delayCall+=Release;
    }
}
