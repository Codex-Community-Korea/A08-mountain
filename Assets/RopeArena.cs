using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class RopeArena : MonoBehaviour
{
    public MergedDungeon Dungeon {get;private set;}
    public Expedition Run { get; private set; }=new Expedition();
    [Header("Scene")]
    public Rigidbody2D player;
    public Transform moleArt, moleHead;
    [Tooltip("비워 두면 기존 MoleLoop를 사용합니다. 플레이 중에도 교체할 수 있습니다.")]
    public Texture2D loopOverride;
    [Range(0,4)] public int walkHeadPixels=2;
    [Range(0,6)] public float pullHeadPixels=4, dashHeadPixels=3;
    [Min(.01f)] public float strideLength=.65f;
    MoleSteps steps;
    Vector3 headRest;
    bool dashRequested;
    Gamepad ropePad;
    bool stickArmed;
    float neutralSince=-1;
    Vector2 padAim=Vector2.right;
    [Range(.2f,.9f)] public float stickArm=.38f;
    [Range(.01f,.18f)] public float stickNeutral=.12f;
    [Range(0,.12f)] public float stickDelay=.045f;
    bool Stretched => target && Vector2.Distance(player.position,Anchor)>baseLength+.001f;
    SpriteRenderer weaponArt, charmArt;
    public Transform club, rope, monsters, pillars;
    public Camera view;
    [Header("Movement")]
    [Min(0)] public float walkSpeed=6, dashSpeed=30, orbitSpeed=13;
    [Min(1)] public float walkAcceleration=90;
    [Min(.1f)] public float fleeSpeed=4.2f;
    [Header("Rope")]
    public bool testMonsters;
    public bool showRange=true;
    [Min(1)] public float missSpeed=65;
    public float MaxRange => baseLength+extraLength;
    LineRenderer baseRing, maxRing;
    Vector2 missDirection;
    float missLength;
    bool returning;
    static readonly Color BaseColor=new Color(.2f,.95f,.89f,.7f);
    static readonly Color MaxColor=new Color(1,.65f,.16f,.85f);
    [Min(1.3f)] public float baseLength=10;
    [Min(0)] public float extraLength=3;
    [Tooltip("Additional launch speed per unit of stretch")]
    [Min(0)] public float tension=5;
    [Range(1,360)] public float rotationAngle=90;
    [Min(1)] public float retractSpeed=22;
    [Min(.01f)] public float glideDuration=.38f;
    [Min(0)] public float aimAssist=.32f;
    [Header("Club")]
    [Range(10,300)] public float arc=130;
    [Min(.1f)] public float reach=2.6f, swingTime=.16f, recovery=.12f;
    [Min(0)] public float impulse=14, damage=1, dashMultiplier=1.9f;
    [Header("Camera")]
    [Min(2)] public float zoom=8;
    public ArenaEffects Effects {get;private set;}
    [Min(.1f)] public float chainRadius=5, shockDamage=2, warningTime=1.2f;
    [Min(0)] public float rockInterval=8;
    [Min(.005f)] public float boltWidth=.065f;
    [Range(0,8)] public int branches=3;
    [Range(1,10)] public int hops=3;
    [Header("Combat feedback")]
    [Range(0,.5f)] public float shakeAmount=.14f;
    [Range(0,.5f)] public float squash=.24f;
    [Range(.01f,.25f)] public float weaponLag=.065f;
    [Range(0,1)] public float attackStep=.42f;
    float hitPulse,rollAngle,lastStep,weaponAngle,extension;
    Vector2 grip;
    bool steppingAttack;
    [Header("Impact")]
    [Range(1,2)] public float bounceBoost=1.22f;
    [Min(1)] public float maxBounceSpeed=34;
    [Min(0)] public float minImpactSpeed=2;
    public DungeonSounds sounds=new();
    public AudioClip impactSound;
    [Range(0,1)] public float impactVolume=.7f;
    public Sprite impactSprite;
    public Color starColor=new Color(1,.82f,.04f);
    [Min(.01f)] public float effectLifetime=.18f;
    [Min(1)] public float starSize=1.95f;
    public void Impact(ArenaBall ball)
    {
        if(impactSound) view.GetComponent<AudioSource>().PlayOneShot(impactSound,impactVolume);
        else sounds.Action("Impact",ball.transform.position,impactVolume);
        ball.Pulse();
        Effects.Shake(.68f);
        ball.ShowStar();
    }
    enum State { Free, Casting, Held, Dash, Orbit, Glide, Miss }
    float castTime, castDuration, loopRadius;
    LineRenderer cord;
    SpriteRenderer loop;
    Material cordMaterial;
    Sprite loopSprite;
    State state;
    Transform target;
    bool retracting, releaseRequested;
    Vector2 releaseMove, glideVelocity;
    float remainingAngle, bonusSpeed, glideTime, glideTotal, knockPower;
    Vector2 Anchor => target.TryGetComponent<Rigidbody2D>(out var body) ? body.position : (Vector2)target.position;
    float radius, sign, elapsed, wait, facing, strikeAngle, power;
    Vector2 move, spawn;
    bool attacking, queued;
    ArenaBall[] balls;
    readonly HashSet<ArenaBall> hit=new();
    static Vector2 Dir(float a) => new(Mathf.Cos(a*Mathf.Deg2Rad),Mathf.Sin(a*Mathf.Deg2Rad));
    void Awake()
    {
        Dungeon=GetComponent<MergedDungeon>();
        sounds.Init(player.transform);
        Run.Damaged+=DamageFeedback;
        spawn=player.position;
        if(moleHead) headRest=moleHead.localPosition;
        if(moleArt) steps=moleArt.gameObject.AddComponent<MoleSteps>();
        player.gameObject.AddComponent<RopeContact>().arena=this;
        rope.GetComponent<SpriteRenderer>().enabled=false;
        SetupLasso();
        weaponArt=club.GetComponent<SpriteRenderer>();
        weaponArt.color=Color.white;
        charmArt=new GameObject("Rod charm").AddComponent<SpriteRenderer>();
        charmArt.transform.SetParent(club,false);
        charmArt.sortingLayerID=weaponArt.sortingLayerID;
        charmArt.sortingOrder=weaponArt.sortingOrder+1;
        foreach(Transform part in club)
            if(part.name=="Head") part.gameObject.SetActive(false);
        balls=monsters.GetComponentsInChildren<ArenaBall>(Dungeon != null);
        if(Dungeon && balls.Length>0 && balls.Length<MergedDungeon.PackCapacity)
        {
            int count=balls.Length;
            System.Array.Resize(ref balls,MergedDungeon.PackCapacity);
            for(int i=count;i<balls.Length;i++)
            {
                balls[i]=Instantiate(balls[0],monsters,false);
                balls[i].name="Room enemy "+(i+1);
                balls[i].arena=this;
            }
        }
        Effects=gameObject.AddComponent<ArenaEffects>();
        if(!GetComponent<ArenaLoot>()) gameObject.AddComponent<ArenaLoot>();
        if(!GetComponent<ArenaHud>()) gameObject.AddComponent<ArenaHud>();
        Release();
        Follow();
    }
    public ArenaBall[] Targets => balls;
    public int Remaining
    {
        get { int n=0; foreach(var b in balls) if(b.isActiveAndEnabled) n++; return n; }
    }
    public ArenaBall Boss => !Dungeon && Run.Floor==Run.Goal && balls.Length>0 ? balls[0] : null;
    public float SafeUntil { get; private set; }
    void DamageFeedback()
    {
        if(steps)steps.FlashWhite();
        sounds.Action("MoleHurt",player.position,1.4f);
    }
    public void Hurt(int amount)
    {
        if(!enabled || Run.Finished || Time.time<SafeUntil) return;
        Run.TakeDamage(amount);
        PlayerImpact(1);
        SafeUntil=Time.time+1.1f;
        if(Run.Dead) StopForFall();
    }
    void Start() => PrepareFloor();
    public void PrepareFloor()
    {
        GetComponent<ArenaLoot>().ResetDrops();
        Effects.ResetFloor();
        sounds.Clear();
        StopForFall();
        player.position=spawn;
        grip=spawn;
        extension=lastStep=0;
        GetComponent<TemporaryFall>()?.ResetTracking();
        wait=0;
        SafeUntil=Time.time+1.2f;
        bool preview=testMonsters && Run.Floor==1;
        int count=Dungeon?0:preview?5:Run.EnemyCount;
        for(int i=0;i<balls.Length;i++)
        {
            if(i>=count) { balls[i].gameObject.SetActive(false); continue; }
            float a=i*2*Mathf.PI/count;
            Vector2 offset=new Vector2(Mathf.Cos(a)*7,Mathf.Sin(a)*4);
            var kind=preview ? (ArenaBall.Kind)(i+1) : ArenaBall.FloorKind(Run.Floor,i);
            balls[i].SpawnAt(spawn+offset,balls[i]==Boss,kind);
        }
    }
    public float RopeDistance => state==State.Miss ? missLength : !target ? 0 :
        Vector2.Distance(player.position,Anchor)*(state==State.Casting ? Mathf.Clamp01(castTime/castDuration) : 1);
    public string RopeStatus => state switch
    {
        State.Casting => "발사 중",
        State.Miss => returning ? "회수 중" : "발사 중",
        State.Held when retracting => !releaseRequested?"자동 수축":dashRequested?"수축 후 돌진":"수축 후 선회",
        State.Held when ropePad!=null => stickArmed?"LS 놓기 돌진 · A 놓기 선회":"LS 이동 후 놓기",
        State.Held => Stretched ? "놓으면 돌진" : move==Vector2.zero ? "놓으면 해제" : "놓으면 선회",
        State.Dash => "돌진 중",
        State.Orbit => "선회 중",
        State.Glide => "활공 중",
        _ => "준비"
    };
    public string ClubStatus => queued ? "강화 공격 예약" : attacking ? "휘두르는 중" :
        wait>0 ? $"회복 {wait:0.00}초" : state==State.Dash ? DungeonInput.Hint("좌클릭으로 강화 공격","X 강화 공격") : "준비";
    public void StopForFall()
    {
        Release();
        attacking=steppingAttack=false;
        ResetPose();
        move=Vector2.zero;
        player.linearVelocity=Vector2.zero;
    }
    void Release()
    {
        state=State.Free;
        retracting=releaseRequested=dashRequested=false;
        ropePad=null;
        stickArmed=false;
        neutralSince=-1;
        target=null;
        queued=false;
        if(loop) loop.enabled=false;
        rope.gameObject.SetActive(false);
    }
    public bool HookedTo(Transform post)=>target==post;
    void Hook(Vector2 dir)
    {
        sounds.Action("Rope",player.position,.68f);
        Release();
        float best=MaxRange;
        foreach(var group in new[]{monsters,pillars})
        foreach(Transform t in group)
        {
            if(!t.gameObject.activeInHierarchy) continue;
            if(t.TryGetComponent<ArenaBall>(out var monster) && !monster.isActiveAndEnabled)continue;
            Vector2 d=(Vector2)t.position-player.position;
            float along=Vector2.Dot(d,dir);
            if(along<=0 || d.magnitude>best) continue;
            if((d-dir*along).magnitude>t.GetComponent<CircleCollider2D>().bounds.extents.x+aimAssist) continue;
            best=d.magnitude;
            target=t;
        }
        if(target && target.TryGetComponent<ArenaBall>(out var prey) && prey.TryDodge(dir)) target=null;
        if(!target)
        {
            state=State.Miss;
            missDirection=dir.sqrMagnitude>0 ? dir.normalized : Vector2.right;
            missLength=0;
            returning=false;
            rope.gameObject.SetActive(true);
            return;
        }
        state=State.Casting;
        castTime=0;
        castDuration=Mathf.Max(.085f,best/Mathf.Max(1,missSpeed));
        loopRadius=target.GetComponent<CircleCollider2D>().bounds.extents.x+.06f;
        rope.gameObject.SetActive(true);
    }
    void AdvanceMiss(float dt)
    {
        missLength=Mathf.MoveTowards(missLength,returning ? 0 : MaxRange,missSpeed*dt);
        if(!returning && missLength>=MaxRange) returning=true;
        else if(returning && missLength<=0) Release();
    }
    void Launch()
    {
        Vector2 r=player.position-Anchor;
        dashRequested |= Stretched;
        if(!dashRequested && releaseMove==Vector2.zero) { Release(); return; }
        if(retracting) return;
        bonusSpeed=Mathf.Clamp(r.magnitude-baseLength,0,extraLength)*tension;
        Effects.LaunchSmoke(player.position);
        if(dashRequested)
        {
            sign=r.x>=0?1:-1;
            state=State.Dash;
            return;
        }
        remainingAngle=rotationAngle*Mathf.Deg2Rad;
        radius=r.magnitude;
        sign=Mathf.Sign(Vector2.Dot(Vector2.Perpendicular(r),releaseMove));
        state=State.Orbit;
    }
    public void RestartRun()
    {
        Run.Damaged-=DamageFeedback;
        Run=new Expedition();
        Run.Damaged+=DamageFeedback;
        if(steps)steps.ClearFlash();
        PrepareFloor();
    }
    int resumeFrame=-1;
    public void BlockMenuExit()
    {
        resumeFrame=Time.frameCount;
        if(ropePad!=null && (!ropePad.added || !ropePad.buttonSouth.isPressed))Release();
        else {stickArmed=false;neutralSince=-1;}
    }
    void Update()
    {
        if(Time.timeScale==0 || Time.frameCount==resumeFrame) return;
        var k=Keyboard.current;
        var m=Mouse.current;
        var pad=Gamepad.current;
        bool attackPressed=m?.leftButton.wasPressedThisFrame==true || pad?.buttonWest.wasPressedThisFrame==true;
        if(!attacking && !queued && !Run.Finished)
        {
            if(Dungeon)Dungeon.SelectEquipment(k,pad);
            else if(k?.qKey.wasPressedThisFrame==true || pad?.buttonNorth.wasPressedThisFrame==true)Run.NextWeapon();
        }
        if(k?.gKey.wasPressedThisFrame==true || pad?.rightShoulder.wasPressedThisFrame==true) showRange=!showRange;
        if(!Dungeon && Run.Finished && DungeonInput.ConfirmEnd)
        {
            RestartRun();
            return;
        }
        if(Run.Finished) return;
        move=DungeonInput.Move;
        bool padHook=pad?.buttonSouth.wasPressedThisFrame==true;
        Vector2 dir;
        if(pad!=null && (DungeonInput.Pad || padHook || ropePad!=null))
        {
            Vector2 stick=DungeonInput.LeftStick(pad);
            if(stick!=Vector2.zero) padAim=stick.normalized;
            dir=padAim;
        }
        else if(m!=null)
        {
            var cursor=m.position.ReadValue();
            dir=((Vector2)view.ScreenToWorldPoint(new Vector3(cursor.x,cursor.y,player.transform.position.z-view.transform.position.z))-player.position).normalized;
        }
        else dir=padAim;
        facing=Vector2.SignedAngle(Vector2.right,dir);
        if(moleArt && Mathf.Abs(dir.x)>.04f)
            moleArt.localScale=new Vector3(dir.x>0 ? -1 : 1,1,1);
        if(padHook)
        {
            Hook(dir);
            if(state==State.Casting) ropePad=pad;
        }
        else if(m?.rightButton.wasPressedThisFrame==true) Hook(dir);
        if(ropePad!=null && !ropePad.added) Release();
        if(!releaseRequested && (state==State.Held || state==State.Casting))
        {
            if(ropePad!=null) ReadPadRope();
            else if(m==null) Release();
            else if(!m.rightButton.isPressed) RequestLaunch(Stretched,move);
        }
        if(k?.spaceKey.wasPressedThisFrame==true || pad?.buttonEast.wasPressedThisFrame==true) Release();
        wait-=Time.deltaTime;
        if(attackPressed && !attacking && wait<=0)
        {
            if(Dungeon && Run.PotionSelected){ Dungeon.DrinkPotion(); return; }
            if(state==State.Dash || (releaseRequested && dashRequested && (state==State.Casting || state==State.Held))) queued=true;
            else Begin(facing,1);
        }
    }
    void RequestLaunch(bool dash,Vector2 direction)
    {
        dashRequested=dash;
        releaseMove=direction;
        releaseRequested=true;
        if(state==State.Held) Launch();
    }
    void ReadPadRope()
    {
        Vector2 stick=DungeonInput.LeftStick(ropePad);
        float strength=stick.magnitude;
        if(strength>=stickArm) stickArmed=true;
        // Button release wins a simultaneous release. Neutral without a prior tilt never fires.
        if(!ropePad.buttonSouth.isPressed)
        {
            if(Stretched && state==State.Held)RequestLaunch(true,Vector2.zero);
            else if(strength>stickNeutral) RequestLaunch(false,stick.normalized);
            else Release();
            return;
        }
        if(!stickArmed || strength>stickNeutral) { neutralSince=-1; return; }
        if(neutralSince<0) neutralSince=Time.time;
        if(Time.time-neutralSince>=stickDelay) RequestLaunch(true,Vector2.zero);
    }
    void Begin(float angle,float strength)
    {
        sounds.Action("Swing",player.position,.74f);
        hit.Clear();
        elapsed=0;
        attacking=true;
        steppingAttack=state==State.Free;
        strikeAngle=angle;
        power=strength;
        knockPower=strength;
        foreach(var b in balls)
        {
            if(!b.isActiveAndEnabled || b.Species!=ArenaBall.Kind.Cricket) continue;
            Vector2 d=(Vector2)b.transform.position-player.position;
            if(d.magnitude<=reach+.5f && Vector2.Angle(Dir(angle),d)<=arc*.5f+10)
                b.TryDodge(d.normalized);
        }
    }
    // ArenaBall runs after the player's physics step. Limit the fleeing end of
    // a moving tether, preserving the player's input at full extension.
    public bool TryFleeVelocity(Rigidbody2D monster,out Vector2 velocity)
    {
        velocity=Vector2.zero;
        if(state!=State.Held || target!=monster.transform) return false;
        if(retracting) return true;
        float dt=Time.fixedDeltaTime;
        Vector2 separation=monster.position-player.position;
        Vector2 away=separation.normalized;
        float load=Mathf.Clamp01((separation.magnitude-baseLength)/Mathf.Max(.001f,extraLength));
        float speed=fleeSpeed*Mathf.Lerp(1,.25f,load);
        Vector2 predicted=separation+(away*speed-player.linearVelocity)*dt;
        Vector2 excess=predicted-Vector2.ClampMagnitude(predicted,MaxRange);
        velocity=Vector2.ClampMagnitude(away*speed-excess/dt,walkSpeed+fleeSpeed);
        return true;
    }
    Vector2 Hold(Vector2 pos,float dt)
    {
        Vector2 r=pos-Anchor;
        float distance=r.magnitude;
        Vector2 outward=r.normalized;
        if(retracting)
        {
            if(distance>baseLength+.001f)
                return -outward*Mathf.Min(retractSpeed,(distance-baseLength)/dt);
            retracting=false;
            if(releaseRequested) { Launch(); return Vector2.zero; }
        }
        if(target.TryGetComponent<ArenaBall>(out _))
        {
            float load=Mathf.Clamp01((distance-baseLength)/Mathf.Max(.001f,extraLength));
            Vector2 walk=move*walkSpeed;
            // Only the outward component meets resistance. Sideways steering stays free.
            Vector2 freeWalk=walk-outward*(Mathf.Max(0,Vector2.Dot(walk,outward))*.25f*load);
            // If a wall blocks the monster, stop further extension without locking lateral input.
            float excess=Mathf.Max(0,distance-MaxRange);
            if(excess>.01f)
                freeWalk-=outward*(Mathf.Max(0,Vector2.Dot(freeWalk,outward))+Mathf.Min(walkSpeed,excess/dt));
            return freeWalk;
        }
        // A fixed post cannot be pulled along with the player.
        float stretch=Mathf.Max(0,distance-baseLength);
        Vector2 input=move*walkSpeed;
        float resistance=Mathf.Min(stretch/dt,stretch*tension);
        if(Vector2.Dot(input,outward)>0)
            resistance=Mathf.Min(resistance,Vector2.Dot(input,outward)*.75f);
        Vector2 desired=r+(input-outward*resistance)*dt;
        return (Vector2.ClampMagnitude(desired,baseLength+extraLength)-r)/dt;
    }
    Vector2 Swing(Vector2 r,float dt)
    {
        float speed=Mathf.Max(.1f,orbitSpeed+bonusSpeed);
        float step=Mathf.Min(remainingAngle,speed*dt/Mathf.Max(radius,.1f));
        float a=sign*step;
        Vector2 next=radius*(r.normalized*Mathf.Cos(a)+Vector2.Perpendicular(r.normalized)*Mathf.Sin(a));
        remainingAngle-=step;
        if(remainingAngle<=0)
        {
            // Finish the arc and spend any unused fraction of this tick on the tangent.
            glideVelocity=sign*Vector2.Perpendicular(next.normalized)*speed;
            float leftover=Mathf.Max(0,dt-step*radius/speed);
            next+=glideVelocity*leftover;
            Release();
            state=State.Glide;
            glideTotal=glideDuration*Run.Travel;
            glideTime=glideTotal-leftover;
        }
        return (next-r)/dt;
    }
    void FixedUpdate()
    {
        if(Run.Finished) { player.linearVelocity=Vector2.zero; return; }
        float dt=Time.fixedDeltaTime;
        Vector2 pos=player.position;
        Vector2 velocity=move*walkSpeed;
        if(Dungeon && state==State.Free && Dungeon.OnSlime(pos))velocity*=.65f;
        if((!target || !target.gameObject.activeInHierarchy || (target.TryGetComponent<ArenaBall>(out var hooked) && !hooked.isActiveAndEnabled)) && (state==State.Casting || state==State.Held || state==State.Dash || state==State.Orbit))
            Release();
        if(state==State.Casting)
        {
            castTime+=dt;
            if(castTime>=castDuration)
            {
                state=State.Held;
                retracting=Vector2.Distance(pos,Anchor)>baseLength;
                if(releaseRequested) Launch();
            }
        }
        if(state==State.Held) velocity=Hold(pos,dt);
        if(state==State.Glide)
        {
            velocity=Vector2.Lerp(velocity,glideVelocity,glideTime/Mathf.Max(.01f,glideTotal));
            glideTime-=dt;
            if(glideTime<=0) Release();
        }
        else if(state==State.Dash || state==State.Orbit)
        {
            Vector2 r=pos-Anchor;
            if(state==State.Dash)
            {
                velocity=-r.normalized*Mathf.Min(dashSpeed+bonusSpeed,Mathf.Max(0,r.magnitude-.96f)/dt);
                if(queued && r.magnitude<=Mathf.Max(1.3f,reach*.85f))
                {
                    Begin(Vector2.SignedAngle(Vector2.right,-r),dashMultiplier);
                    Release();
                }
                else if(velocity.sqrMagnitude<.01f) { RopeCollision(target); velocity=Vector2.zero; }
            }
            else velocity=Swing(r,dt);
        }
        if(state==State.Free || state==State.Casting || state==State.Miss)
            velocity=Vector2.MoveTowards(player.linearVelocity,velocity,walkAcceleration*dt);
        if(attacking && steppingAttack && state==State.Free)
        {
            float duration=swingTime*.55f;
            float dtInStep=Mathf.Clamp(duration-elapsed,0,dt);
            velocity=move*walkSpeed+Dir(strikeAngle)*(attackStep/duration)*(dtInStep/dt);
        }
        player.linearVelocity=Dungeon?Dungeon.Constrain(pos,velocity,dt):velocity;
        if(!attacking) return;
        float from=arc*(elapsed/swingTime-.5f);
        elapsed=Mathf.Min(swingTime,elapsed+dt);
        float to=arc*(elapsed/swingTime-.5f);
        if(Dungeon)Dungeon.StrikeRemains(pos,Dir(strikeAngle),from-10,to+10,reach);
        foreach(var b in balls)
        {
            if(!b.isActiveAndEnabled) continue;
            if(hit.Contains(b) || !b.SwingContact(pos,Dir(strikeAngle),from-10,to+10,reach,out var d)) continue;
            hit.Add(b);
            Effects.Strike(b,d.normalized*impulse*knockPower*Run.Knockback,damage*power*Run.Power);
            if(Run.Equipped is Expedition.Item charm && Run.WearCharm())
            {
                sounds.Action("Snap",player.position);
                GetComponent<ArenaLoot>().CharmBroken(charm);
            }
            if(b.transform==target) Release();
        }
        if(elapsed>=swingTime) { attacking=false; wait=recovery; }
    }
    public void RopeCollision(Transform other)
    {
        if(state==State.Held && retracting) { Release(); return; }
        if(state!=State.Dash && state!=State.Orbit && state!=State.Glide) return;
        if(queued && other==target)
            Begin(Vector2.SignedAngle(Vector2.right,Anchor-player.position),dashMultiplier);
        else if((state==State.Dash || state==State.Glide) && other.TryGetComponent<ArenaBall>(out var ball))
        {
            // A queued club swing and a body impact must not damage the same ball twice.
            if(!attacking || hit.Add(ball))
            {
                Vector2 normal=(other.GetComponent<Rigidbody2D>().position-player.position).normalized;
                Effects.Strike(ball,normal*impulse*Run.Knockback,damage*Run.Power);
                if(ball.isActiveAndEnabled) Impact(ball);
            }
        }
        Release();
    }
    LineRenderer Ring(string label,Color color)
    {
        var obj=new GameObject(label);
        obj.transform.SetParent(player.transform,false);
        var line=obj.AddComponent<LineRenderer>();
        line.sharedMaterial=rope.GetComponent<SpriteRenderer>().sharedMaterial;
        line.useWorldSpace=false;
        line.loop=true;
        line.positionCount=160;
        line.startColor=line.endColor=color;
        line.sortingOrder=-1;
        for(int i=0;i<line.positionCount;i++)
            line.SetPosition(i,Dir(i*360f/line.positionCount));
        return line;
    }
    void OnDisable()
    {
        sounds.Clear();
        ResetPose();
        if(moleHead) moleHead.localPosition=headRest;
        if(rope) Release();
        if(baseRing) baseRing.enabled=false;
        if(maxRing) maxRing.enabled=false;
    }
    void ShowRing(LineRenderer line,float distance)
    {
        line.enabled=showRange;
        if(!showRange) return;
        line.transform.localScale=Vector3.one*distance;
        line.widthMultiplier=view.orthographicSize*3.5f/Mathf.Max(1,view.pixelHeight);
    }
    void Follow()
    {
        if(Dungeon) Dungeon.Follow();
        else view.orthographicSize=showRange ? Mathf.Max(zoom,(MaxRange+.65f)/Mathf.Min(1,Mathf.Max(.1f,view.aspect))) : zoom;
        if(showRange && !baseRing)
        {
            baseRing=Ring("Base range",BaseColor);
            maxRing=Ring("Maximum range",MaxColor);
        }
        if(baseRing)
        {
            ShowRing(baseRing,baseLength);
            ShowRing(maxRing,MaxRange);
        }
        if(!Dungeon)view.transform.position=player.transform.position+Effects.CameraOffset()+Vector3.back*(view.orthographic ? 10 : view.orthographicSize/Mathf.Tan(view.fieldOfView*Mathf.Deg2Rad*.5f));
    }
    void PoseHead()
    {
        if(!moleHead) return;
        // Snap to the eight neighboring cells even when the artwork faces left.
        Vector2 offset=new Vector2(Mathf.Round(move.x),Mathf.Round(move.y))*walkHeadPixels;
        if(state==State.Glide) offset=-glideVelocity.normalized*dashHeadPixels;
        else if(target && state==State.Dash) offset=(player.position-Anchor).normalized*dashHeadPixels;
        else if(state==State.Held && !retracting && Stretched)
        {
            Vector2 away=(player.position-Anchor).normalized;
            float load=Mathf.Clamp01((RopeDistance-baseLength)/Mathf.Max(extraLength,.001f));
            offset=away*Mathf.Lerp(walkHeadPixels,pullHeadPixels,load);
        }
        moleHead.localPosition=headRest+moleHead.parent.InverseTransformVector(offset/16f);
    }
    void LateUpdate()
    {
        sounds.Pull(state==State.Held ? (RopeDistance-baseLength)/Mathf.Max(extraLength,.001f) : 0);
        if(Time.timeScale==0) return;
        Follow();
        AnimateCombat();
        sounds.Ambience(this);
        if(state==State.Miss) AdvanceMiss(Time.deltaTime);
        if(!target && state!=State.Miss) return;
        DrawLasso();
    }
    public void PlayerImpact(float strength)
    {
        hitPulse=Time.time+.18f;
        Effects.Shake(strength);
    }
    void ResetPose()
    {
        rollAngle=hitPulse=0;
        if(moleArt)
        {
            moleArt.localRotation=Quaternion.identity;
            moleArt.localScale=new Vector3(Mathf.Sign(moleArt.localScale.x),1,1);
        }
        if(steps) steps.Tick(0);
    }
    void AnimateCombat()
    {
        float dt=Time.deltaTime;
        bool rolling=state==State.Orbit || state==State.Dash;
        float distance=player.linearVelocity.magnitude*dt;
        if(rolling) rollAngle=Mathf.Repeat(rollAngle+sign*distance*115,360);
        else rollAngle=Mathf.MoveTowardsAngle(rollAngle,0,dt*1050);
        if(moleArt)
        {
            moleArt.localRotation=Quaternion.Euler(0,0,rollAngle);
            float t=Mathf.Clamp01((hitPulse-Time.time)/.18f);
            float k=squash*t*Mathf.Cos(7*(1-t));
            moleArt.localScale=new Vector3(Mathf.Sign(moleArt.localScale.x)*(1+k),1-k,1);
        }
        PoseHead();
        bool walking=move.sqrMagnitude>0 && state!=State.Glide && state!=State.Dash && !rolling && !Run.Finished;
        if(steps) steps.Tick(walking?distance/strideLength:0);
        if(walking)
        {
            lastStep+=distance;
            if(lastStep>=strideLength)
            {
                lastStep%=strideLength;
                sounds.Step();
                Effects.Footfall(player.position+Vector2.down*.52f-move*.24f);
            }
        }
        else lastStep=0;
        // Grip trails a small distance in world space. During a swing the club
        // follows the same swept angle as the hit test, then retracts.
        float follow=1-Mathf.Exp(-dt/weaponLag);
        grip=Vector2.Lerp(grip,player.position,follow);
        grip=player.position+Vector2.ClampMagnitude(grip-player.position,.34f);
        if(attacking)
        {
            weaponAngle=strikeAngle+arc*(elapsed/swingTime-.5f);
            extension=Mathf.MoveTowards(extension,1,dt*32);
        }
        else
        {
            weaponAngle=Mathf.LerpAngle(weaponAngle,facing,follow);
            extension=Mathf.MoveTowards(extension,0,dt/Mathf.Max(.08f,recovery));
        }
        float length=reach*Mathf.Lerp(.62f,1,extension);
        club.rotation=Quaternion.Euler(0,0,weaponAngle-45);
        club.position=(Vector3)(Vector2.Lerp(grip,player.position,extension)+Dir(weaponAngle)*(length*.5f));
        DungeonArt.Fit(weaponArt,Run.WeaponIcon,length*.8f);
        var icon=Run.CharmIcon(Run.WeaponSlot);
        charmArt.enabled=icon!=null;
        if(charmArt.enabled)
        {
            float size=weaponArt.sprite.bounds.size.x;
            charmArt.transform.localPosition=new Vector3(.39f,.39f,0)*size;
            DungeonArt.Fit(charmArt,icon,size*.42f);
        }
    }
    void SetupLasso()
    {
        var source=rope.GetComponent<SpriteRenderer>();
        var tile=Resources.Load<Texture2D>("MoleCord");
        tile.filterMode=FilterMode.Point;
        tile.wrapMode=TextureWrapMode.Repeat;
        cord=rope.gameObject.AddComponent<LineRenderer>();
        cordMaterial=new Material(source.sharedMaterial);
        cordMaterial.SetTexture("_MainTex",tile);
        cord.sharedMaterial=cordMaterial;
        cord.sortingLayerID=source.sortingLayerID;
        cord.sortingOrder=6;
        cord.useWorldSpace=true;
        cord.textureMode=LineTextureMode.Tile;
        cord.numCornerVertices=2;
        loop=new GameObject("Lasso knot").AddComponent<SpriteRenderer>();
        loop.transform.SetParent(player.transform,false);
        loop.sharedMaterial=source.sharedMaterial;
        loop.sortingLayerID=source.sortingLayerID;
        loop.sortingOrder=7;
        SetLoopTexture();
        loop.enabled=false;
    }
    internal void SetLoopTexture()
    {
        if(!loop) return;
        var ring=loopOverride ? loopOverride : Resources.Load<Texture2D>("MoleLoop");
        ring.filterMode=FilterMode.Point;
        if(loopSprite) Destroy(loopSprite);
        loopSprite=Sprite.Create(ring,new Rect(0,0,ring.width,ring.height),new Vector2(.5f,.5f),ring.width);
        loop.sprite=loopSprite;
    }
    void OnDestroy()
    {
        Run.Damaged-=DamageFeedback;
        if(cordMaterial) Destroy(cordMaterial);
        if(loopSprite) Destroy(loopSprite);
        if(loop) Destroy(loop.gameObject);
    }
    void DrawLasso()
    {
        bool miss=state==State.Miss;
        bool flying=miss || state==State.Casting;
        float progress=miss ? missLength/Mathf.Max(.01f,MaxRange) :
            flying ? Mathf.Clamp01(castTime/castDuration) : 1f;
        Vector3 start=player.transform.position;
        Vector3 delta=miss ? (Vector3)(missDirection*missLength) : (target.position-start)*progress;
        float distance=delta.magnitude;
        Vector3 dir=delta.normalized;
        Vector3 normal=new Vector3(-dir.y,dir.x,0);
        float size=miss ? Mathf.Min(.31f,distance*.35f) : Mathf.Lerp(.22f,loopRadius,progress*progress);
        float load=Mathf.Clamp01((((Vector2)delta).magnitude-baseLength)/Mathf.Max(extraLength,.001f));
        float diameter=size*2.45f;
        loop.enabled=true;
        // Let the front half of the stacked post occlude the back of the knot.
        loop.sortingOrder=Dungeon && !flying && target.parent==pillars?-1:7;
        loop.transform.position=start+delta;
        loop.transform.localScale=Vector3.one*diameter;
        loop.transform.rotation=Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.up,dir));
        cord.widthMultiplier=.14f+.02f*load;
        cord.textureScale=new Vector2(1f,1f);
        cord.startColor=cord.endColor=Color.Lerp(Color.white,new Color(1,.65f,.5f),load);
        int count=flying ? 48 : 2;
        cord.positionCount=count;
        float length=Mathf.Max(0,distance-size);
        float amplitude=Mathf.Min(.36f,length*.13f)*(miss ? 1f : 1f-progress*progress);
        for(int i=0;i<count;i++)
        {
            float t=i/(count-1f);
            float wave=flying ? amplitude*Mathf.Sin(Mathf.PI*t)*Mathf.Sin(t*length*2.9f-Time.time*24f) : 0;
            Vector3 point=start+dir*(t*length)+normal*wave;
            cord.SetPosition(i,point);

        }
    }
}


