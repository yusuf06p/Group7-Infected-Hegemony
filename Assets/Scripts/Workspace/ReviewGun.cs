using UnityEngine;
using Hegemony.Port;
public class ReviewGun:MonoBehaviour {
    void OnPostRender(){
        if(!GetComponent<Camera>().targetTexture)return;
        GL.PushMatrix();
        GL.LoadPixelMatrix(0,Screen.width,Screen.height,0);
        PortPlayer.Instance.DrawReviewWeapon();
        GL.PopMatrix();
    }
}
