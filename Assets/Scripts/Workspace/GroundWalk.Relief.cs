using System.Collections.Generic;
using UnityEngine;

public partial class GroundWalk
{
    // Reference space is measured in source texels from the upper left.
    // The third coordinate is relief in metres, towards the player or upwards.
    sealed class YardRelief
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> indices = new List<int>();
        readonly List<Color32> shades = new List<Color32>();
        Vector3 origin, right, down, normal;
        float tone;
        bool terrain;

        void Frame(Vector3 topLeft,Vector3 dx,Vector3 dy,float shade)
        {
            origin=topLeft;right=dx;down=dy;
            normal=Vector3.Cross(dx.normalized,dy.normalized);
            tone=shade;
        }
        void Point(Vector3 v,float shade)
        {
            Vector3 world=origin+right*v.x+down*v.y+normal*v.z;
            if(terrain){
                world.y+=Mathf.Clamp((world.z+54)*.25f,-2,0);
                if(world.z>=-62.01f && world.z<=-53.99f)world.y+=.007f;
            }
            vertices.Add(world);
            uv.Add(new Vector2(v.x/864f,1-v.y/1152f));
            shades.Add(new Color32(255,255,255,(byte)Mathf.Clamp(160*shade*tone,0,255)));
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float shade=1)
        {
            int j=vertices.Count;
            Point(a,shade);Point(b,shade);Point(c,shade);Point(d,shade);
            indices.Add(j);indices.Add(j+1);indices.Add(j+2);
            indices.Add(j);indices.Add(j+2);indices.Add(j+3);
        }
        void Panel(float x,float y,float endX,float endY,float depth,float baseZ,float shade=1)
        {
            var a=new Vector3(x,y,depth);var b=new Vector3(endX,y,depth);
            var c=new Vector3(endX,endY,depth);var d=new Vector3(x,endY,depth);
            Quad(a,b,c,d,shade);
            if(depth<=baseZ)return;
            Vector3 dz=Vector3.forward*(depth-baseZ);
            Quad(a,a-dz,b-dz,b,.91f);Quad(b,b-dz,c-dz,c,.6f);
            Quad(c,c-dz,d-dz,d,.43f);Quad(d,d-dz,a-dz,a,.72f);
        }

