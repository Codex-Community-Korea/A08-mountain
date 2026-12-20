using UnityEngine;
using Kind = ArenaBall.Kind;

public sealed partial class MergedDungeon
{
    public const int PackCapacity=24;
    sealed class Pack
    {
        public readonly int level;
        public readonly Vector2 center;
        public readonly (Kind kind,int hp)[] group,backup;
        public int start;
        public bool awake,reinforce;
        public float due;
        public Pack(int level,int x,int y,(Kind,int)[] group,(Kind,int)[] backup=null)
        {
            this.level=level;center=new Vector2(x,y);this.group=group;this.backup=backup;
        }
    }
    readonly Pack[] packs={
        new Pack(1,-6,0,new[]{(Kind.Fly,2),(Kind.Fly,2),(Kind.Fly,2)}),
        new Pack(1,56,0,new[]{(Kind.Mushroom,3),(Kind.Fly,2),(Kind.Fly,2)}),
        new Pack(2,0,0,new[]{(Kind.Fly,2),(Kind.Mushroom,3),(Kind.Cricket,2)}),
        new Pack(2,0,21,new[]{(Kind.Spider,3),(Kind.Mushroom,3),(Kind.Spider,3)}),
        new Pack(3,0,0,new[]{(Kind.Cricket,2),(Kind.Fly,2),(Kind.Cricket,2),(Kind.Mushroom,3)}),
        new Pack(3,-26,-21,new[]{(Kind.Spider,3),(Kind.Mushroom,3),(Kind.Spider,3),(Kind.Fly,2)}),
        new Pack(3,26,21,new[]{(Kind.Bee,2),(Kind.Fly,2),(Kind.Fly,2),(Kind.Fly,2)}),
        new Pack(4,4,0,new[]{(Kind.Beetle,5),(Kind.Fly,2),(Kind.Cricket,2),(Kind.Mushroom,3)}),
        new Pack(4,0,21,new[]{(Kind.Bee,2),(Kind.Spider,3),(Kind.Spider,3),(Kind.Fly,2)}),
        new Pack(4,26,-21,new[]{(Kind.Mushroom,3),(Kind.Cricket,2),(Kind.Fly,2),(Kind.Fly,2)}),
        new Pack(5,0,0,new[]{(Kind.Spider,4),(Kind.Fly,2),(Kind.Cricket,2),(Kind.Mushroom,3),(Kind.Spider,3)}),
        new Pack(5,0,21,new[]{(Kind.Cricket,2),(Kind.Bee,2),(Kind.Spider,3),(Kind.Fly,2),(Kind.Fly,2)}),
        new Pack(5,-56,0,new[]{(Kind.Spider,3),(Kind.Mushroom,3),(Kind.Fly,2),(Kind.Fly,2),(Kind.Cricket,2)}),
        new Pack(6,0,0,new[]{(Kind.Bee,3),(Kind.Beetle,5),(Kind.Cricket,2),(Kind.Mushroom,3),(Kind.Spider,3)}),
        new Pack(6,26,-21,new[]{(Kind.Spider,4),(Kind.Mushroom,3),(Kind.Spider,3),(Kind.Fly,2),(Kind.Fly,2)}),
        new Pack(6,-26,21,new[]{(Kind.Bee,2),(Kind.Cricket,2),(Kind.Fly,2),(Kind.Fly,2),(Kind.Cricket,2)}),
        new Pack(6,-56,0,new[]{(Kind.Fly,2),(Kind.Fly,2),(Kind.Cricket,2),(Kind.Mushroom,3),(Kind.Spider,3)}),
        new Pack(7,-4,0,new[]{(Kind.Spider,4),(Kind.Beetle,5),(Kind.Fly,2),(Kind.Mushroom,3),(Kind.Spider,3)}),
        new Pack(7,-26,21,new[]{(Kind.Bee,2),(Kind.Mushroom,3),(Kind.Fly,2),(Kind.Fly,2),(Kind.Fly,2)}),
        new Pack(7,0,-21,new[]{(Kind.Bee,3),(Kind.Cricket,2),(Kind.Fly,2),(Kind.Cricket,2),(Kind.Mushroom,3)}),
        new Pack(7,26,21,new[]{(Kind.Spider,3),(Kind.Fly,2),(Kind.Mushroom,3),(Kind.Spider,3),(Kind.Fly,2)}),
        new Pack(8,0,0,new[]{(Kind.Beetle,6),(Kind.Fly,2),(Kind.Cricket,2),(Kind.Mushroom,3),(Kind.Spider,3),(Kind.Fly,2)}),
        new Pack(8,0,21,new[]{(Kind.Spider,4),(Kind.Bee,2),(Kind.Spider,3),(Kind.Fly,2),(Kind.Fly,2),(Kind.Fly,2)}),
        new Pack(8,56,0,new[]{(Kind.Beetle,5),(Kind.Mushroom,3),(Kind.Cricket,2),(Kind.Fly,2),(Kind.Cricket,2),(Kind.Mushroom,3)},new[]{(Kind.Fly,2),(Kind.Bee,3)}),
        new Pack(9,0,0,new[]{(Kind.Beetle,6),(Kind.Spider,4),(Kind.Cricket,2),(Kind.Mushroom,3),(Kind.Spider,3),(Kind.Fly,2)}),
        new Pack(9,-26,-21,new[]{(Kind.Cricket,2),(Kind.Mushroom,3),(Kind.Spider,3),(Kind.Fly,2),(Kind.Fly,2),(Kind.Fly,2)}),
        new Pack(9,26,21,new[]{(Kind.Bee,3),(Kind.Spider,3),(Kind.Fly,2),(Kind.Fly,2),(Kind.Cricket,2),(Kind.Mushroom,3)}),
        new Pack(9,56,0,new[]{(Kind.Beetle,5),(Kind.Bee,2),(Kind.Fly,2),(Kind.Mushroom,3),(Kind.Spider,3),(Kind.Fly,2)},new[]{(Kind.Spider,4),(Kind.Fly,2)}),
    };
    readonly Vector2[] lastGround=new Vector2[PackCapacity];
    void ResetRooms(){ClearWeb();ClearSlime();}
    static int CombatHp(int hp)=>Mathf.CeilToInt(hp*1.5f);

