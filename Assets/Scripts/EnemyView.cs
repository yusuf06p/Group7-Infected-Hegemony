using System;
using UnityEngine;

[Serializable] public class FrameInfo {public int w,h,x,y,width,height,bottom;public float dt;}
[Serializable] public class ClipInfo {public string name; public int w,h; public FrameInfo[] frames;}
[Serializable] public class PoseInfo {public float dt,mx,my,vx,vy,ex,ey;}
[Serializable] public class AtlasData {
    public ClipInfo[] clips;
    public PoseInfo[] gun;
    static AtlasData data;
    public static AtlasData Load()=>data??=JsonUtility.FromJson<AtlasData>(Resources.Load<TextAsset>("Frames").text);
}

public class EnemyView:MonoBehaviour {
    public string actor;
    public bool Dead {get;private set;}
    bool guard=>actor=="Guard";
    SpriteRenderer view;
    ClipInfo clip;
    int index,hp;
    float timer,cooldown,attack,flinch;
    AudioSource audioOut;
    CorridorTrial game;
    readonly System.Collections.Generic.Dictionary<string,Sprite[]> sheets=new();
    void Start(){
        game=FindFirstObjectByType<CorridorTrial>();
        view=GetComponent<SpriteRenderer>();
        audioOut=gameObject.AddComponent<AudioSource>();
        hp=guard?1:2;
        Play(guard?"idle_front":"idle");
    }
    void Play(string action){
        string key=actor+"_"+action;
        if(clip?.name==key)return;
        clip=Array.Find(AtlasData.Load().clips,c=>c.name==key);
        if(!sheets.ContainsKey(key)){
            var t=Resources.Load<Texture2D>(key);
            var sprites=new Sprite[clip.frames.Length];
            for(int i=0;i<sprites.Length;i++){
                var f=clip.frames[i];
                var rect=new Rect(i%4*clip.w,t.height-i/4*clip.h-f.h,f.w,f.h);
                sprites[i]=Sprite.Create(t,rect,new Vector2(.5f,1-f.bottom/(float)f.h),64,0,SpriteMeshType.FullRect);
            }
            sheets.Add(key,sprites);
        }
        index=0; timer=0; view.sprite=sheets[key][0];
    }
    void OnDestroy(){foreach(var sheet in sheets.Values)foreach(var s in sheet)Destroy(s);}
    public float Trace(Transform eye){
        if(Dead)return float.PositiveInfinity;
        Vector3 delta=transform.position-eye.position;
        float d=Vector3.Dot(delta,transform.forward)/Vector3.Dot(eye.forward,transform.forward);
        if(!(d>0 && d<32))return float.PositiveInfinity;
        var p=transform.InverseTransformPoint(eye.position+eye.forward*d);
        var s=view.sprite;
        var uv=s.pivot+new Vector2(p.x,p.y)*64;
        if(!new Rect(Vector2.zero,s.rect.size).Contains(uv))return float.PositiveInfinity;
        return s.texture.GetPixel((int)(uv.x+s.rect.x),(int)(uv.y+s.rect.y)).a>.18f?d:float.PositiveInfinity;
    }
    public void Hit(){
        flinch=.14f;attack=0;
        audioOut.PlayOneShot(Resources.Load<AudioClip>("Impact"),.55f);
        if(--hp<=0){
            Dead=true;
            Play("death");
        }
    }
    void Update(){
        float dt=Time.deltaTime;
        transform.rotation=game.transform.rotation;
        timer+=dt;
        while(timer>=clip.frames[index].dt){
            timer-=clip.frames[index].dt;
            if(index+1<clip.frames.Length)index++;
            else if(!Dead)index=0;
            view.sprite=sheets[clip.name][index];
        }
        flinch-=dt;
        view.color=flinch>0?new Color(1,.48f,.44f):new Color(.84f,.86f,.9f);
        if(Dead||!game.Alert||game.Hp<=0||flinch>0)return;
        cooldown-=dt;
        Vector3 delta=game.transform.position-transform.position;delta.y=0;
        float range=guard?6:1.35f;
        if(attack>0){
            attack-=dt;
            if(attack<=0){
                if(guard)audioOut.PlayOneShot(Resources.Load<AudioClip>("GuardShot"),.5f);
                if(delta.magnitude<range+.6f)game.Hurt(guard?10:18);
                cooldown=guard?1.6f:1.15f;
            }
        }else if(delta.magnitude>range){
            transform.position+=delta.normalized*dt*(guard?1.75f:4.5f);
            Play(guard?"walk":"run");
        }else if(cooldown<=0){
            attack=guard?.42f:.36f; Play(guard?"shoot_front":"jump");
        }else Play(guard?"idle_front":"idle");
    }
}
