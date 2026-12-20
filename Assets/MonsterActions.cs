using UnityEngine;

public partial class ArenaBall
{
    public enum Kind { Fly, Spider, Cricket, Beetle, Mushroom, Bee }
    public Kind Species { get; private set; }
    [Header("Cricket")]
    [Range(0,1)] public float dodgeChance=.7f;
    [Min(.1f)] public float dodgeDistance=2.5f;
    [Header("Beetle")]
    [Min(.1f)] public float chargeDelay=1, chargeSpeed=15, stunDuration=1.5f;
    [Range(.5f,1)] public float shellSpacing=.74f;
    [Range(.5f,2)] public float hornReach=1.45f;
    [Header("Bee")]
    [Min(.3f)] public float hoverTime=1.1f;
    [Min(.1f)] public float dartTime=.32f;
    [Min(.1f)] public float dartSpeed=11, stingSpeed=10;
    [Header("Mushroom")]
    [Min(.1f)] public float burstRadius=3.5f;
    float dodgeUntil, dodgeReady, stunUntil;
    bool tethered;
    Vector2 dodgeDir;
    SpriteRenderer proxy, marker;
    SpiderLegs legs;
    SpriteRenderer farWing;
    Vector3 restScale;
    public bool Charging => Species==Kind.Beetle && Time.time<dashUntil;
    public bool Stunned => Time.time<stunUntil;
    bool Braced => Species==Kind.Spider && Warning && !tethered;
    float KnockbackFactor => Stunned?2:Braced?.3f:Species==Kind.Mushroom?.45f:1;
    float ChaseSpeed => boss?2.5f:Species switch
    {
        Kind.Mushroom=>.55f, Kind.Spider=>2.7f, Kind.Bee=>3.1f, Kind.Cricket=>2.15f, Kind.Beetle=>1.8f,
        _=>1.45f+.25f*arena.Run.Floor
    };
    public static Kind FloorKind(int floor,int index)
    {
        if(floor==1) return index==0?Kind.Fly:Kind.Mushroom;
        if(floor==2) return index switch {0 or 4=>Kind.Spider,1=>Kind.Cricket,2=>Kind.Mushroom,3=>Kind.Bee,_=>Kind.Fly};
        if(floor==3) return index switch {0 or 3=>Kind.Beetle,1 or 5=>Kind.Spider,2=>Kind.Mushroom,4=>Kind.Cricket,6=>Kind.Bee,_=>Kind.Fly};
        return index switch {1=>Kind.Spider,2=>Kind.Cricket,_=>Kind.Fly};
    }
    SpriteRenderer Part(string label,int order)
    {
        var r=new GameObject(label).AddComponent<SpriteRenderer>();
        r.transform.SetParent(transform,false);

        r.sortingOrder=order;
        return r;
    }
    void SetupSpecies(Kind kind)
    {
        Species=kind;
        dodgeUntil=dodgeReady=stunUntil=0;
        tethered=false;
        bool fly=kind==Kind.Fly;
        if(TryGetComponent<FlyWings>(out var wings))
        {
            wings.enabled=fly;
            wings.torso.enabled=wings.leftWing.enabled=wings.rightWing.enabled=fly;
        }
        else art.enabled=fly;
        if(legs) legs.enabled=false;
        if(proxy) proxy.enabled=!fly;
        if(marker) marker.enabled=false;
        if(farWing) farWing.enabled=false;
        ResetParts();
        if(fly) return;
        if(!proxy)
        {
            proxy=Part("Creature body",3);
            marker=Part("Facing",4);
        }
        string key=kind==Kind.Beetle?"Shell":kind.ToString();
        CreatureArt.Set(proxy,key,kind switch
        {
            Kind.Beetle=>.83f, Kind.Spider=>1.17f, Kind.Cricket=>.96f, Kind.Bee=>1.35f, _=>1.12f
        });
        restScale=proxy.transform.localScale;
        proxy.transform.localRotation=Quaternion.identity;
        proxy.transform.localPosition=Vector3.zero;
        proxy.flipX=false;
        proxy.color=marker.color=Color.white;
        marker.enabled=kind==Kind.Beetle || kind==Kind.Bee;
        marker.flipX=false;
        if(kind==Kind.Cricket || kind==Kind.Beetle) BuildParts();
        if(kind==Kind.Beetle)
        {
            marker.name="Left mandible";
            marker.sortingOrder=4;
            CreatureArt.Set(marker,"Left jaw",1.12f);
        }
        if(kind==Kind.Bee)
        {
            if(!farWing) farWing=Part("Far wing",1);
            farWing.enabled=true;
            marker.name="Near wing";
            marker.sortingOrder=2;
            CreatureArt.Set(marker,"Wing",.7f);
            CreatureArt.Set(farWing,"Wing",.58f);
        }
        if(kind==Kind.Spider)
        {
            if(!legs) legs=gameObject.AddComponent<SpiderLegs>();
            legs.enabled=true;
        }
    }
    void UpdateProxy()
    {
        if(Species==Kind.Fly) { PulseFly(); return; }
        Vector2 dir=Charging || (Warning && Species==Kind.Beetle)?aim:(arena.player.position-body.position).normalized;
        proxy.color=Stunned?Color.gray:Warning || flash>0?art.color:Color.white;
        proxy.transform.localScale=Vector3.Scale(restScale,PulseScale)*(Warning?.9f:1);
        // Step poses on a low-frequency clock, leaving steering and IK continuous.
        float clock=Time.time+transform.GetSiblingIndex()*.17f;
        bool raised=Mathf.Repeat(clock*(Species==Kind.Mushroom?2:4),1)<.5f;
        if(Species==Kind.Mushroom || Species==Kind.Cricket)
        {
            bool jump=Species==Kind.Cricket && (Time.time<dodgeUntil || Time.time<dashUntil);
            float lift=jump?.19f:raised?.0625f:0;
            float squash=raised?1:Species==Kind.Mushroom?.83f:.9f;
            proxy.transform.localScale=Vector3.Scale(proxy.transform.localScale,new Vector3(1+(1-squash)*.55f,squash,1));
            proxy.transform.localPosition=Vector3.up*(lift-(1-squash)*.5f);
            proxy.transform.localRotation=Quaternion.Euler(0,0,(dir.x>0?1:-1)*(jump?15:raised?4:-3));
        }
        if(Species==Kind.Beetle || Species==Kind.Spider)
        {
            var rot=Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.up,dir));
            proxy.transform.localRotation=rot;
            if(Species==Kind.Spider) proxy.transform.localPosition=dir*(raised?.045f:-.025f);
            if(Species==Kind.Beetle)
            {
                proxy.transform.localPosition=-dir*.21f;
                PoseTrain(dir,rot);
            }
        }
        else proxy.flipX=dir.x>0;
        if(Species==Kind.Cricket) PoseCricket();
        if(Species==Kind.Bee)
        {
            float beat=Mathf.Repeat(clock*8,1)<.5f?1:-1;
            float side=proxy.flipX?-1:1;
            float bob=raised?.0625f:0;
            proxy.transform.localPosition=Vector3.up*bob;
            void Flap(SpriteRenderer wing,float angle,float len)
            {
                wing.flipX=proxy.flipX;
                var rot=Quaternion.Euler(0,0,side*angle);
                wing.transform.localRotation=rot;
                wing.transform.localPosition=new Vector3(.18f*side,bob+.03f,0)+rot*new Vector3(.1f*side,len,0);
            }
            Flap(marker,-31+beat*34,.3f);
            Flap(farWing,16+beat*23,.26f);
        }
        if(legs) legs.folded=Time.time<staggerUntil;
    }
    readonly RaycastHit2D[] obstacles=new RaycastHit2D[8];
    float Clearance(Vector2 direction)
    {
        int n=body.Cast(direction,obstacles,dodgeDistance);
        float result=dodgeDistance;
        for(int i=0;i<n;i++)
            if(!obstacles[i].collider.isTrigger) result=Mathf.Min(result,obstacles[i].distance);
        return result;
    }
    public bool TryDodge(Vector2 direction)
    {
        if(Species!=Kind.Cricket || tethered || Time.time<staggerUntil || Time.time<dodgeReady) return false;
        dodgeReady=Time.time+.6f;
        if(Random.value>=dodgeChance) return false;
        Vector2 side=Vector2.Perpendicular(direction.normalized);
        float left=Clearance(side), right=Clearance(-side);
        if(Mathf.Max(left,right)<.8f) return false;
        dodgeDir=left==right?(Random.value<.5f?side:-side):left>right?side:-side;
        arena.sounds.Attack(this,false);
        dodgeUntil=Time.time+.16f;
        dodgeReady=dodgeUntil+.6f;
        windupUntil=0;
        nextAttack=dodgeUntil;
        return true;
    }
    bool SpecialMove(Vector2 delta)
    {
        if(Species==Kind.Bee) { BeeMove(delta); return true; }
        if(Species==Kind.Cricket)
        {
            if(Time.time<dodgeUntil) { body.linearVelocity=dodgeDir*(dodgeDistance/.16f); return true; }
            if(dodgeUntil>0)
            {
                dodgeUntil=0;
                aim=delta.normalized;
                dashUntil=Time.time+.18f;
                nextAttack=Time.time+1;
            }
            if(Time.time<dashUntil)
            {
                body.linearVelocity=aim*9;
                if(delta.magnitude<1.15f) arena.Hurt(1);
                return true;
            }
        }
        if(Species!=Kind.Beetle) return false;
        if(Charging)
        {
            body.linearVelocity=aim*chargeSpeed;
            ScissorAttack(delta);
            return true;
        }
        if(windupUntil>0)
        {
            body.linearVelocity=Vector2.zero;
            if(windupUntil-Time.time>.2f) aim=delta.normalized;
            if(!Warning)
            {
                windupUntil=0;
                dashUntil=Time.time+.9f;
                clampAt=0;
                ScissorAttack(delta);
                nextAttack=dashUntil+1.2f;
            }
            return true;
        }
        if(Time.time<nextAttack || delta.magnitude>8) return false;
        aim=delta.normalized;
        arena.sounds.Attack(this,false);
        windupUntil=Time.time+chargeDelay;
        body.linearVelocity=Vector2.zero;
        return true;
    }
    void StunBeetle()
    {
        dashUntil=0;
        clampAt=0;
        stunUntil=staggerUntil=Time.time+stunDuration;
        nextAttack=stunUntil+.5f;
        body.linearVelocity=Vector2.zero;
        arena.Impact(this);
    }
    void Burst()
    {
        foreach(var b in arena.Targets)
        {
            if(b==this || !b.isActiveAndEnabled) continue;
            Vector2 offset=b.body.position-body.position;
            if(offset.magnitude<=burstRadius) b.Hit(offset.normalized*16,0);
        }
        Vector2 away=arena.player.position-body.position;
        if(away.magnitude<=burstRadius) arena.player.linearVelocity=away.normalized*16;
    }
}
