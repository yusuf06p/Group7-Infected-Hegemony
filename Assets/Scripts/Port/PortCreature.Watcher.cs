using UnityEngine;

namespace Hegemony.Port
{
    public partial class PortCreature
    {
        enum WatchState { Emerge, Hunt, Spit, Row, Scatter, Swipe, Coil, Rush, Dazed, Slam, Pounce, Roar, Order, Rest }
        WatchState watch;
        float elapsed,attackWait,hurtTime,chargeCooldown,slamCooldown;
        bool struck;
        int shots;
        Vector3 rushDir,ledge;
        System.Action<float> shakeView;
        System.Action<int> summon;
        internal static PortCreature Boss {get;private set;}
        internal int Rage => phase;
        internal bool Risen => watch!=WatchState.Emerge;
        internal float Life => WatcherLife;
        internal float PhaseMark(int k){return k==0?Balance.Now.boss.phase2:Balance.Now.boss.phase3;}
        internal bool WatcherDown => Dead && fallen;
        bool fallen;
        float WatcherLife => Mathf.Clamp01(health/(float)fullHealth);
        static readonly Vector3 ShaftCenter=new Vector3(0,0,56);
        static readonly int CoreLight=Shader.PropertyToID("_WatcherCore");
        LineRenderer ring;
        float waveAge;
        Vector3 ringCenter;
        bool waveHit;
        // Şaft ağzının yarı genişliği ve gövdenin ona yaklaşabildiği sınır.
        const float Edge=HallKitShaft.Half+.95f, Chest=1.8f*WatcherArt.Tall/2.8f;
        Vector3 leapFrom,leapTo;
        float pounceCooldown,callClock,nextClick,nextRage;
        WatchState lastSpit;
        bool ordered,rowTold;
        AudioSource maw,claws;
        static AudioClip[] rages,clicks,spits;
        static AudioClip roar,call,crash,dying,gripping;
        static AudioClip Sound(string name){return Resources.Load<AudioClip>("Port/snd/"+name);}
        AudioSource Voice(float near){
            var a=gameObject.AddComponent<AudioSource>();
            a.playOnAwake=false;a.spatialBlend=.85f;a.dopplerLevel=0;
            a.rolloffMode=AudioRolloffMode.Logarithmic;a.minDistance=near;a.maxDistance=80;a.priority=40;
            return a;
        }
        void FindMaw(){
            if(!roar){
                rages=new[]{Sound("BossRage0"),Sound("BossRage1"),Sound("BossRage2")};
                clicks=new[]{Sound("BossClick0"),Sound("BossClick1"),Sound("BossClick2")};
                spits=new[]{Sound("BossSpit0"),Sound("BossSpit1"),Sound("BossSpit2")};
                roar=Sound("BossRoar");call=Sound("BossCall");crash=Sound("BossLand");dying=Sound("BossDeath");gripping=Sound("BossGrip");
            }
            maw=Voice(10);claws=Voice(11);
        }
        // Tek gırtlak: haykırış tıkırdamayı keser.
        void Shout(AudioClip clip,float volume,float pitch=1){
            if(!clip)return;
            maw.Stop();maw.clip=clip;maw.volume=volume;maw.pitch=pitch*Random.Range(.96f,1.04f);maw.Play();
        }
        void Make(AudioClip clip,float volume){if(clip)claws.PlayOneShot(clip,volume);}
        int Hard(int damage){return Mathf.RoundToInt(damage*Mathf.Lerp(Balance.Now.boss.rage,1,WatcherLife));}
        void Batter(PortPlayer hero,int damage,float push,float lift){
            var away=hero.transform.position-transform.position;
            hero.PlayerTakeDamage(Hard(damage),boss:1);
            hero.Knock(away,push,lift);
        }

        internal void BeginWatcher(PortPlayer hero,System.Action<float> kick,System.Action<int> order){
            shakeView=kick;summon=order;Boss=this;
            var d=hero.transform.position-ShaftCenter;
            ledge=Mathf.Abs(d.x)>Mathf.Abs(d.z)?Vector3.right*Mathf.Sign(d.x):Vector3.forward*Mathf.Sign(d.z);
            SpawnAtPosition(ShaftCenter+ledge*(HallKitShaft.Half-.1f));
            active=false;
            anchored=true;
            cc.enabled=false;
            cc.radius=.66f;cc.height=WatcherArt.Tall*.96f;cc.center=Vector3.up*(cc.height*.5f);
            health=fullHealth=Balance.Now.boss.health;
            WatcherArt.Bind(sprite);
            hb.groundY=0;hb.headRatio=1.2f;
            sprite.transform.localPosition=Vector3.up*(WatcherArt.Tall*.5f);
            FindMaw();
            Make(gripping,1);
            callClock=11;pounceCooldown=3;
            ChangeWatcher(WatchState.Emerge);
        }