#if UNITY_EDITOR
[UnityEditor.CustomEditor(typeof(RopeArena))]
public class RopeArenaInspector : UnityEditor.Editor
{
    bool scene, combat, impact;
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        void Field(string id,string label) =>
            UnityEditor.EditorGUILayout.PropertyField(serializedObject.FindProperty(id),new GUIContent(label));
        var arena=(RopeArena)target;
        UnityEditor.EditorGUILayout.HelpBox($"청록색 원  기본 {arena.baseLength:0.##}     주황색 원  최대 {arena.MaxRange:0.##}\n최대 거리 = 기본 길이 + 여유 길이     |     G  범위 표시 전환",UnityEditor.MessageType.Info);
        Field("stickArm","패드 돌진 준비 기울기");
        Field("stickNeutral","패드 중립 범위");
        Field("stickDelay","중립 유지 시간 (초)");
        Field("testMonsters","1층 신규 몬스터 5종 테스트 (R)");
        Field("showRange","범위 표시 및 화면 맞춤");
        Field("baseLength","기본 길이");
        Field("extraLength","여유 길이");
        Field("missSpeed","빗나간 로프 왕복 속도");
        Field("aimAssist","조준 허용 폭");
        Field("tension","장력");
        Field("rotationAngle","선회 각도 (°)");
        Field("retractSpeed","자동 수축 속도");
        Field("glideDuration","선회 후 활공 시간 (초)");
        Field("strideLength","발 자세 전환 거리");
        Field("walkHeadPixels","이동 시 머리 이동 (칸)");
        Field("pullHeadPixels","최대 장력 시 머리 이동 (픽셀)");
        Field("dashHeadPixels","돌진 반동 (픽셀)");
        Field("walkSpeed","기본 이동 속도");
        Field("walkAcceleration","이동 가속도");
        Field("fleeSpeed","로프에 잡힌 적 도주 속도");
        Field("dashSpeed","돌진 속도");
        Field("orbitSpeed","선회 속도");
        Field("zoom","기본 카메라 크기");
        Field("chainRadius","감전 전파 거리");
        Field("hops","최대 전파 횟수");
        Field("shockDamage","감전 피해");
        Field("boltWidth","번개 굵기");
        Field("branches","번개 갈래 수");
        Field("rockInterval","낙석 대기 시간 (0 끔)");
        Field("warningTime","낙석 예고 시간");
        combat=UnityEditor.EditorGUILayout.Foldout(combat,"몽둥이 공격",true);
        if(combat) DrawGroup("arc","reach","swingTime","recovery","impulse","damage","dashMultiplier");
        Field("sounds","효과음");
        impact=UnityEditor.EditorGUILayout.Foldout(impact,"충돌 및 이펙트",true);
        if(impact)
        {
            Field("shakeAmount","화면 흔들림");
            Field("squash","충돌 시 압축");
            Field("weaponLag","무기 추종 지연 (초)");
            Field("attackStep","일반 공격 전진 거리");
        }
        if(impact) DrawGroup("bounceBoost","maxBounceSpeed","minImpactSpeed","impactSound","impactVolume","impactSprite","starColor","effectLifetime","starSize");
        scene=UnityEditor.EditorGUILayout.Foldout(scene,"씬 오브젝트 연결",true);
        if(scene) DrawGroup("player","moleArt","moleHead","club","rope","monsters","pillars","view");
        var previousLoop=arena.loopOverride;
        Field("loopOverride","고리 원화 (기본은 비움)");
        serializedObject.ApplyModifiedProperties();
        if(Application.isPlaying && previousLoop!=arena.loopOverride)
            arena.SetLoopTexture();
    }
    void OnSceneGUI()
    {
        var a=(RopeArena)target;
        if(!a.player || !a.showRange || Application.isPlaying) return;
        using(new UnityEditor.Handles.DrawingScope(new Color(.2f,.95f,.89f)))
            UnityEditor.Handles.DrawWireDisc(a.player.transform.position,Vector3.forward,a.baseLength);
        using(new UnityEditor.Handles.DrawingScope(new Color(1,.65f,.16f)))
            UnityEditor.Handles.DrawWireDisc(a.player.transform.position,Vector3.forward,a.MaxRange);
    }
    void DrawGroup(params string[] ids)
    {
        foreach(string id in ids) UnityEditor.EditorGUILayout.PropertyField(serializedObject.FindProperty(id));
    }
}
#endif

