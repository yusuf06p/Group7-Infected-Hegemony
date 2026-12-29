using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;
using System.Collections;
public class CorridorTrial:MonoBehaviour {
    public int Hp{get;private set;}=100;
    public bool Alert{get;private set;}
    CharacterController body;
    Transform eye;
    PlasmaGun gun;
    EnemyView[] targets;
    float pitch,vertical,red;
    bool test;
    int kills;
    void Start(){
        body=GetComponent<CharacterController>();
        eye=Camera.main.transform;
        gun=GetComponent<PlasmaGun>();
        targets=FindObjectsByType<EnemyView>(FindObjectsSortMode.None);
        test=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--prova")>=0;
        Application.targetFrameRate=100;
        if(test){
            Application.runInBackground=true;
            Time.captureFramerate=30;
            StartCoroutine(Probe());
        }else Cursor.lockState=CursorLockMode.Locked;
    }
    public void Hurt(int n){
        Hp=Mathf.Max(0,Hp-n);red=.18f;gun.Sound("Hit",.5f);
    }
    void Fire(){
        if(!gun.Ready||Hp<=0)return;
        Alert=true;gun.Shoot();
        EnemyView victim=null;
        float near=33;
        foreach(var enemy in targets){
            float t=enemy.Trace(eye);
            if(t<near){near=t;victim=enemy;}
        }
        if(victim!=null){
            victim.Hit();
            if(victim.Dead)kills++;
        }
    }
    void Update(){
        red-=Time.deltaTime;
        if(test)return;
        if(Input.GetKeyDown(KeyCode.Escape)){Cursor.lockState=CursorLockMode.None;return;}
        if(Hp<=0)return;
        if(Cursor.lockState!=CursorLockMode.Locked){
            if(Input.GetMouseButtonDown(0))Cursor.lockState=CursorLockMode.Locked;
            return;
        }
        if(Input.GetKeyDown(KeyCode.F2))Time.timeScale=Time.timeScale==1?.35f:1;
        if(Input.GetKeyDown(KeyCode.F4))Alert=true;
        transform.Rotate(0,Input.GetAxisRaw("Mouse X")*2,0);
        pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*2,-80,80);
        eye.localRotation=Quaternion.Euler(pitch,0,0);
        Vector3 move=transform.forward*Input.GetAxisRaw("Vertical")+transform.right*Input.GetAxisRaw("Horizontal");
        if(body.isGrounded)vertical=Input.GetKey(KeyCode.Space)?6:-2;
        vertical-=18*Time.deltaTime;
        body.Move((Vector3.ClampMagnitude(move,1)*(Input.GetKey(KeyCode.LeftShift)?8:4.6f)+Vector3.up*vertical)*Time.deltaTime);
        if(Input.GetMouseButton(0))Fire();
    }
    void OnDisable(){Time.timeScale=1;Cursor.lockState=CursorLockMode.None;}
    void OnGUI(){
        if(Event.current.type!=EventType.Repaint)return;
        float s=Screen.height/1080f;
        if(red>0){GUI.color=new Color(1,0,0,red);GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);}
        GUI.color=Color.white;
        var style=new GUIStyle(GUI.skin.label){fontSize=Mathf.Max(14,(int)(30*s)),fontStyle=FontStyle.Bold};
        void Label(float x,float y,string line){
            GUI.color=Color.black;GUI.Label(new Rect(x+2,y+2,Screen.width,48),line,style);
            GUI.color=new Color(.85f,.96f,.96f);GUI.Label(new Rect(x,y,Screen.width,48),line,style);
        }
        Label(22,Screen.height-45,$"CAN  {Hp}     /     {kills}  ·  2");
        style.alignment=TextAnchor.MiddleCenter;
        Label(0,Screen.height*.5f-24,"+");
        if(Hp<=0||kills==2)Label(0,20,(Hp<=0?"SİNYAL KESİLDİ":"KORİDOR TEMİZ"));
        else if(!test&&Cursor.lockState!=CursorLockMode.Locked)Label(0,20,"DEVAM İÇİN TIKLA");
    }
    IEnumerator Photo(string name){
        yield return new WaitForEndOfFrame();
        string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Onizleme"));
        Directory.CreateDirectory(dir);
        var cam=Camera.main;
        var rt=RenderTexture.GetTemporary(Screen.width,Screen.height,24);
        var previous=RenderTexture.active;
        cam.targetTexture=rt; cam.Render();
        RenderTexture.active=rt;
        var shot=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        shot.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
        File.WriteAllBytes(Path.Combine(dir,name+".png"),shot.EncodeToPNG());
        Destroy(shot);cam.targetTexture=null; RenderTexture.active=previous; RenderTexture.ReleaseTemporary(rt);
    }
    IEnumerator Probe(){
        yield return new WaitForSeconds(.2f);
        yield return Photo("Koridor");
        transform.rotation=Quaternion.Euler(0,-53,0);
        yield return Photo("Duvar");
        System.Array.Sort(targets,(a,b)=>a.transform.position.z.CompareTo(b.transform.position.z));
        foreach(var e in targets){
            for(int i=0;i<4&&!e.Dead;i++){
                while(!gun.Ready)yield return null;
                transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(e.transform.position-transform.position,Vector3.up));
                eye.LookAt(e.transform.position+Vector3.up*1.35f);
                yield return null;
                Fire();
                yield return Photo(e.actor+"Atis");
                yield return new WaitForSeconds(.45f);
                yield return Photo(e.actor+"Pompa");
            }
        }
        yield return new WaitForSeconds(1.5f);
        yield return Photo("Son");
        Debug.Log("PROVA kills="+kills+" hp="+Hp);
        Application.Quit(kills==2?0:1);
    }
}


