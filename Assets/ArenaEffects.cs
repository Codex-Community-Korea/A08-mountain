using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(200)]
public sealed partial class ArenaEffects : MonoBehaviour
{
    RopeArena arena;
    TemporaryFall shaft;
    Transform transient;
    Sprite disk;
    readonly List<(Transform actor,SpriteRenderer shadow)> shadows=new();
    Sprite dustNear,dustFar,smoke;
    static Sprite SmokeSprite()
    {
        const int n=16;
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
        var pixels=new Color32[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            var p=new Vector2(x,y);
            float d=Mathf.Min(Vector2.Distance(p,new Vector2(5,7))-4,
                Vector2.Distance(p,new Vector2(10,6))-4);
            d=Mathf.Min(d,Vector2.Distance(p,new Vector2(8,10))-4);
            if(d>0)continue;
            pixels[y*n+x]=y<5 || (d>-.9f && x>8)?new Color32(107,77,73,255):
                y>=10 && x<10?new Color32(240,209,157,255):new Color32(184,142,111,255);
        }
        tex.SetPixels32(pixels);tex.Apply(false,true);
        return Sprite.Create(tex,new Rect(0,0,n,n),Vector2.one*.5f,n,0,SpriteMeshType.FullRect);
    }
    public void LaunchSmoke(Vector2 origin)
    {
        if(!smoke)smoke=SmokeSprite();
        StartCoroutine(Spread(origin+Vector2.down*.32f));
    }
    IEnumerator Spread(Vector2 origin)
    {
        var puffs=new SpriteRenderer[9];
        for(int i=0;i<puffs.Length;i++)
        {
            var r=puffs[i]=Renderer("Launch smoke",transient,1);
            r.sprite=smoke;
            r.flipX=i%2==0;
        }
        for(float age=0;age<.39f;age+=Time.deltaTime)
        {
            float t=age/.39f;
            float spread=1-(1-t)*(1-t);
            for(int i=0;i<puffs.Length;i++)
            {
                var r=puffs[i];
                float a=i*Mathf.PI*2/puffs.Length;
                Vector2 dir=new(Mathf.Cos(a),Mathf.Sin(a)*.75f);
                r.transform.position=origin+dir*(.35f+spread*(1.1f+i%3*.23f))+Vector2.up*(t*.32f);
                r.transform.localScale=Vector3.one*((.48f+.24f*(i%3))*(1+.45f*spread));
                r.color=new Color(1,1,1,.92f*(1-Mathf.SmoothStep(0,1,t)));
            }
            yield return null;
        }
        foreach(var puff in puffs)Destroy(puff.gameObject);
    }
    // Two sparse 16px particle masks, shared by every puff and impact.
    static Sprite Dust(bool spread)
    {
        const int size=16;
        var tex=new Texture2D(size,size,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        var pixels=new Color32[size*size];
        var random=new System.Random(73);
        for(int i=0;i<16;i++)
        {
            float angle=i*2.4f;
            float radius=(.35f+.65f*(float)random.NextDouble())*(spread?7:4);
            int x=7+Mathf.RoundToInt(Mathf.Cos(angle)*radius);
            int y=7+Mathf.RoundToInt(Mathf.Sin(angle)*radius*.8f);
            int width=spread?1+i%2:2+i%2;
            Color32 tint=i%3==0?new Color32(158,143,124,185):new Color32(204,188,163,205);
            for(int v=0;v<width;v++) for(int u=0;u<width;u++) pixels[(y+v)*size+x+u]=tint;
        }
        tex.SetPixels32(pixels);
        tex.Apply(false,true);
        return Sprite.Create(tex,new Rect(0,0,size,size),Vector2.one*.5f,size,0,SpriteMeshType.FullRect);
    }
    void OnDestroy()
    {
        foreach(var s in new[]{dustNear,dustFar,fluid,needle,smoke})
            if(s) { Destroy(s.texture); Destroy(s); }
    }
    float nextRock;
    bool busy;
    void Awake()
    {
        fluid=Mask(false);
        needle=Mask(true);
        dustNear=Dust(false);
        dustFar=Dust(true);
        arena=GetComponent<RopeArena>();
        shaft=GetComponent<TemporaryFall>();
        transient=new GameObject("Combat VFX").transform;
        transient.SetParent(transform,false);
        disk=arena.pillars.GetChild(0).GetComponent<SpriteRenderer>().sprite;
        void Track(Transform actor) => shadows.Add((actor,Shadow(transform)));
        Track(arena.player.transform);
        foreach(var b in arena.Targets) Track(b.transform);
    }
    public void ResetFloor()
    {
        StopAllCoroutines();
        shots.Clear();
        shake=0;
        foreach(Transform child in transient) Destroy(child.gameObject);
        busy=false;
        nextRock=Time.time+arena.rockInterval;
    }
    public void Strike(ArenaBall target,Vector2 velocity,float damage)
    {
        bool electric=arena.Run.Equipped==Expedition.Item.Battery;
        if(electric) Connect(arena.player.transform,target.transform);
        target.Hit(velocity,damage,true);
        if(electric && !Discharge(target) && target.isActiveAndEnabled)
            target.chargedUntil=Time.time+1.5f;
    }
    public bool Discharge(ArenaBall source)
    {
        source.chargedUntil=0;
        var seen=new HashSet<ArenaBall>{source};
        for(int i=0;i<arena.hops && !arena.Run.Finished;i++)
        {
            Vector2 origin=source.transform.position;
            float best=arena.chainRadius*arena.chainRadius;
            ArenaBall next=null;
            foreach(var b in arena.Targets)
            {
                if(!b.isActiveAndEnabled || seen.Contains(b)) continue;
                float d=((Vector2)b.transform.position-origin).sqrMagnitude;
                if(d>best) continue;
                best=d;
                next=b;
            }
            if(!next) break;
            seen.Add(next);
            Connect(source.transform,next.transform);
            next.Hit(((Vector2)next.transform.position-origin).normalized*5,arena.shockDamage);
            source=next;
        }
        return seen.Count>1;
    }
    void Connect(Transform a,Transform b)
    {
        StartCoroutine(Bolt(a,b));
    }
    LineRenderer Line(Transform root,float width,Color tint,int order)
    {
        var line=new GameObject("Lightning").AddComponent<LineRenderer>();
        line.transform.SetParent(root,false);
        line.sharedMaterial=arena.rope.GetComponent<SpriteRenderer>().sharedMaterial;
        line.sortingOrder=order;
        line.widthMultiplier=width;
        line.startColor=line.endColor=tint;
        return line;
    }
    IEnumerator Bolt(Transform start,Transform end)
    {
        var root=new GameObject("Chain").transform;
        root.SetParent(transient,false);
        var glow=Line(root,arena.boltWidth*3,new Color(.1f,.65f,1,.58f),25);
        var core=Line(root,arena.boltWidth,Color.white,26);
        var forks=new LineRenderer[arena.branches];
        for(int i=0;i<forks.Length;i++) forks[i]=Line(root,arena.boltWidth*.55f,Color.cyan,25);
        var rng=new System.Random(root.GetHashCode());
        float Noise() => (float)rng.NextDouble()*2-1;
        for(int frame=0;frame<6;frame++)
        {
            Vector3 a=start.position,d=end.position-a;
            Vector3 side=Vector3.Cross(Vector3.forward,d.normalized);
            int n=Mathf.Clamp(Mathf.CeilToInt(d.magnitude*5),4,80);
            core.positionCount=glow.positionCount=n+1;
            for(int i=0;i<=n;i++)
            {
                Vector3 p=a+d*(i/(float)n);
                if(i>0 && i<n) p+=side*Noise()*Mathf.Min(.19f,d.magnitude*.12f);
                core.SetPosition(i,p);
                glow.SetPosition(i,p);
            }
            foreach(var fork in forks)
            {
                var p=core.GetPosition(rng.Next(1,n));
                var v=side*Noise()*.55f+d.normalized*.35f;
                fork.positionCount=3;
                fork.SetPosition(0,p);
                fork.SetPosition(1,p+v*.5f+side*Noise()*.13f);
                fork.SetPosition(2,p+v);
            }
            yield return new WaitForSeconds(.032f);
        }
        Destroy(root.gameObject);
    }
    SpriteRenderer Renderer(string label,Transform parent,int order)
    {
        var r=new GameObject(label).AddComponent<SpriteRenderer>();
        r.transform.SetParent(parent,false);
        r.sortingOrder=order;
        return r;
    }
    SpriteRenderer Shadow(Transform parent)
    {
        var s=Renderer("Ground shadow",parent,0);
        s.sprite=disk;
        s.color=new Color(0,0,0,.55f);
        return s;
    }
    static void Project(SpriteRenderer s,Vector3 ground,float height,float width,int order)
    {
        float scale=width/(1+Mathf.Max(0,height-2)*.14f)/s.sprite.bounds.size.x;
        s.transform.position=ground;
        s.transform.localScale=new Vector3(scale,scale*.58f,1);
        s.sortingOrder=order;
    }
    void LateUpdate()
    {
        bool below=shaft && shaft.InShaft;
        foreach(var (actor,s) in shadows)
        {
            bool player=actor==arena.player.transform;
            s.enabled=actor.gameObject.activeInHierarchy && (!below || player);
            if(!s.enabled) continue;
            Vector3 p=actor.position;
            float z=0;
            int order=0;
            if(below)
            {
                var surface=shaft.bottom;
                foreach(var ledge in shaft.ledges)
                {
                    if(!ledge || !ledge.enabled || !ledge.gameObject.activeInHierarchy) continue;
                    float depth=ledge.transform.position.z;
                    if(depth>=p.z && depth<surface.transform.position.z &&
                       ledge.bounds.Contains(new Vector3(p.x,p.y,ledge.bounds.center.z))) surface=ledge;
                }
                z=surface.transform.position.z;
                order=surface.sortingOrder+1;
            }
            Project(s,new Vector3(p.x,p.y-.24f,z),z-p.z,actor.lossyScale.x*1.05f,order);
        }
        if(!arena.enabled)
        {
            if(busy || transient.childCount>0) ResetFloor();
            return;
        }
        if(arena.Run.Finished) return;
        if(arena.Remaining>0 && !busy && arena.rockInterval>0 && Time.time>=nextRock && Time.timeScale>0 &&
           !(shaft && shaft.pit && shaft.pit.OverlapPoint(arena.player.position)))
            StartCoroutine(Rockfall(arena.player.position));
    }
    IEnumerator Rockfall(Vector2 target)
    {
        busy=true;
        var shadow=Shadow(transient);
        var rock=Renderer("Falling rock",transient,18);
        DungeonArt.Fit(rock,"Rock",2.1f);
        rock.enabled=false;
        var cam=arena.view;
        float height=Mathf.Min(9,-cam.transform.position.z*.65f);
        Project(shadow,target,height,2.4f,1);
        float side=cam.WorldToViewportPoint(target).x<.5f?.93f:.07f;
        const int count=10;
        var smoke=new SpriteRenderer[count];
        for(int i=0;i<count;i++) smoke[i]=Renderer("Smoke",transient,16);
        for(float t=0;t<1;t+=Time.deltaTime/arena.warningTime)
        {
            float near=cam.nearClipPlane+1.25f;
            Vector3 from=cam.ViewportToWorldPoint(new Vector3(side,.83f,near));
            for(int i=0;i<count;i++)
            {
                float u=Mathf.Clamp01((t-.045f*i)/.55f);
                var r=smoke[i];
                r.transform.position=Vector3.Lerp(from,target,u)+Vector3.up*(Mathf.Sin(i*3.8f)*u*.24f);
                r.sprite=u<.65f?dustNear:dustFar;
                r.flipX=i%2==0;
                r.transform.localScale=Vector3.one*Mathf.Lerp(.18f,1.8f,u);
                r.color=new Color(1,1,1,.85f*Mathf.Sin(u*Mathf.PI));
            }
            yield return null;
        }
        foreach(var r in smoke) Destroy(r.gameObject);
        rock.enabled=true;
        for(float t=0;t<1;t+=Time.deltaTime/.85f)
        {
            float h=height*(1-t*t);
            rock.transform.position=(Vector3)target+Vector3.back*h;
            Project(shadow,target,h,2.4f,1);
            yield return null;
        }
        Destroy(shadow.gameObject);
        rock.transform.position=target;
        Shake(1);
        if(Vector2.Distance(target,arena.player.position)<=1.3f) arena.Hurt(2);
        foreach(var b in arena.Targets)
        {
            if(!b.isActiveAndEnabled || arena.Run.Finished) continue;
            Vector2 delta=(Vector2)b.transform.position-target;
            if(delta.magnitude<=1.3f) b.Hit(delta.normalized*10,2);
        }
        rock.sprite=dustNear;
        rock.transform.localScale=Vector3.one*3.3f;
        yield return new WaitForSeconds(.1f);
        rock.sprite=dustFar;
        rock.transform.localScale=Vector3.one*3.7f;
        yield return new WaitForSeconds(.18f);
        Destroy(rock.gameObject);
        busy=false;
        nextRock=Time.time+arena.rockInterval;
    }
}
