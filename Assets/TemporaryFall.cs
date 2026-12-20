using UnityEngine;
using UnityEngine.InputSystem;

// XY is the playable plane. Positive Z is depth below the arena.
[DefaultExecutionOrder(100)]
public sealed class TemporaryFall : MonoBehaviour
{
    public FallRush fallRush=new();
    public RopeArena arena;
    public PolygonCollider2D pit;
    public SpriteRenderer[] ledges;
    public SpriteRenderer bottom;
    [Range(0,1)] public float movementMultiplier=.4f;
    [Min(.1f)] public float duration=4f;
    [Min(.1f)] public float lookDistance=3.5f;
    [Min(0)] public float edgeMargin=.04f;

    Rigidbody2D Body => arena.player;
    Vector2 spawn, previous;
    Vector3 entryCamera;
    float radius, speed, elapsed;
    bool below, clubVisible;
    SpriteRenderer standing;
    public bool InShaft => below;
    public bool CanEnter => standing && arena.Run.LastFloor+1>arena.Run.Floor && !arena.Run.Finished;
    public SpriteRenderer StandingOn => standing;
    public float FallSpeed => speed;
    readonly System.Collections.Generic.List<float> levels=new();
    public int FloorAt(float depth) => levels.FindIndex(z=>Mathf.Approximately(z,depth))+1;
    Bounds Opening => pit.bounds;
    Vector2[] normals;
    float[] limits;
    void Start()
    {
        spawn=previous=Body.position;
        radius=Body.GetComponent<CircleCollider2D>().bounds.extents.x;
        // Inward offset of the convex opening keeps the whole player inside.
        var points=pit.points;
        normals=new Vector2[points.Length];
        limits=new float[points.Length];
        for(int i=0;i<points.Length;i++)
        {
            Vector2 a=pit.transform.TransformPoint(points[i]+pit.offset);
            Vector2 b=pit.transform.TransformPoint(points[(i+1)%points.Length]+pit.offset);
            Vector2 n=Vector2.Perpendicular(b-a).normalized;
            if(Vector2.Dot(n,a-(Vector2)Opening.center)<0) n=-n;
            normals[i]=n;
            limits[i]=Vector2.Dot(n,a);
        }
    }
    public void DrawRush()
    {
        if(!below || standing || arena.Run.Finished) return;
        float z=Body.transform.position.z;
        int first=arena.Run.LastFloor;
        int next=first;
        while(next<levels.Count && levels[next]<=z) next++;
        fallRush.Draw(speed,next-first,next>first?z-levels[next-1]:0);
    }
    public void ResetTracking() => previous=Body.position;
    void LateUpdate()
    {
        if(Time.timeScale==0) return;
        if(!below)
        {
            if(arena.Run.Finished || arena.Run.Floor==Expedition.FinalFloor) return;
            if(!arena.enabled || !pit.isActiveAndEnabled) { ResetTracking(); return; }
            Vector2 current=Body.position;
            Bounds bounds=Opening;
            float distance=Vector2.Distance(current,pit.ClosestPoint(current));
            float look=Mathf.SmoothStep(0,1,1-distance/lookDistance);
            Vector3 camera=arena.view.transform.position;
            Vector3 focus=bounds.center;
            focus.z=camera.z;
            arena.view.transform.position=Vector3.Lerp(camera,focus,look*.70f);
            Vector2 start=previous;
            previous=current;
            if(!Crossing(start,current,out Vector2 contact)) return;
            Enter(contact);
        }
        if(arena.Run.Finished && DungeonInput.ConfirmEnd)
        {
            ReturnToArena();
            arena.RestartRun();
            return;
        }
        if(arena.Run.Dead) return;
        if(CanEnter && DungeonInput.Use && arena.Run.EnterFloor(arena.Remaining))
        {
            ReturnToArena();
            arena.PrepareFloor();
            return;
        }
        Vector2 input=DungeonInput.Move;
        Advance(input,Time.deltaTime);
    }
    bool Crossing(Vector2 from,Vector2 to,out Vector2 contact)
    {
        // Clip the full movement segment against each face, including diagonals.
        contact=from;
        Vector2 delta=to-from;
        float enter=0,exit=1;
        for(int i=0;i<normals.Length;i++)
        {
            float remaining=limits[i]-radius-edgeMargin-Vector2.Dot(normals[i],from);
            float speed=Vector2.Dot(normals[i],delta);
            if(Mathf.Abs(speed)<.000001f)
            {
                if(remaining<0) return false;
                continue;
            }
            if(speed<0) enter=Mathf.Max(enter,remaining/speed);
            else exit=Mathf.Min(exit,remaining/speed);
            if(enter>exit) return false;
        }
        contact=from+delta*enter;
        return true;
    }
    void Enter(Vector2 point)
    {
        levels.Clear();
        levels.Add(bottom.transform.position.z);
        foreach(var ledge in ledges)
            if(ledge && ledge.transform.position.z>0 && ledge.transform.position.z<bottom.transform.position.z &&
               FloorAt(ledge.transform.position.z)==0) levels.Add(ledge.transform.position.z);
        levels.Sort();
        arena.Run.BeginShaft();
        arena.StopForFall();
        entryCamera=arena.view.transform.position;
        clubVisible=arena.club.gameObject.activeSelf;
        arena.club.gameObject.SetActive(false);
        arena.enabled=false;
        Body.simulated=false;
        Body.transform.position=point;
        standing=null;
        if(arena.Run.Floor>1)
            foreach(var ledge in ledges)
                if(ledge && FloorAt(ledge.transform.position.z)==arena.Run.Floor-1)
                {
                    standing=ledge;
                    Body.transform.position=ledge.bounds.center;
                    break;
                }
        speed=elapsed=0;
        below=true;
    }
    Vector2 Constrain(Vector2 pos)
    {
        for(int i=0;i<normals.Length;i++)
        {
            float overlap=Vector2.Dot(normals[i],pos)+radius+edgeMargin-limits[i];
            if(overlap>0) pos-=normals[i]*overlap;
        }
        return pos;
    }
    static bool OnTop(SpriteRenderer surface,Vector2 point)
    {
        Bounds b=surface.bounds;
        return surface.enabled && surface.gameObject.activeInHierarchy && point.x>=b.min.x && point.x<=b.max.x &&
               point.y>=b.min.y && point.y<=b.max.y;
    }
    void Advance(Vector2 input,float dt)
    {
        // Substep so a slow frame cannot skip the corner of a ledge.
        while(dt>0)
        {
            float h=Mathf.Min(dt,1f/90);
            dt-=h;
            elapsed+=h;
            Vector3 old=Body.transform.position;
            float rate=arena.walkSpeed*(standing?1:movementMultiplier);
            Vector2 pos=Constrain((Vector2)old+input.normalized*(rate*h));
            if(standing && !OnTop(standing,pos)) standing=null;
            float z=old.z;
            if(!standing)
            {
                float g=2*bottom.transform.position.z/(duration*duration);
                z+=speed*h+.5f*g*h*h;
                speed+=g*h;
                foreach(var ledge in ledges)
                {
                    if(!ledge) continue;
                    float level=ledge.transform.position.z;
                    if(level<=old.z || level>z) continue;
                    Vector2 crossing=Vector2.Lerp(old,pos,(level-old.z)/(z-old.z));
                    if(!OnTop(ledge,crossing)) continue;
                    standing=ledge;
                    z=level;
                }
                if(z>=bottom.transform.position.z) { standing=bottom; z=bottom.transform.position.z; }
                if(standing)
                {
                    speed=0;
                    arena.Run.Land(FloorAt(z));
                    arena.sounds.Land(arena.Run.Drop);
                    if(arena.Run.Dead) dt=0;
                }
            }
            Body.transform.position=new Vector3(pos.x,pos.y,z);
        }
        var cam=arena.view;
        Vector3 center=Opening.center;
        float half=Mathf.Max(Opening.extents.y,Opening.extents.x/Mathf.Max(.1f,cam.aspect))+.85f;
        center.z=Body.transform.position.z-half/Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f);
        cam.transform.position=Vector3.Lerp(entryCamera,center,Mathf.SmoothStep(0,1,elapsed/.65f));
    }
    void OnDisable() { if(below && arena && arena.player) ReturnToArena(); }
    void ReturnToArena()
    {
        below=false;
        standing=null;
        Body.transform.position=spawn;
        Body.simulated=true;
        Body.position=previous=spawn;
        Body.linearVelocity=Vector2.zero;
        arena.club.gameObject.SetActive(clubVisible);
        arena.enabled=true;
        arena.view.transform.position=(Vector3)spawn+Vector3.back*(arena.view.orthographicSize/Mathf.Tan(arena.view.fieldOfView*Mathf.Deg2Rad*.5f));
    }
}

