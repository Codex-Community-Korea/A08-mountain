using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class RopeArena : MonoBehaviour
{
    public Expedition Run { get; private set; }=new Expedition();
    [Header("Scene")]
    public Rigidbody2D player;
    public Transform moleArt, moleHead;
    [Range(0,2)] public int walkHeadPixels=1;
    [Range(0,3)] public float pullHeadPixels=2, dashHeadPixels=1.5f;
    Vector3 headRest;
    bool dashRequested;
    bool Stretched => target && Vector2.Distance(player.position,Anchor)>baseLength+.001f;
    public Transform club, rope, monsters, pillars;
    public Camera view;
    [Header("Movement")]
    [Min(0)] public float walkSpeed=6, dashSpeed=30, orbitSpeed=13;
    [Header("Rope")]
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
    [Header("Impact")]
    [Range(1,2)] public float bounceBoost=1.22f;
    [Min(1)] public float maxBounceSpeed=34;
    [Min(0)] public float minImpactSpeed=2;
    public AudioClip impactSound;
    [Range(0,1)] public float impactVolume=.7f;
    public Sprite impactSprite;
    public Color starColor=new Color(1,.82f,.04f);
    [Min(.01f)] public float effectLifetime=.18f;
    [Min(1)] public float starSize=1.95f;
    public void Impact(ArenaBall ball)
    {
        if(impactSound) view.GetComponent<AudioSource>().PlayOneShot(impactSound,impactVolume);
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
    float remainingAngle, bonusSpeed, glideTime;
    Vector2 Anchor => target.TryGetComponent<Rigidbody2D>(out var body) ? body.position : (Vector2)target.position;
    float radius, sign, elapsed, wait, facing, strikeAngle, power;
    Vector2 move, spawn;
    bool attacking, queued;
    ArenaBall[] balls;
    readonly HashSet<ArenaBall> hit=new();
    static Vector2 Dir(float a) => new(Mathf.Cos(a*Mathf.Deg2Rad),Mathf.Sin(a*Mathf.Deg2Rad));
    void Awake()
    {
        spawn=player.position;
        if(moleHead) headRest=moleHead.localPosition;
        player.gameObject.AddComponent<RopeContact>().arena=this;
        rope.GetComponent<SpriteRenderer>().enabled=false;
        SetupLasso();
        balls=monsters.GetComponentsInChildren<ArenaBall>();
        if(!GetComponent<ArenaLoot>()) gameObject.AddComponent<ArenaLoot>();
        if(!GetComponent<ArenaHud>()) gameObject.AddComponent<ArenaHud>();
        Release();
        Follow();
    }
    public ArenaBall[] Targets => balls;
    public float RopeDistance => state==State.Miss ? missLength : !target ? 0 :
        Vector2.Distance(player.position,Anchor)*(state==State.Casting ? Mathf.Clamp01(castTime/castDuration) : 1);
    public string RopeStatus => state switch
    {
        State.Casting => "발사 중",
        State.Miss => returning ? "회수 중" : "발사 중",
        State.Held when retracting => releaseRequested ? "수축 후 돌진" : "자동 수축",
        State.Held => Stretched ? "놓으면 돌진" : move==Vector2.zero ? "놓으면 해제" : "놓으면 선회",
        State.Dash => "돌진 중",
        State.Orbit => "선회 중",
        State.Glide => "활공 중",
        _ => "준비"
    };
    public string ClubStatus => queued ? "강화 공격 예약" : attacking ? "휘두르는 중" :
        wait>0 ? $"회복 {wait:0.00}초" : state==State.Dash ? "좌클릭으로 강화 공격" : "준비";
    public void StopForFall()
    {
        Release();
        attacking=false;
        move=Vector2.zero;
        player.linearVelocity=Vector2.zero;
    }
    void Release()
    {
        state=State.Free;
        retracting=releaseRequested=dashRequested=false;
        target=null;
        queued=false;
        if(loop) loop.enabled=false;
        rope.gameObject.SetActive(false);
    }
    void Hook(Vector2 dir)
    {
        Release();
        float best=MaxRange;
        foreach(var group in new[]{monsters,pillars})
        foreach(Transform t in group)
        {
            if(!t.gameObject.activeInHierarchy) continue;
            Vector2 d=(Vector2)t.position-player.position;
            float along=Vector2.Dot(d,dir);
            if(along<=0 || d.magnitude>best) continue;
            if((d-dir*along).magnitude>t.GetComponent<CircleCollider2D>().bounds.extents.x+aimAssist) continue;
            best=d.magnitude;
            target=t;
        }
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
        if(dashRequested)
        {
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
        Run=new Expedition();
        GetComponent<ArenaLoot>().ResetDrops();
        Release();
        player.position=spawn;
        GetComponent<TemporaryFall>()?.ResetTracking();
        player.linearVelocity=Vector2.zero;
        foreach(var b in balls) b.ResetBall();
        attacking=false;
        wait=0;
    }
    void Update()
    {
        if(Time.timeScale==0) return;
        var k=Keyboard.current;
        var m=Mouse.current;
        if(k==null || m==null) return;
        if(k.gKey.wasPressedThisFrame) showRange=!showRange;
        if(k.rKey.wasPressedThisFrame)
        {
            RestartRun();
        }
        move=new Vector2(k.dKey.ReadValue()-k.aKey.ReadValue(),k.wKey.ReadValue()-k.sKey.ReadValue()).normalized;
        Vector2 dir=((Vector2)view.ScreenToWorldPoint(new Vector3(m.position.x.ReadValue(),m.position.y.ReadValue(),player.transform.position.z-view.transform.position.z))-player.position).normalized;
        facing=Vector2.SignedAngle(Vector2.right,dir);
        if(moleArt && Mathf.Abs(dir.x)>.04f)
            moleArt.localScale=new Vector3(dir.x>0 ? -1 : 1,1,1);
        if(m.rightButton.wasPressedThisFrame) Hook(dir);
        if(!m.rightButton.isPressed && !releaseRequested && (state==State.Held || state==State.Casting))
        {
            dashRequested=Stretched;
            releaseMove=move;
            releaseRequested=true;
            if(state==State.Held) Launch();
        }
        if(k.spaceKey.wasPressedThisFrame) Release();
        wait-=Time.deltaTime;
        if(m.leftButton.wasPressedThisFrame && !attacking && wait<=0)
        {
            if(state==State.Dash || (state==State.Casting && releaseRequested && dashRequested)) queued=true;
            else Begin(facing,1);
        }
    }
    void Begin(float angle,float strength)
    {
        hit.Clear();
        elapsed=0;
        attacking=true;
        strikeAngle=angle;
        power=strength;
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
        // Pull against the spring with WASD. Releasing samples the current stretch.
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
            glideTime=glideDuration-leftover;
        }
        return (next-r)/dt;
    }
    void FixedUpdate()
    {
        float dt=Time.fixedDeltaTime;
        Vector2 pos=player.position;
        Vector2 velocity=move*walkSpeed;
        if(!target && (state==State.Casting || state==State.Held || state==State.Dash || state==State.Orbit))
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
            velocity=Vector2.Lerp(velocity,glideVelocity,glideTime/glideDuration);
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
        player.linearVelocity=velocity;
        if(!attacking) return;
        float from=arc*(elapsed/swingTime-.5f);
        elapsed=Mathf.Min(swingTime,elapsed+dt);
        float to=arc*(elapsed/swingTime-.5f);
        foreach(var b in balls)
        {
            if(!b.isActiveAndEnabled) continue;
            Vector2 d=(Vector2)b.transform.position-pos;
            float angle=Vector2.SignedAngle(Dir(strikeAngle),d);
            if(d.magnitude>reach+.5f || angle<from-10 || angle>to+10 || !hit.Add(b)) continue;
            b.Hit(d.normalized*impulse*power,damage*power);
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
                ball.Hit(normal*impulse,damage);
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
        view.orthographicSize=showRange ? Mathf.Max(zoom,(MaxRange+.65f)/Mathf.Min(1,Mathf.Max(.1f,view.aspect))) : zoom;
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
        view.transform.position=player.transform.position+Vector3.back*(view.orthographic ? 10 : view.orthographicSize/Mathf.Tan(view.fieldOfView*Mathf.Deg2Rad*.5f));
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
        if(Time.timeScale==0) return;
        Follow();
        PoseHead();
        float a=attacking?strikeAngle+arc*(elapsed/swingTime-.5f):facing;
        club.rotation=Quaternion.Euler(0,0,a);
        club.localPosition=Dir(a)*(reach*.5f);
        club.localScale=new Vector3(reach,.17f,1);
        if(state==State.Miss) AdvanceMiss(Time.deltaTime);
        if(!target && state!=State.Miss) return;
        DrawLasso();
    }
    void SetupLasso()
    {
        var source=rope.GetComponent<SpriteRenderer>();
        var tile=Resources.Load<Texture2D>("MoleCord");
        var ring=Resources.Load<Texture2D>("MoleLoop");
        tile.filterMode=ring.filterMode=FilterMode.Point;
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
        loopSprite=Sprite.Create(ring,new Rect(0,0,ring.width,ring.height),new Vector2(.5f,.5f),ring.width);
        loop.sprite=loopSprite;
        loop.enabled=false;
    }
    void OnDestroy()
    {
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
        float load=Mathf.Clamp01((distance-baseLength)/Mathf.Max(extraLength,.001f));
        float diameter=size*2.45f;
        loop.enabled=true;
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
        Field("showRange","범위 표시 및 화면 맞춤");
        Field("baseLength","기본 길이");
        Field("extraLength","여유 길이");
        Field("missSpeed","빗나간 로프 왕복 속도");
        Field("aimAssist","조준 허용 폭");
        Field("tension","장력");
        Field("rotationAngle","선회 각도 (°)");
        Field("retractSpeed","자동 수축 속도");
        Field("glideDuration","선회 후 활공 시간 (초)");
        Field("walkHeadPixels","이동 시 머리 이동 (칸)");
        Field("pullHeadPixels","최대 장력 시 머리 이동 (픽셀)");
        Field("dashHeadPixels","돌진 반동 (픽셀)");
        Field("walkSpeed","기본 이동 속도");
        Field("dashSpeed","돌진 속도");
        Field("orbitSpeed","선회 속도");
        Field("zoom","기본 카메라 크기");
        combat=UnityEditor.EditorGUILayout.Foldout(combat,"몽둥이 공격",true);
        if(combat) DrawGroup("arc","reach","swingTime","recovery","impulse","damage","dashMultiplier");
        impact=UnityEditor.EditorGUILayout.Foldout(impact,"충돌 및 이펙트",true);
        if(impact) DrawGroup("bounceBoost","maxBounceSpeed","minImpactSpeed","impactSound","impactVolume","impactSprite","starColor","effectLifetime","starSize");
        scene=UnityEditor.EditorGUILayout.Foldout(scene,"씬 오브젝트 연결",true);
        if(scene) DrawGroup("player","moleArt","moleHead","club","rope","monsters","pillars","view");
        serializedObject.ApplyModifiedProperties();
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