    void PlacePacks()
    {
        int slot=0;
        foreach(var pack in packs)
        {
            if(pack.level!=floor)continue;
            pack.start=slot;
            pack.awake=false;
            pack.reinforce=pack.backup!=null && Random.value<.25f;
            pack.due=0;
            SpawnPack(pack,pack.group,true);
            slot+=pack.group.Length;
        }
    }

    void SpawnPack(Pack pack,(Kind kind,int hp)[] units,bool resting)
    {
        for(int i=0;i<units.Length;i++)
        {
            int slot=pack.start+i;
            var unit=units[i];
            var actor=arena.Targets[slot];
            Vector2 point=pack.center;
            for(int j=0;j<32;j++)
            {
                float angle=(i*360f/units.Length+floor*27+j*137.5f)*Mathf.Deg2Rad;
                float radius=1.65f+.22f*(j%9);
                var p=pack.center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;
                if(!Ground(p) || !Fits(p) || Vector2.Distance(p,Pos)<3.5f)continue;
                bool free=true;
                for(int t=pack.start;t<slot;t++)if(Vector2.Distance(lastGround[t],p)<1.4f)free=false;
                foreach(Transform post in arena.pillars)
                    if(post.gameObject.activeSelf && Vector2.Distance(post.position,p)<1.4f)free=false;
                if(free){point=p;break;}
            }
            lastGround[slot]=point;
            actor.transform.position=point;
            actor.SpawnAt(point,false,unit.kind);
            actor.maxHp=CombatHp(unit.hp);
            actor.Resting=resting;
        }
    }

    void TickRooms()
    {
        foreach(var pack in packs)
        {
            if(pack.level!=floor || (pack.awake && !pack.reinforce))continue;
            bool alive=false;
            bool wake=Vector2.Distance(pack.center,Pos)<7.5f;
            for(int i=0;i<pack.group.Length;i++)
            {
                var actor=arena.Targets[pack.start+i];
                alive|=actor.isActiveAndEnabled;
                wake|=!actor.isActiveAndEnabled || actor.damageTaken>0;
            }
            if(!pack.awake && wake)
            {
                pack.awake=true;
                for(int i=0;i<pack.group.Length;i++)arena.Targets[pack.start+i].Resting=false;
            }
            if(alive || !pack.reinforce)continue;
            if(pack.due==0)pack.due=Time.time+2;
            if(Time.time<pack.due)continue;
            pack.reinforce=false;
            SpawnPack(pack,pack.backup,false);
        }
    }

    void KeepOnFloor()
    {
        for(int i=0;i<arena.Targets.Length;i++)
        {
            var actor=arena.Targets[i];
            if(!actor.isActiveAndEnabled)continue;
            var body=actor.GetComponent<Rigidbody2D>();
            if(Ground(body.position))lastGround[i]=body.position;
            else if(InOpening(body.position))
                actor.FallIntoShaft((ShaftOrigin(floor)-body.position).normalized);
            else
            {
                Vector2 prev=lastGround[i],p=body.position;
                bool blockX=!Ground(new Vector2(p.x,prev.y));
                bool blockY=!Ground(new Vector2(prev.x,p.y));
                var normal=new Vector2(blockX?prev.x-p.x:0,blockY?prev.y-p.y:0);
                body.position=prev;
                actor.Rebound(normal.sqrMagnitude>0?normal.normalized:(prev-p).normalized);
            }
        }
    }
}