        void ChangeWatcher(WatchState state){
            watch=state;
            elapsed=0;shots=0;struck=false;ordered=false;hurtTime=0;
            sprite.modulate=Color.white;
        }
        void Pose(string clip,int frame=0){
            var a=sprite.anim;
            if(a.animation!=clip)a.Play(clip);
            if(!a.anim.loop){a.playing=false;a.frame=frame;}
        }
        void WatcherHit(int amount,Vector3 point,string weapon,bool head){
            if(watch==WatchState.Emerge || watch==WatchState.Roar)return;
            var core=transform.position+Vector3.up*Chest;
            bool exposed=watch==WatchState.Dazed || watch==WatchState.Spit || watch==WatchState.Row || watch==WatchState.Scatter || watch==WatchState.Slam;
            if(exposed && (point-core).sqrMagnitude<.5f)amount=Mathf.RoundToInt(amount*1.6f);
            else if(head && weapon!="shotgun")amount=Mathf.RoundToInt(amount*1.25f);
            health-=Gate(amount);
            if(health>0){
                Shed();
                // Her mermide değil, arada bir öfkeyle haykırır.
                if(watch!=WatchState.Order && !(maw.isPlaying && maw.clip==roar) && Time.time>=nextRage){
                    nextRage=Time.time+Mathf.Lerp(1.5f,2.9f,WatcherLife)*Random.Range(.8f,1.25f);
                    nextClick=Time.time+2.4f;
                    Shout(rages[Random.Range(0,rages.Length)],.95f);
                }else hitSound.Play();
                if(watch==WatchState.Hunt && hurtTime<=-.45f)hurtTime=.12f;
                return;
            }
            cc.enabled=false;
            gameObject.layer=PortPlayer.CORPSE_LAYER;
            if(watch==WatchState.Pounce && !struck)transform.position=leapTo;
            sprite.modulate=Color.white;
            sprite.anim.Play("death");
            sprite.anim.playing=false;sprite.anim.frame=0;
            if(ring)ring.enabled=false;
            StartCoroutine(Collapse());
        }
        // Ölüm: kare kare çöker, her karede başka bir haykırış. Göğsündeki ışık titreyerek söner.
        System.Collections.IEnumerator Collapse(){
            float[] hold={1.25f,.95f,.85f,.75f,.6f};
            var rest=sprite.transform.localPosition;
            float total=0,full=0;
            foreach(float h in hold)full+=h;
            for(int k=0;k<hold.Length;k++){
                sprite.anim.playing=false;sprite.anim.frame=k;
                if(k==0){Shout(roar,1,.92f);shakeView(.7f);}
                else if(k==1){Make(rages[0],.9f);shakeView(.35f);}
                else if(k==2){Shout(dying,1,.9f);shakeView(.4f);}
                else if(k==3)Make(rages[2],.55f);
                else{Make(crash,1);shakeView(1);}
                for(float t=0;t<hold[k];t+=Time.deltaTime){
                    total+=Time.deltaTime;
                    float left=1-Mathf.Clamp01(total/(full-hold[4]));
                    float shiver=k==4?0:Mathf.Lerp(.02f,.075f,left)*Mathf.Clamp01(1.3f-t/hold[k]);
                    sprite.transform.localPosition=rest+new Vector3(Mathf.Sin(total*61),Mathf.Sin(total*47)*.4f,Mathf.Sin(total*53))*shiver;
                    float beat=left*(.55f+.45f*Mathf.Sin(total*(11+16*(1-left))));
                    sprite.modulate=Color.Lerp(Color.white,new Color(1.45f,1.05f,1.7f),beat);
                    Shader.SetGlobalVector(CoreLight,new Vector4(transform.position.x,transform.position.y+Chest*Mathf.Lerp(.35f,1,left),transform.position.z,3.4f*beat));
                    yield return null;
                }
            }
            sprite.transform.localPosition=rest;
            sprite.modulate=Color.white;
            Shader.SetGlobalVector(CoreLight,Vector4.zero);
            Loot.Give(LootKind.Oz,Rim());
            fallen=true;
        }
        bool ClearTo(PortPlayer hero,Vector3 from){
            if(!Physics.Linecast(from,hero.body.bounds.center,out var h,PortPlayer.WorldMask,QueryTriggerInteraction.Ignore))return true;
            return h.collider==hero.body || h.transform.IsChildOf(hero.transform);
        }

