using UnityEngine;
[DefaultExecutionOrder(10)]
public partial class ArenaBall : MonoBehaviour
{
    public RopeArena arena;
    public float damageTaken;
    [Min(1)] public int maxHp=2;
    public Expedition.Item byproduct=Expedition.Item.Byproduct;
    bool launched;
    Vector2 beforeContact;
    Coroutine descent;
    [System.NonSerialized] public float chargedUntil;
    // A beetle can start its charge while already touching a wall.
    void OnCollisionStay2D(Collision2D collision)
    {
        if(Charging && arena.enabled && !arena.Run.Finished && IsChargeWall(collision)) StunBeetle();
    }
    bool IsChargeWall(Collision2D collision)
    {
        if(collision.rigidbody && collision.rigidbody.bodyType!=RigidbodyType2D.Static) return false;
        for(int i=0;i<collision.contactCount;i++)
            if(Vector2.Dot(collision.GetContact(i).normal,aim)<-.1f) return true;
        return false;
    }
    void OnCollisionEnter2D(Collision2D collision)
    {
        if(!arena || !arena.enabled || arena.Run.Finished || collision.contactCount==0) return;
        if(collision.rigidbody==arena.player)
        {
            if(Charging) ScissorAttack(arena.player.position-body.position);
            return;
        }
        var other=collision.gameObject.GetComponent<ArenaBall>();
        if(Charging && !other && IsChargeWall(collision)) { StunBeetle(); return; }
        var contact=collision.GetContact(0);
        if(other)
        {
            // Each body handles only its own velocity. Never pass launch state along a crowd.
            var normal=contact.normal;
            if(!launched)
            {
                float outward=Vector2.Dot(body.linearVelocity,normal);
                float limit=Mathf.Max(0,Vector2.Dot(beforeContact,normal))+1.2f;
                if(outward>limit)body.linearVelocity-=normal*(outward-limit);
                return;
            }
            if(Vector2.Dot(beforeContact,normal)>-arena.minImpactSpeed)return;
            body.linearVelocity=Vector2.ClampMagnitude(Vector2.Reflect(beforeContact,normal)*.76f,arena.maxBounceSpeed);
            arena.Impact(this);
            if(chargedUntil>Time.time)arena.Effects.Discharge(this);
            return;
        }
        if(!launched)return;
        float speed=-Vector2.Dot(beforeContact,contact.normal);
        if(speed<arena.minImpactSpeed)return;
        body.linearVelocity=Vector2.ClampMagnitude(Vector2.Reflect(beforeContact,contact.normal)+contact.normal*speed*(arena.bounceBoost-1),arena.maxBounceSpeed);
        arena.Impact(this);
        if(chargedUntil>Time.time) arena.Effects.Discharge(this);
    }
    SpriteRenderer star;
    float starTime;
    public void ShowStar()
    {
        if(!arena.impactSprite) return;
        if(!star)
        {
            star=new GameObject("Impact Star").AddComponent<SpriteRenderer>();
            star.transform.SetParent(transform,false);
            star.sortingLayerID=art.sortingLayerID;
            star.sortingOrder=art.sortingOrder-1;
        }
        star.sprite=arena.impactSprite;
        star.color=arena.starColor;
        star.transform.localScale=Vector3.one*arena.starSize;
        starTime=arena.effectLifetime;
        star.enabled=true;
    }
    public void Rebound(Vector2 normal)
    {
        var v=body.linearVelocity;
        if(!launched || v.sqrMagnitude<9 || Vector2.Dot(v,normal)>=0)
        {
            body.linearVelocity=Vector2.zero;
            return;
        }
        body.linearVelocity=Vector2.ClampMagnitude(Vector2.Reflect(v,normal)*.94f,arena.maxBounceSpeed);
        arena.Impact(this);
    }
    Rigidbody2D body;
    Vector2 spawn;
    float flash;
    SpriteRenderer art;
    Color tint;
    Vector3 normalScale;
    int normalHp;
    bool boss;
    NestBeast beast;
    public string BossPattern=>IsBeast?beast.Pattern:"";
    public bool IsBeast=>boss && beast && beast.isActiveAndEnabled;
    float staggerUntil, nextAttack, windupUntil, dashUntil;
    Vector2 aim;
    public bool Warning => IsBeast?beast.Winding:windupUntil>Time.time || (Species==Kind.Bee && beePhase==BeePhase.Aim);
    void Awake()=>EnsureInitialized();
    void EnsureInitialized()
    {
        if(body)return;
        body=GetComponent<Rigidbody2D>();
        // Keep normal monster contacts inelastic. Player strikes reflect explicitly.
        body.sharedMaterial=null;
        GetComponent<CircleCollider2D>().sharedMaterial=null;
        spawn=body.position;
        art=GetComponent<SpriteRenderer>();
        tint=art.color;
        normalScale=transform.localScale;
        normalHp=maxHp;
    }
    public void SpawnAt(Vector2 point,bool isBoss,Kind kind=Kind.Fly)
    {
        if(beast)beast.enabled=false;
        ResetBall();
        boss=isBoss;
        body.position=point;
        SetupSpecies(isBoss?Kind.Fly:kind);
        byproduct=Species switch
        {
            Kind.Spider=>Expedition.Item.Silk,
            Kind.Mushroom=>Expedition.Item.Mushroom,
            Kind.Bee or Kind.Beetle=>Expedition.Item.Spine,
            _=>Expedition.Item.Byproduct
        };
        maxHp=boss?12:Species==Kind.Beetle?5:Species==Kind.Spider || Species==Kind.Mushroom?3:normalHp;
        transform.localScale=normalScale*(boss?1.8f:1f);
        windupUntil=dashUntil=staggerUntil=0;
        nextAttack=Time.time+1.2f;
        if(isBoss && arena.Dungeon)
        {
            maxHp=36;
            art.enabled=false;
            if(wingRig)
            {
                wingRig.enabled=false;
                wingRig.torso.enabled=wingRig.leftWing.enabled=wingRig.rightWing.enabled=false;
            }
            if(!beast)beast=gameObject.AddComponent<NestBeast>();
            beast.Wake(this);
        }
    }
    public bool Resting {get;set;}
    void FixedUpdate()
    {
        StepMonster();
        beforeContact=body.linearVelocity;
    }
    void StepMonster()
    {
        if(Resting){body.linearVelocity=Vector2.zero;return;}
        if(!arena.enabled || arena.Run.Finished) { body.linearVelocity=Vector2.zero; return; }
        if(IsBeast){beast.Step();return;}
        tethered=false;
        if((Species!=Kind.Fly || arena.Dungeon && launched) && Time.time<staggerUntil) return;
        if(arena.Dungeon && Time.time>=staggerUntil)launched=false;
        if(arena.TryFleeVelocity(body,out var escape))
        {
            tethered=true;
            if(Species==Kind.Bee) RestBee();
            windupUntil=dashUntil=dodgeUntil=0;
            nextAttack=Time.time+.45f;
            body.linearVelocity=Species==Kind.Mushroom?escape*.15f:escape;
            return;
        }
        if(Time.time<staggerUntil) return;
        Vector2 delta=arena.player.position-body.position;
        if(SpecialMove(delta)) return;
        float range=boss?1.65f:1.12f;
        if(windupUntil>0)
        {
            body.linearVelocity=Vector2.zero;
            if(Warning) return;
            windupUntil=0;
            if(boss) dashUntil=Time.time+.4f;
            else if(delta.magnitude<=range+.25f)
            {
                arena.Hurt(1);
                if(Species==Kind.Spider && arena.Dungeon)arena.Dungeon.SpillSilk(arena.player.position);
            }
            nextAttack=Time.time+(boss?2.3f:1.4f);
        }
        if(Time.time<dashUntil)
        {
            body.linearVelocity=aim*16;
            if(delta.magnitude<=range) arena.Hurt(2);
            return;
        }
        if(Species!=Kind.Beetle && Time.time>=nextAttack && delta.magnitude<=(boss?7f:range))
        {
            aim=delta.normalized;
            arena.sounds.Attack(this,boss);
            windupUntil=Time.time+(boss?.72f:.38f);
            body.linearVelocity=Vector2.zero;
            return;
        }
        Vector2 dir=delta.normalized;
        if(Species==Kind.Cricket && delta.magnitude>1.7f && delta.magnitude<6)
            dir=(dir+Vector2.Perpendicular(dir)*Mathf.Sin(Time.time*2.8f)*.8f).normalized;
        if(Species==Kind.Spider)
        {
            int n=body.Cast(dir,obstacles,1.1f);
            for(int i=0;i<n;i++)
            {
                var h=obstacles[i];
                if(h.collider.isTrigger || h.rigidbody || Vector2.Dot(dir,h.normal)>-.1f) continue;
                var tangent=Vector2.Perpendicular(h.normal);
                dir=tangent*Mathf.Sign(Vector2.Dot(tangent,dir));
                break;
            }
        }
        // Steer around the circular posts instead of pushing into them.
        foreach(Transform post in arena.pillars)
        {
            Vector2 offset=(Vector2)post.position-body.position;
            float along=Vector2.Dot(offset,dir);
            if(along<=0 || along>2.2f || along>=delta.magnitude) continue;
            var side=Vector2.Perpendicular(dir);
            float lateral=Vector2.Dot(offset,side);
            if(Mathf.Abs(lateral)<(boss?1.7f:1.3f))
                dir=(dir-side*Mathf.Sign(lateral)*1.8f).normalized;
        }
        Vector2 chase=delta.magnitude<range*.9f ? Vector2.zero :
            dir*ChaseSpeed*(arena.Dungeon?1.4f:1);
        body.linearVelocity=Vector2.MoveTowards(body.linearVelocity,chase,28f*Time.fixedDeltaTime);
    }
    public void Hit(Vector2 velocity,float damage,bool directStrike=false)
    {
        if(!isActiveAndEnabled) return;
        if(damage>0 && damageTaken+damage<maxHp) arena.sounds.Action("Impact",body.position,.87f);
        Pulse();
        if(Species==Kind.Bee) RestBee();
        if(Charging)
        {
            damageTaken+=damage;
            if(damageTaken<maxHp) { flash=.1f; return; }
        }
        else damageTaken+=damage;
        launched=directStrike && !boss;
        if(damageTaken>=maxHp)
        {
            arena.sounds.Death(this,boss);
            arena.Effects.Shatter(this,velocity);
            if(Species==Kind.Mushroom) Burst();
            if(boss) { arena.Run.DefeatBoss(); arena.StopForFall(); }
            else arena.GetComponent<ArenaLoot>().Drop(body.position,byproduct);
            gameObject.SetActive(false);
            return;
        }
        float factor=boss?.24f:KnockbackFactor;
        if(!boss)
        {
            windupUntil=dashUntil=0;
            dodgeUntil=0;
            staggerUntil=Mathf.Max(staggerUntil,Time.time+(arena.Dungeon?.75f:.45f));
        }
        Resting=false;
        body.linearVelocity=Vector2.ClampMagnitude(velocity*factor,arena.maxBounceSpeed);
        beforeContact=body.linearVelocity;
        art.color=new Color(1f,.48f,.42f,1f);
        flash=.1f;
    }
    void Update()
    {
        if(star && star.enabled)
        {
            starTime-=Time.deltaTime;
            float t=Mathf.Clamp01(starTime/arena.effectLifetime);
            Color c=arena.starColor;
            c.a*=Mathf.Min(1,t*2);
            star.color=c;
            star.enabled=t>0;
        }
        if(body.linearVelocity.sqrMagnitude<.04f) launched=false;
        flash=Mathf.Max(0,flash-Time.deltaTime);
        art.color=Warning?new Color(1,.25f,.12f):flash>0?new Color(1,.48f,.42f):tint;
        if(!IsBeast)UpdateProxy();
    }
    public void FallIntoShaft(Vector2 inward)
    {
        if(!isActiveAndEnabled || boss)return;
        var start=body.position;
        body.linearVelocity=Vector2.zero;
        body.simulated=false;
        launched=false;
        chargedUntil=0;
        if(star)star.enabled=false;
        enabled=false;
        descent=StartCoroutine(Sink(start,inward));
    }
    System.Collections.IEnumerator Sink(Vector2 start,Vector2 inward)
    {
        Vector3 scale=transform.localScale;
        for(float t=0;t<1;t+=Time.deltaTime/.55f)
        {
            transform.position=(Vector3)(start+inward*(1.2f*t))+Vector3.forward*(6*t*t);
            transform.localScale=scale*(1-t*t);
            yield return null;
        }
        descent=null;
        gameObject.SetActive(false);
    }
    public void ResetBall()
    {
        // Inactive scene enemies and their clones can spawn before Unity calls Awake.
        EnsureInitialized();
        if(descent!=null){StopCoroutine(descent);descent=null;}
        enabled=true;
        body.simulated=true;
        transform.localScale=normalScale;
        transform.position=new Vector3(spawn.x,spawn.y,0);
        beforeContact=Vector2.zero;
        Resting=false;
        gameObject.SetActive(true);
        flash=0;
        if(star) star.enabled=false;
        body.position=spawn;
        body.linearVelocity=Vector2.zero;
        chargedUntil=0; launched=false; damageTaken=0;
        art.color=tint;
    }
}

