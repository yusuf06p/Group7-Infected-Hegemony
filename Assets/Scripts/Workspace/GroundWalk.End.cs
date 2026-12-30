using UnityEngine;
using UnityEngine.SceneManagement;

// Prototip sonu: derin asansörde E'ye basınca ekran kararır, bitiş yazısı ve seçenekler gelir.
public partial class GroundWalk
{
    const float EndFade=1.6f, EndReady=2.6f;
    static readonly string[] EndRows={"BAŞTAN BAŞLA","ANA MENÜ","ÇIKIŞ"};
    float endAt;
    GUIStyle endStyle;

    void OpenEnd(){
        if(page!=Page.Closed)return;
        oldAudioPause=AudioListener.pause;
        resumeScale=Time.timeScale;
        Time.timeScale=0;
        AudioListener.pause=true;
        player.CancelWindup();
        Focus(false);
        Go(Page.End);
        endAt=Time.unscaledTime;
    }
    static Rect EndRow(int i)=>new Rect(418,430+i*62,443,51);

    void TickEnd(){
        if(Time.unscaledTime-endAt<EndReady)return;
        if(Cursor.lockState!=CursorLockMode.None || !Cursor.visible)Focus(false);
        Vector2 pointer=MenuPointer();
        if(pointer!=lastPointer){
            lastPointer=pointer;
            for(int i=0;i<EndRows.Length;i++)if(EndRow(i).Contains(pointer))selected=i;
        }
        if(Input.GetKeyDown(KeyCode.UpArrow))selected=(selected+EndRows.Length-1)%EndRows.Length;
        if(Input.GetKeyDown(KeyCode.DownArrow))selected=(selected+1)%EndRows.Length;
        if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)){ChooseEnd(selected);return;}
        if(Input.GetMouseButtonDown(0))
            for(int i=0;i<EndRows.Length;i++)if(EndRow(i).Contains(pointer)){ChooseEnd(i);return;}
    }
    void ChooseEnd(int i){
        if(i==2){
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit();
#endif
            return;
        }
        ReleaseMenu();
        Time.timeScale=1;
        Shader.SetGlobalVector("_FlashPoint",Vector4.zero);
        restarting=i==0;
        resuming=false;
        SceneManager.LoadScene(gameObject.scene.buildIndex);
    }
    void DrawEnd(){
        if(Event.current.type!=EventType.Repaint)return;
        var matrix=GUI.matrix;var color=GUI.color;int depth=GUI.depth;
        GUI.depth=-1000;
        float t=Time.unscaledTime-endAt;
        GUI.color=new Color(0,0,0,Mathf.SmoothStep(0,1,t/EndFade));
        GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
        float k=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*k)/2,(Screen.height-720*k)/2,0),Quaternion.identity,new Vector3(k,k,1));
        if(endStyle==null)endStyle=new GUIStyle{alignment=TextAnchor.MiddleCenter};
        void Print(string s,float y,int size,Color ink,Font font,float alpha){
            endStyle.font=font;endStyle.fontSize=size;endStyle.normal.textColor=ink;
            GUI.color=new Color(1,1,1,alpha);
            GUI.Label(new Rect(0,y,1280,size*1.35f),s,endStyle);
        }
        float words=Mathf.SmoothStep(0,1,(t-EndFade)/.6f);
        if(words>0){
            Print("INFECTED HEGEMONY",120,30,Subtle,terminal,words);
            Print("MILESTONE 3",168,84,Color.white,heading,words);
            Print("PROTOTİP SONU",286,56,Mint,terminal,words);
            Print("Oynadığın için teşekkürler.",362,26,Subtle,terminal,words);
        }
        if(t>=EndReady)for(int i=0;i<EndRows.Length;i++){
            var row=EndRow(i);bool active=i==selected;
            GUI.color=active?Mint:new Color(.05f,.14f,.15f,1);
            GUI.DrawTexture(row,Texture2D.whiteTexture);
            Print(EndRows[i],row.y+5,30,active?Ink:Color.white,terminal,1);
        }
        GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;
    }
}
