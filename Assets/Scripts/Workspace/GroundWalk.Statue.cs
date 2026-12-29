using System;
using UnityEngine;

// Ana kapının önündeki meydanda duran Lider heykeli. Ağ Resources/leader_statue dosyasında durur, ileri yönü +z.
public partial class GroundWalk
{
    // 180: gelen oyuncuya bakar. 0: kapıya bakar.
    const float StatueYaw=180;
    static readonly Vector3 statuePoint=new Vector3(0,0,-20);

    // Dosyalar yerindeyse kaba blok anıt çizilmez.
    static bool StatueReady=>Resources.Load<TextAsset>("leader_statue") && Resources.Load<Shader>("LeaderStone");

    void BuildStatue(){
        var file=Resources.Load<TextAsset>("leader_statue");
        var shader=Resources.Load<Shader>("LeaderStone");
        if(!file || !shader){Debug.LogWarning("Lider heykeli eksik, blok yer tutucu kaldı.");return;}
        var data=file.bytes;
        int count=BitConverter.ToInt32(data,0),indices=BitConverter.ToInt32(data,4),at=8;
        float Next(){float x=BitConverter.ToSingle(data,at);at+=4;return x;}
        var low=new Vector3(Next(),Next(),Next());
        var span=new Vector3(Next(),Next(),Next());
        var points=new Vector3[count];var normals=new Vector3[count];
        var tint=new Color32[count];var faces=new int[indices];
        float Step(){float x=BitConverter.ToUInt16(data,at)/65535f;at+=2;return x;}
        for(int i=0;i<count;i++){float x=Step(),y=Step(),z=Step();points[i]=low+new Vector3(x*span.x,y*span.y,z*span.z);}
        for(int i=0;i<count;i++,at+=3)normals[i]=new Vector3((sbyte)data[at],(sbyte)data[at+1],(sbyte)data[at+2])/127f;
        for(int i=0;i<count;i++,at+=4)tint[i]=new Color32(data[at],data[at+1],data[at+2],data[at+3]);
        for(int i=0;i<indices;i++,at+=2)faces[i]=BitConverter.ToUInt16(data,at);
        Resources.UnloadAsset(file);
        var mesh=new Mesh{name="Lider heykeli",vertices=points,normals=normals,colors32=tint,triangles=faces};
        mesh.RecalculateBounds();mesh.UploadMeshData(true);yardMeshes.Add(mesh);
        var stone=new Material(shader);surfaces[-519]=stone;
        var statue=new GameObject("Lider heykeli",typeof(MeshFilter),typeof(MeshRenderer),typeof(BoxCollider));
        statue.transform.SetParent(yard,false);
        statue.transform.SetPositionAndRotation(statuePoint,Quaternion.Euler(0,StatueYaw,0));
        statue.GetComponent<MeshFilter>().sharedMesh=mesh;
        statue.GetComponent<MeshRenderer>().sharedMaterial=stone;
        // Bacaklar ve pelerin; kaidenin ve gövdenin eski çarpışması yerinde.
        var body=statue.GetComponent<BoxCollider>();
        body.center=new Vector3(0,4.5f,-.25f);body.size=new Vector3(3.1f,7,2.7f);

        // Gri yer tutucular görünmez olur, çarpışmaları kalır.
        foreach(var root in gameObject.scene.GetRootGameObjects()){
            if(root.transform==yard)continue;
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true)){
                var p=r.transform.position;
                if(r.name=="Blok" && Mathf.Abs(p.x)<.05f && Mathf.Abs(p.z+20)<.05f)r.forceRenderingOff=true;
            }
        }
    }
}
