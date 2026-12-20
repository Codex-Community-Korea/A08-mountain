using UnityEngine;

// Bones are in the prefab so authored animation clips can use the same paths.
public sealed class NestBeast : MonoBehaviour
{
    [System.Serializable]
    public class PatternSettings
    {
        [Min(0),InspectorName("선딜 (초)"),Tooltip("추적을 끝내고 공격을 예고하는 시간")]
        public float windup=.92f;
        [Min(0),InspectorName("후딜 (초)"),Tooltip("공격 종료 후 다음 추적까지의 시간. 연속 돌진은 마지막 돌진의 후딜을 사용합니다.")]
        public float recovery=1.2f;
        [Min(0),InspectorName("피해량")] public int damage=2;
    }
    [System.Serializable]
    public sealed class BiteSettings : PatternSettings
    {
        [Min(.01f),InspectorName("턱 전방 사거리")] public float reach=4.8f;
        [Min(.01f),InspectorName("공격 전체 폭")] public float width=2.2f;
        [Min(0),InspectorName("돌진 속도 (유닛/초)")] public float speed=18;
        [Min(.02f),InspectorName("돌진 지속 시간 (초)")] public float duration=.54f;
    }
    [System.Serializable]
    public sealed class VolleySettings : PatternSettings
    {
        [Min(0),InspectorName("격노 후딜 (초)")] public float rageRecovery=.85f;
        [Min(.01f),InspectorName("착탄 피해 반경")] public float radius=1.05f;
        [Min(.02f),InspectorName("가시 발사 간격 (초)")] public float interval=.72f;
    }
    [System.Serializable]
    public sealed class SweepSettings : PatternSettings
    {
        [Min(0),InspectorName("격노 후딜 (초)")] public float rageRecovery=.85f;
        [Min(.01f),InspectorName("휩쓸기 반경")] public float radius=3.85f;
    }
    RopeArena arena;
    ArenaBall ball;
    Rigidbody2D body;
    Transform rig,upper,lower,tongue;
    Animator animator;
    readonly Transform[] arms=new Transform[6],guts=new Transform[8],spines=new Transform[4];
    readonly Transform[] posts=new Transform[4];
    static readonly Vector2[] tips={new(-10,32),new(-7,40),new(7,38),new(18,27)};
    Sprite disc;
    const float FlightTime=.58f;
    struct Shot
    {
        public bool active;
        public Vector3 origin;
        public Vector2 from,to;
        public float age;
        public LineRenderer ring;
    }
    readonly Shot[] flying=new Shot[4];
    int airborne;
    Vector2 forward;
    float clock;
    int slot;
    enum Attack { Bite, Volley, Sweep }
    enum Phase { Approach, Windup, Strike, Recover }
    Attack attack;
    Phase phase;
    int shots;
    bool hit,followUp,enraged;
    LineRenderer warning;
    BiteSettings Bite=>followUp?arena.Dungeon.returnBite:arena.Dungeon.bite;
    VolleySettings Volley=>arena.Dungeon.volley;
    SweepSettings Sweep=>arena.Dungeon.sweep;
    PatternSettings Current=>attack switch {Attack.Volley=>Volley,Attack.Sweep=>Sweep,_=>Bite};
    float Windup=>Mathf.Max(.001f,Current.windup);
    float Recovery=>enraged && attack==Attack.Volley?Volley.rageRecovery:
        enraged && attack==Attack.Sweep?Sweep.rageRecovery:Current.recovery;
    public bool Winding=>phase==Phase.Windup;
    public string Pattern=>phase switch
    {
        Phase.Approach=>enraged?"격노":"추적",
        Phase.Recover=>"빈틈",
        _=>attack switch
        {
            Attack.Volley=>"가시 연사",
            Attack.Sweep=>"양팔 휩쓸기",
            _=>followUp?"되돌아 돌진":"턱 돌진"
        }
    };
    public Vector2 Snout=>body.position+forward*2.9f;
    public void Wake(ArenaBall owner)
    {
        ball=owner;
        arena=owner.arena;
        body=GetComponent<Rigidbody2D>();
        if(!rig)
        {
            rig=Instantiate(Resources.Load<GameObject>("NestBeast"),transform,false).transform;
            animator=rig.GetComponent<Animator>();
            var chest=rig.Find("Thorax");
            var neck=chest.Find("Neck");
            upper=neck.Find("UpperJaw"); lower=neck.Find("LowerJaw"); tongue=neck.Find("Tongue");
            for(int i=0;i<2;i++)
            {
                string side=i==0?"L":"R";
                arms[3*i]=chest.Find("Shoulder"+side);
                arms[3*i+1]=arms[3*i].Find("Elbow"+side);
                arms[3*i+2]=arms[3*i+1].Find("Wrist"+side);
            }
            foreach(var s in Resources.LoadAll<Sprite>("NestBeastParts"))
                if(s.name=="SpineDisc")disc=s;
            for(int i=0;i<4;i++)
            {
                guts[2*i]=chest.Find($"Stump/Viscera{i}_0");
                guts[2*i+1]=guts[2*i].Find($"Viscera{i}_1");
                spines[i]=chest.Find("Quill"+i);
            }
        }
        rig.localScale=Vector3.one/Mathf.Abs(transform.lossyScale.x);
        rig.gameObject.SetActive(true);
        enabled=true;
        if(!warning)
        {
            warning=new GameObject("Attack warning").AddComponent<LineRenderer>();
            warning.transform.SetParent(transform,false);
            warning.sharedMaterial=arena.rope.GetComponent<SpriteRenderer>().sharedMaterial;
            warning.useWorldSpace=true;
            warning.startWidth=warning.endWidth=.075f;
            warning.sortingOrder=2;
            warning.loop=true;
        }
        warning.enabled=false;
        clock=0; slot=0; shots=0;
        hit=followUp=enraged=false;
        phase=Phase.Approach;
        attack=Attack.Bite;
        forward=Vector2.left;
        foreach(var spine in spines)spine.gameObject.SetActive(true);
        Pose();
    }
    Transform MakePost(int index)
    {
        Transform root=new GameObject("Landed spine "+index).transform;
        root.SetParent(arena.pillars,false);
        root.gameObject.AddComponent<CircleCollider2D>().radius=.47f;
        // Overlapping transverse discs. Only the airborne/back quill tapers.
        const int count=26;
        for(int i=0;i<=count;i++)
        {
            float t=(float)i/count;
            var r=new GameObject("Section").AddComponent<SpriteRenderer>();
            r.transform.SetParent(root,false);
            r.sprite=disc;
            const float diameter=.98f;
            r.transform.localScale=Vector3.one*(diameter/disc.bounds.size.x);
            r.transform.localPosition=Vector3.back*(t*2.2f);
            r.sortingOrder=i/5;
            float shade=.42f+.58f*t;
            r.color=new Color(shade,shade,shade);
        }
        return root;
    }
    void Pose()
    {
        rig.rotation=Quaternion.Euler(0,0,Vector2.SignedAngle(new Vector2(-.53f,-.85f),forward));
        if(animator && animator.isActiveAndEnabled && animator.runtimeAnimatorController)return;
        float opening=attack!=Attack.Bite?0:phase==Phase.Windup?
            Mathf.SmoothStep(0,1,clock/Windup):phase==Phase.Strike?1-Mathf.SmoothStep(0,1,clock/.16f):0;
        float sweep=attack!=Attack.Sweep?0:phase==Phase.Windup?-Mathf.Clamp01(clock/Windup):
            phase==Phase.Strike?Mathf.Lerp(-1,1,clock/.4f):phase==Phase.Recover?Mathf.Clamp01(1-clock/.3f):0;
        float shut=1-opening;
        upper.localRotation=Quaternion.Euler(0,0,11*shut-5*opening);
        lower.localRotation=Quaternion.Euler(0,0,-18*shut+9*opening);
        tongue.localScale=Vector3.one*(.38f+.62f*opening);
        tongue.localRotation=Quaternion.Euler(0,0,Mathf.Sin(Time.time*17)*6);
        for(int i=0;i<6;i++)
        {
            float f=Mathf.Sin(Time.time*7-i%3*.66f+(i>=3?Mathf.PI:0));
            float swing=(i<3?1:-1)*sweep*(i%3==0?53:i%3==1?34:12);
            arms[i].localRotation=Quaternion.Euler(0,0,swing+f*(i%3==1?24:-12)*(1-Mathf.Abs(sweep)));
        }
        for(int i=0;i<8;i++)
            guts[i].localRotation=Quaternion.Euler(0,0,Mathf.Sin(Time.time*8+i*1.7f)*(i%2==0?13:26));
    }
    void SetPhase(Phase next)
    {
        phase=next;
        clock=0;
        hit=false;
        if(next==Phase.Windup)arena.sounds.Attack(ball,true);
        if(next==Phase.Strike)
        {
            if(attack==Attack.Volley)
            {
                shots=enraged?4:3;
                FireNext();
            }
            else arena.sounds.Action(attack==Attack.Bite?"Snap":"Swing",body.position,1.25f);
        }
    }
    void FireNext()
    {
        shots--;
        Shoot();
    }
    void Aim(Vector2 delta)
    {
        if(delta.sqrMagnitude>.001f)forward=delta.normalized;
    }
    void RecoverOrRepeat(Vector2 delta)
    {
        if(attack==Attack.Bite && enraged && !followUp)
        {
            followUp=true;
            Aim(delta);
            SetPhase(Phase.Windup);
        }
        else SetPhase(Phase.Recover);
    }
    public void Step()
    {
        float dt=Time.fixedDeltaTime;
        clock+=dt;
        Vector2 delta=arena.player.position-body.position;
        Vector2 v=Vector2.zero;
        for(int i=0;i<flying.Length;i++)if(flying[i].active)AdvanceShot(i,dt);
        if(ball.damageTaken>=ball.maxHp*.5f)enraged=true;
        switch(phase)
        {
            case Phase.Approach:
                Aim(delta);
                float range=attack==Attack.Sweep?2.75f:attack==Attack.Volley?7:4;
                if(delta.magnitude>range)v=forward*(enraged?4.7f:3.6f);
                if(clock>=(attack==Attack.Sweep?2.2f:1.35f) ||
                   (clock>.55f && attack==Attack.Sweep && delta.magnitude<range))
                    SetPhase(Phase.Windup);
                break;
            case Phase.Windup:
                // Direction locks before the warning. Lateral rope movement can evade the bite.
                if(clock>=Windup)SetPhase(Phase.Strike);
                break;
            case Phase.Strike:
                if(attack==Attack.Volley)
                {
                    if(shots>0 && clock>=Volley.interval)
                    {
                        clock-=Volley.interval;
                        Aim(delta);
                        FireNext();
                    }
                    if(shots==0 && airborne==0)SetPhase(Phase.Recover);
                }
                else if(attack==Attack.Bite)
                {
                    // Account for the last partial physics step when tuning duration.
                    float remaining=Bite.duration-(clock-dt);
                    v=forward*(Bite.speed*Mathf.Clamp01(remaining/dt));
                    float along=Vector2.Dot(delta,forward);
                    if(!hit && along>=0 && along<=Bite.reach &&
                       Mathf.Abs(Vector2.Dot(delta,Vector2.Perpendicular(forward)))<=Bite.width*.5f)
                    {hit=true;if(Bite.damage>0)arena.Hurt(Bite.damage);}
                    if(remaining<=.00001f || !Inside(body.position+v*dt))
                    {v=Vector2.zero;RecoverOrRepeat(delta);}
                }
                else
                {
                    if(!hit && clock>=.13f && clock<=.4f && delta.sqrMagnitude<=Sweep.radius*Sweep.radius)
                    {hit=true;if(Sweep.damage>0)arena.Hurt(Sweep.damage);}
                    if(clock>=.48f)SetPhase(Phase.Recover);
                }
                break;
            case Phase.Recover:
                if(clock>=Recovery)
                {
                    attack=attack==Attack.Bite?Attack.Volley:attack==Attack.Volley?Attack.Sweep:Attack.Bite;
                    followUp=false;
                    SetPhase(Phase.Approach);
                }
                break;
        }
        if(!Inside(body.position+v*dt))v=(new Vector2(56,0)-body.position).normalized*3;
        body.linearVelocity=arena.Dungeon.Constrain(body.position,v,dt);
        Pose();
        ShowWarning();
    }
    void ShowWarning()
    {
        warning.enabled=Winding && attack!=Attack.Volley;
        if(!warning.enabled)return;
        WarningColor(warning,clock/Windup);
        if(attack==Attack.Bite)
        {
            Vector2 left=Vector2.Perpendicular(forward)*(Bite.width*.5f);
            Vector2 end=body.position+forward*(Bite.reach+Bite.speed*Bite.duration);
            warning.positionCount=4;
            warning.SetPosition(0,body.position-left);
            warning.SetPosition(1,body.position+left);
            warning.SetPosition(2,end+left);
            warning.SetPosition(3,end-left);
            return;
        }
        Ring(warning,body.position,Sweep.radius);
    }
    static void WarningColor(LineRenderer line,float progress)
    {
        line.startColor=line.endColor=Color.Lerp(new Color(1,.67f,.24f),new Color(1,.14f,.09f),progress);
    }
    static void Ring(LineRenderer line,Vector2 center,float radius)
    {
        line.positionCount=48;
        for(int i=0;i<48;i++)
        {
            float a=i*(Mathf.PI*2/48);
            line.SetPosition(i,center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius);
        }
    }
    static bool Inside(Vector2 p)=>new Vector2((p.x-56)/15.5f,p.y/12.5f).sqrMagnitude<1;
    bool ClearLanding(Vector2 p)
    {
        if(!Inside(p) || !arena.Dungeon.PostGround(p))return false;
        foreach(var shot in flying)
            if(shot.active && Vector2.Distance(p,shot.to)<1.25f)return false;
        foreach(Transform old in arena.pillars)
            if(old.gameObject.activeInHierarchy && old!=posts[slot] && Vector2.Distance(p,old.position)<1.25f)return false;
        return true;
    }
    void NextQuill()
    {
        slot=(slot+1)%spines.Length;
        if(slot==0)
            for(int i=0;i<spines.Length;i++)if(!flying[i].active)spines[i].gameObject.SetActive(true);
    }
    void Shoot()
    {
        // Never move the player's current anchor, even during a four-shot volley.
        for(int n=0;n<spines.Length;n++)
        {
            if(!flying[slot].active && (!posts[slot] || !arena.HookedTo(posts[slot])))break;
            NextQuill();
        }
        if(flying[slot].active || (posts[slot] && arena.HookedTo(posts[slot])))return;
        var q=spines[slot];
        // Predict a little, then lock the impact point so a sidestep works.
        Vector2 shotAt=arena.player.position+arena.player.linearVelocity*.18f;
        for(int j=0;j<20 && (!Inside(shotAt)||!arena.Dungeon.PostGround(shotAt));j++)
            shotAt=Vector2.Lerp(shotAt,new Vector2(56,0),.15f);
        Vector2 center=shotAt;
        for(int j=0;j<16 && !ClearLanding(shotAt);j++)
        {
            float a=j*Mathf.PI/4;
            shotAt=center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(j<8?1.6f:2.9f);
        }
        if(!ClearLanding(shotAt))return;
        ref Shot shot=ref flying[slot];
        shot.active=true;
        shot.origin=q.localPosition;
        shot.from=q.position;
        shot.to=shotAt;
        shot.age=0;
        airborne++;
        if(!shot.ring)
        {
            shot.ring=Instantiate(warning,transform);
            shot.ring.name="Spine landing "+slot;
        }
        shot.ring.enabled=true;
        WarningColor(shot.ring,0);
        Ring(shot.ring,shot.to,Volley.radius);
        q.gameObject.SetActive(true);
        q.rotation=Quaternion.Euler(0,0,Vector2.SignedAngle(tips[slot],shot.to-shot.from));
        arena.sounds.Action("Sting",shot.from);
        NextQuill();
    }
    void ResetShot(int i)
    {
        ref Shot shot=ref flying[i];
        shot.active=false;
        airborne--;
        if(shot.ring)shot.ring.enabled=false;
        if(!spines[i])return;
        spines[i].localPosition=shot.origin;
        spines[i].localRotation=Quaternion.identity;
        spines[i].gameObject.SetActive(i>=slot);
    }
    void AdvanceShot(int i,float dt)
    {
        ref Shot shot=ref flying[i];
        shot.age+=dt;
        float u=Mathf.Clamp01(shot.age/FlightTime);
        var q=spines[i];
        q.rotation=Quaternion.Euler(0,0,Vector2.SignedAngle(tips[i],shot.to-shot.from));
        q.position=(Vector3)Vector2.Lerp(shot.from,shot.to,u)+Vector3.back*(1.5f*Mathf.Sin(u*Mathf.PI));
        WarningColor(shot.ring,u);
        Ring(shot.ring,shot.to,Volley.radius);
        if(u<1)return;
        if(Volley.damage>0 && Vector2.Distance(arena.player.position,shot.to)<=Volley.radius)
            arena.Hurt(Volley.damage);
        if(!posts[i])posts[i]=MakePost(i);
        if(!arena.HookedTo(posts[i]))posts[i].position=shot.to;
        arena.sounds.Action("Impact",shot.to);
        ResetShot(i);
    }
    void OnDisable()
    {
        for(int i=0;i<flying.Length;i++)if(flying[i].active)ResetShot(i);
        if(warning)warning.enabled=false;
        if(rig)rig.gameObject.SetActive(false);
        foreach(var p in posts)if(p)
        {
            p.gameObject.SetActive(false);
            p.SetParent(null,true);
            Destroy(p.gameObject);
        }
    }
}
