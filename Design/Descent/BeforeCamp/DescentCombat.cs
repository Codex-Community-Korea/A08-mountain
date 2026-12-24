using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class DescentRun
{
    sealed class Foe {
        public Vector2 p,v,warning;
        public SpriteRenderer art,line;
        public float wait,wind,rush,rolling,cd,flash,radius;
        public bool fatal,guard;
        public int hp,maxHp,reward;
    }
    readonly List<Foe> foes=new();
    Foe target,pinned,casting;
    bool releasedInFlight;
    float castElapsed;
    float cooldown,swing,dash,evade,slow,reachTime,rotation;
    bool taut,ropeDash,bank,redirect;
    Vector2 heading,launchPoint;
    readonly List<Vector2> trace=new();
    void Spawn(Transform t){
        bool boss=t.name=="Guardian";
        var r=Art(t.name,boss?artGuardian:foes.Count%2==0?artWasp:artBurrower,13,Color.white);
        int life=boss?175:14+index*4;
        foes.Add(new Foe{p=XY(t),art=r,line=Art("Warning",rect,11,Red),guard=boss,
            hp=life,maxHp=life,reward=boss?50:4+index/3,wait=.7f+.34f*foes.Count,radius=boss?1:.53f});
    }
    void RemoveView(Foe f){Destroy(f.art.gameObject);Destroy(f.line.gameObject);}
    void StopAttack(){
        if(target!=null)target.wait=.85f;
        if(pinned!=null)pinned.wait=.85f;
        target=pinned=casting=null;taut=ropeDash=bank=redirect=releasedInFlight=false;
        dash=evade=swing=slow=reachTime=rotation=0;trace.Clear();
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
    void Tie(Foe e){
        e.v=e.warning=Vector2.zero;e.wind=e.rush=e.rolling=0;
        target=e;taut=false;trace.Clear();evade=reachTime=0;
        Say("연결 · 버튼 유지 · 줄이 팽팽해지면 놓기");
    }
    void Tether(Vector2 move,float dt,float real,bool up){
        var f=target;var away=(f.p-pos).normalized;
        if(away.sqrMagnitude<.01f)away=face;
        float pull=Max(0,Vector2.Dot(-away,move));
        Vector2 sideways=move-away*Vector2.Dot(away,move);
        var next=f.p+away*(Max(0,3.55f-5.68f*pull)*dt);
        if(here.Inside(next,f.radius*.65f))f.p=next;
        float distance=Vector2.Distance(f.p,pos);
        if(!taut&&distance>=ropeLength){
            taut=true;slow=Own(Focus)?.85f:0;MovePlayer(-away*Min(.35f,Max(0,ropeLength+ropeExtra-distance)));
            Say(Own(Counter)?"장력 · 버튼을 떼면 돌진":"장력 · 버튼을 떼면 당겨 공격");
        }
        if(taut){
            float rest=ropeLength+.23f+.3f*pull;
            MovePlayer(sideways*(9.1f*(dt+.95f*(real-dt)))+away*((distance-rest)*(1-Exp(-17*dt))));
            var d=pos-f.p;
            if(d.magnitude>ropeLength+ropeExtra)MovePlayer(-d.normalized*(d.magnitude-ropeLength-ropeExtra));
        }else MovePlayer(move*walkSpeed*dt);
        if(!ClearLine(pos,f.p)||Vector2.Distance(pos,f.p)>ropeLength+ropeExtra+.1f){StopAttack();return;}
        if(!up)return;
        bool counter=taut&&Own(Counter);
        var hit=(f.p-pos).normalized;
        StopAttack();
        if(counter)Burst(hit,true);
        else Strike(f,8+2*Power,-hit,6,false);
    }
    void Strike(Foe f,int damage,Vector2 dir,float speed,bool fromRope){
        if(f.fatal){f.hp=0;return;}
        f.hp-=damage;f.flash=.1f;f.cd=.1f;
        if(f.hp<=0&&fromRope){f.hp=1;f.fatal=true;}
        f.wind=f.rush=0;f.wait=.85f;
        if(dir.sqrMagnitude<.001f)dir=face;
        f.v=dir*speed*(f.guard&&!f.fatal?.55f:1);f.rolling=speed>0?1.45f:0;
    }
    void Burst(Vector2 dir,bool tethered,bool again=false){
        heading=dir;ropeDash=tethered;dash=.29f;cooldown=.36f;
        bank=Own(Bank);redirect=Own(Redirect)&&!again;
    }
    void Swing(float cone,float reach,int damage,float push){
        swing=.15f;cooldown=tool==2?.47f:.29f;
        foreach(var f in foes){
            var d=f.p-pos;
            if(d.magnitude<=reach+f.radius&&Vector2.Dot(face,d.normalized)>=cone&&ClearLine(pos,f.p))
                Strike(f,damage,d.normalized,push,false);
        }
    }
    void Begin(){
        if(pinned!=null){pinned.wait=1;pinned.cd=.2f;pinned=null;Burst(face,false);return;}
        if(dash>0&&redirect){Burst(face,false,true);return;}
        if(cooldown>0||dash>0||evade>0)return;
        if(tool==0){
            if(Own(Drive))Burst(face,false);
            else Swing(.55f,1.85f,10+Power*2,3.5f);
        }else if(tool==1){
            cooldown=.38f;float range=ropeLength+ropeExtra;
            launchPoint=pos;reachTime=.16f;castElapsed=0;releasedInFlight=false;
            casting=Nearest(range,.79f);
            heading=casting==null?face:(casting.p-pos).normalized;
            if(casting==null&&Own(Dodge)){evade=.18f;reachTime=0;trace.Clear();}
        }else{
            if(Own(Spin))rotation=.38f;
            Swing(Own(Spin)?-1:.05f,2.45f,13+Power*2,Own(Smash)?21:12);
        }
    }
    void Cast(float dt,bool up){
        releasedInFlight|=up;
        castElapsed+=dt;reachTime-=dt;
        float length=Min(ropeLength+ropeExtra,castElapsed*25);
        var next=pos+heading*length;
        if(!ClearLine(pos,next)){casting=null;reachTime=0;return;}
        launchPoint=next;
        if(casting!=null&&casting.hp>0&&!casting.fatal&&
            Vector2.Distance(next,casting.p)<=casting.radius+.35f&&ClearLine(pos,casting.p)){
            var caught=casting;casting=null;Tie(caught);
            if(releasedInFlight){StopAttack();Strike(caught,8+2*Power,(pos-caught.p).normalized,6,false);}
        }else if(reachTime<=0)casting=null;
    }
    void AdvanceDash(float dt,bool held){
        if(Own(Steer))heading=Dir(MoveTowardsAngle(Angle(heading),Angle(face),dt*400)*Deg2Rad);
        Vector2 step=heading*(21.82f*dt);
        if(!here.Inside(pos+step)){
            if(!bank){dash=0;return;}
            bank=false;
            if(!here.Inside(pos+Vector2.right*step.x))heading.x*=-1;else heading.y*=-1;
            return;
        }
        pos+=step;dash-=dt;
        foreach(var f in foes){
            if(f.hp<=0||f.cd>0||Vector2.Distance(f.p,pos)>f.radius+.55f)continue;
            dash=0;Strike(f,18+2*Power,heading,20.23f,ropeDash);
            if(f.hp<=0||f.fatal)break;
            if(held&&Own(Link))Tie(f);
            else if(held&&Own(Hold)){pinned=f;f.rolling=0;f.v=Vector2.zero;}
            break;
        }
    }
    void Fight(Vector2 move,bool down,bool up,bool held,float real){
        float dt=slow>0?real*.25f:real;
        slow-=real;cooldown-=dt;swing-=dt;rotation-=dt;
        if(down&&target==null)Begin();
        if(reachTime>0)Cast(dt,up);
        else if(target!=null)Tether(move,dt,real,up);
        else if(pinned!=null){
            if(up||!held){pinned.cd=.18f;pinned=null;Burst(face,false);}
        }else if(dash>0)AdvanceDash(dt,held);
        else if(evade>0){
            trace.Add(pos);MovePlayer(heading*18.86f*dt);evade-=dt;
            while(trace.Count>0&&Vector2.Distance(trace[0],pos)>1.45f)trace.RemoveAt(0);
            if(held)foreach(var e in foes){
                if(!e.fatal&&(e.rush>0||e.rolling>0)&&trace.Exists(q=>Vector2.Distance(q,e.p)<.64f)){Tie(e);break;}
            }
        }else MovePlayer(move*walkSpeed*dt);
        foreach(var f in foes)if(f!=target&&f!=pinned&&f.hp>0)TickFoe(f,dt);
        for(int i=foes.Count-1;i>=0;i--){
            var f=foes[i];if(f.hp>0)continue;
            if(f==target||f==pinned)StopAttack();
            Earn(f.reward);kills++;RemoveView(f);foes.RemoveAt(i);
        }
        if(!finished&&here.locked&&foes.Count==0){
            cleared=true;here.Lock(false);if(index==Last)End(true);else Say("전투 종료 · 통로 개방");
        }
    }
    void TickFoe(Foe f,float dt){
        f.cd-=dt;f.flash-=dt;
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
            if(f.cd<=0&&d.magnitude<f.radius+.5f&&Vector2.Dot(d,f.v)>0&&dash<=0&&evade<=0){
                Hurt(2);if(f.fatal)f.hp=0;f.rolling=0;
            }
            return;
        }
        if(f.rush>0){
            f.rush-=dt;
            var q=f.p+f.warning*(dt*(f.guard?18:15));
            if(here.Inside(q,.45f))f.p=q;else f.rush=0;
            if(d.magnitude<f.radius+.52f&&evade<=0&&dash<=0){Hurt(f.guard?5:3);f.rush=0;}
            return;
        }
        if(f.wind>0){
            f.wind-=dt;if(f.wind<=0){f.rush=.35f;f.wait=1.35f;}
            return;
        }
        if(index!=Last&&d.magnitude>12&&OpenExit)return;
        f.wait-=dt;
        if(f.wait<=0&&d.magnitude<5.1f&&ClearLine(f.p,pos)){
            f.warning=d.sqrMagnitude<.001f?Vector2.right:d.normalized;
            f.wind=f.guard?.32f:.46f;return;
        }
        Vector2 dir=d.normalized;
        if(!ClearLine(f.p,pos))dir=Chase(f);
        if(d.magnitude<1.55f)dir=-dir;
        foreach(var b in foes)if(b!=f&&Vector2.Distance(b.p,f.p)<1.45f)dir+=(f.p-b.p).normalized;
        var step=dir.normalized*(2.3f*dt);
        if(here.Inside(f.p+step,.44f))f.p+=step;
    }
    void RenderFight(){
        foreach(var e in foes){
            e.art.transform.position=At(e.p,depth);
            e.art.color=e.fatal?Gold:e.flash>0?Red:Color.white;
            e.line.enabled=e.wind>0;
            if(e.line.enabled)Segment(e.line,e.p,e.p+e.warning*5,.065f);
        }
        weapon.enabled=cord.enabled=aimLine.enabled=hook.enabled=false;
        if(falling||finished)return;
        var dir=dash>0?heading:rotation>0?Dir(Angle(face)*Deg2Rad+rotation*16.53f):face;
        float len=swing>0?(tool==2?2.45f:1.85f):dash>0?1.55f:1;
        weapon.enabled=true;
        weapon.sprite=dash>0||pinned!=null?artDrill:tool==2?artRod:tool==0?artDrill:artHook;
        weapon.transform.position=At(pos+dir*(len-weapon.sprite.bounds.size.x*.32f+.18f),depth);
        weapon.transform.rotation=Quaternion.Euler(0,0,Angle(dir));
        if(target!=null||reachTime>0||evade>0&&trace.Count>0){
            Vector2 end=target!=null?target.p:evade>0?trace[0]:launchPoint;
            weapon.enabled=false;
            var along=(end-pos).normalized;
            cord.enabled=true;cord.color=taut?Color.white:new Color(.82f,.76f,.72f);
            float length=Max(.05f,Vector2.Distance(pos,end)-.42f);
            cord.size=new Vector2(length,5f/16);
            cord.transform.position=At(pos+along*(length/2),depth);
            cord.transform.rotation=Quaternion.Euler(0,0,Angle(along));
            hook.enabled=true;hook.transform.position=At(end,depth);
            hook.transform.rotation=Quaternion.Euler(0,0,Angle(along)-90);
            if(taut)Segment(aimLine,end,end+(end-pos).normalized*4,.05f);
        }else if(pinned!=null)Segment(aimLine,pos,pos+face*6,.06f);
    }
}
