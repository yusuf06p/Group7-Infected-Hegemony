using System.Collections;
using UnityEngine;

namespace Hegemony.Port
{
    public partial class PortCreature
    {
        public bool BleedsEssence => worker;
        bool worker, kneeling, swung, dropping;

        // İşçinin sesi: canavar değil, acı çeken bir insan. Tek boğaz olduğu için yeni ses öncekini keser.
        static AudioClip[] moans, hurtCries, dieCries;
        static float nextMoanAll;
        AudioSource throat;
        float nextMoan, nextCry, tone;
        bool silenced;          // kafası dağıldıysa çığlık atamaz
        static AudioClip[] Cries(string name, int n)
        {
            var list=new AudioClip[n];
            for(int i=0;i<n;i++)list[i]=Resources.Load<AudioClip>("Port/snd/"+name+i);
            return list;
        }
        void FindVoice(){
            if(moans==null || !moans[0]){moans=Cries("WorkerMoan",3);hurtCries=Cries("WorkerHurt",4);dieCries=Cries("WorkerDie",3);}
            throat=gameObject.AddComponent<AudioSource>();
            throat.playOnAwake=false;
            throat.spatialBlend=1;
            throat.rolloffMode=AudioRolloffMode.Logarithmic;
            throat.minDistance=3.4f;throat.maxDistance=40;
            throat.dopplerLevel=0;
            tone=G.RandRange(.91f,1.08f);       // herkesin sesi biraz farklı
            nextMoan=Time.time+G.RandRange(.6f,3.5f);
        }
        void Cry(AudioClip[] set,float volume,bool last=false){
            if(!throat || silenced || set==null)return;
            var clip=set[Random.Range(0,set.Length)];
            if(!clip)return;
            throat.Stop();
            throat.clip=clip;
            throat.volume=volume;
            throat.pitch=tone*G.RandRange(.96f,1.04f);
            throat.Play();
            if(last)silenced=true;
        }
        void Moan(){
            float now=Time.time;
            if(nextMoanAll>now+2)nextMoanAll=0;
            if(now<nextMoan || now<nextMoanAll || throat.isPlaying)return;
            Cry(moans,kneeling?.5f:.66f);
            nextMoan=now+(kneeling?G.RandRange(4.5f,9f):G.RandRange(2.8f,6f));
            nextMoanAll=now+1.1f;
        }
        // drop: tavandan bu kadar yukarıda başlar, iner, dizinden kalkar.
        public void MakeWorker(bool seated=false,float drop=0){
            worker=true;
            spawnOnStart=false;
            cc.enabled=false;
            cc.radius=.4f;
            cc.height=2;
            cc.center=Vector3.up;
            var p=transform.position;
            p.y=FindFloorY();
            transform.position=p;
            cc.enabled=true;
            NativeArt.Bind(sprite);
            FindVoice();
            pxDeath=sprite.pixelSize;
            hb=new SpriteHitbox(transform,sprite,0);
            kneeling=seated;
            dropping=drop>0;
            if(dropping){cc.enabled=false;transform.position+=Vector3.up*drop;cc.enabled=true;}
            if(seated || dropping){
                sprite.anim.Play("rise");
                sprite.anim.playing=false;
            }
            hb.AlignNow();
        }

        void TickWorker(float dt){
            var player=PortPlayer.Instance;
            if(!player)return;
            var delta=player.transform.position-transform.position;
            float dist=new Vector2(delta.x,delta.z).magnitude;
            var a=sprite.anim;
            Moan();
            velocity.y-=gravity*dt;
            attackCooldown-=dt;
            Vector3 move=Vector3.zero;
            if(dropping){
                if(cc.isGrounded){
                    dropping=false;
                    a.Play("rise");
                    Cry(moans,.8f);
                }
            }else if(kneeling){
                if(dist<5 && CanSee(player)){
                    kneeling=false;
                    a.Play("rise");
                }
            }else if(a.animation=="claw" && a.playing){
                if(!swung && a.frame>=1){
                    swung=true;
                    if(dist<=stats.biteRange+.35f && Mathf.Abs(delta.y)<1.7f && CanSee(player))
                        player.PlayerTakeDamage(stats.biteDamage, claw: true);
                }
            }else if(!a.playing || (a.animation!="hurt" && a.animation!="rise")){
                if(mode==Mode.BiteWind)SetMode(Mode.Run,0);
                if(dist<=stats.biteRange && Mathf.Abs(delta.y)<1.7f && CanSee(player)){
                    if(attackCooldown<=0 && jaws.Take(this,stats.maxAttackers)){
                        SetMode(Mode.BiteWind,.62f);
                        swung=false;
                        attackCooldown=.62f+stats.biteRest;
                        a.Play("claw");
                    }else a.Play("idle");
                }else{
                    move=walker.Toward(transform.position,player.transform.position,Floor,dt);
                    a.Play(move.sqrMagnitude>.01f?"walk":"idle");
                }
            }
            Drive(move,3.45f,dt);
        }

