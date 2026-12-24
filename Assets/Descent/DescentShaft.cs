using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class DescentRun
{
    const float BoreRadius=2.75f, BodyRadius=14f/32;
    Vector2 airVelocity;
    float roll,rollCooldown,shaftRadius;

    float Bottom=>title?camp.Depth:floors[index+1].Depth;
    float TimeToLand=>(Sqrt(fallSpeed*fallSpeed+2*fallGravity*Max(0,Bottom-depth))-fallSpeed)/fallGravity;
    void OnDestroy(){if(font)Destroy(font);}
    void StartFall(Transform entry){
        shaftRadius=BoreRadius*entry.lossyScale.x;
        practiceDrop=entry.name=="PracticeDrop";
        StopAttack();shaft=XY(entry);falling=true;fallSpeed=roll=rollCooldown=0;
        airVelocity=floorVelocity;

    }
    void Fall(Vector2 move,float dt,bool down){
        if(down&&rollCooldown<=0){roll=.36f;rollCooldown=.56f;}
        float tick=Min(dt,TimeToLand),before=depth;
        roll-=tick;rollCooldown-=tick;
        depth+=fallSpeed*tick+.5f*fallGravity*tick*tick;
        fallSpeed+=fallGravity*tick;
        airVelocity=(airVelocity+move*(570f/32*tick))*Exp(-2.8f*tick);
        pos+=airVelocity*tick;
        float limit=shaftRadius-BodyRadius;
        Vector2 offset=pos-shaft;
        if(offset.magnitude>limit){
            Vector2 normal=offset.normalized;
            pos=shaft+normal*limit;
            airVelocity-=normal*Max(0,Vector2.Dot(normal,airVelocity));
        }
        foreach(var rock in here.rocks)
            if(before<rock.position.z&&depth>=rock.position.z&&Vector2.Distance(pos,XY(rock))<29f/32+BodyRadius)Hurt(1);
        if(finished||depth<Bottom-.0001f)return;
        // Lower floors have a receiving platform at the same world XY as each hole.
        floorVelocity=airVelocity;Pulse(Vector2.down,roll>0?.085f:.175f);
        if(title){
            title=falling=false;
            depth=camp.Depth;fallSpeed=0;landLock=.25f;
            openingShaft.gameObject.SetActive(false);
            Say("왼쪽은 연습 · 오른쪽은 탐사");
            return;
        }
        Enter(index+1);
        if(index==0){invulnerable=.5f;return;}
        if(roll>0){invulnerable=.35f;Say("구르기 착지 · 피해 없음");}
        else if(fallSpeed>650f/32){invulnerable=0;Hurt(1);Say("착지 피해 1 · 바닥 직전에 K / X");}
    }
    // One breadth-first field per player cell, shared by every monster.
    const float Nav=.55f;
    Vector2 fieldOrigin=new(9999,9999);
    readonly Dictionary<Vector2Int,Vector2Int> route=new();
    readonly Queue<Vector2Int> queue=new();
    static readonly Vector2Int[] Steps={Vector2Int.left,Vector2Int.right,Vector2Int.up,Vector2Int.down};
    void Field(Vector2 goal){
        var start=Vector2Int.RoundToInt(goal/Nav);
        if((fieldOrigin-goal).sqrMagnitude<Nav*Nav*.75f)return;
        fieldOrigin=goal;route.Clear();queue.Clear();
        route[start]=start;queue.Enqueue(start);
        while(queue.Count>0){
            var c=queue.Dequeue();
            foreach(var step in Steps){
                var q=c+step;
                if(route.ContainsKey(q)||!here.Inside((Vector2)q*Nav,FoeClearance)
                    ||!here.Inside(((Vector2)c+(Vector2)q)*(.5f*Nav),FoeClearance))continue;
                route[q]=c;queue.Enqueue(q);
            }
        }
    }
    const float FoeClearance=.44f;
    bool CanTravel(Vector2 a,Vector2 b){
        int steps=Max(1,CeilToInt(Vector2.Distance(a,b)/.18f));
        for(int i=1;i<=steps;i++)
            if(!here.Inside(Vector2.Lerp(a,b,(float)i/steps),FoeClearance))return false;
        return true;
    }
    Vector2 Approach(Foe f,Vector2 delta){
        if(f.repath>0&&(f.waypoint-f.p).sqrMagnitude>.04f)return (f.waypoint-f.p).normalized;
        f.repath=.10f;
        if(CanTravel(f.p,pos)){
            // Sixteen approach bearings bias the curve, never a mandatory orbit.
            var direction=delta.normalized;
            if(delta.magnitude>3.6f){
                var side=Vector2.Perpendicular(direction);
                float offset=Vector2.Dot(f.bearing,side)*Mathf.Min(5f,delta.magnitude-3.6f);
                var aim=pos+side*offset;
                if(CanTravel(f.p,aim)){f.waypoint=aim;return (aim-f.p).normalized;}
            }
            f.waypoint=pos;return direction;
        }
        Field(pos);
        var cell=Vector2Int.RoundToInt(f.p/Nav);
        float best=float.PositiveInfinity;
        var entry=cell;
        for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
            var c=cell+new Vector2Int(x,y);
            if(!route.ContainsKey(c))continue;
            var point=(Vector2)c*Nav;
            float cost=(point-f.p).sqrMagnitude;
            if(cost>=best||!CanTravel(f.p,point))continue;
            entry=c;best=cost;
        }
        if(float.IsInfinity(best)){f.waypoint=f.p;return Vector2.zero;}
        f.waypoint=(Vector2)entry*Nav;
        for(int i=0;i<8&&route.TryGetValue(entry,out var next)&&entry!=next;i++){
            var point=(Vector2)next*Nav;
            if(!CanTravel(f.p,point))break;
            f.waypoint=point;entry=next;
        }
        return (f.waypoint-f.p).normalized;
    }

}
