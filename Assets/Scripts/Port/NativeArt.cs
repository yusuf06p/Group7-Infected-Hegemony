using UnityEngine;
using Sheet = Hegemony.Port.ShotgunnerArt.Sheet;

namespace Hegemony.Port
{
    static class NativeArt
    {
        const int W=144,H=144,Stride=W*5,Height=H*5;
        static SpriteSetData set;
        static Texture2D atlas;

        public static void Bind(Sprite3DView view){
            if(!atlas)Build();
            view.sheet=atlas;
            view.set=set;
            view.pixelSize=set.pixelSize;
            view.fixedY=true;
            view.flipH=false;
            view.offset=Vector2.zero;
            view.anim=new SpriteAnimator(set);
            view.anim.Play("idle");
        }

        static void Build(){
            var pixels=new Color32[Stride*Height];
            int slot=0;
            var fallSource=new Sheet("fall","YI");
            FrameData Frame(Sheet src,int cx,int cy,int standing,int left,int right,
                            int top=0,int bottom=1152,int head=0,float fold=0,float duration=1,
                            int cutX=0,int cutY=0,int rx=0,int ry=0,float pulp=0){
                int sx=slot%5*W,sy=slot/5*H;
                slot++;
                float scale=standing/128f;
                int first=H,last=0;
                for(int y=0;y<H;y++)for(int x=0;x<W;x++){
                    float u=cx+(x+.5f-W/2)*scale,v=cy+(y+.5f-H/2)*scale;
                    if(u<left || u>=right || v<top || v>=bottom)continue;
                    var c=src.Sample(u,v);
                    if(c.a==0)continue;
                    if(rx>0){
                        float dx=(u-cutX)/rx,dy=(v-cutY)/ry;
                        float d=dx*dx+dy*dy, torn=d+.75f*(Chip(x/3,y/2)-.35f);
                        // Above the neck line the head is gone. Below it lies in front of the body, so fill it.
                        if(dy<pulp && d<1+.3f*Chip(x/2,y/2))continue;
                        // Lying down: the side away from the torso breaks up into scraps.
                        if(pulp<-1 && d<1.08f && torn>.42f && dy-dx*1.2f>-.35f)continue;
                        if(d<1)c=Essence(Chip(x/2,y),torn);
                    }
                    // Keep the painted folds readable at the same palette depth throughout the fall.
                    if(fold>0 || src==fallSource){
                        c.r=(byte)(c.r&248);c.g=(byte)(c.g&248);c.b=(byte)(c.b&248);
                    }
                    pixels[(Height-1-sy-y)*Stride+sx+x]=c;
                    first=Mathf.Min(first,y);last=Mathf.Max(last,y);
                }
                ShotgunnerArt.Fringe(pixels,Stride,sx,Height-sy-H,W,H);
                int mid=W/2+Mathf.RoundToInt(head/scale);
                return new FrameData{sx=sx,sy=sy,sw=W,sh=H,w=W,h=H,d=duration,info=true,
                    rx=47,rw=50,ry=first,rh=last-first+1,top=first,hl=mid-10,hr=mid+10,
                    bb=last-Mathf.RoundToInt((last-first)*fold)};
            }
            float Chip(int x,int y){
                int n=x*374761+y*668265;n=(n^(n>>13))*1274126;
                return ((n^(n>>16))&255)/255f;
            }
            Color32 Essence(float grain,float d){
                if(d>.86f)return new Color32(58,22,14,255);
                if(d>.58f)return new Color32(112,46,12,255);
                return grain>.88f?new Color32(255,190,60,255):grain>.6f?new Color32(214,108,18,255):new Color32(156,66,12,255);
            }
            AnimData Clip(string name,float speed,bool loop,params FrameData[] frames){
                return new AnimData{name=name,speed=speed,loop=loop,frames=frames};
            }
            var idle=new Sheet("idle","YI");
            var walk=new Sheet("walk","YI");
            var claw=new Sheet("claw","YI");
            var hurt=new Sheet("hurt","YI");
            FrameData[] Fall(bool cut){
                // Absolute source bounds follow the head as it tips forward.
                var heads=new[]{(221,94,40,50,.62f),(566,158,40,52,.55f),(916,198,40,50,.12f),
                                (131,669,38,43,-2f),(516,758,42,36,-2f)};
                var frames=new FrameData[5];
                for(int j=0;j<5;j++){
                    int col=j%3, row=j/3;
                    var (x,y,rx,ry,pulp)=heads[j];
                    frames[j]=Frame(fallSource,col*384+(j==0?207:192),row==0?249:727,385,
                        col*384,(col+1)*384,row==0?0:500,row==0?500:864,
                        fold:0,cutX:x,cutY:y,rx:cut?rx:0,ry:ry,pulp:pulp);
                }
                return frames;
            }
            var fallen=Fall(false);
            var recoil=Frame(hurt,308,463,660,0,576,head:55);
            set=new SpriteSetData{name="YI",pixelSize=1f/64,centered=true,billboard=2,anims=new[]{
                // The base pose is broader than these two, so it stays out of the loop.
                Clip("idle",2,true,Frame(idle,224,629,940,0,442),Frame(idle,642,629,940,442,864)),
                Clip("walk",7,true,Frame(walk,216,298,540,0,432,0,576),
                    Frame(walk,648,298,540,432,864,0,576),Frame(walk,216,874,540,0,432,576,1152),
                    Frame(walk,648,874,540,432,864,576,1152)),
                Clip("claw",10,false,Frame(claw,210,466,654,0,392,duration:3.2f),
                    Frame(claw,580,466,654,392,793,head:21),Frame(claw,950,466,654,793,1152,head:10,duration:2)),
                Clip("hurt",9,false,recoil,Frame(hurt,847,463,660,576,1152,head:38)),
                Clip("rise",6,false,fallen[2],fallen[1],fallen[0]),
                Clip("death_launch",10,false,recoil,fallen[0],fallen[1],fallen[3],fallen[4]),
                Clip("death",8,false,fallen),Clip("death_hit",8,false,Fall(true))
            }};
            atlas=new Texture2D(Stride,Height,TextureFormat.RGBA32,false){
                name="YI",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            atlas.SetPixels32(pixels);atlas.Apply(false,true);
        }
    }
}
