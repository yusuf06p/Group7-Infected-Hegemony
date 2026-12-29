using UnityEngine;
using System.Collections.Generic;

namespace Hegemony.Port
{
    internal static class WatcherArt
    {
        internal const float Tall=3.5f;    // ayakta boy, metre
        const int W=224,H=256,Stride=7*W,Height=4*H;
        static Texture2D atlas;
        static SpriteSetData set;

        internal static void Bind(Sprite3DView view){
            if(!atlas)Build();
            view.sheet=atlas;
            view.set=set;
            view.pixelSize=set.pixelSize;
            view.fixedY=true;
            view.flipH=false;
            view.offset=Vector2.zero;
            view.anim=new SpriteAnimator(set);
            view.anim.Play("emerge");
        }

        static void Build(){
            var pixels=new Color32[Stride*Height];
            var frames=new List<FrameData>();
            // Source height is the standing figure, even for a crouch or a fallen pose.
            void Sheet(int number,int cols,int rows,int count,int standing,params int[] centers){
                var data=Resources.Load<TextAsset>("Port/MB/MB"+number.ToString("00"));
                var tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
                tex.LoadImage(data.bytes);
                int w=tex.width,h=tex.height;
                var raw=tex.GetPixels32();
                Object.Destroy(tex);
                Resources.UnloadAsset(data);
                float scale=standing/192f;
                for(int k=0;k<count;k++){
                    int left=k%cols*w/cols,right=left+w/cols,start=k/cols*h/rows,end=start+h/rows;
                    if(number==8){if(k==0)right=544;else left=544;}
                    int cx=centers.Length>0?centers[k]:(left+right)/2;
                    int sx=frames.Count%7*W,sy=frames.Count/7*H;
                    int first=H,last=-1;
                    for(int y=0;y<H;y++){
                        int v=(int)((start+end)*.5f+(y+.5f-H/2)*scale);
                        if(v<start || v>=end)continue;
                        for(int x=0;x<W;x++){
                            int u=(int)(cx+(x+.5f-W/2)*scale);
                            if(u<left || u>=right)continue;
                            var c=raw[(h-1-v)*w+u];
                            if(c.a<128 || c.g>Mathf.Max(c.r,c.b)+24)continue;
                            c.g=(byte)Mathf.Min(c.g,Mathf.Max(c.r,c.b));
                            pixels[(Height-1-sy-y)*Stride+sx+x]=c;
                            first=Mathf.Min(first,y);last=Mathf.Max(last,y);
                        }
                    }
                    int head=number==7 && k==0?first+36:first;
                    frames.Add(new FrameData{sx=sx,sy=sy,w=W,h=H,sw=W,sh=H,d=1,info=true,
                        rx=W/2-39,rw=78,ry=head,rh=last-head+1,top=head,hl=W/2-15,hr=W/2+15,bb=last});
                }
            }
            Sheet(1,1,1,1,1034);
            Sheet(2,2,1,2,780,306,845);
            Sheet(3,2,2,4,390);
            Sheet(4,3,1,3,634);
            Sheet(5,3,1,3,524);
            Sheet(6,3,1,3,450);
            Sheet(7,3,1,3,635);
            Sheet(8,2,1,2,780,300,852);
            Sheet(9,3,2,5,404);
            Sheet(10,2,1,2,776,288,842);
            AnimData Clip(string name,int start,int count=1,float fps=1,bool loop=false){
                return new AnimData{name=name,frames=frames.GetRange(start,count).ToArray(),speed=fps,loop=loop};
            }
            frames[22].d=2.6f; // Hold the final look before the collapse.
            set=new SpriteSetData{name="Watcher",pixelSize=Tall/192,centered=true,billboard=2,anims=new[]{
                Clip("ready",0),Clip("idle",1,2,3.4f,true),Clip("walk",3,4,10,true),
                Clip("spit",7,3),Clip("swipe",10,3),Clip("coil",13),Clip("rush",14,2,18,true),
                Clip("slam",16,3),Clip("hurt",19),Clip("roar",20),Clip("death",21,5,7),
                Clip("emerge",26),Clip("command",27)
            }};
            atlas=new Texture2D(Stride,Height,TextureFormat.RGBA32,false){
                name="Watcher",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            atlas.SetPixels32(pixels);
            atlas.Apply(false,true);
        }
    }
}