        // The shaft spans +/-4 m. Route around the expanded square, including rail and capsule clearance.
        static bool CrossesPit(Vector3 a,Vector3 b){
            a-=ShaftCenter;b-=ShaftCenter;
            float low=0,high=1;
            for(int axis=0;axis<=2;axis+=2){
                float d=b[axis]-a[axis];
                if(Mathf.Abs(d)<.001f){if(Mathf.Abs(a[axis])>=Edge)return false;continue;}
                float p=(-Edge-a[axis])/d,q=(Edge-a[axis])/d;
                low=Mathf.Max(low,Mathf.Min(p,q));high=Mathf.Min(high,Mathf.Max(p,q));
            }
            return low<high;
        }
        static Vector3 Approach(Vector3 p,Vector3 target){
            if(!CrossesPit(p,target))return target;
            float best=float.MaxValue;
            var dest=p;
            for(int i=0;i<4;i++){
                var corner=ShaftCenter+new Vector3((i&1)==0?-Edge-.7f:Edge+.7f,0,i<2?-Edge-.7f:Edge+.7f);
                float dist=Vector3.Distance(p,corner);
                if(dist<.45f || CrossesPit(p,corner))continue;
                float cost=dist+Vector3.Distance(corner,target)+(CrossesPit(corner,target)?6:0);
                if(cost<best){best=cost;dest=corner;}
            }
            return dest;
        }
        bool Advance(Vector3 step){
            var p=transform.position;
            var q=p+step;
            if(Mathf.Abs(q.x)>13 || q.z<41 || q.z>67 || CrossesPit(p,q))return false;
            var flags=cc.Move(step+Vector3.down*.045f);
            return (flags&CollisionFlags.Sides)==0;
        }
        // Atlayışın ineceği yer: oyuncunun gittiği yönün biraz önü, şaft ağzının ve duvarların dışı.
        bool LandingSpot(PortPlayer hero,out Vector3 spot){
            spot=hero.transform.position+new Vector3(hero.velocity.x,0,hero.velocity.z)*.22f;
            var d=spot-ShaftCenter;d.y=0;
            if(Mathf.Abs(d.x)<Edge+.3f && Mathf.Abs(d.z)<Edge+.3f){
                if(Mathf.Abs(d.x)>Mathf.Abs(d.z))d.x=Mathf.Sign(d.x)*(Edge+.35f);else d.z=Mathf.Sign(d.z)*(Edge+.35f);
            }
            spot=ShaftCenter+d;
            spot.x=Mathf.Clamp(spot.x,-12,12);spot.z=Mathf.Clamp(spot.z,42,66);spot.y=.03f;
            return Nav.Standable(spot,.03f) && (spot-transform.position).magnitude>3.4f;
        }
        // Havadayken evre değişirse öfke nöbeti yere inince başlar.
        bool enraged;
        void Enrage(){
            if(watch==WatchState.Pounce && !struck){enraged=true;return;}
            enraged=false;
            ChangeWatcher(WatchState.Roar);
            Shout(roar,1);
            shakeView(.6f);
        }
        void Crash(float power){
            shakeView(power);Make(crash,power);StartRing();
        }
        // Ağırlıklı seçim. Aynı balçık saldırısı arka arkaya gelmez.
        void ChooseSpit(){
            float life=WatcherLife;
            float row=lastSpit==WatchState.Row?0:1.1f,scatter=lastSpit==WatchState.Scatter?0:Mathf.Lerp(1.15f,.7f,life),aimed=lastSpit==WatchState.Spit?0:.75f;
            float at=Random.value*(row+scatter+aimed);
            lastSpit=at<row?WatchState.Row:at<row+scatter?WatchState.Scatter:WatchState.Spit;
            ChangeWatcher(lastSpit);
        }
        static float Gauss(){return Mathf.Sqrt(-2*Mathf.Log(1-Random.value*.9999f))*Mathf.Cos(2*Mathf.PI*Random.value);}
        static int Poisson(float mean){
            float limit=Mathf.Exp(-mean),product=1;int n=0;
            do{product*=Random.value;n++;}while(product>limit && n<20);
            return n-1;
        }
        void Hawk(){Make(spits[Random.Range(0,spits.Length)],1);}

