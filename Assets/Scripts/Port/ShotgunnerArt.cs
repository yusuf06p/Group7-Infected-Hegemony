using UnityEngine;

namespace Hegemony.Port
{
    // Source sheets have different margins and scales. Keep a common pivot and
    // pixels/metre throughout each sequence, including foreshortened falls.
    public static class ShotgunnerArt
    {
        const int W=144,H=156,Stride=W*6;
        static Texture2D gun, standing, atlas;
        static SpriteSetData set;
        public static Texture2D Weapon {
            get {
                if(!gun){
                    var src=new Sheet("gun");
                    var pixels=new Color32[192*56];
                    for(int y=0;y<56;y++)
                        for(int x=0;x<192;x++)
                            pixels[(55-y)*192+x]=src.Sample(576+(x-95.5f)*5.6f,457+(y-27.5f)*5.6f);
                    Fringe(pixels,192,0,0,192,56);
                    gun=Texture("SG09",192,56,pixels);
                }
                return gun;
            }
        }

        // Yerde dik duran tüfek: dipçik altta, namlu yukarıda.
        public static Texture2D Standing {
            get {
                if(!standing){
                    int w=Weapon.width,h=Weapon.height;
                    var from=Weapon.GetPixels32();
                    var to=new Color32[w*h];
                    for(int y=0;y<h;y++)
                        for(int x=0;x<w;x++)
                            to[x*h+h-1-y]=from[y*w+x];
                    standing=Texture("SG09 • Dik",h,w,to);
                }
                return standing;
            }
        }

        static Texture2D Texture(string name,int w,int h,Color32[] pixels){
            var t=new Texture2D(w,h,TextureFormat.RGBA32,false){
                name=name,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            t.SetPixels32(pixels);
            t.Apply(false,false);
            return t;
        }

        internal class Sheet {
            readonly int w,h;
            readonly Color32[] pixels;
            public Sheet(string key,string folder="SG"){
                var data=Resources.Load<TextAsset>("Port/"+folder+"/"+key);
                var t=new Texture2D(2,2);
                t.LoadImage(data.bytes);
                w=t.width; h=t.height;
                pixels=t.GetPixels32();
                Object.Destroy(t);
                Resources.UnloadAsset(data);
            }
            public Color32 Sample(float x,float y){
                if(x<0 || y<0 || x>=w || y>=h)return default;
                var c=pixels[(h-1-(int)y)*w+(int)x];
                return c.r>92 && c.b>92 && c.g<100 && c.b>c.g+60 ? default : c;
            }
        }

        // The sheets are painted on magenta. Pixels along the outline are blends of the figure and
        // that backdrop: drop the ones that are mostly backdrop, take the magenta out of the rest.
        // Only two pixels in from the outline are touched, so painted colours inside stay as they are.
        internal static void Fringe(Color32[] px,int stride,int x0,int y0,int w,int h){
            var open=new bool[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)open[y*w+x]=px[(y0+y)*stride+x0+x].a==0;
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                if(open[y*w+x])continue;
                int i=(y0+y)*stride+x0+x;
                var c=px[i];
                int key=Mathf.Min(c.r,c.b)-c.g;
                if(key<=4)continue;
                bool edge=false;
                for(int v=Mathf.Max(0,y-2);v<=Mathf.Min(h-1,y+2) && !edge;v++)
                    for(int u=Mathf.Max(0,x-2);u<=Mathf.Min(w-1,x+2);u++)
                        if(open[v*w+u]){edge=true;break;}
                if(!edge)continue;
                if(key>100){px[i]=default;continue;}
                c.r=(byte)(c.r-key);c.b=(byte)(c.b-key);
                px[i]=c;
            }
        }

        public static Color PlasmaRed {
            get {
                var rgb=PortData.Root.plasma.lightColor;
                return new Color(rgb[0],rgb[1],rgb[2]);
            }
        }

