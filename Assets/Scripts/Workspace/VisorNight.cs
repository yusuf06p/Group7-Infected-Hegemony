using UnityEngine;

// Composite the world and weapon together. The visor stays above this pass.
[RequireComponent(typeof(Camera))]
public sealed class VisorNight : MonoBehaviour
{
    public GroundWalk walk;
    Material filter;
    float gain, dark, startup;
    void Awake(){
        var shader=Resources.Load<Shader>("VisorNight");
        if(shader && shader.isSupported)filter=new Material(shader);
    }
    void OnRenderImage(RenderTexture source,RenderTexture destination){
        if(!walk || !filter){Graphics.Blit(source,destination);return;}
        if(walk.Starting){
            // One full-target blit covers every pixel, even before the optics come online.
            filter.SetFloat("_Exposure",Mathf.SmoothStep(0,1,(walk.BootTime-5.5f)/16.3f));
            filter.SetFloat("_Gain",0);
            filter.SetFloat("_Startup",0);
            filter.SetFloat("_Dark",0);
            Graphics.Blit(source,destination,filter);
            return;
        }
        filter.SetFloat("_Exposure",1);
        Vector3 pos=walk.transform.position;
        float corridor=walk.Blackout && pos.z>-.5f && pos.z<40.5f ? Mathf.Clamp01((3.5f-pos.x)*.66f):walk.CorridorDim;
        dark=Mathf.MoveTowards(dark,corridor,Time.deltaTime*5);
        gain=Mathf.MoveTowards(gain,walk.NightVision?1:0,Time.deltaTime*9f);
        startup=walk.NightVision?Mathf.Min(1,startup+Time.deltaTime*3.1f):0;
        if(gain<=0 && dark<=0){Graphics.Blit(source,destination);return;}
        filter.SetFloat("_Gain",gain);
        filter.SetFloat("_Startup",startup);
        filter.SetFloat("_Dark",dark);
        if(!walk.player || (walk.lobby && walk.lobby.reading) || (walk.dorm && walk.dorm.reading!=0)){
            Graphics.Blit(source,destination,filter);
            return;
        }
        var scene=RenderTexture.GetTemporary(source.width,source.height,0,source.format);
        try{
            Graphics.Blit(source,scene);
            walk.player.RenderForeground(scene);
            Graphics.Blit(scene,destination,filter);
        }finally{
            RenderTexture.ReleaseTemporary(scene);
        }
    }
    void OnDestroy(){if(filter)Destroy(filter);}
}
