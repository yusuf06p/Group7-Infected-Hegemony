using System.Collections;
using UnityEngine;
using System.IO;
using Hegemony.Port;

public class GroundWalk : MonoBehaviour {
    public Camera eye,plan;
    public Renderer[] roofs;
    public BoxCollider[] doors;
    public Transform bridge,seal;
    public Transform[] markers,rooms;
    public PortPlayer player;
    bool overhead,locked,debugR2,testing;
    public bool ShowMarkers=>overhead||debugR2;
    Vector3 closed;
    float pitch;
    void Start(){
        player.body.height=1.8f;player.body.center=Vector3.zero;
        eye.transform.localPosition=Vector3.up*.77f;
        closed=seal.position;
        seal.position+=Vector3.up*3.1f;
        Focus(true);
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--zemin-prova")>=0) StartCoroutine(Test());
    }
    void Focus(bool state){
        Cursor.lockState=state?CursorLockMode.Locked:CursorLockMode.None;
        Cursor.visible=!state;
    }
    void Map(bool state){
        overhead=state;
        foreach(var r in roofs) r.enabled=!state;
        eye.enabled=!state;plan.enabled=state;
        plan.orthographicSize=Mathf.Max(68,45/plan.aspect);
    }
    Transform Near(){
        Vector3 pos=transform.position;
        foreach(var d in doors){
            if(!d.gameObject.activeSelf || (d.transform==seal&&!locked))continue;
            if(Vector3.Distance(d.ClosestPoint(pos),pos)<2.2f)return d.transform;
        }
        if(bridge.position.y>1 && Vector3.Distance(pos,new Vector3(23,1,68))<2.6f)return bridge;
        return null;
    }
    void Interact(){
        var obj=Near();
        if(obj==bridge)bridge.position=new Vector3(bridge.position.x,-.11f,bridge.position.z);
        else if(obj)obj.gameObject.SetActive(false);
    }
    void Warp(Vector3 p){
        player.body.enabled=false; transform.position=p;player.body.enabled=true;player.velocity=Vector3.zero;
    }
    void Update(){
        if(testing)return;
        if(Input.GetKeyDown(KeyCode.F3))debugR2=!debugR2;
        if(Input.GetKeyDown(KeyCode.Escape))Focus(false);
        if(Input.GetMouseButtonDown(0))Focus(true);
        if(Input.GetKeyDown(KeyCode.Tab))Map(!overhead);
        if(overhead||Cursor.lockState!=CursorLockMode.Locked)return;
        transform.Rotate(0,Input.GetAxisRaw("Mouse X")*1.72f,0);
        pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*1.72f,-85,85);
        eye.transform.localRotation=Quaternion.Euler(pitch,0,0);
        player.HandleMovement(Time.deltaTime);
        var p=transform.position;
        if(p.y<-.65f)Warp(p.x>16?new Vector3(25,1,67):new Vector3(0,1,49));
        if(!locked && p.z>12){locked=true;seal.position=closed;}
        if(Input.GetKeyDown(KeyCode.E))Interact();
    }
    void OnGUI(){
        GUI.Box(new Rect(12,10,295,29),overhead?"KUZEY ↑     TAB   Geri     R   Baştan":"TAB   Plan      E   Etkileşim      R   Baştan");
        if(!overhead && Near())GUI.Box(new Rect(Screen.width/2-95,Screen.height-82,190,32),"[ E ]   "+Near().name+" aç");
        var style=new GUIStyle(GUI.skin.box){alignment=TextAnchor.MiddleCenter,fontSize=overhead?Mathf.Clamp(Screen.height/70,10,17):14};
        var camera=overhead?plan:eye;
        foreach(var t in overhead?rooms:markers){
            if(!ShowMarkers && Mathf.Abs(t.position.x)<1.8f && t.position.z>8 && t.position.z<40)continue;
            var point=camera.WorldToScreenPoint(t.position+(overhead?Vector3.zero:Vector3.up*.76f));
            if(point.z<0 || (!overhead&&(point.z>14||Physics.Linecast(eye.transform.position,t.position))))continue;
            string title=overhead?t.name.Split(' ')[0]:t.name;
            float w=style.CalcSize(new GUIContent(title)).x+3;
            GUI.Box(new Rect(point.x-w/2,Screen.height-point.y-10,w,style.fontSize+5),title,style);
        }
        if(overhead){
            float step=Mathf.Min(29,(Screen.height-74)/20f);
            var legend=new GUIStyle(GUI.skin.label){fontSize=(int)Mathf.Clamp(step*.68f,10,17)};
            for(int i=0;i<rooms.Length;i++)GUI.Label(new Rect(20,52+i*step,170,step),rooms[i].name,legend);
            var p=plan.WorldToScreenPoint(transform.position);
            GUI.color=Color.cyan;GUI.DrawTexture(new Rect(p.x-4,Screen.height-p.y-4,8,8),Texture2D.whiteTexture);GUI.color=Color.white;
        }
    }
    IEnumerator Test(){
        Application.runInBackground=true;
        yield return new WaitForSeconds(.4f);
        ReviewShot.Save(eye,"Meydan");
        Map(true);ReviewShot.Save(plan,"Plan"); Map(false);
        Warp(new Vector3(0,1,-1));Physics.SyncTransforms();
        var gate=Near();Interact();
        bool ok=gate && !gate.gameObject.activeSelf;
        Warp(new Vector3(0,1,8.34f));yield return new WaitForSeconds(.62f);
        ReviewShot.Save(eye,"R2-Sis");
        Warp(new Vector3(0,1,11.3f));yield return new WaitForSeconds(.1f);
        ReviewShot.Save(eye,"R2-Giris");
        Warp(new Vector3(0,1,14));yield return new WaitForSeconds(1.7f);
        eye.transform.localRotation=Quaternion.Euler(-14,12,0);
        ReviewShot.Save(eye,"R2-Kablo");
        eye.transform.localRotation=Quaternion.identity;
        ReviewShot.Save(eye,"Karantina");
        ok &= locked;
        testing=true;Warp(new Vector3(0,1,21));eye.transform.localRotation=Quaternion.Euler(0,44,0);
        yield return null;ReviewShot.Save(eye,"R2-Bakim");
        Warp(new Vector3(0,1,36));eye.transform.localRotation=Quaternion.identity;
        yield return new WaitForSeconds(.72f);ReviewShot.Save(eye,"R2-Cikis");
        Warp(new Vector3(23,1,68));Interact();
        ok &= bridge.position.y<0 && rooms.Length==20 && markers.Length==15;
        foreach(var d in doors)d.gameObject.SetActive(false);
        Physics.SyncTransforms();
        int[,] paths={{0,-4,0,15},{0,23,10,23},{7,21,7,10},{13,10,25,10},{25,10,25,30},{25,30,21,30},{21,30,21,21},{21,20,11,20},{0,36,0,43},{-20,56,-6,56},{-6,56,-6,50},{-6,50,7,50},{7,50,7,56},{7,56,26,56},{27,55,27,47},{27,47,25,47},{25,47,25,42},{27,55,27,65},{26,67,26,79},{26,79,27,79},{27,79,27,83},{32,67,38,67},{30,82,30,99},{-3,87,-19,87},{-19,87,-19,83},{-26,75,-33,75},{-23,71,-23,65},{-23,65,-21,65},{-21,65,-21,59},{0,63,0,72}};
        int total=paths.GetLength(0), passed=0;
        for(int j=0;j<total;j++){
            var start=new Vector3(paths[j,0],.91f,paths[j,1]);
            var goal=new Vector3(paths[j,2],.91f,paths[j,3]);
            var dir=(goal-start).normalized;
            Warp(start);
            for(int k=0;k<500 && Vector3.Dot(goal-transform.position,dir)>.14f;k++)
                player.body.Move((dir*7+Vector3.down*1.5f)/60f);
            if(Vector3.Dot(goal-transform.position,dir)<=.14f && transform.position.y>0)passed++;
            else Debug.LogWarning("ROTA "+j+" "+start+" -> "+goal+" konum "+transform.position);
        }
        Debug.Log("ROTA TEST "+passed+"/"+total);
        ok &= passed==total; 
        Debug.Log("ZEMIN TEST "+ok+" doors="+doors.Length);
        if(ok)UnityEngine.SceneManagement.SceneManager.LoadScene("KoridorTam");
        else Application.Quit(1);
    }
}




