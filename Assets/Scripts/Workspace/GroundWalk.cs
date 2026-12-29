using System.Collections;
using UnityEngine;
using System.IO;
using Hegemony.Port;

public class GroundWalk : MonoBehaviour {
    public Camera eye,plan;
    public SecurityLobby lobby;
    public Dormitory dorm;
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
        if(dorm && dorm.Use())return;
        if(lobby && lobby.Use(obj))return;
        if(obj==bridge)bridge.position=new Vector3(bridge.position.x,-.11f,bridge.position.z);
        else if(obj)obj.gameObject.SetActive(false);
    }
    void Warp(Vector3 p){
        player.body.enabled=false; transform.position=p;player.body.enabled=true;player.velocity=Vector3.zero;
    }
    void LobbyStart(){
        Map(false);Focus(true);
        foreach(var d in doors)if(d.name=="Bakım")d.gameObject.SetActive(false);
        Warp(new Vector3(3.28f,1,23));
        transform.rotation=Quaternion.Euler(0,74.6f,0);pitch=1;
        eye.transform.localRotation=Quaternion.Euler(pitch,0,0);
        locked=true;seal.position=closed;
    }
    void DormStart(){
        LobbyStart();
        Warp(new Vector3(7,1,15.31f));transform.rotation=Quaternion.Euler(0,157,0);
        pitch=4;eye.transform.localRotation=Quaternion.Euler(pitch,0,0);
    }
    void Update(){
        if(testing)return;
        if(dorm && dorm.reading!=0){
            if(Input.GetKeyDown(KeyCode.E)||Input.GetKeyDown(KeyCode.Escape))dorm.Use();
            return;
        }
        if(lobby && lobby.reading){
            if(Input.GetKeyDown(KeyCode.E)||Input.GetKeyDown(KeyCode.Escape))lobby.Use(null);
            return;
        }
        if(dorm && Input.GetKeyDown(KeyCode.F9)){DormStart();return;}
        if(lobby && Input.GetKeyDown(KeyCode.F8)){LobbyStart();return;}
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
        if(dorm && dorm.reading!=0)return;
        GUI.Box(new Rect(12,10,431,29),overhead?"KUZEY ↑     TAB   Geri     R   Baştan":"TAB  Plan     E  Etkileşim     F8  Lobi    F9  Koğuş    R  Baştan");
        if(lobby && lobby.reading)return;
        if(!overhead){
            var near=Near();
            string hint=lobby?lobby.Hint(near):null;
            if(hint==null && near)hint="[ E ]   "+near.name+" aç";
            if(hint!=null)GUI.Box(new Rect(Screen.width/2-126,Screen.height-82,252,32),hint);
        }
        var style=new GUIStyle(GUI.skin.box){alignment=TextAnchor.MiddleCenter,fontSize=overhead?Mathf.Clamp(Screen.height/70,10,17):14};
        var camera=overhead?plan:eye;
        foreach(var t in overhead?rooms:markers){
            if(!ShowMarkers && dorm && dorm.IsMark(t))continue;
            if(!ShowMarkers && lobby && t==lobby.spawn.transform)continue;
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
        Warp(new Vector3(1,1,23));Physics.SyncTransforms();
        Interact();Physics.SyncTransforms();
        void LobbyShot(Vector3 pos,Vector3 at,string label){
            Warp(pos);eye.transform.LookAt(at);Physics.SyncTransforms();ReviewShot.Save(eye,label);
        }
        LobbyStart();yield return null;ReviewShot.Save(eye,"R3-Giris");
        LobbyShot(new Vector3(6.81f,1,21.54f),new Vector3(8.21f,1.87f,26.9f),"R3-Konsol");
        LobbyShot(new Vector3(8.85f,1,23.66f),new Vector3(7.71f,1.41f,18.3f),"R3-Kogus");
        LobbyShot(new Vector3(9.26f,1,22.19f),new Vector3(14,1.54f,23.64f),"R3-Ofis");
        Warp(new Vector3(8.33f,1,23.56f));Interact();bool read=lobby.reading && lobby.logged;Interact();
        Warp(new Vector3(12.31f,1,20));Interact();bool blocked=lobby.failed && lobby.office.gameObject.activeSelf;
        Warp(new Vector3(15.55f,1,20));Interact();bool opened=!lobby.office.gameObject.activeSelf;
        ok &= read && blocked && opened;
        Debug.Log("R3 TEST N8="+read+" kilit="+blocked+" kisayol="+opened);
        DormStart();yield return null;
        ReviewShot.Save(eye,"R5-Giris");
        LobbyShot(new Vector3(7.76f,1,12.47f),new Vector3(6.42f,.98f,13.24f),"R5-Mektup");
        Interact();bool letter=dorm.reading==2;Interact();
        LobbyShot(new Vector3(7.43f,1,10.03f),new Vector3(15,1.61f,10),"R5-Arsiv");
        yield return null;yield return null;
        LobbyShot(new Vector3(9.3f,1,8.51f),new Vector3(12.1f,1.7f,14),"R5-Ranza");
        LobbyShot(new Vector3(8.16f,1,8.85f),new Vector3(8.57f,1.62f,4.69f),"R5-Poster");
        LobbyShot(new Vector3(13.77f,1,6.49f),new Vector3(14.18f,1.82f,4.58f),"R5-Nora");
        Interact();bool health=dorm.reading==7;Interact();
        ok &= letter && health && dorm.triggered;
        Debug.Log("R5 TEST N2="+letter+" N7="+health+" T4="+dorm.triggered);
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








