using System.Collections.Generic;
using UnityEngine;

// R08 only. Mount the lining on the inside of the existing collision shell.
internal sealed class AtriumSurface
{
    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Vector2> uv = new List<Vector2>();
    readonly List<Color> colors = new List<Color>();
    readonly List<int> indices = new List<int>();
    Vector3 origin, right, inward;
    float width, height;

    public static void Build(Transform parent,List<Object> owned)
    {
        var hall=GameObject.Find("R08  Ana hal");
        var walls=GameObject.Find("Duvarlar");
        var shader=Resources.Load<Shader>("AtriumSurface");
        var panel=Resources.Load<Texture2D>("R8M09C");
        var tiles=Resources.Load<Texture2D>("R8M09E");
        if(!hall || !walls || !shader || !panel || !tiles)return;
        var surface=new AtriumSurface();
        var floor=new Material(shader){mainTexture=tiles};
        floor.SetFloat("_Floor",1);
        owned.Add(floor);
        foreach(Transform t in hall.transform){
            // The four shaft liners end flush with the slabs, under the railing.
            // Recess their top edges by 2 cm while keeping the bottom fixed.
            if(t.name=="Zemin" && Mathf.Abs(t.position.y+4)<.001f &&
                Mathf.Abs(t.localScale.y-8)<.001f){
                t.localScale-=Vector3.up*.02f;
                t.position-=Vector3.up*.01f;
            }
            if(t.name=="Zemin" && Mathf.Abs(t.position.y+.125f)<.01f &&
                t.TryGetComponent<Renderer>(out var r))r.sharedMaterial=floor;
        }
        foreach(Transform t in walls.transform){
            Vector3 p=t.position, s=t.lossyScale;
            if(Mathf.Abs(p.y+s.y*.5f-14)>.01f)continue;
            Vector3 normal;
            float length;
            if(Mathf.Abs(Mathf.Abs(p.x)-14)<.01f && p.z>40 && p.z<68 && s.x<.6f){
                normal=p.x>0?Vector3.left:Vector3.right;
                length=s.z;
            }else if(Mathf.Abs(Mathf.Abs(p.z-54)-14)<.01f && Mathf.Abs(p.x)<14 && s.z<.6f){
                normal=p.z>54?Vector3.back:Vector3.forward;
                length=s.x;
            }else continue;
            surface.Wall(p,normal,length,14-s.y);
        }
        if(surface.vertices.Count==0)return;
        var mesh=new Mesh{name="R8 • Servis hatları ve emaye paneller",
            indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        mesh.SetVertices(surface.vertices);
        mesh.SetUVs(0,surface.uv);
        mesh.SetColors(surface.colors);
        mesh.SetTriangles(surface.indices,0);
        var mat=new Material(shader){mainTexture=panel};
        owned.Add(mesh);owned.Add(mat);
        var go=new GameObject(mesh.name);
        go.transform.SetParent(parent,false);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial=mat;
    }

    void Wall(Vector3 p,Vector3 normal,float length,float sill)
    {
        inward=normal;
        right=Vector3.Cross(normal,Vector3.up);
        var start=new Vector3(p.x,0,p.z)+normal*.254f-right*(length*.5f);
        int count=Mathf.Max(1,Mathf.RoundToInt(length/6.7f));
        width=length/count;
        for(int i=0;i<count;i++){
            Vector3 foot=start+right*(i*width);
            origin=foot+Vector3.up*sill;
            height=6.25f-sill;
            if(sill<.01f)Bay();
            else{
                // Recessed observation band above each clear door opening.
                Plate(125,0,1218,756,.012f,0,.42f,0,0,125,0,1218,228);
                Glass(0,756);
                Plate(125,694,1218,756,.085f,0,1,0,0,125,197,1218,227);
            }
            origin=foot+Vector3.up*6.25f;
            height=6.25f;
            Bay();
            origin=foot+Vector3.up*12.5f;
            height=1.5f;
            Plate(125,0,1218,756,.06f,0,.67f,0,0,125,443,1218,527);
            Plate(125,0,1218,100,.18f,0,.9f,0,0,125,0,1218,28);
            Plate(125,648,1218,756,.16f,0,1,0,0,125,723,1218,754);
        }
    }

    void Bay()
    {
        Plate(125,0,1218,756,.004f,0,.43f);
        Glass(0,227);
        Plate(125,0,166,756,.17f);
        Plate(1176,0,1218,756,.17f);
        Plate(166,201,1176,231,.14f);
        Plate(166,721,1176,756,.16f);
        for(int i=0;i<3;i++){
            int l=i==0?168:i==1?533:870;
            int r=i==0?473:i==1?810:1174;
            Plate(l,232,r,441,.118f,14,1,5,i==1?1:0);
            Plate(l,529,r,719,.118f,14,1,5);
            int vent=232+346*i;
            Plate(vent,454,vent+170,515,.065f,5);
            for(int j=0;j<12;j++){
                int x=vent+20+j*12;
                Plate(x,469,x+5,501,.085f,0,1.3f,0,0,254,470,257,500);
            }
        }
        foreach(int x in new[]{474,811}){
            for(int j=0;j<2;j++){
                int y=j==0?232:529;
                int end=j==0?443:721;
                Plate(x+8,y,x+26,end,.056f);
                Plate(x+35,y,x+54,end,.058f);
                Plate(x+1,y+39,x+58,y+61,.09f,2);
                Plate(x+1,end-51,x+58,end-31,.09f,2);
            }
        }
        Plate(702,398,748,442,.15f,4,1,2,1);
    }

    void Glass(int top,int bottom)
    {
        float h=(bottom-top)/227f;
        Plate(166,top,1176,bottom,.045f,0,1,0,2,166,0,1176,227);
        foreach(int x in new[]{479,817})
            Plate(x,top+28*h,x+43,top+201*h,.108f,4,1,0,0,x,28,x+43,201);
        Plate(166,top,1176,top+28*h,.115f,0,1,0,0,166,0,1176,28);
    }

    // Atlas coordinates are measured from the upper left. Extrude a clipped
    // octagon with a narrow bevel, using the painted edges for the side UVs.
    void Plate(float x,float y,float x2,float y2,float depth,float cut=0,float shade=1,
        float bevel=0,float kind=0,float u=-1,float v=0,float u2=0,float v2=0)
    {
        if(u<0){u=x;u2=x2;v=y;v2=y2;}
        int first=vertices.Count, n=cut>0?8:4;
        int rings=bevel>0?3:2;
        for(int ring=0;ring<rings;ring++){
            float b=ring==0?bevel:0;
            float z=ring==0?depth:ring==rings-1?0:depth-.027f;
            for(int j=0;j<n;j++){
                int k=n==4?j*2:j;
                float a=k==0||k==5?x+cut:k==1||k==4?x2-cut:k<4?x2-b:x+b;
                float t=k==2||k==7?y+cut:k==3||k==6?y2-cut:k<2?y+b:y2-b;
                vertices.Add(origin+right*((a-125)*width/1093)+Vector3.up*((756-t)*height/756)+inward*z);
                uv.Add(new Vector2(Mathf.Lerp(u,u2,(a-x)/(x2-x))/1344,1-Mathf.Lerp(v,v2,(t-y)/(y2-y))/756));
                colors.Add(new Color(shade*(ring==0?1:ring==1 && bevel>0?.81f:.34f),kind,0,1));
            }
            if(ring==0){
                for(int j=1;j<n-1;j++)Tri(first,first+j,first+j+1);
            }else for(int j=0;j<n;j++){
                int a=first+(ring-1)*n+j,bx=first+(ring-1)*n+(j+1)%n;
                Tri(a,a+n,bx);Tri(bx,a+n,bx+n);
            }
        }
    }
    void Tri(int a,int b,int c){indices.Add(a);indices.Add(b);indices.Add(c);}
}