        internal void TickWatcher(PortPlayer hero,float dt){
            if(Dead || !PortGame.Combat || dt<=0)return;
            elapsed+=dt;hurtTime-=dt;chargeCooldown-=dt;slamCooldown-=dt;pounceCooldown-=dt;callClock-=dt;
            var p=transform.position;
            var target=hero.transform.position;target.y=p.y;
            var delta=target-p;
            float range=delta.magnitude;
            var b=Balance.Now.boss;
            float fury=1-WatcherLife;
            var mouth=p+Vector3.up*(WatcherArt.Tall*.78f)+(range>.1f?delta/range*.5f:Vector3.zero);
            TickRing(hero,dt);
            bool spitting=watch==WatchState.Spit || watch==WatchState.Row || watch==WatchState.Scatter;
            bool lit=watch==WatchState.Slam || watch==WatchState.Coil || watch==WatchState.Roar || watch==WatchState.Pounce || spitting;
            Shader.SetGlobalVector(CoreLight,new Vector4(p.x,p.y+Chest,p.z,lit?2.8f:.52f+.13f*Mathf.Sin(Time.time*6)));
            sprite.modulate=lit?new Color(1.25f,1.05f,1.42f):Color.white;
            if(watch==WatchState.Hunt && Time.time>=nextClick && !maw.isPlaying){
                nextClick=Time.time+Random.Range(1.3f,2.8f);
                Shout(clicks[Random.Range(0,clicks.Length)],.72f);
            }
            switch(watch){
                case WatchState.Emerge:
                    if(elapsed<1.2f){
                        Pose("emerge");
                        // Elleri demiri kavradıkça kademe kademe yükselir.
                        float climb=.42f*Mathf.SmoothStep(0,1,elapsed/.38f)+.58f*Mathf.SmoothStep(0,1,(elapsed-.46f)/.62f);
                        transform.position=ShaftCenter+ledge*(HallKitShaft.Half-.1f)+Vector3.up*Mathf.Lerp(-2.3f,.92f,climb);
                        if(!struck && elapsed>.46f){struck=true;shakeView(.3f);}
                    }else{
                        Pose("ready");
                        float u=Mathf.Clamp01((elapsed-1.2f)/.72f);
                        transform.position=ShaftCenter+ledge*(HallKitShaft.Half-.1f+2.2f*u)+Vector3.up*(.92f*(1-u)+2.6f*u*(1-u)*2);
                        if(u>=1){
                            transform.position=ShaftCenter+ledge*(HallKitShaft.Half+2.1f)+Vector3.up*.03f;
                            cc.enabled=true;
                            Crash(1);Shout(roar,1);
                            attackWait=1.1f;ChangeWatcher(WatchState.Hunt);
                        }
                    }
                    break;
                case WatchState.Hunt:
                    attackWait-=dt;
                    if(hurtTime>0){Pose("hurt");break;}
                    if(attackWait<=0){
                        if(callClock<=0)ChangeWatcher(WatchState.Order);
                        else if(range<3.2f){
                            if(slamCooldown<=0 && Random.value<.38f){slamCooldown=4.5f;ChangeWatcher(WatchState.Slam);}
                            else if(Random.value<.24f)ChooseSpit();
                            else ChangeWatcher(WatchState.Swipe);
                        }else if(pounceCooldown<=0 && range<17 && Random.value<Mathf.Lerp(.62f,.42f,WatcherLife) && LandingSpot(hero,out leapTo)){
                            pounceCooldown=Mathf.Lerp(3.4f,6.2f,WatcherLife);leapFrom=p;ChangeWatcher(WatchState.Pounce);
                        }else if(phase>=2 && chargeCooldown<=0 && range>4 && range<14 && Random.value<.5f && !CrossesPit(p,target)){
                            chargeCooldown=5;ChangeWatcher(WatchState.Coil);
                        }else ChooseSpit();
                        break;
                    }
                    if(range>2.2f){
                        Pose("walk");
                        var next=Approach(p,target);
                        Advance(Vector3.ClampMagnitude(next-p,(b.walk+(phase-1)*b.walkPhase)*dt));
                    }else Pose("idle");
                    break;
                // Peş peşe nişanlı atış: önce üstüne, sonra kaçtığın yöne ve ters yana.
                case WatchState.Spit:{
                    int total=Mathf.RoundToInt(Mathf.Lerp(3,7,fury));
                    float gap=Mathf.Lerp(.12f,.2f,WatcherLife),t=elapsed-.42f;
                    Pose("spit",t<0?0:t-(total-1)*gap<.12f?1:2);
                    while(shots<total && t>=shots*gap)Spit(hero,mouth,shots++);
                    if(t>(total-1)*gap+.22f)ChangeWatcher(WatchState.Rest);
                    break;}
                // Yatay sıra: yerden gelir, zıplayarak geçilir. Son evrede ikinci sıra ardından iner.
                case WatchState.Row:{
                    int rows=phase==3?2:1;
                    float t=elapsed-.5f;
                    Pose("spit",t<0?0:t<(rows-1)*.72f+.2f?1:2);
                    while(shots<rows && t>=shots*.72f){
                        shots++;Hawk();
                        hero.SpitRow(mouth,range>.1f?delta/range:transform.forward,Mathf.RoundToInt(Mathf.Lerp(b.rowMin,b.rowMax,fury)),Hard(b.spitDamage),Mathf.Lerp(15.5f,12.5f,WatcherLife));
                        if(!rowTold){rowTold=true;HelmetHud.Notice("BALÇIK DALGASI   /   ZIPLA",2.2f);}
                    }
                    if(t>(rows-1)*.72f+.32f)ChangeWatcher(WatchState.Rest);
                    break;}
                // Yaylım: düşeceği yerler oyuncunun çevresinde normal dağılır.
                case WatchState.Scatter:{
                    int total=Mathf.RoundToInt(Mathf.Lerp(b.scatterMin,b.scatterMax,fury));
                    float t=elapsed-.46f;
                    Pose("spit",t<0?0:t<total*.045f+.14f?1:2);
                    while(shots<total && t>=shots*.045f){
                        if(shots++%4==0)Hawk();
                        var at=hero.transform.position+new Vector3(Gauss(),0,Gauss())*2.9f+new Vector3(hero.velocity.x,0,hero.velocity.z)*.25f;
                        at.x=Mathf.Clamp(at.x,-13,13);at.z=Mathf.Clamp(at.z,41,67);at.y=.05f;
                        hero.SpitAt(mouth,at,Hard(b.spitDamage),Random.Range(.62f,.95f),Random.Range(10.5f,14.5f));
                    }
                    if(t>total*.045f+.26f)ChangeWatcher(WatchState.Rest);
                    break;}
                case WatchState.Swipe:
                    Pose("swipe",elapsed<.3f?0:elapsed<.44f?1:2);
                    if(!struck && elapsed>=.3f){
                        struck=true;
                        if(range<3.7f && ClearTo(hero,p+Vector3.up*1.5f)){Batter(hero,b.swipeDamage,9.5f,8.2f);shakeView(.8f);}
                    }
                    if(elapsed>.6f)ChangeWatcher(WatchState.Rest);
                    break;
                case WatchState.Coil:
                    Pose("coil");
                    if(elapsed>=.44f){rushDir=delta.normalized;ChangeWatcher(WatchState.Rush);}
                    break;
                case WatchState.Rush:
                    Pose("rush");
                    if(range<2.05f && ClearTo(hero,p+Vector3.up)){
                        Batter(hero,b.rushDamage,12,7.4f);shakeView(.85f);ChangeWatcher(WatchState.Rest);
                    }else if(!Advance(rushDir*(b.rush*dt))){
                        shakeView(.6f);Make(crash,.6f);ChangeWatcher(WatchState.Dazed);
                    }else if(elapsed>.8f)ChangeWatcher(WatchState.Rest);
                    break;
                case WatchState.Dazed:
                    Pose("hurt");
                    if(elapsed>.95f)ChangeWatcher(WatchState.Rest);
                    break;
                // Çömelir, üstüne atlar, bütün kütlesiyle yere çakılır. Şok dalgası zıplayarak geçilir.
                case WatchState.Pounce:{
                    const float crouch=.36f,air=.66f;
                    if(elapsed<crouch){Pose("coil");break;}
                    float u=Mathf.Clamp01((elapsed-crouch)/air);
                    if(!struck){
                        Pose("rush");
                        cc.enabled=false;
                        transform.position=Vector3.Lerp(leapFrom,leapTo,u)+Vector3.up*(4*3.3f*u*(1-u));
                        cc.enabled=true;
                        if(u<1)break;
                        struck=true;
                        Crash(1);
                        if(enraged){Enrage();break;}
                        delta=hero.transform.position-transform.position;delta.y=0;
                        if(delta.magnitude<3 && hero.body.bounds.min.y<1.6f){waveHit=true;Batter(hero,b.leapDamage,10.5f,8.6f);}
                    }
                    Pose("slam",elapsed<crouch+air+.32f?1:2);
                    if(elapsed>crouch+air+.5f)ChangeWatcher(WatchState.Rest);
                    break;}
                case WatchState.Slam:
                    Pose("slam",elapsed<.52f?0:elapsed<.8f?1:2);
                    if(!struck && elapsed>=.52f){struck=true;Crash(.85f);}
                    if(elapsed>1f)ChangeWatcher(WatchState.Rest);
                    break;
                case WatchState.Roar:
                    Pose("roar");
                    if(elapsed>b.phasePause)ChangeWatcher(WatchState.Order);
                    break;
                case WatchState.Order:
                    Pose("command");
                    if(!struck){struck=true;Shout(call,1);}
                    if(!ordered && elapsed>.42f){
                        ordered=true;
                        callClock=b.callEvery*Mathf.Lerp(.68f,1,WatcherLife)*Random.Range(.8f,1.2f);
                        summon(Mathf.Clamp(Poisson(Mathf.Lerp(b.callMax,b.callMin,WatcherLife)),3,7));
                    }
                    if(elapsed>.95f)ChangeWatcher(WatchState.Rest);
                    break;
                case WatchState.Rest:
                    Pose("idle");
                    if(elapsed>.14f){
                        attackWait=(range<3.2f?.22f:Mathf.Lerp(b.spitFast,b.spitRest,WatcherLife))*Random.Range(.8f,1.2f);
                        ChangeWatcher(WatchState.Hunt);
                    }
                    break;
            }
        }