        // Clockwise quarter-turn into the runway grid. Clip the white margins in geometry.
        public void Deck(float x,float z,float width,float length,int variant)
        {
            terrain=true;
            float sign=(variant&1)==0?1:-1;
            var dx=Vector3.forward*(sign*length/792);
            var dy=Vector3.right*(sign*width/1080);
            float impact=Mathf.Clamp01(1-Vector2.Distance(new Vector2(x,z),new Vector2(-4,-70))/4.7f);
            Frame(new Vector3(x,0,z)-dx*432-dy*576,dx,dy,(.92f+.04f*(variant%4))*(1-.71f*impact));
            const float rim=.019f, core=.011f, bed=.003f;
            void Strip(int y,int l,int r,int y2,int l2,int r2,float h,float shade=1)
            {
                Quad(new Vector3(l,y,h),new Vector3(r,y,h),new Vector3(r2,y2,h),new Vector3(l2,y2,h),shade);
            }
            Strip(42,99,757,82,59,757,rim);
            Strip(82,59,757,108,42,784,rim);
            Strip(108,42,821,1054,42,821,bed,.56f);
            Strip(1054,42,821,1110,99,765,rim);
            // Split both steel rails around four sunken lifting pockets.
            foreach(int left in new[]{42,746}){
                int right=left==42?118:821;
                int outer=left==42?42:786, end=left==42?78:821;
                Panel(outer,108,end,292,rim,bed);
                Panel(outer,397,end,773,rim,bed);
                Panel(outer,878,end,1054,rim,bed);
                foreach(int y in new[]{306,787}){
                    Panel(left,y-14,right,y,rim,bed);
                    Panel(left,y+78,right,y+91,rim,bed);
                    Panel(left,y,left+14,y+78,rim,bed);
                    Panel(right-14,y,right,y+78,rim,bed);
                }
            }
            Panel(78,108,786,292,core,bed);
            Panel(118,292,746,397,core,bed);
            Panel(78,397,786,773,core,bed);
            Panel(118,773,746,878,core,bed);
            Panel(78,878,786,1054,core,bed);
        }
        public void Hatch(){
            var dx=Vector3.right*(2.34f/576);
            var dy=Vector3.down*(2.98f/854);
            Frame(new Vector3(-4,-.46f,-68.676f)-432*dx-580*dy,dx,dy,1.15f);
            // Crop out the stationary gasket and leave the four clipped corners open.
            Panel(144,216,720,944,.01f,0);
            Quad(new Vector3(207,153,.01f),new Vector3(657,153,.01f),new Vector3(720,216,.01f),new Vector3(144,216,.01f));
            Quad(new Vector3(144,944,.01f),new Vector3(720,944,.01f),new Vector3(657,1007,.01f),new Vector3(207,1007,.01f));
            foreach(int y in new[]{301,444,684,827})
                Panel(165,y,698,y+32,.074f,.01f);
            Panel(310,499,553,665,.055f,.01f);
            foreach(int x in new[]{247,617}){
                Panel(x-25,220,x+25,940,.091f,.01f);
                Panel(x-32,159,x+32,230,.135f,.01f);
                Panel(x-32,934,x+32,998,.135f,.01f);
            }
        }
        public void Gate()
        {
            // Only the leaf occupies this rectangle in A03. The jambs stay on the building.
            var dx=Vector3.right*(7.96f/705);
            var dy=Vector3.down*(5.96f/563);
            Frame(new Vector3(-3.98f,5.98f,-8.27f)-80*dx-293*dy,dx,dy,1.12f);
            Panel(80,293,785,856,.012f,0,.68f);
            foreach(int x in new[]{80,434}){
                foreach(int y in new[]{293,481,669}){
                    Panel(x,y,x+350,y+186,.057f,.012f);
                    Panel(x,y,x+350,y+19,.115f,.057f);
                    Panel(x,y+19,x+35,y+186,.10f,.057f);
                    Panel(x+308,y+19,x+350,y+186,.10f,.057f);
                    int rail=x==80?102:550;
                    foreach(int offset in new[]{72,108})
                        Panel(rail,y+offset,rail+211,y+offset+12,.15f,.057f);
                }
                Panel(x,837,x+350,855,.12f,.057f);
            }
        }
        public Mesh MeshFor(string label)
        {
            var m=new Mesh{name=label,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            m.SetVertices(vertices);m.SetUVs(0,uv);m.SetColors(shades);m.SetTriangles(indices,0);
            m.RecalculateNormals();m.RecalculateBounds();
            return m;
        }
    }

    void BuildReferences()
    {
        void Attach(YardRelief data,string label,string image,int id,Vector2 grid,Transform parent=null)
        {
            var mesh=data.MeshFor(label);
            yardMeshes.Add(mesh);
            var mat=new Material(Resources.Load<Shader>("YardRelief"));
            mat.mainTexture=Resources.Load<Texture2D>("YardKit/"+image);
            mat.SetVector("_Grid",new Vector4(grid.x,grid.y,0,0));
            surfaces[id]=mat;
            var go=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(parent?parent:yard,true);
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial=mat;
        }
        var door=new YardRelief();
        door.Hatch();
        Attach(door,"A10 / İç zırh","A10",-610,new Vector2(432,576),hatch);
        // A03 kapısı iki kanat ve dönen kilit olarak GroundWalk.Locks.cs içinde kuruluyor.
        var floor=new YardRelief();
        // Rows stop at each grade change. The central lock and passage retain their metal floor.
        for(int row=0;row<35;row++){
            float z=-77+row*2;
            for(int i=0;i<12;i++){
                float x=(i-5.5f)*(8f/3);
                floor.Deck(x,z,8f/3,2,(row*17+i*13+row*i)%7);
            }
            if(z< -32)foreach(int side in new[]{-1,1})floor.Deck(side*17,z,2,2,row%7);
        }
        Attach(floor,"A02 • Pist ve giriş döşemesi","A02",-602,new Vector2(140,182));
    }
}
