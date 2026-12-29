// Gözcü'nün balçığı: tek topak, yere serpilen yaylım ve üstünden atlanan yatay sıra.
using System.Collections;
using UnityEngine;

namespace Hegemony.Port
{
    public partial class PortPlayer
    {
        static readonly Sprite[] slime=new Sprite[8];   // 0-2 uçuş, 3-6 çarpma, 7 yerdeki iz
        static AudioClip[] slimeHits;
        float slimeSafe,nextSplat;

        static Sprite Slime(int i){
            if(slime[0])return slime[i];
            var data=Resources.Load<TextAsset>("Port/MB/MB11");
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
            if(data)tex.LoadImage(data.bytes);
            tex.filterMode=FilterMode.Point;tex.wrapMode=TextureWrapMode.Clamp;
            int size=tex.height;
            for(int k=0;k<8 && (k+1)*size<=tex.width;k++)
                slime[k]=Sprite.Create(tex,new Rect(k*size,0,size,size),Vector2.one*.5f,size,0,SpriteMeshType.FullRect);
            slimeHits=new AudioClip[3];
            for(int k=0;k<3;k++)slimeHits[k]=Resources.Load<AudioClip>("Port/snd/SlimeHit"+k);
            return slime[i];
        }
        SpriteRenderer Glob(Vector3 at,float size){
            var r=new GameObject("Gözcü • Balçık").AddComponent<SpriteRenderer>();
            r.sprite=Slime(0);
            r.transform.position=at;
            r.transform.localScale=Vector3.one*size;
            return r;
        }
        void Face(Transform t){
            var d=t.position-cam.transform.position;
            if(d.sqrMagnitude>.001f)t.rotation=Quaternion.LookRotation(d);
        }
        // Aynı anda düşen topaklar üst üste binip tek karede öldürmesin.
        bool SlimeHurt(int damage){
            if(Time.time<slimeSafe)return false;
            slimeSafe=Time.time+.32f;
            PlayerTakeDamage(damage,boss:.62f);
            launcherShake?.Invoke(.34f);
            return true;
        }
        // Boss darbesi oyuncuyu havaya kaldırıp geri savurur.
        internal void Knock(Vector3 dir,float push,float lift){
            if(dead)return;
            dir.y=0;
            dir=dir.sqrMagnitude>.001f?dir.normalized:-transform.forward;
            dashLeft=queuedFor=0;
            velocity=dir*push+Vector3.up*lift;
            leftByJump=true;airJumpReady=true;
        }

        internal void SpitAt(Vector3 from,Vector3 target,int damage,float size,float speed=14f){StartCoroutine(FlySlime(from,target,damage,size,speed));}
        IEnumerator FlySlime(Vector3 from,Vector3 target,int damage,float size,float speed){
            var glob=Glob(from,size);
            var t=glob.transform;
            const float pull=11;
            var delta=target-from;
            float span=Mathf.Max(.42f,delta.magnitude/speed),age=0,seed=Random.value;
            var v=delta/span+Vector3.up*(pull*span*.5f);
            var normal=Vector3.up;
            yield return null;
            while(age<3){
                if(!PortGame.Combat){yield return null;continue;}
                float dt=Time.deltaTime;
                age+=dt;
                var move=v*dt+Vector3.down*(pull*dt*dt*.5f);
                v.y-=pull*dt;
                bool hit=SlimeStop(t.position,move,out var at,out var n);
                if(body.Raycast(new Ray(t.position,move.normalized),out var direct,move.magnitude+.2f)){at=direct.point;hit=true;}
                t.position=hit?at:t.position+move;
                if(hit){normal=n;break;}
                glob.sprite=Slime((int)(age*12+seed*3)%3);
                Face(t);
                yield return null;
            }
            var p=t.position;
            if((body.bounds.ClosestPoint(p)-p).magnitude<1.05f+size*.35f && !CoverBetween(p+normal*.1f,body.bounds.center))SlimeHurt(damage);
            yield return Splat(glob,p,normal,size);
        }
        bool SlimeStop(Vector3 from,Vector3 move,out Vector3 at,out Vector3 normal){
            at=from+move;normal=Vector3.up;
            float best=move.magnitude;
            bool hit=false;
            foreach(var h in Physics.RaycastAll(from,move.normalized,best,WorldMask,QueryTriggerInteraction.Ignore)){
                if(h.collider==body || h.transform.IsChildOf(transform) || h.distance>best)continue;
                best=h.distance;at=h.point+h.normal*.04f;normal=h.normal;hit=true;
            }
            return hit;
        }