        void StartRing(){
            if(!ring){
                var go=new GameObject("Gözcü • Şok dalgası");
                go.transform.SetParent(transform,false);
                ring=go.AddComponent<LineRenderer>();
                var source=go.AddComponent<SpriteRenderer>();
                source.enabled=false;
                ring.sharedMaterial=source.sharedMaterial;
                ring.loop=true;ring.useWorldSpace=true;ring.positionCount=64;
                ring.widthMultiplier=.27f;
            }
            ring.enabled=true;waveAge=0;waveHit=false;
            ringCenter=transform.position+Vector3.up*.13f;
            DrawRing(.4f);
        }
        void DrawRing(float radius){
            for(int i=0;i<64;i++){
                float a=i*Mathf.PI/32;
                ring.SetPosition(i,ringCenter+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*radius);
            }
            ring.startColor=ring.endColor=new Color(.78f,.2f,1,Mathf.Clamp01(2-radius/5));
        }
        void TickRing(PortPlayer hero,float dt){
            if(!ring || !ring.enabled)return;
            float inner=waveAge*11;
            waveAge+=dt;
            float radius=waveAge*11;
            DrawRing(radius);
            var diff=hero.body.bounds.center-ringCenter;diff.y=0;
            if(!waveHit && diff.magnitude>=inner-.25f && diff.magnitude<=Mathf.Min(radius,10)+.25f){
                waveHit=true;
                if(hero.body.bounds.min.y<.3f && ClearTo(hero,ringCenter+Vector3.up*.35f))
{
                    hero.PlayerTakeDamage(Hard(Balance.Now.boss.ringDamage),boss:.7f);
                    hero.Knock(diff,5,4.6f);
                }
            }
            if(radius>=10)ring.enabled=false;
        }
    }
}
