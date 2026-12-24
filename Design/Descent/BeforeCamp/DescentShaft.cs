using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class DescentRun
{
    const float BoreRadius=2.75f, BodyRadius=14f/32;
    Vector2 airVelocity;
    float roll,rollCooldown;

    float Bottom=>floors[index+1].Depth;
    float TimeToLand=>(Sqrt(fallSpeed*fallSpeed+2*fallGravity*Max(0,Bottom-depth))-fallSpeed)/fallGravity;
    void OnDestroy(){if(font)Destroy(font);}
    void StartFall(Transform entry){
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
        float limit=BoreRadius-BodyRadius;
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
        Enter(index+1);
        if(roll>0){invulnerable=.35f;Say("구르기 착지 · 피해 없음");}
        else if(fallSpeed>650f/32){invulnerable=0;Hurt(1);Say("착지 피해 1 · 바닥 직전에 J / A");}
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
                if(route.ContainsKey(q)||!here.Inside((Vector2)q*Nav,.38f))continue;
                route[q]=c;queue.Enqueue(q);
            }
        }
    }
    Vector2 Chase(Foe f){
        Field(pos);
        var cell=Vector2Int.RoundToInt(f.p/Nav);
        return route.TryGetValue(cell,out var next)?((Vector2)next*Nav-f.p).normalized:(pos-f.p).normalized;
    }
}
