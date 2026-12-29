using System.Collections;
using UnityEngine;

namespace Hegemony.Port
{
    public partial class PortPlayer
    {
        float nextLaunch;
        float launchTime = -10;
        internal System.Action<float> launcherShake;
        readonly Texture2D[] tubeFrames=new Texture2D[6];
        readonly Sprite[] rounds=new Sprite[3], bursts=new Sprite[5];
        static readonly int AmberPoint=Shader.PropertyToID("_AmberPoint");
        Sprite plasmaBall,spitBall;
        void Launch(){
            nextLaunch=Time.time+Balance.Now.launcher.interval;
            launchTime=Time.time;
            launcherShake?.Invoke(.37f);
            shotgunSound.Play();
            if(PortGame.Instance)PortGame.Instance.OnPlayerFired();
            var eye=cam.transform;
            Lob(eye.position,eye.position+eye.forward*30,true);
        }
        // Pixel discs for the two projectile types, also reused for the impact.
        Sprite Orb(bool friendly){
            var orb=friendly?plasmaBall:spitBall;
            if(orb)return orb;
            var tex=new Texture2D(32,32,TextureFormat.RGBA32,false);
            tex.filterMode=FilterMode.Point;
            for(int y=0;y<32;y++)for(int x=0;x<32;x++){
                float r=new Vector2(x-15.5f,y-15.5f).magnitude;
                var tint=friendly?new Color(1,.34f,.03f):new Color(.71f,.08f,.97f);
                Color c=Color.Lerp(Color.white,tint,Mathf.Clamp01((r-2)/7));
                c.a=Mathf.Clamp01((15-r)/6);
                tex.SetPixel(x,y,c);
            }
            tex.Apply(false,true);
            orb=Sprite.Create(tex,new Rect(0,0,32,32),Vector2.one*.5f,32,0,SpriteMeshType.FullRect);
            if(friendly)plasmaBall=orb;else spitBall=orb;
            return orb;
        }
        internal void Lob(Vector3 start,Vector3 target,bool friendly){
            var projectile=new GameObject(friendly?"Plazma bombası":"Şaft • Balçık");
            if(friendly)PrepareLauncher();
            projectile.AddComponent<SpriteRenderer>().sprite=friendly?rounds[2]:Orb(false);
            projectile.transform.position=start;
            projectile.transform.localScale=Vector3.one*(friendly?.23f:.57f);
            StartCoroutine(Fly(projectile.transform,target,friendly));
        }
        bool CoverBetween(Vector3 from,Vector3 to){
            var d=to-from;
            if(d.sqrMagnitude<.0001f)return false;
            foreach(var h in Physics.RaycastAll(from,d.normalized,d.magnitude,WorldMask,QueryTriggerInteraction.Ignore))
                if(h.collider!=body && !h.transform.IsChildOf(transform))return true;
            return false;
        }
        IEnumerator Fly(Transform obj,Vector3 target,bool friendly){
            var delta=target-obj.position;
            float gravity=friendly?8f:4f;
            float span=Mathf.Max(.48f,delta.magnitude/10.4f);
            var velocity=friendly?delta.normalized*29f:delta/span+Vector3.up*(gravity*span*.5f);
            float age=0,trailAt=0;
            var sr=obj.GetComponent<SpriteRenderer>();
            if(friendly)sr.enabled=false;
            int mask=friendly?AimMask:WorldMask;
            // Ignore the firing body. Enemy spit tests the player separately.
            yield return null;
            while(age<3.6f){
                if(!PortGame.Combat){yield return null;continue;}
                float dt=Time.deltaTime;
                age+=dt;
                var move=velocity*dt+Vector3.down*(gravity*dt*dt*.5f);
                velocity.y-=gravity*dt;
                obj.rotation=cam.transform.rotation;
                var ray=new Ray(obj.position,move.normalized);
                float distance=move.magnitude;
                bool hit=false;
                foreach(var h in Physics.RaycastAll(ray,distance,mask,QueryTriggerInteraction.Ignore)){
                    if(h.collider==body || h.transform.IsChildOf(transform) || h.distance>distance)continue;
                    distance=h.distance;hit=true;
                }
                if(!friendly && body.Raycast(ray,out var playerHit,distance)){
                    distance=playerHit.distance;hit=true;
                }
                obj.position=ray.GetPoint(Mathf.Max(0,distance-(hit?.045f:0)));
                if(hit || (!friendly && age>=span))break;
                if(friendly){
                    sr.enabled=true;
                    var dir=velocity.normalized;
                    float alignment=Vector3.Dot(dir,(obj.position-cam.transform.position).normalized);
                    int view=alignment>.97f?2:alignment>.55f?1:0;
                    sr.sprite=rounds[view];
                    var local=cam.transform.InverseTransformDirection(dir);
                    float angle=view==2?age*320:Mathf.Atan2(local.y,local.x)*Mathf.Rad2Deg;
                    obj.rotation*=Quaternion.Euler(0,0,angle);
                    Shader.SetGlobalVector(AmberPoint,new Vector4(obj.position.x,obj.position.y,obj.position.z,.76f));
                    if(age>=trailAt){
                        trailAt=age+.025f;
                        StartCoroutine(Ember(obj.position,false));
                    }
                }
                yield return null;
            }
            Vector3 impact=obj.position;
            if(friendly){
                foreach(var enemy in Targets.ToArray()){
                    if(!(enemy is Component component) || !component || enemy.IsCorpse || !enemy.BodyCollider)continue;
                    var point=enemy.BodyCollider.bounds.ClosestPoint(impact);
                    float range=Vector3.Distance(impact,point);
                    if(range>Balance.Now.launcher.radius || CoverBetween(impact,point))continue;
                    enemy.TakeDamage(Mathf.RoundToInt(Mathf.Lerp(Balance.Now.launcher.near,Balance.Now.launcher.far,range/Balance.Now.launcher.radius)),point,"launcher",false);
                }
                launcherShake?.Invoke(.85f*Mathf.Clamp01(1-Vector3.Distance(cam.transform.position,impact)/12));
                for(int i=0;i<12;i++)StartCoroutine(Ember(impact,true));
                var blast=tripleBlast?tripleBlast:shotgunSound.clip;
                if(blast)AudioSource.PlayClipAtPoint(blast,impact,.94f);
            }else if(Vector3.Distance(impact,body.bounds.ClosestPoint(impact))<1.8f &&
                !CoverBetween(impact,body.bounds.center))
                PlayerTakeDamage(Balance.Now.boss.spitDamage);
            if(friendly){
                sr.enabled=true;
                obj.position=Vector3.MoveTowards(impact,cam.transform.position,.12f);
                obj.localScale=Vector3.one*5.2f;
                for(float t=0;t<.52f;t+=Time.deltaTime){
                    sr.sprite=bursts[t<.045f?0:t<.11f?1:t<.21f?2:t<.34f?3:4];
                    sr.color=new Color(1,1,1,1-Mathf.InverseLerp(.36f,.52f,t));
                    obj.rotation=cam.transform.rotation;
                    Shader.SetGlobalVector(AmberPoint,new Vector4(impact.x,impact.y,impact.z,5*Mathf.Clamp01(1-t/.32f)));
                    yield return null;
                }
                Shader.SetGlobalVector(AmberPoint,Vector4.zero);
                Destroy(obj.gameObject);
                yield break;
            }
            for(float t=0;t<1;t+=Time.deltaTime/.31f){
                obj.rotation=cam.transform.rotation;
                obj.localScale=Vector3.one*(.4f+Mathf.Floor(t*7)*(friendly?.79f:.52f));
                sr.color=new Color(1,1,1,(1-t)*.86f);
                yield return null;
            }
            Destroy(obj.gameObject);
        }
        IEnumerator Ember(Vector3 p,bool burst){
            var particle=new GameObject("Amber spark");
            var r=particle.AddComponent<SpriteRenderer>();
            r.sprite=Orb(true);
            var v=Random.insideUnitSphere*(burst?7f:.8f);
            float duration=burst?.34f:.16f;
            for(float t=0;t<1;t+=Time.deltaTime/duration){
                particle.transform.SetPositionAndRotation(p,cam.transform.rotation);
                particle.transform.localScale=Vector3.one*((burst?.13f:.09f)*(1-t));
                p+=v*Time.deltaTime;
                v.y-=Time.deltaTime*7;
                yield return null;
            }
            Destroy(particle);
        }

