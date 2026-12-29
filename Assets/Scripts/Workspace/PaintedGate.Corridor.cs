using System.Collections.Generic;
using UnityEngine;

// Yeşil kapının koridora bakan yan duvarı. Karantina koridorunun kendi katmanları
// (QuarantineBuild.Plate) aynı yükseklik, renk ve malzemeyle köşeyi döner:
// kırmızı kuşak, siyah hat, kaburgalar, havalandırma ve taban borusu kesintisiz devam eder.
internal static partial class PaintedGate
{
    internal sealed class Lining
    {
        public readonly List<Vector3> points=new List<Vector3>(),dims=new List<Vector3>(),normals=new List<Vector3>();
        public readonly List<Vector2> uv=new List<Vector2>();
        public readonly List<Color32> tint=new List<Color32>();
        public readonly List<int> faces=new List<int>();
        const int Steel=0x586779,Pale=0x99a5ab,Edge=0x344050,Black=0x19212c,Brass=0xe1a047,Ice=0xaff5ff,Band=0xac492e;

        void Box(float x,float y,float z,float w,float h,float d,int rgb,int tag=166){   // 166: R2.shader içindeki desen ve kesme kurallarının dışında
            var c=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,(byte)tag);
            var center=new Vector3(x,y,z);
            Vector3 X=new Vector3(w/2,0,0),Y=new Vector3(0,h/2,0),Z=new Vector3(0,0,d/2);
            Face(center,X,Y,Z,c);Face(center,-X,Z,Y,c);Face(center,Y,Z,X,c);Face(center,-Y,X,Z,c);Face(center,Z,X,Y,c);Face(center,-Z,Y,X,c);
        }
        void Face(Vector3 center,Vector3 n,Vector3 a,Vector3 b,Color32 c){
            int k=points.Count;
            points.Add(center+n-a-b);points.Add(center+n+a-b);points.Add(center+n+a+b);points.Add(center+n-a+b);
            faces.Add(k);faces.Add(k+1);faces.Add(k+2);faces.Add(k);faces.Add(k+2);faces.Add(k+3);
            uv.Add(new Vector2(0,0));uv.Add(new Vector2(1,0));uv.Add(new Vector2(1,1));uv.Add(new Vector2(0,1));
            for(int j=0;j<4;j++){dims.Add(new Vector3(a.magnitude*2,b.magnitude*2,0));tint.Add(c);normals.Add(n.normalized);}
        }
        float wallZ;
        void Layer(float x,float y,float width,float h,float depth,int rgb,int tag=166)=>
            Box(x,y,wallZ-depth/2+.01f,width,h,depth+.02f,rgb,tag);
        // a..b: duvarın x aralığı, wall: koridora bakan yüz (oyuncu eksi z tarafında)
        public void Fill(float a,float b,float height,float wall,bool grille){
            float w=b-a,m=(a+b)/2;
            wallZ=wall;
            Layer(m,height/2,w,height,.03f,Black);
            Layer(m,2.55f,w-.05f,3.62f,.10f,Steel);
            Layer(m,2.68f,w-.14f,3.05f,.155f,Pale);
            Layer(m,1.89f,w-.15f,.285f,.182f,Band);
            Layer(m,1.60f,w-.15f,.065f,.176f,Black);
            foreach(int s in new[]{-1,1}){
                float x=m+s*(w/2-.15f);
                Layer(x,2.83f,.075f,2.66f,.19f,Edge);
                for(int j=0;j<5;j++)Layer(x,2.2f+j*.44f,.05f,.07f,.215f,Black);
            }
            if(grille){
                float g=Mathf.Min(1.25f,w-.62f);
                Layer(m,3.07f,g,1.16f,.205f,Edge);
                for(int j=0;j<10;j++)Layer(m,2.60f+.105f*j,g-.16f,.058f,.235f,Black);
                Layer(m+g*.36f,3.55f,.09f,.06f,.245f,Ice,110);
            }else{
                Layer(m,2.98f,w-.95f,1.26f,.178f,0x8b979e);
                foreach(int s in new[]{-1,1})foreach(int k in new[]{-1,1})
                    Layer(m+s*((w-.95f)/2-.1f),2.98f+k*.52f,.055f,.055f,.20f,Black);
            }
            Layer(m,.42f,w,.76f,.25f,Edge);
            Layer(m,.54f,w,.13f,.30f,Black);
            Layer(m,.13f,w,.10f,.27f,Brass,200);
            Layer(m,height-.13f,w,.24f,.27f,Black);
            Layer(m,height-.29f,w,.05f,.22f,Steel);
        }
    }
    static void CorridorSides(Vector3 foot,float inner,float outer,float height,float half,Transform art,List<Object> owned){
        Material coat=null;
        var structure=GameObject.Find("Karantina • Mimari");
        if(structure)foreach(var r in structure.GetComponentsInChildren<MeshRenderer>(true))
            if(r.name.StartsWith("Sektör")){coat=r.sharedMaterial;break;}
        if(!coat)return;
        var s=new Lining();
        s.Fill(foot.x+inner,foot.x+outer,height,foot.z-half,true);
        s.Fill(foot.x-outer,foot.x-inner,height,foot.z-half,false);
        var mesh=new Mesh{name="Koridor • Kapı yanları"};
        mesh.SetVertices(s.points);mesh.SetNormals(s.normals);mesh.SetColors(s.tint);
        mesh.SetUVs(0,s.uv);mesh.SetUVs(1,s.dims);mesh.SetTriangles(s.faces,0);
        owned.Add(mesh);
        var go=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));
        go.GetComponent<MeshFilter>().sharedMesh=mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial=coat;
        go.transform.SetParent(art,true);
    }
}
