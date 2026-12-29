using UnityEngine;

// Draw the same weapon into the game window and offscreen camera targets.
[RequireComponent(typeof(Camera))]
public class DeckOverlay:MonoBehaviour {
    PlasmaGun gun;
    void Start()=>gun=GetComponentInParent<PlasmaGun>();
    void OnPostRender(){
        if(!gun)return;
        var cam=GetComponent<Camera>();
        float halfWidth=540f*cam.aspect;
        GL.PushMatrix();
        GL.LoadPixelMatrix(960-halfWidth,960+halfWidth,1080,0);
        gun.Draw();
        GL.PopMatrix();
    }
}