        static void Build(){
            int slot=0;
            Color32 red=PlasmaRed;
            var front=new Sheet("front");
            const int atlasHeight=H*7;
            var pixels=new Color32[Stride*atlasHeight];
            FrameData Add(Sheet src,int cx,int cy,float height,int left=0,int right=1152,
                          int row=0,int rows=1,float fold=0,float duration=1,int headX=0,int neckY=0){
                int sx=slot%6*W,sy=slot/6*H;
                slot++;
                int top=H,bottom=0;
                float scale=height/138;
                for(int y=0;y<H;y++){
                    for(int x=0;x<W;x++){
                        float u=x+.5f-W/2,v=y+.5f-H/2;
                        float px=cx+u*scale,py=cy+v*scale;
                        if(px<left || px>=right || (rows==2 && (py<row*432 || py>=(row+1)*432)))continue;
                        var c=src.Sample(px,py);
                        if(c.a==0)continue;
                        if(src==front && px>=640 && py<465){
                            // Match the two poses. Only tint the extra light on the face and gloves.
                            var basePixel=front.Sample(px-640,py);
                            int gain=c.r-basePixel.r;
                            if(Mathf.Abs(px-960)<112 && Mathf.Abs(py-321)<82 && c.r>155 && c.r>c.b+12){
                                float hot=Mathf.SmoothStep(0,1,Mathf.InverseLerp(85,226,c.b));
                                c.g=(byte)Mathf.Lerp(red.g*c.r/255f,c.r*.94f,hot);
                                c.b=(byte)Mathf.Lerp(red.b*c.r/255f,c.r*.94f,hot);
                            }else if(basePixel.a!=0 && gain>10 && c.r>c.g && c.g>basePixel.g){
                                c.g=(byte)Mathf.Min(c.g,basePixel.g+gain*red.g/255);
                                c.b=(byte)Mathf.Min(c.b,basePixel.b+gain*red.b/255);
                            }
                        }
                        // Per-pose helmet bounds in source coordinates for close fatal hits.
                        if(neckY>0 && Mathf.Abs(px-headX)<39){
                            float edge=neckY-(x*7%5);
                            if(py<edge)continue;
                            if(py<edge+7 && Mathf.Abs(px-headX)<28)c=PortFX.Blood;
                        }
                        pixels[(atlasHeight-1-sy-y)*Stride+sx+x]=c;
                    }
                }
                Fringe(pixels,Stride,sx,atlasHeight-sy-H,W,H);
                for(int y=0;y<H;y++)
                    for(int x=0;x<W;x++)
                        if(pixels[(atlasHeight-1-sy-y)*Stride+sx+x].a!=0){
                            top=Mathf.Min(top,y);bottom=Mathf.Max(bottom,y);
                        }
                return new FrameData{sx=sx,sy=sy,w=W,h=H,sw=W,sh=H,d=duration,info=true,
                    rx=40,rw=64,ry=top,top=top,rh=bottom-top+1,hl=60,hr=84,
                    bb=bottom-Mathf.RoundToInt((bottom-top)*fold)};
            }
            FrameData[] Death(Sheet src,int count,float height,float fold,(int x,int y)[] cuts=null){
                var result=new FrameData[count];
                for(int i=0;i<count;i++){
                    int x=i%3*384,row=i/3;
                    result[i]=Add(src,x+192,216+row*432,height,x,x+384,row,2,
                        fold:i==count-1?fold:i==count-2?fold*.35f:0,
                        headX:cuts==null?0:cuts[i].x,neckY:cuts==null?0:cuts[i].y);
                }
                return result;
            }
            AnimData Clip(string name,float speed,bool loop,params FrameData[] frames){
                return new AnimData{name=name,speed=speed,loop=loop,frames=frames};
            }
            var walk=new Sheet("walk");
            var hurt=new Sheet("hurt");
            var fall=new Sheet("fall");
            var launch=new Sheet("launch");
            var flat=Death(fall,5,387,.52f);
            var seated=Death(launch,6,398,.23f);
            var flatHit=Death(fall,5,387,.52f,new[]{(203,103),(592,133),(975,176),(204,637),(575,669)});
            var seatedHit=Death(launch,6,398,.23f,new[]{(222,105),(611,108),(1007,136),(238,572),(597,615),(975,632)});
            var idle=new Sheet("idle");
            var back=new Sheet("back");
            var aim=new Sheet("aim");
            var pump=new Sheet("pump");
            var rest=Add(new Sheet("base"),432,604,990);
            var a=Add(idle,288,453,742,0,576);
            var b=Add(idle,864,453,742,576);
            set=new SpriteSetData{name="Shotgunner",pixelSize=PortData.Root.soldier.sprite.pixelSize,
                centered=true,billboard=2,anims=new[]{
                    Clip("idle_front",3,true,rest,a,rest,b),
                    Clip("idle_back",2,true,Add(back,288,453,742,0,576),Add(back,864,453,742,576)),
                    Clip("walk",8,true,Add(walk,288,222,388,0,576,0,2),Add(walk,864,222,388,576,1152,0,2),
                        Add(walk,288,654,388,0,576,1,2),Add(walk,864,654,388,576,1152,1,2)),
                    Clip("hurt",8,false,Add(hurt,302,451,742,0,576),Add(hurt,835,451,742,576)),
                    Clip("aim",6,false,Add(aim,196,467,710,0,384),Add(front,320,502,824,0,640)),
                    Clip("shoot_front",10,false,Add(front,960,502,824,640,1280,duration:.75f),
                        Add(aim,936,467,710,756,duration:1.8f),
                        Add(pump,250,453,742,0,576,duration:1.8f),Add(pump,826,453,742,576,duration:1.9f)),
                    Clip("death_fall",10,false,flat[0],flat[1],flat[2]),
                    Clip("death_launch",9,false,seated[0],seated[1],seated[2],seated[3]),
                    Clip("death_flat",10,false,flat[3],flat[4]),
                    Clip("death_sit",9,false,seated[4],seated[5]),
                    Clip("death_fall_hit",10,false,flatHit[0],flatHit[1],flatHit[2]),
                    Clip("death_launch_hit",9,false,seatedHit[0],seatedHit[1],seatedHit[2],seatedHit[3]),
                    Clip("death_flat_hit",10,false,flatHit[3],flatHit[4]),
                    Clip("death_sit_hit",9,false,seatedHit[4],seatedHit[5])
                }};
            atlas=Texture("Shotgunner",Stride,atlasHeight,pixels);
        }

        public static void Bind(Sprite3DView view){
            if(!atlas)Build();
            view.sheet=atlas;
            view.set=set;
            view.offset=Vector2.zero;
            view.flipH=false;
            view.anim=new SpriteAnimator(set);
            view.anim.Play("idle_front");
        }
    }
}
