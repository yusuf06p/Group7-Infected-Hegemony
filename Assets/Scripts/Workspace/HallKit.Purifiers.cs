using UnityEngine;

internal sealed partial class HallKit
{
    void Purifiers(Transform art){
        var group=GameObject.Find("Donanım");
        var glass=Resources.Load<Shader>("PurifierGlass");
        if(!group || !glass)return;
        var window=new Material(glass);
        assets.Add(window);
        var liquid=new Material(material);
        assets.Add(liquid);
        liquid.SetFloat("_Leak",1);
        foreach(Transform block in group.transform){
            Vector3 p=block.position;
            if((p.x!=18 && p.x!=24 && p.x!=30) || (p.z!=50 && p.z!=59)
               || block.localScale.x!=3 || block.localScale.z!=3)continue;
            bool broken=block.localScale.y<2;
            var root=new GameObject(broken?"M10 • Kırık arıtıcı":"M10 • Öz arıtıcı").transform;
            root.SetParent(art,false);
            TankFrame(broken);
            Flush("Emaye ve çelik",root);
            TankWindow(broken,window,root);
            root.position=new Vector3(p.x,0,p.z);
            root.rotation=Quaternion.Euler(0,p.z<54?180:0,0);
            if(broken)TankSpill(root,liquid);
            block.GetComponent<Renderer>().forceRenderingOff=true;
        }
    }

    // Model in metres around the local Y axis. Front faces the central aisle.
    void TankFrame(bool broken){
        void Drum(float y,float r,float h,int paint,bool lit=false){
            At(Vector3.zero,0,90);
            Part(0,0,y,2*r,2*r,h,paint,glow:lit,sides:24);
        }
        void Pipe(Vector3 a,Vector3 b,float r,int paint){
            origin=(a+b)*.5f;
            rotation=Quaternion.FromToRotation(Vector3.forward,b-a);
            Part(0,0,0,r*2,r*2,(b-a).magnitude+.012f,paint,sides:10);
        }
        Drum(.11f,1.27f,.22f,Ink);
        Drum(.33f,1.23f,.31f,White);
        Drum(.51f,1.17f,.09f,Grey);
        Drum(.59f,1.13f,.10f,Navy);
        Drum(.66f,1.04f,.05f,Steel);
        Drum(.693f,.97f,.022f,0x935020,true);
        if(broken)Drum(.706f,.995f,.004f,0xffae31,true);
        float end=broken?1.08f:2.75f;
        Drum((end+.68f)/2,.205f,end-.68f,0xb56c22,true);
        foreach(float y in new[]{.73f,end-.08f})Drum(y,.35f,.078f,Steel);
        if(!broken){
            Drum(2.76f,1.12f,.16f,Navy);
            Drum(2.86f,1.17f,.08f,Steel);
            Drum(3.07f,1.13f,.37f,White);
            Drum(3.29f,1.06f,.10f,Grey);
            Drum(3.37f,.91f,.09f,White);
            Drum(3.45f,.62f,.10f,Steel);
            for(int s=-1;s<=1;s+=2){
                float z=s*.26f;
                var a=new Vector3(.10f*s,3.5f,z);
                var b=a+Vector3.up*.27f;
                var c=b+new Vector3(.14f*s,.14f,0);
                var d=c+Vector3.right*(.75f*s);
                var e=d+new Vector3(.14f*s,-.14f,0);
                Pipe(a,b,.095f,Edge);Pipe(b,c,.095f,Edge);Pipe(c,d,.095f,Edge);
                Pipe(d,e,.095f,Edge);Pipe(e,e-Vector3.up*.87f,.095f,Edge);
                Pipe(a,a+Vector3.up*.09f,.16f,Navy);
                Pipe(c,c+Vector3.right*(.06f*s),.13f,Steel);
                Pipe(d,d-Vector3.right*(.06f*s),.13f,Steel);
            }
        }
        for(int i=0;i<12;i++){
            At(Vector3.zero,i*30);
            Part(0,.34f,1.219f,.60f,.30f,.055f,White,.034f);
            Bolt(.23f,.42f,1.26f,.032f);
            Part(0,.59f,1.133f,.18f,.03f,.022f,Ice,glow:true);
            if(i%2==1){
                Part(0,.31f,1.27f,.29f,.29f,.11f,Navy,sides:10);
                Part(0,.31f,1.37f,.18f,.18f,.24f,Edge,sides:10);
                Part(0,.16f,1.45f,.18f,.34f,.18f,Steel,.045f);
                Part(0,.04f,1.45f,.39f,.08f,.35f,Navy,.03f);
            }
            if(!broken){
                Part(0,3.07f,1.119f,.57f,.355f,.061f,White,.025f);
                Part(0,3.04f,1.155f,.56f,.072f,.022f,Steel);
                Part(0,3.04f,1.17f,.55f,.035f,.012f,Ice,glow:true);
                Bolt(.224f,3.19f,1.16f,.031f);
                Part(0,2.765f,1.13f,.17f,.027f,.02f,Ice,glow:true);
            }
            if(i%2==0){
                Part(0,(end+.7f)/2,.33f,.055f,end-.7f,.055f,Edge);
                float top=broken?(i==0?.74f:1.19f):3.23f;
                Part(0,(top+.49f)/2,1.064f,.13f,top-.49f,.106f,Navy,.022f);
                Part(0,(top+.49f)/2,1.124f,.073f,top-.49f,.021f,Steel);
                if(!broken)foreach(float y in new[]{1.12f,2.18f,2.79f}){
                    Part(0,y,1.135f,.205f,.16f,.07f,Steel,.023f);
                    Bolt(0,y,1.176f,.036f);
                }
            }
        }
        if(!broken){
            for(int i=0;i<24;i++){
                At(Vector3.zero,15*i+7.5f);
                foreach(float y in new[]{1.12f,2.18f})
                    Part(0,y,1.03f,.278f,.089f,.055f,Navy);
            }
            At(Vector3.zero,20);
            Part(0,.39f,1.31f,.12f,.12f,.25f,Steel,sides:10);
            for(int i=0;i<8;i++){
                float a=i*Mathf.PI/4;
                Part(-.166f*Mathf.Sin(a),.39f+.166f*Mathf.Cos(a),1.44f,.145f,.04f,.04f,Ink,0,i*45);
                if(i%2==0)Part(0,.39f,1.44f,.34f,.028f,.03f,Steel,0,i*45);
            }
        }
    }

