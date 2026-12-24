using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class DescentRun
{
    sealed class Foe {
        public Vector2 p,v,warning,bearing,waypoint;
        public float repath,attackDelay;
        public SpriteRenderer art,line;
        public float pose,wait,wind,rush,rolling,cd,flash,radius;
        public bool fatal,guard;
        public int hp,maxHp,reward;
    }
    readonly List<Foe> foes=new();
    Foe target,pinned,casting;
    bool releasedInFlight;
    float castElapsed;
    float cooldown,swing,dash,evade,slow,reachTime,rotation;
    float evadeLock,drillClock,kick;
    int remaining;
    bool evadeCatch;
    Vector2 swingAxis;
    float Grip=>ropeLength*Reach;
    float Throw=> (ropeLength+ropeExtra)*Reach;
    bool Busy=>dash>0||evade>0||target!=null||pinned!=null||reachTime>0||kick>0||swing>0;
    bool taut,ropeDash,bank,redirect;
    Vector2 heading,launchPoint;
    readonly List<Vector2> trace=new();
    void Spawn(Transform t){
        bool boss=t.name=="Guardian";
        var r=Art(t.name,boss?artGuardian:foes.Count%2==0?artWasp:artBurrower,13,Color.white);
        int life=training?80:boss?175:14+index*4;
        foes.Add(new Foe{bearing=Dir((foes.Count*7%16)*PI/8),p=XY(t),art=r,line=Art("Warning",rect,11,Red),guard=boss,
            hp=life,maxHp=life,reward=boss?50:4+index/3,wait=.7f+.34f*foes.Count,radius=boss?1:.53f});
    }
    void RemoveView(Foe f){Destroy(f.art.gameObject);Destroy(f.line.gameObject);}
    Vector2 hitVelocity;
    float stun;
    void Contact(Foe f,int damage,Vector2 incoming){
        if(training||finished||dash>0||evade>0||kick>0||f==target||f==pinned)return;
        var n=(pos-f.p).normalized;
        if(n==Vector2.zero)n=incoming==Vector2.zero?-face:incoming.normalized;
        if(invulnerable>0){
            // An airborne player can glance off another body without taking damage again.
            float approach=-Vector2.Dot(hitVelocity,n);
            if(approach>1&&f.cd<=0){
                hitVelocity+=1.68f*approach*n;
                f.cd=.09f;
                Pulse(n,.055f);
            }
            return;
        }
        float closing=Max(0,Vector2.Dot(incoming-floorVelocity,n));
        var tangent=floorVelocity-n*Vector2.Dot(floorVelocity,n);
        StopAttack();
        Hurt(damage,n);
        if(finished)return;
        hitVelocity=n*Clamp(8+.7f*closing,9,23)+tangent*.55f;
        stun=.115f;
        f.cd=.14f;
    }
    void Knockback(float dt){
        stun-=dt;
        var delta=hitVelocity*dt;
        if(here.Inside(pos+delta))pos+=delta;
        else{
            bool blockX=!here.Inside(pos+Vector2.right*delta.x);
            bool blockY=!here.Inside(pos+Vector2.up*delta.y);
            if(!blockX&&!blockY){
                blockX=Abs(delta.x)>=Abs(delta.y);
                blockY=!blockX;
            }
            if(blockX)hitVelocity.x*=-1;
            if(blockY)hitVelocity.y*=-1;
            hitVelocity*=.78f;
            Pulse(hitVelocity.normalized,.08f);
        }
        hitVelocity*=Exp(-5.2f*dt);
        if(hitVelocity.sqrMagnitude<1)hitVelocity=Vector2.zero;
    }
    void StopAttack(){
        hitVelocity=Vector2.zero;stun=0;
        if(target!=null)target.wait=.85f;
        if(pinned!=null)pinned.wait=.85f;
        target=pinned=casting=null;taut=ropeDash=bank=redirect=releasedInFlight=false;
        evadeCatch=false;kick=dash=evade=swing=slow=reachTime=rotation=0;trace.Clear();
    }
    bool ClearLine(Vector2 a,Vector2 b){
        int n=CeilToInt(Vector2.Distance(a,b)*4);
        for(int i=1;i<n;i++)if(!here.Inside(Vector2.Lerp(a,b,(float)i/n),.08f))return false;
        return true;
    }
    Foe Nearest(float range,float dot){
        Foe pick=null;
        foreach(var e in foes){
            var d=e.p-pos;
            if(e.hp<=0||e.fatal||d.magnitude>range||Vector2.Dot(d.normalized,face)<dot||!ClearLine(pos,e.p))continue;
            pick=e;range=d.magnitude;
        }
        return pick;
    }
    void Tie(Foe e,bool caught=false){
        e.v=e.warning=Vector2.zero;e.wind=e.rush=e.rolling=e.cd=0;
        target=e;evadeCatch=caught;taut=false;trace.Clear();evade=reachTime=0;
        Say(caught?"회피 포획 · 공격으로 돌진":"연결 · 공격을 놓으면 돌진");
    }
    void Tether(Vector2 move,float dt,float real,bool up){
        var f=target;var away=(f.p-pos).normalized;
        if(away.sqrMagnitude<.01f)away=face;
        float pull=Max(0,Vector2.Dot(-away,move));
        Vector2 sideways=move-away*Vector2.Dot(away,move);
        var next=f.p+away*(Max(0,3.55f-5.68f*pull)*dt);
        if(here.Inside(next,f.radius*.65f))f.p=next;
        float distance=Vector2.Distance(f.p,pos);
        if(!taut&&distance>=Grip){
            Pulse(-away,.09f);taut=true;slow=Own(Focus)?.85f:0;MovePlayer(-away*Min(.35f,Max(0,Throw-distance)));
            Say(evadeCatch?"공격으로 돌진":"장력 · 공격을 놓으면 돌진");
        }
        if(taut){
            float rest=Grip+.23f+.3f*pull;
            MovePlayer(sideways*(9.1f*(dt+.95f*(real-dt)))+away*((distance-rest)*(1-Exp(-17*dt))));
            var d=pos-f.p;
            if(d.magnitude>Throw)MovePlayer(-d.normalized*(d.magnitude-Throw));
        }else MovePlayer(move*walkSpeed*dt);
        if(!ClearLine(pos,f.p)||Vector2.Distance(pos,f.p)>Throw+.35f){StopAttack();return;}
        if(!up)return;
        var hit=(f.p-pos).normalized;
        StopAttack();Burst(hit,true);
    }
    void Strike(Foe f,int damage,Vector2 dir,float speed,bool fromRope){
        if(f.fatal){f.hp=0;return;}
        Pulse(-dir,fromRope?.13f:.065f);f.hp-=damage;f.flash=.1f;f.cd=.1f;
        if(f.hp<=0&&fromRope){f.hp=1;f.fatal=true;}
        f.wind=f.rush=0;f.wait=.85f;
        if(dir.sqrMagnitude<.001f)dir=face;
        f.v=dir*speed*(f.guard&&!f.fatal?.55f:1);f.rolling=speed>0?1.45f:0;
    }
    void Burst(Vector2 dir,bool tethered,bool again=false){
        heading=dir.sqrMagnitude>.01f?dir.normalized:face;ropeDash=tethered;
        Pulse(-heading,.08f);dash=tethered?(Throw+1)/27f:.27f*Reach;cooldown=.36f;
        bank=!tethered&&Own(Bank);redirect=!tethered&&Own(Redirect)&&!again;
    }
    void Swing(bool circle){
        swingAxis=face;swing=circle?.25f:.19f;rotation=circle?.25f:0;cooldown=.31f;
        foreach(var f in foes){
            var d=f.p-pos;
            if(d.magnitude>2.55f*Reach+f.radius||(!circle&&Vector2.Dot(swingAxis,d.normalized)<-.17f)||!ClearLine(pos,f.p))continue;
            int damage=10+2*Power;
            if(Own(Smash)&&d.magnitude>1.785f*Reach)damage*=2;
            Strike(f,damage,d.normalized,4,false);
        }
    }
    void Begin(){
        if(kick>0&&Own(Redirect)){kick=0;Burst(face,false,true);return;}
        if(dash>0&&redirect){Burst(face,false,true);return;}
        if(Busy||cooldown>0)return;
        if(slot==3){UsePotion();return;}
        if(tool==Drill)Burst(face,false);
        else if(tool==Rope){
            cooldown=.32f;launchPoint=pos;reachTime=.22f;castElapsed=0;releasedInFlight=false;
            casting=Nearest(Throw,.50f);
            heading=casting==null?face:(casting.p-pos).normalized;
        }else Swing(false);
    }
    void Cast(float dt,bool up){
        releasedInFlight|=up;castElapsed+=dt;reachTime-=dt;
        float length=Min(Throw,castElapsed*Throw/.18f);
        if(casting!=null&&casting.hp>0&&!casting.fatal){
            var d=casting.p-pos;
            if(Vector2.Dot(d.normalized,heading)>.55f)heading=d.normalized;
            if(d.magnitude<=length+casting.radius+.3f&&ClearLine(pos,casting.p)){
                var caught=casting;casting=null;
                if(releasedInFlight){reachTime=0;Burst(heading,true);}else Tie(caught);
                return;
            }
        }
        launchPoint=pos+heading*length;
        if(!ClearLine(pos,launchPoint)||reachTime<=0){casting=null;reachTime=0;}
    }
    void AdvanceDash(float dt,bool held){
        if(!ropeDash&&Own(Steer))heading=Dir(MoveTowardsAngle(Angle(heading),Angle(face),dt*400)*Deg2Rad);
        Vector2 step=heading*((ropeDash?27:24)*dt);
        if(!here.Inside(pos+step)){
            if(!bank){dash=0;return;}
            bank=false;
            if(!here.Inside(pos+Vector2.right*step.x))heading.x*=-1;else heading.y*=-1;
            return;
        }
        pos+=step;dash-=dt;
        foreach(var f in foes){
            if(f.hp<=0||f.cd>0||Vector2.Distance(f.p,pos)>f.radius+.55f)continue;
            dash=0;
            if(ropeDash){
                Strike(f,18+2*Power,heading,20.23f,true);
                if(f.hp>0&&!f.fatal&&held&&Own(Link))Tie(f);
            }else{
                Strike(f,8+2*Power,heading,0,false);
                pinned=f;remaining=3+ranks[Ticks];drillClock=.095f;
                if(f.hp<=0)KickOut(Vector2.zero);
            }
            invulnerable=Max(invulnerable,.14f);
            break;
        }
    }
    void KickOut(Vector2 move){
        if(pinned!=null){pinned.wait=.48f;pinned.cd=.15f;}
        Pulse(-heading,.13f);pinned=null;heading=move.sqrMagnitude>.04f?move.normalized:-heading;
        kick=.16f;invulnerable=Max(invulnerable,.26f);cooldown=.21f;
    }
    void Fight(Vector2 move,bool down,bool up,bool held,bool dodge,float real){
        float dt=slow>0?real*.25f:real;
        slow-=real;cooldown-=dt;swing-=dt;rotation-=dt;evadeLock-=real;
        if(stun>0){down=dodge=false;}
        if(dodge&&evadeLock<=0&&pinned==null&&evade<=0){
            StopAttack();evadeLock=.56f;evade=.25f;heading=face;
            invulnerable=Max(invulnerable,.29f);
            if(tool==Rod&&Own(Spin))Swing(true);
        }else if(down&&target==null)Begin();
        if(hitVelocity!=Vector2.zero){
            if(dash>0||swing>0||reachTime>0)hitVelocity=Vector2.zero;
            else Knockback(dt);
        }
        if(reachTime>0)Cast(dt,up||!held);
        else if(target!=null)Tether(move,dt,real,evadeCatch?down:up||!held);
        else if(pinned!=null){
            drillClock-=dt;
            if(drillClock<=0){
                Pulse(-heading,.055f);pinned.hp-=3+ranks[Bite];pinned.flash=.07f;drillClock+=.095f;
                if(--remaining<=0||pinned.hp<=0)KickOut(move);
            }
        }else if(kick>0){MovePlayer(heading*19*dt);kick-=dt;}
        else if(dash>0)AdvanceDash(dt,held);
        else if(evade>0){
            trace.Add(pos);MovePlayer(heading*17*dt);evade-=dt;
            while(trace.Count>0&&Vector2.Distance(trace[0],pos)>2.9f)trace.RemoveAt(0);
            if(tool==Rope&&Own(Dodge))foreach(var e in foes){
                if(!e.fatal&&(e.rush>0||e.rolling>0)&&trace.Exists(q=>Vector2.Distance(q,e.p)<1.15f)){Tie(e,true);break;}
            }
        }else if(stun<=0)MovePlayer(move*walkSpeed*dt);
        foreach(var f in foes)if(f!=target&&f!=pinned&&f.hp>0)TickFoe(f,dt);
        ResolveBodies();
        for(int i=foes.Count-1;i>=0;i--){
            var f=foes[i];if(f.hp>0)continue;
            if(f==target||f==pinned)StopAttack();
            if(!training){Earn(f.reward);kills++;}
            RemoveView(f);foes.RemoveAt(i);
        }
        if(training&&foes.Count==0)Spawn(here.spawns[0]);
        if(!finished&&here.locked&&foes.Count==0){
            cleared=true;here.Lock(false);if(index==Last)End(true);else Say("전투 종료 · 통로 개방");
        }
    }
    void ResolveBodies(){
        // Positional correction does not inject impact speed or trigger chain damage.
        for(int pass=0;pass<5;pass++){
            bool overlap=false;
            for(int i=0;i<foes.Count;i++)for(int j=i+1;j<foes.Count;j++){
                var a=foes[i];var b=foes[j];if(a.hp<=0||b.hp<=0)continue;
                Vector2 delta=b.p-a.p;float dist=delta.magnitude,amount=a.radius+b.radius-dist;
                if(amount<=.0001f)continue;
                overlap=true;
                Vector2 v=(dist>.0001f?delta/dist:Vector2.right)*(amount+.001f);
                bool Free(Foe f,Vector2 shift)=>f!=pinned&&f!=target&&here.Inside(f.p+shift,f.radius*.7f);
                if(Free(a,-v*.5f)&&Free(b,v*.5f)){a.p-=v*.5f;b.p+=v*.5f;}
                else if(Free(a,-v))a.p-=v;
                else if(Free(b,v))b.p+=v;
            }
            if(!overlap)break;
        }
        if(training||dash>0||kick>0||evade>0)return;
        foreach(var f in foes)if(f.hp>0&&f!=pinned&&f!=target&&f.cd<=0&&Vector2.Distance(pos,f.p)<f.radius+BodyRadius)
            Contact(f,f.guard?4:2,Vector2.zero);
    }
    void TickFoe(Foe f,float dt){
        f.pose+=dt*(f.rolling>0?19:6);
        f.attackDelay-=dt;f.repath-=dt;f.cd-=dt;f.flash-=dt;
        Vector2 d=pos-f.p;
        if(f.fatal||f.rolling>0){
            f.rolling-=dt;
            var q=f.p+f.v*dt;
            if(!here.Inside(q,.35f)){
                if(f.fatal){f.hp=0;return;}
                f.hp-=12;
                if(!here.Inside(f.p+Vector2.right*f.v.x*dt,.35f))f.v.x*=-1;else f.v.y*=-1;
                f.v*=.85f;f.flash=.1f;return;
            }
            f.p=q;
            if(!f.fatal&&f.rolling<1.2f)f.v*=Exp(-1.35f*dt);
            foreach(var b in foes){
                if(b==f||b==target||b==pinned||b.hp<=0||b.cd>0)continue;
                var axis=b.p-f.p;
                if(axis.magnitude>b.radius+f.radius||Vector2.Dot(axis,f.v)<=0)continue;
                Strike(b,14,axis.normalized,Min(28,f.v.magnitude*1.06f),false);
                f.hp=f.fatal?0:f.hp-14;f.rolling=0;f.wait=.6f;return;
            }
            if(!training&&f.cd<=0&&(pos-f.p).magnitude<f.radius+.5f&&Vector2.Dot(pos-f.p,f.v)>0&&dash<=0&&evade<=0){
                Contact(f,2,f.v);if(f.fatal)f.hp=0;f.rolling=0;
            }
            return;
        }
        if(training)return;
        if(f.rush>0){
            f.rush-=dt;
            var q=f.p+f.warning*(dt*(f.guard?18:15));
            if(here.Inside(q,.45f))f.p=q;else f.rush=0;
            if((pos-f.p).magnitude<f.radius+.52f&&evade<=0&&dash<=0){
                Contact(f,f.guard?5:3,f.warning*(f.guard?18:15));f.rush=0;
            }
            if(f.rush<=0){f.attackDelay=f.guard?1.15f:1.6f;f.repath=0;}
            return;
        }
        if(f.wind>0){
            f.wind-=dt;if(f.wind<=0){f.rush=.35f;f.wait=0;}
            return;
        }
        f.wait-=dt;
        var dir=Approach(f,d);
        if(f.wait<=0&&f.attackDelay<=0&&d.magnitude<5.1f&&CanTravel(f.p,pos)){
            f.warning=d.sqrMagnitude<.001f?Vector2.right:d.normalized;
            f.wind=f.guard?.32f:.46f;return;
        }
        if(d.magnitude<f.radius+.36f)dir=Vector2.zero;
        Vector2 avoid=Vector2.zero;
        foreach(var b in foes){
            if(b==f||b.hp<=0)continue;
            var gap=f.p-b.p;
            float range=f.radius+b.radius+.65f;
            if(gap.sqrMagnitude<range*range)avoid+=gap.normalized*(range-gap.magnitude)*1.6f;
        }
        var step=(dir+Vector2.ClampMagnitude(avoid,.8f)).normalized*(2.85f*dt);
        if(here.Inside(f.p+step,FoeClearance))f.p+=step;
        else if(here.Inside(f.p+dir*(2.85f*dt),FoeClearance))f.p+=dir*(2.85f*dt);
        else if(here.Inside(f.p+Vector2.right*step.x,FoeClearance))f.p.x+=step.x;
        else if(here.Inside(f.p+Vector2.up*step.y,FoeClearance))f.p.y+=step.y;
    }
    void RenderFight(){
        foreach(var e in foes){
            float wind=Clamp01(e.wind/(e.guard?.32f:.46f));
            float prep=e.wind>0?SmoothStep(0,1,1-wind):0;
            float hit=Clamp01(e.flash*10);
            float squash=.18f*prep+.14f*hit-.11f*Clamp01(e.rush*12)+.026f*Sin(e.pose+e.maxHp);
            var t=e.art.transform;
            t.position=At(e.p-e.warning*(prep*.15f)+Vector2.up*(.04f*Sin(e.pose)),depth);
            t.localScale=new Vector3(1+squash,1-squash,1);
            t.localRotation=Quaternion.Euler(0,0,e.rolling>0?Sin(e.pose)*16:4*Sin(e.pose)-e.warning.x*prep*11);
            e.art.color=e.fatal?Gold:e.flash>0?Red:Color.white;
            e.line.enabled=e.wind>0;
            if(e.line.enabled)Segment(e.line,e.p,e.p+e.warning*5,.065f);
        }
        weapon.enabled=cord.enabled=aimLine.enabled=hook.enabled=false;
        if(falling||finished||title)return;
        bool rod=tool==Rod;
        var dir=dash>0||pinned!=null?heading:face;
        if(rod&&swing>0){
            float angle=rotation>0?360*(1-rotation/.25f):Lerp(-100,100,1-Pow(Clamp01(swing/.19f),2.25f));
            dir=Dir((Angle(swingAxis)+angle)*Deg2Rad);
        }
        if(evade>0&&rotation<=0)dir=Dir((Angle(dir)-side*360*SmoothStep(0,1,evade/.25f))*Deg2Rad);
        weapon.enabled=true;
        weapon.sprite=dash>0||pinned!=null?artDrill:tool==Rope?artHook:tool==Rod?artRod:artDrill;
        float w=weapon.sprite.bounds.size.x;
        float weaponLength=rod&&swing>0?2.55f*Reach:w;
        weapon.transform.localScale=new Vector3(weaponLength/w,1,1);
        float pivot=rod?weaponLength*.5f:dash>0||pinned!=null?1.15f:.72f;
        if(!rod)pivot+=pinned!=null?.08f*Sin(clock*99):impulse.magnitude*.5f;
        Vector2 origin=rod&&swing>0?pos:XY(hero);
        weapon.transform.position=At(origin+dir*pivot,depth);
        weapon.transform.rotation=Quaternion.Euler(0,0,Angle(dir));
        if(target!=null||reachTime>0||tool==Rope&&Own(Dodge)&&evade>0&&trace.Count>0){
            Vector2 end=target!=null?target.p:evade>0?trace[0]:launchPoint;
            weapon.enabled=false;
            var along=(end-pos).normalized;
            cord.enabled=true;cord.color=taut?Color.white:new Color(.82f,.76f,.72f);
            float length=Max(.05f,Vector2.Distance(pos,end)-.42f);
            cord.size=new Vector2(length,(taut?4.5f:5.2f+.35f*Sin(clock*28))/16);
            cord.transform.position=At(pos+along*(length/2),depth);
            cord.transform.rotation=Quaternion.Euler(0,0,Angle(along));
            hook.enabled=true;hook.transform.position=At(end,depth);
            hook.transform.rotation=Quaternion.Euler(0,0,Angle(along)-90);
            if(taut)Segment(aimLine,end,end+(end-pos).normalized*4,.05f);
        }else if(pinned!=null)Segment(aimLine,pos,pos+face*6,.06f);
    }
}