        void WorkerHit(int amount,Vector3 at,string weapon,bool head,int shells){
            kneeling=dropping=false;
            if(head)amount=Mathf.RoundToInt(amount*(weapon=="shotgun"?Balance.Now.shellHead:Balance.Now.headMultiplier));
            health-=amount;
            var hero=PortPlayer.Instance;
            bool burst=Dead && head && weapon=="shotgun" && hero && (hero.cam.transform.position-at).sqrMagnitude<=16;
            // İnsan kanıyla aynı yol, yalnız renk Öz.
            float wound=Mathf.Clamp01(1-Mathf.Max(0,health)/(float)stats.health);
            PortFX.BloodSplash(at,Dead,burst?3:weapon=="shotgun"?shells:0,burst?Mathf.Max(160,amount):amount,wound,transform,true);
            PortBleed.Set(transform,at,wound,Dead,true);
            if(Dead){
                if(burst){silenced=true;throat.Stop();}
                Die(weapon);
                if(burst){
                    sprite.anim.Play("death_hit");
                    hb.AlignNow();
                    PortSound.Create(gameObject,"Soldier_HeadShot").Play();
                }
                if(weapon=="shotgun" && hero)LaunchWorker(hero,shells,burst);
                StartCoroutine(WorkerPool());
                return;
            }
            // Seri ateşte her mermide baştan başlamasın.
            if(Time.time>=nextCry){nextCry=Time.time+.34f;Cry(hurtCries,.92f);}
            if(Time.time<nextFlinch)return;
            nextFlinch=Time.time+1.05f;
            SetMode(Mode.Run,0);
            sprite.anim.Play("hurt");
        }

        bool workerFlying;
        float flightTime,flightSpin;
        void LaunchWorker(PortPlayer hero,int shells,bool burst){
            Vector3 away=Vector3.ProjectOnPlane(transform.position-hero.transform.position,Vector3.up);
            float close=1-Mathf.InverseLerp(2,10,away.magnitude);
            if(away.sqrMagnitude<.001f)away=Vector3.ProjectOnPlane(hero.cam.transform.forward,Vector3.up);
            float extra=Mathf.Clamp(shells,1,3)-1;
            velocity=away.normalized*(4.4f+1.7f*close+extra)+Vector3.up*(3.1f+.7f*close+.35f*extra);
            flightSpin=Random.value<.5f?-.24f:.24f;
            flightTime=0;
            workerFlying=true;
            corpseGrounded=false;
            // Preserve the close-range headshot frames. Hold the landing until ground contact.
            if(!burst)sprite.anim.Play("death_launch");
            sprite.anim.playing=false;
            sprite.anim.SetFrame(0);
            hb.AlignNow();
            cc.height=1.35f;
            cc.center=Vector3.up*(cc.height*.5f);
            cc.stepOffset=0;
            cc.enabled=true;
            Physics.IgnoreCollision(cc,hero.body,true);
        }

        void TickWorkerFlight(float dt){
            const float pull=16f;
            while(dt>0 && workerFlying){
                float step=Mathf.Min(dt,1f/60);
                dt-=step;
                flightTime+=step;
                var contact=cc.Move(velocity*step-Vector3.up*(.5f*pull*step*step));
                velocity.y-=pull*step;
                if((contact&CollisionFlags.Above)!=0)velocity.y=Mathf.Min(0,velocity.y);
                if((contact&CollisionFlags.Sides)!=0){
                    velocity.x=velocity.z=0;
                    velocity.y=Mathf.Min(0,velocity.y);
                }
                bool down=velocity.y<=0 && (contact&CollisionFlags.Below)!=0;
                if(!down && flightTime<2f)continue;
                workerFlying=false;
                cc.enabled=false;
                corpseFloorY=FindFloorY();
                corpseGrounded=transform.position.y<=corpseFloorY+.06f;
                if(corpseGrounded){
                    var p=transform.position;
                    p.y=corpseFloorY;
                    transform.position=p;
                }
                velocity=Vector3.zero;
                sprite.roll=0;
                sprite.anim.SetFrame(3);
                sprite.anim.playing=true;
                hb.AlignNow();
                return;
            }
            bool burst=sprite.anim.animation=="death_hit";
            int frame=flightTime<.14f?0:velocity.y>-.9f?1:2;
            // Skip the upright kneel during the airborne part of a close headshot.
            if(burst)frame=Mathf.Max(0,frame-1);
            if(sprite.anim.frame!=frame)sprite.anim.SetFrame(frame);
            sprite.roll=flightSpin*Mathf.Clamp01(flightTime*4);
        }

        IEnumerator WorkerPool(){
            while(!corpseGrounded || sprite.anim.frame<4)yield return null;
            var feet=transform.position;
            Loot.Drop(LootFoe.Worker,feet);
            if(!PortSurfaces.Find(feet+Vector3.up*.35f,Vector3.down,.7f,out var floor))yield break;
            var pool=PortFX.Stain("YI • Öz gölü",floor.point,floor.normal,.19f,
                new Vector2(2.12f,1.6f),Color.white,PortFX.PooledBlood(true)).transform;
            PortSurfaces.Fit(pool.gameObject,96,64);
            pool.position-=floor.normal*.006f;
            pool.SetParent(transform,true);
            var full=pool.localScale;
            for(int i=0;i<16;i++){
                pool.localScale=full*Mathf.Lerp(.13f,1f,G.QuadOut(i/15f));
                yield return new WaitForSeconds(.085f);
            }
        }
    }
}

public partial class GroundWalk
{
    bool workerInBunks;
    void PostWorker(float x,float z,bool seated=false,float drop=0){
        for(int i=0;i<9;i++){
            int k=(4+i)%9;
            var pos=new Vector3(x+(k%3-1)*1.2f,.08f,z+(k/3-1)*1.2f);
            if(Physics.CheckCapsule(pos+Vector3.up*.4f,pos+Vector3.up*1.6f,.4f,~0,QueryTriggerInteraction.Ignore))continue;
            if(!Physics.Raycast(pos+Vector3.up*.15f,Vector3.down,.45f,Hegemony.Port.PortPlayer.WorldMask,QueryTriggerInteraction.Ignore))continue;
            var go=new GameObject("YI • Enfekte işçi");
            go.transform.position=pos;
            var c=go.AddComponent<Hegemony.Port.PortCreature>();
            c.spawnOnStart=false;
            c.SpawnAtPosition(pos);
            c.MakeWorker(seated,drop);
            encounter.StartCombat();
            return;
        }
    }
}
