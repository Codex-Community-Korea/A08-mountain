using UnityEngine;
using Kind = ArenaBall.Kind;

public sealed partial class MergedDungeon
{
    Transform rushGate;
    void UpdateGate()
    {
        if(!rushGate && floor==Goal)
        {
            rushGate=new GameObject("Rush | Barricade").transform;
            rushGate.SetParent(layers[Goal],false);
            rushGate.localPosition=Vector3.right*16;
            for(int i=-3;i<=3;i++)
            {
                var post=new GameObject("Barricade").AddComponent<SpriteRenderer>();
                post.transform.SetParent(rushGate,false);
                post.transform.localPosition=Vector3.up*(i*1.2f);
                DungeonArt.Fit(post,"WoodRod",1.9f);
                post.transform.localRotation=Quaternion.Euler(0,0,45);
                post.sortingOrder=2;
            }
        }
        if(rushGate)rushGate.gameObject.SetActive(floor==Goal && rushWave<=Rush.Length);
    }
    int rushWave;
    float rushAt;
    static readonly (Kind kind,int hp,int x,int y)[][] Rush =
    {
        new[]{(Kind.Fly,2,-5,10),(Kind.Fly,2,5,10),(Kind.Mushroom,3,12,1)},
        new[]{(Kind.Spider,3,-2,-10),(Kind.Bee,2,10,7),(Kind.Cricket,2,10,-7)},
        new[]{(Kind.Beetle,5,13,0),(Kind.Spider,4,-12,1),(Kind.Fly,2,0,10),(Kind.Fly,2,0,-10)}
    };

    void TickRush()
    {
        if(rushWave>Rush.Length || arena.Remaining>0)return;
        if(rushWave==Rush.Length)
        {
            rushWave++;
            Hint("동쪽 통로가 열렸다");
            return;
        }
        if(rushAt==0)
        {
            if(rushWave==0 && Pos.x < -13)return;
            rushAt=Time.time+(rushWave==0?1.5f:2.5f);
            Hint($"러시  {rushWave+1} / 3");
            return;
        }
        if(Time.time<rushAt)return;
        var group=Rush[rushWave++];
        rushAt=0;
        for(int i=0;i<group.Length;i++)
        {
            var unit=group[i];
            var ball=arena.Targets[i];
            ball.transform.position=new Vector3(unit.x,unit.y,0);
            ball.SpawnAt(new Vector2(unit.x,unit.y),false,unit.kind);
            ball.maxHp=CombatHp(unit.hp);
        }
    }

    void FixedUpdate()
    {
        if(!arena || finished || falling || training || floor==0 || OnShelf)return;
        if(floor<Goal){KeepOnFloor();return;}
        if(rushWave==0 || rushWave>Rush.Length)return;
        foreach(var ball in arena.Targets)
        {
            if(!ball.isActiveAndEnabled)continue;
            var body=ball.GetComponent<Rigidbody2D>();
            var p=body.position;
            // The hall uses painted tiles, without physical perimeter colliders.
            Vector2 normalized=new(p.x/16,p.y/12);
            if(normalized.sqrMagnitude<=1 && Ground(p))continue;
            normalized=Vector2.ClampMagnitude(normalized,.96f);
            var q=new Vector2(normalized.x*16,normalized.y*12);
            while(!Ground(q) && q.sqrMagnitude>1)q*=.9f;
            body.position=q;
            ball.Rebound((q-p).normalized);
        }
    }
}

