using UnityEngine;
using UnityEngine.SceneManagement;

public class StudioRoute : MonoBehaviour {
    public bool ground;
    public static bool ShowHelp { get; private set; }
    void Update(){
        if(Input.GetKeyDown(KeyCode.F1))ShowHelp=!ShowHelp;
        if(Input.GetKeyDown(KeyCode.F6)) Open("ZeminKat");
        else if(Input.GetKeyDown(KeyCode.F7)) Open("KoridorTam");
    }
    static void Open(string scene){
        Time.timeScale=1;
        Shader.SetGlobalVector("_FlashPoint",Vector4.zero);
        SceneManager.LoadScene(scene);
    }
    void OnGUI(){
        if(!ShowHelp)return;
        var s=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleRight,fontSize=14};
        GUI.Box(new Rect(Screen.width-269,10,258,29),"");
        if(!ground)GUI.Box(new Rect(Screen.width/2-215,10,430,29),Hegemony.Port.Loc.T("DEBUG_KEYS"));
        GUI.Label(new Rect(Screen.width-267,10,244,29),ground?"F6  Zemin kat     /     F7  Çatışma →":"← F6  Zemin kat     /     F7  Çatışma",s);
    }
}
