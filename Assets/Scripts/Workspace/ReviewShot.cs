using System.IO;
using UnityEngine;

public static class ReviewShot {
    public static void Save(Camera camera,string name){
        var dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Onizleme"));
        Directory.CreateDirectory(dir);
        var old=RenderTexture.active;
        var target=camera.targetTexture;
        var rt=RenderTexture.GetTemporary(Screen.width,Screen.height,24);
        camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
        var shot=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        shot.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
        File.WriteAllBytes(Path.Combine(dir,name+".png"),shot.EncodeToPNG());
        Object.Destroy(shot);camera.targetTexture=target;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);
    }
}
