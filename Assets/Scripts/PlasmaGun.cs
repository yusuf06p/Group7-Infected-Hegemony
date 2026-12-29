using UnityEngine;
using System.Collections.Generic;
public class PlasmaGun:MonoBehaviour {
    Texture2D gun,flare,shell,mist;
    PoseInfo[] poses;
    AudioSource source;
    int frame;
    float elapsed,age,smoke,steam,eject;
    public bool Ready=>frame==0;
    struct Gas {public Vector2 at;public float start;public int row;}
    readonly List<Gas> clouds=new();
    static Vector2 anchor=>new(1342,1049);
    static Vector2 Point(float x,float y)=>anchor+new Vector2(x,y)*2.76f;
    void Awake(){
        gun=Resources.Load<Texture2D>("Plasma");
        flare=Resources.Load<Texture2D>("Flash");
        shell=Resources.Load<Texture2D>("Shell");
        mist=Resources.Load<Texture2D>("Mist");
        poses=AtlasData.Load().gun;
        source=gameObject.AddComponent<AudioSource>();
    }
    public void Sound(string key,float volume)=>source.PlayOneShot(Resources.Load<AudioClip>(key),volume);
    public void Shoot(){
        frame=1;age=elapsed=smoke=steam=eject=0;
        Sound("blast",.88f);
    }
    void Update(){
        source.pitch=Time.timeScale;
        clouds.RemoveAll(g=>Time.time-g.start>=(g.row<3?.79f:.44f));
        if(Ready)return;
        age+=Time.deltaTime;elapsed+=Time.deltaTime;
        while(frame!=0 && elapsed>=poses[frame].dt){
            elapsed-=poses[frame].dt;
            if(frame>=9)eject+=poses[frame].dt;
            frame=(frame+1)%poses.Length;
            if(frame==7)Sound("rack",.86f);
            if(frame==10)Sound("spark",.8f);
            if(frame==0)Sound("Drop",.45f);
        }
        var p=poses[frame];
        if(age>=smoke && smoke<.235f){
            clouds.Add(new Gas{at=Point(p.mx,p.my),start=Time.time,row=clouds.Count%3});smoke+=.083f;
        }
        if(age>=steam && steam<.84f){
            clouds.Add(new Gas{at=Point(p.vx,p.vy),start=Time.time,row=3+clouds.Count%3});steam+=.112f;
        }
    }
    void LateUpdate(){
        var eye=Camera.main.transform;
        Vector3 p=eye.position+eye.forward*1.3f;
        Shader.SetGlobalVector("_FlashPoint",new Vector4(p.x,p.y,p.z,Ready?0:Mathf.Max(0,1-age/.14f)*4));
    }
    void OnDisable()=>Shader.SetGlobalVector("_FlashPoint",Vector4.zero);
    static void Cell(Texture2D t,int i,int cols,int rows,Vector2 pos,float scale){
        Vector2 size=new Vector2(t.width/cols,t.height/rows)*scale;
        Graphics.DrawTexture(new Rect(pos-size*.5f,size),t,new Rect((i%cols)/(float)cols,1-(i/cols+1)/(float)rows,1f/cols,1f/rows),0,0,0,0);
    }
    public void Draw(){
        var p=poses[frame];
        if(!Ready && age<.135f)Cell(flare,Mathf.Min(3,(int)(age/.033f)),2,2,Point(p.mx,p.my),3);
        Cell(gun,frame,4,4,Point(-85,-55),2.76f);
        foreach(var g in clouds){
            float t=(Time.time-g.start)/(g.row<3?.79f:.44f);
            int k=Mathf.Clamp((int)(10*t),0,9);
            Cell(mist,g.row*10+k,10,6,g.at+new Vector2((g.row%3-1)*4,-13)*k,3);
        }
        if(frame>=9){
            var start=poses[9];
            var pos=Point(start.ex,start.ey)+new Vector2(1380,-1370+4520*eject)*eject;
            int i=eject<.073f?0:eject<.154f?1:2;
            GL.PushMatrix();
            GL.MultMatrix(Matrix4x4.Translate(pos)*Matrix4x4.Rotate(Quaternion.Euler(0,0,(5.2f*eject-(i==0?0:i==1?.76f:1.32f))*Mathf.Rad2Deg))*Matrix4x4.Translate(-pos));
            Cell(shell,i,3,1,pos,3);
            GL.PopMatrix();
        }
    }
}