        // Yan yana dizilmiş topaklar yerin hemen üstünden gelir. Aralarından geçilmez, üstünden atlanır.
        internal void SpitRow(Vector3 mouth,Vector3 dir,int count,int damage,float speed){StartCoroutine(RollRow(mouth,dir,count,damage,speed));}
        IEnumerator RollRow(Vector3 mouth,Vector3 dir,int count,int damage,float speed){
            const float gap=1.12f,height=.46f,size=.98f;
            var across=Vector3.Cross(Vector3.up,dir);
            float floor=body.bounds.min.y;
            if(Physics.Raycast(new Vector3(mouth.x,mouth.y,mouth.z)+dir*1.2f,Vector3.down,out var ground,6,WorldMask,QueryTriggerInteraction.Ignore))floor=ground.point.y;
            var globs=new SpriteRenderer[count];
            for(int i=0;i<count;i++)globs[i]=Glob(mouth,size);
            bool struck=false;
            int left=count;
            for(float age=0;age<2.6f && left>0;){
                if(!PortGame.Combat){yield return null;continue;}
                age+=Time.deltaTime;
                // Ağızdan çıkıp kısa sürede açılır ve yere iner.
                float open=Mathf.SmoothStep(0,1,age/.26f);
                var centre=body.bounds.center;
                float feet=body.bounds.min.y;
                for(int i=0;i<count;i++){
                    if(!globs[i])continue;
                    var t=globs[i].transform;
                    var next=mouth+dir*(speed*age)+across*((i-(count-1)*.5f)*gap*open);
                    next.y=Mathf.Lerp(mouth.y,floor+height,open)+.05f*Mathf.Sin(age*15+i*2);
                    if(age>.12f && SlimeStop(t.position,next-t.position,out var at,out var n)){
                        StartCoroutine(Splat(globs[i],at,n,size));
                        globs[i]=null;left--;
                        continue;
                    }
                    t.position=next;
                    globs[i].sprite=Slime((int)(age*13+i)%3);
                    Face(t);
                    var d=centre-next;d.y=0;
                    if(!struck && d.sqrMagnitude<.72f*.72f && feet<next.y+.24f && centre.y+.9f>next.y){
                        struck=true;
                        if(SlimeHurt(damage))Knock(dir,5,3.4f);
                    }
                }
                yield return null;
            }
            foreach(var g in globs)if(g)StartCoroutine(Splat(g,g.transform.position,Vector3.up,size));
        }
        IEnumerator Splat(SpriteRenderer r,Vector3 p,Vector3 normal,float size){
            if(Time.time>=nextSplat && slimeHits!=null){
                nextSplat=Time.time+.045f;
                var clip=slimeHits[Random.Range(0,3)];
                if(clip)AudioSource.PlayClipAtPoint(clip,p,.62f);
            }
            var t=r.transform;
            bool ground=normal.y>.7f;
            t.position=p+(ground?Vector3.up*size*.62f:normal*.06f);
            t.localScale=Vector3.one*size*1.5f;
            for(float age=0;age<.30f;age+=Time.deltaTime){
                r.sprite=Slime(3+Mathf.Min(3,(int)(age/.075f)));
                Face(t);
                yield return null;
            }
            if(!ground){Destroy(r.gameObject);yield break;}
            r.sprite=Slime(7);
            t.SetPositionAndRotation(p+Vector3.up*Random.Range(.006f,.02f),Quaternion.Euler(90,Random.Range(0,4)*90,0));
            t.localScale=Vector3.one*size*1.35f;
            r.sortingOrder=-1;
            for(float k=0;k<1;k+=Time.deltaTime/3.2f){
                r.color=new Color(1,1,1,.85f*Mathf.Clamp01((1-k)*2.5f));
                yield return null;
            }
            Destroy(r.gameObject);
        }
    }
}
