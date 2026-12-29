using UnityEngine;

// Composite the world and weapon together. The visor stays above this pass.
// The world is always shown on the inner wall of a shallow cylinder. Its centre keeps
// the original scale, so aiming and the weapon sprites do not change.
[RequireComponent(typeof(Camera))]
public sealed class VisorNight : MonoBehaviour
{
    public const float DefaultCurve=.5f;
    // 0 düz ekran. Büyüdükçe kenarlar oyuncuya doğru gelir.
    public static float Curve=DefaultCurve;
    public GroundWalk walk;
    public Hegemony.Port.PortPlayer runner;
    Material filter;
    float gain, dark, startup;

    // Kameranın düz görüntüsündeki nokta (0..1), kavisli ekranda nereye düşüyor?
    public static Vector2 ToScreen(Vector2 view){
        if(Curve<=.001f)return view;
        float ray=Mathf.Tan(Mathf.Clamp((view.x*2-1)*Curve,-1.4f,1.4f));
        return new Vector2(.5f+.5f*ray/Curve,.5f+(view.y-.5f)*Mathf.Sqrt(1+ray*ray));
    }
    void Awake(){
        var shader=Resources.Load<Shader>("VisorNight");
        if(shader && shader.isSupported)filter=new Material(shader);
        else Curve=0;
    }
    void OnRenderImage(RenderTexture source,RenderTexture destination){
        if(!filter){Graphics.Blit(source,destination);return;}
        filter.SetFloat("_Curve",Curve);
        Vector3 blur=runner && (!walk || !walk.CombatBlocked) ? runner.DashBlur : Vector3.zero;
        filter.SetVector("_Dash",new Vector4(blur.x,blur.y,blur.z,0));
        filter.SetFloat("_Exposure",1);
        if(!walk){
            filter.SetFloat("_Gain",0);
            filter.SetFloat("_Dark",0);
            Graphics.Blit(source,destination,filter,0);
            return;
        }
        if(walk.Starting){
            // One full-target blit covers every pixel, even before the optics come online.
            filter.SetFloat("_Exposure",Mathf.SmoothStep(0,1,(walk.BootTime-5.5f)/16.3f));
            filter.SetFloat("_Gain",0);
            filter.SetFloat("_Startup",0);
            filter.SetFloat("_Dark",0);
            Graphics.Blit(source,destination,filter,0);
            return;
        }
        Vector3 pos=walk.transform.position;
        // Zemin katın elektrik kesintisi üst kata taşmaz: odalar aynı x ve z üzerinde duruyor.
        float corridor=walk.OnDeck?0:walk.Blackout && pos.z>-.5f && pos.z<40.5f ? Mathf.Clamp01((3.5f-pos.x)*.66f):walk.CorridorDim;
        dark=Mathf.MoveTowards(dark,corridor,Time.deltaTime*5);
        gain=Mathf.MoveTowards(gain,walk.NightVision?1:0,Time.deltaTime*9f);
        startup=walk.NightVision?Mathf.Min(1,startup+Time.deltaTime*3.1f):0;
        filter.SetFloat("_Gain",gain);
        filter.SetFloat("_Startup",startup);
        filter.SetFloat("_Dark",dark);
        if((gain<=0 && dark<=0) || !walk.player || (walk.lobby && walk.lobby.reading) || (walk.dorm && walk.dorm.reading!=0)){
            Graphics.Blit(source,destination,filter,0);
            return;
        }
        // Bend the world first. The weapon is already in screen space and stays straight.
        var scene=RenderTexture.GetTemporary(source.width,source.height,0,source.format);
        try{
            Graphics.Blit(source,scene,filter,1);
            walk.player.RenderForeground(scene);
            filter.SetFloat("_Curve",0);
            Graphics.Blit(scene,destination,filter,0);
        }finally{
            RenderTexture.ReleaseTemporary(scene);
        }
    }
    void OnDestroy(){if(filter)Destroy(filter);}
}