        // Sheet coordinates start at the upper left. Keep the original margins for animated frames.
        internal static Texture2D LauncherTile(ShotgunnerArt.Sheet src,int x,int y,int w,int h,int width,int height){
            var px=new Color32[width*height];
            for(int j=0;j<height;j++)for(int i=0;i<width;i++)
                px[(height-1-j)*width+i]=src.Sample(x+(i+.5f)*w/width,y+(j+.5f)*h/height);
            return LauncherTexture(px,width,height);
        }
        static Texture2D LauncherTexture(Color32[] px,int w,int h){
            ShotgunnerArt.Fringe(px,w,0,0,w,h);
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            tex.SetPixels32(px);tex.Apply(false,true);
            return tex;
        }
        static Sprite Billboard(Texture2D tex){
            return Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f,tex.height,0,SpriteMeshType.FullRect);
        }
        internal void PrepareLauncher(){
            if(tubeFrames[0])return;
            var idle=new ShotgunnerArt.Sheet("BA01","BA");
            var fire=new ShotgunnerArt.Sheet("BA03","BA");
            var cycle=new ShotgunnerArt.Sheet("BA04","BA");
            const int size=256;
            tubeFrames[0]=LauncherTile(idle,0,0,1024,1024,size,size);
            for(int i=0;i<3;i++)tubeFrames[i+1]=LauncherTile(fire,384*i,251,384,384,size,size);
            // Register the exposed drum only. BA04 has a different sight line and grip.
            for(int phase=0;phase<2;phase++){
                var px=new Color32[size*size];
                for(int j=0;j<size;j++)for(int i=0;i<size;i++){
                    int x=i*4+2,y=j*4+2;
                    var c=idle.Sample(x,y);
                    float u=(x-490)/94f,v=(y-550)/148f;
                    if(u*u+v*v<1 && x<569 && y>408 && y<680){
                        var part=cycle.Sample(phase*576+276+u*57,460+v*82);
                        if(part.a>0)c=part;
                    }
                    px[(size-1-j)*size+i]=c;
                }
                tubeFrames[4+phase]=LauncherTexture(px,size,size);
            }
            var shell=new ShotgunnerArt.Sheet("BA02","BA");
            rounds[0]=Billboard(LauncherTile(shell,78,272,432,216,48,24));
            rounds[1]=Billboard(LauncherTile(shell,574,244,408,272,42,28));
            rounds[2]=Billboard(LauncherTile(shell,1049,271,216,216,24,24));
            var fxSheet=new ShotgunnerArt.Sheet("BA07","BA");
            for(int i=0;i<5;i++)bursts[i]=Billboard(LauncherTile(fxSheet,i%3*384,i/3*432+24,384,384,96,96));
        }
        void ClearLauncher(){
            Shader.SetGlobalVector(AmberPoint,Vector4.zero);
            foreach(var frame in tubeFrames)if(frame)Destroy(frame);
            foreach(var set in new[]{rounds,bursts,new[]{plasmaBall,spitBall}})
                foreach(var orb in set)if(orb){Destroy(orb.texture);Destroy(orb);}
        }
        void DrawLauncher(){
            PrepareLauncher();
            float age=Time.time-launchTime;
            int frame=age<.065f?1:age<.15f?2:age<.23f?3:age<.31f?4:age<.42f?5:0;
            var r=ToScreen(720+GunBaseX-baseX,456+GunBaseY-baseY,704,704);
            // Namlu parlarken kendi ışığıyla görünür.
            Graphics.DrawTexture(r,tubeFrames[frame],new Rect(0,0,1,1),0,0,0,0,frame>0 && frame<4?Color.Lerp(HandPaint,new Color(.5f,.5f,.5f,.5f),.7f):HandPaint);
        }
    }
}
