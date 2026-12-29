using UnityEngine;
using UnityEngine.SceneManagement;

public class StudioRoute : MonoBehaviour {
    public bool ground;
    void Update(){
        if(Input.GetKeyDown(KeyCode.F6)) Open("ZeminKat");
        else if(Input.GetKeyDown(KeyCode.F7)) Open("KoridorTam");
        else if(Input.GetKeyDown(KeyCode.R)) Open(SceneManager.GetActiveScene().name);
    }
    static void Open(string scene){
        Time.timeScale=1;
        Shader.SetGlobalVector("_FlashPoint",Vector4.zero);
        SceneManager.LoadScene(scene);
    }
    void OnGUI(){
        var s=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleRight,fontSize=14};
        GUI.Box(new Rect(Screen.width-269,10,258,29),"");
        GUI.Label(new Rect(Screen.width-267,10,244,29),ground?"F6  Zemin kat     /     F7  Çatışma →":"← F6  Zemin kat     /     F7  Çatışma",s);
    }
}