    void TankSpill(Transform root,Material liquid){
        const int honey=0xe89220,deep=0xb95c10,foam=0xffbe43;
        void Patch(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int paint){
            int n=points.Count;
            points.Add(a);points.Add(b);points.Add(c);points.Add(d);
            var col=new Color32((byte)(paint>>16),(byte)(paint>>8),(byte)paint,255);
            for(int i=0;i<4;i++)colors.Add(col);
            Tri(n,n+1,n+2);Tri(n,n+2,n+3);
        }
        Vector3[] last=null;
        void Lip(float z,float y,float half,float drift){
            var row=new Vector3[9];
            for(int i=0;i<=8;i++){
                float u=(i-4)*.25f;
                row[i]=new Vector3(u*half+drift,y-.012f*u*u,-z);
                if(last==null || i==0)continue;
                Patch(last[i-1],last[i],row[i],row[i-1],i==1||i==8?deep:honey);
                if(i==1 || i==8){
                    int k=i==1?0:8;
                    var down=new Vector3(0,-.018f,.032f);
                    Patch(last[k],row[k],row[k]+down,last[k]+down,deep);
                }
            }
            last=row;
        }
        Lip(.79f,.711f,.305f,0);
        Lip(1.06f,.713f,.283f,0);
        Lip(1.24f,.675f,.231f,.018f);
        Lip(1.34f,.59f,.185f,.031f);
        Lip(1.45f,.388f,.152f,.043f);
        Lip(1.54f,.12f,.133f,.052f);
        Lip(1.58f,.061f,.206f,.046f);
        Lip(1.71f,.039f,.327f,.021f);
        void Pool(float x,float z,float w,float depth,float y,float phase){
            var p=new Vector3(x,y,-z);
            var low=p-Vector3.up*.008f;
            Vector3 EdgeAt(int i){
                float a=i%40*Mathf.PI/20;
                float r=1+.16f*Mathf.Sin(3*a+phase)+.12f*Mathf.Cos(5*a-phase)+.063f*Mathf.Sin(9*a);
                return new Vector3(Mathf.Cos(a)*w,0,Mathf.Sin(a)*depth)*r;
            }
            for(int i=0;i<40;i++){
                var a=EdgeAt(i);var b=EdgeAt(i+1);
                Patch(p,p+b*.83f,p+a*.83f,p,honey);
                Patch(p+a*.83f,p+b*.83f,low+b*.95f,low+a*.95f,i%7==1?foam:deep);
                Patch(low+a*.95f,low+b*.95f,low+b,low+a,0x703716);
            }
        }
        float phase=root.position.z<54?.7f:2.6f;
        Pool(0,2.05f,.85f,.724f,.028f,phase);
        Pool(.041f,1.58f,.48f,.391f,.034f,2);
        Pool(-.58f,2.313f,.51f,.31f,.023f,4);
        Pool(.49f,2.58f,.37f,.29f,.019f,1);
        for(int i=0;i<9;i++){
            float a=i*2.4f+phase;
            Pool(1.17f*Mathf.Cos(a),2.18f+.814f*Mathf.Sin(a),.049f+i*.005f,.055f,.013f,a);
        }
        var flow=Flush("M10 • Taşan Öz",root);
        flow.transform.localPosition=Vector3.zero;
        flow.transform.localRotation=Quaternion.identity;
        flow.sharedMaterial=liquid;
    }
    void TankWindow(bool broken,Material glass,Transform parent,float? fill=null){
        const int n=48;
        var verts=new Vector3[n*2];
        var indices=new int[n*6];
        for(int i=0;i<n;i++){
            float a=2*Mathf.PI*i/n;
            Vector3 radial=new Vector3(Mathf.Sin(a),0,-Mathf.Cos(a));
            float top=broken?Mathf.Min(i,n-i)<4?.68f:.82f+.37f*((i*17)%11)/10f:2.72f;
            verts[2*i]=radial+Vector3.up*.68f;
            verts[2*i+1]=radial+Vector3.up*top;
            int k=i*6,v=i*2,next=(v+2)%(2*n);
            indices[k]=v;indices[k+1]=v+1;indices[k+2]=next;
            indices[k+3]=next;indices[k+4]=v+1;indices[k+5]=next+1;
        }
        var mesh=new Mesh{name="M10 • Cam",vertices=verts,triangles=indices};
        assets.Add(mesh);
        var go=new GameObject("Cam ve Öz",typeof(MeshFilter),typeof(MeshRenderer));
        go.transform.SetParent(parent,false);
        go.GetComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial=glass;
        var props=new MaterialPropertyBlock();
        props.SetFloat("_Fill",fill ?? (broken?.704f:2.01f));
        renderer.SetPropertyBlock(props);
    }
}
