// Hegemony menüsü: Godot'tan birebir aktarılan oyuncu/silah/düşman sistemini Codex'in koridor
// sahnesine yerleştirip ayrı bir sahne olarak kaydeder. Codex'in Koridor.unity sahnesine dokunmaz.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using Hegemony.Port;

public static class PortBuilder
{
    const string Source = "Assets/Scenes/Koridor.unity";
    const string Target = "Assets/Scenes/KoridorTam.unity";

    static Material Mat(string name, string shader)
    {
        string path = "Assets/Resources/Port/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        var sh = Shader.Find(shader);
        if (sh == null) throw new Exception("Gölgelendirici bulunamadı: " + shader);
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
        else m.shader = sh;
        EditorUtility.SetDirty(m);
        return m;
    }

    [MenuItem("Hegemony/Tam aktarım sahnesini kur")]
    public static void Create()
    {
        AssetDatabase.Refresh();
        Mat("PortSprite", "Hegemony/PortSprite");
        Mat("PortDecal", "Hegemony/PortDecal");
        Mat("PortSpread", "Hegemony/PortSpread");
        Mat("HudDraw", "Hegemony/HudDraw");       // kask HUD'u (HelmetHud)
        Mat("HudHelmet", "Hegemony/HudHelmet");
        AssetDatabase.SaveAssets();

        var scene = EditorSceneManager.OpenScene(Source, OpenSceneMode.Single);
        Color background = new Color(.015f, .025f, .04f);
        foreach (var go in scene.GetRootGameObjects())
        {
            if (go.name == "Oyuncu")
            {
                var c = go.GetComponentInChildren<Camera>();
                if (c != null) background = c.backgroundColor;
                UnityEngine.Object.DestroyImmediate(go);
            }
            else if (go.name == "Guard" || go.name == "Alien") UnityEngine.Object.DestroyImmediate(go);
        }

        var data = PortData.Root;
        var player = new GameObject("Oyuncu (aktarım)", typeof(CharacterController));
        player.transform.position = new Vector3(0f, 1f, 1.5f);
        var cam = new GameObject("Camera3D", typeof(Camera), typeof(AudioListener));
        cam.tag = "MainCamera";
        cam.transform.SetParent(player.transform, false);
        var eye = cam.GetComponent<Camera>();
        eye.clearFlags = CameraClearFlags.SolidColor;
        eye.backgroundColor = background;
        player.AddComponent<PortPlayer>().cam = eye;

        var soldier = new GameObject("InfectedSoldier");
        float bottom = data.soldier.cap.y - data.soldier.cap.height / 2f;
        soldier.transform.position = new Vector3(1.0f, -bottom, 10f);
        soldier.AddComponent<PortSoldier>();

        var creature = new GameObject("Creature");
        creature.transform.position = new Vector3(1.4f, 1.5f, 20.5f);
        creature.AddComponent<PortCreature>();

        var game = new GameObject("Deneme (aktarım)");
        game.AddComponent<PortGame>();
        game.AddComponent<PortProbe>();

        game.AddComponent<StudioRoute>();
        EditorSceneManager.SaveScene(scene, Target);
        var list = EditorBuildSettings.scenes.Where(s => s.path != Target).ToList();
        list.Insert(list.Count>0 && list[0].path.EndsWith("ZeminKat.unity")?1:0, new EditorBuildSettingsScene(Target, true));
        EditorBuildSettings.scenes = list.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("AKTARIM sahnesi kuruldu: " + Target);
    }

    [MenuItem("Hegemony/Tam aktarım: kur ve Windows build")]
    public static void Make()
    {
        Create();
        var report = BuildPipeline.BuildPlayer(new[] { Target }, "../WindowsTam/InfectedHegemony.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded) throw new Exception(report.summary.result.ToString());
        Debug.Log("AKTARIM build tamam");
    }
}

