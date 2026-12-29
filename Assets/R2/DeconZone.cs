using UnityEngine;

public class DeconZone:MonoBehaviour {
    public GroundWalk walk;
    public Transform structure;
    public GameObject[] arches;
    public Renderer[] trim,indicators;
    Material[] mist=new Material[2];
    float[] start={-10,-10};
    bool[] inside=new bool[2];
    AudioSource[] jets=new AudioSource[2];
    AudioClip hiss;
    float alarm=-1;
    void Start(){
        int rate=24000;
        var samples=new float[rate*2];
        var random=new System.Random(3161);
        float low=0,slow=0;
        for(int i=0;i<samples.Length;i++){
            float t=i/(float)rate;
            float noise=(float)random.NextDouble()*2-1;
            low+=(noise-low)*.67f;slow+=(low-slow)*.12f;
            float envelope=Mathf.Min(1,t*24)*Mathf.Exp(-Mathf.Max(0,t-1.03f)*6);
            samples[i]=(low-slow)*envelope*.21f;
        }
        hiss=AudioClip.Create("R2 • Hava valfi",samples.Length,1,rate,false);
        hiss.SetData(samples,0);
        for(int i=0;i<2;i++){
            var a=arches[i];
            var faces=a.GetComponentsInChildren<Renderer>();
            mist[i]=new Material(faces[0].sharedMaterial);
            foreach(var face in faces)face.sharedMaterial=mist[i];
            jets[i]=a.AddComponent<AudioSource>();jets[i].spatialBlend=.8f;jets[i].dopplerLevel=0;
            jets[i].clip=hiss;jets[i].minDistance=2;
            a.SetActive(false);
        }
    }
    void LateUpdate(){
        bool view=walk.eye.enabled;
        if(structure.gameObject.activeSelf!=view)structure.gameObject.SetActive(view);
        foreach(var r in trim)r.enabled=view;
        foreach(var r in indicators)if(r)r.enabled=walk.ShowMarkers;
        Vector3 p=walk.transform.position;
        for(int i=0;i<2;i++){
            var a=arches[i];
            float d=Mathf.Abs(p.z-a.transform.position.z);
            if(Mathf.Abs(p.x-a.transform.position.x)>3.8f || d>3.6f)inside[i]=false;
            if(view&&!inside[i]&&d<2.65f&&Mathf.Abs(p.x-a.transform.position.x)<3.8f){
                inside[i]=true;start[i]=Time.time;a.SetActive(true);jets[i].Play();
            }
            float age=Time.time-start[i];
            mist[i].SetFloat("_Age",age);
            a.SetActive(view&&age<2.4f);
        }
        if(!walk.Blackout)alarm=-1;
        else if(alarm<0)alarm=Time.time;
        Shader.SetGlobalFloat("_QAlarm",alarm<0?0:Time.time-alarm);
    }
    void OnDisable(){Shader.SetGlobalFloat("_QAlarm",0);}
    void OnDestroy(){foreach(var m in mist)if(m)Destroy(m);if(hiss)Destroy(hiss);}
}

