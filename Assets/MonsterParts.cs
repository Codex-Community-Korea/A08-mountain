using UnityEngine;

public partial class ArenaBall
{
    SpriteRenderer rightJaw, largeHead;
    readonly SpriteRenderer[] train=new SpriteRenderer[3];
    readonly Vector2[] centers=new Vector2[3];
    readonly RaycastHit2D[] sightHits=new RaycastHit2D[16];
    float clampAt, pulseEnd;
    enum BeePhase { Rest, Aim, Dart }
    BeePhase beePhase;
    float phaseEnd;
    Vector2 beeDir;
    int beeSide;
    public void Pulse() => pulseEnd=Time.time+.18f;
    Vector3 PulseScale
    {
        get
        {
            float t=Mathf.Clamp01((pulseEnd-Time.time)/.18f);
            float p=t*Mathf.Cos((1-t)*7)*arena.squash;
            return new Vector3(1+p,1-p,1);
        }
    }
    FlyWings wingRig;
    Vector3 flyBase;
    void PulseFly()
    {
        if(wingRig) wingRig.torso.transform.localScale=Vector3.Scale(flyBase,PulseScale);
    }
    void ResetParts()
    {
        pulseEnd=clampAt=0;
        if(!wingRig && TryGetComponent(out wingRig)) flyBase=wingRig.torso.transform.localScale;
        PulseFly();
        if(rightJaw) rightJaw.enabled=false;
        if(largeHead) largeHead.enabled=false;
        foreach(var segment in train) if(segment) segment.enabled=false;
        beeSide=transform.GetSiblingIndex()%2==0?1:-1;
        RestBee();
    }
    void BuildParts()
    {
        if(Species==Kind.Cricket)
        {
            CreatureArt.Slice("Cricket","Cricket head",0,.13f,.34f,.87f);
            CreatureArt.Slice("Cricket","Cricket thorax",.29f,0,.71f,.81f);
            proxy.sprite=CreatureArt.Get("Cricket thorax");
            PixelStyle.Apply(proxy,19);
            if(!largeHead) largeHead=Part("Cricket head",4);
            largeHead.enabled=true;
            CreatureArt.Set(largeHead,"Cricket head",1.08f);
            return;
        }
        CreatureArt.Slice("Mandibles","Left jaw",0,0,.5f,1);
        CreatureArt.Slice("Mandibles","Right jaw",.5f,0,.5f,1);
        if(!rightJaw) rightJaw=Part("Right mandible",4);
        CreatureArt.Set(rightJaw,"Right jaw",1.12f);
        rightJaw.enabled=true;
        Vector2 back=(body.position-arena.player.position).normalized;
        if(back==Vector2.zero) back=Vector2.down;
        for(int i=0;i<train.Length;i++)
        {
            if(!train[i]) train[i]=Part("Shell "+(i+2),2);
            var r=train[i];
            r.enabled=true;
            CreatureArt.Set(r,"Shell",.83f-i*.055f);
            centers[i]=body.position+back*(shellSpacing*(1+i)+.21f);
            r.transform.position=centers[i];
        }
    }
    void PoseCricket()
    {
        float side=proxy.flipX?1:-1;
        var t=proxy.transform;
        largeHead.flipX=proxy.flipX;
        largeHead.color=proxy.color;
        largeHead.transform.localRotation=t.localRotation;
        t.localPosition+=t.localRotation*new Vector3(-side*.16f,0,0);
        largeHead.transform.localPosition=t.localPosition+t.localRotation*new Vector3(side*.57f,.07f,0);
        largeHead.transform.localScale=t.localScale*1.31f;
    }
    void PoseTrain(Vector2 dir,Quaternion rot)
    {
        // Each link follows its predecessor at a fixed distance, even on tight turns.
        if(dir.sqrMagnitude<.1f) dir=Vector2.up;
        Vector2 lead=body.position-dir*.21f;
        Vector2 tangent=dir;
        for(int i=0;i<train.Length;i++)
        {
            var r=train[i];
            Vector2 forward=(lead-centers[i]).normalized;
            float bend=Mathf.Clamp(Vector2.SignedAngle(tangent,forward),-37f,37f);
            forward=Quaternion.Euler(0,0,bend)*tangent;
            tangent=forward;
            centers[i]=lead-forward*shellSpacing;
            r.transform.position=centers[i];
            r.transform.rotation=Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.up,forward));
            float light=1f-.075f*(i+1);
            r.color=proxy.color*new Color(light,light,light,1);
            lead=centers[i];
        }
        float closed=clampAt>0?Mathf.Clamp01((Time.time-clampAt)/.075f):0;
        float open=Charging?Mathf.Lerp(23,-24,closed):Warning?20:5;
        void Jaw(SpriteRenderer r,float side)
        {
            Quaternion turn=Quaternion.Euler(0,0,-side*open);
            Vector3 hinge=new Vector3(side*.15f,Charging?.17f:.04f,0);
            r.transform.localPosition=rot*(hinge+turn*new Vector3(side*.09f,.42f,0));
            r.transform.localRotation=rot*turn;
            r.color=proxy.color;
        }
        Jaw(marker,-1);
        Jaw(rightJaw,1);
    }
    public bool SwingContact(Vector2 origin,Vector2 axis,float from,float to,float reach,out Vector2 delta)
    {
        if(IsBeast)
        {
            for(int part=0;part<=3;part++)
            {
                delta=Vector2.Lerp(body.position,beast.Snout,part/3f)-origin;
                float a=Vector2.SignedAngle(axis,delta);
                if(delta.magnitude<=reach+.76f && a>=from-10 && a<=to+10)return true;
            }
        }
        for(int i=-1;i<(Species==Kind.Beetle?train.Length:0);i++)
        {
            delta=(i<0?body.position:centers[i])-origin;
            float angle=Vector2.SignedAngle(axis,delta);
            if(delta.magnitude<=reach+(i<0?.5f:.42f) && angle>=from-10 && angle<=to+10) return true;
        }
        delta=default;
        return false;
    }
    bool Blocked(Vector2 direction,float distance)
    {
        int count=Physics2D.Raycast(body.position,direction,new ContactFilter2D{useTriggers=false},sightHits,distance);
        for(int i=0;i<count;i++)
        {
            var rb=sightHits[i].rigidbody;
            if(!rb || rb.bodyType==RigidbodyType2D.Static) return true;
        }
        return false;
    }
    void ScissorAttack(Vector2 delta)
    {
        if(clampAt>0) return;
        float along=Vector2.Dot(delta,aim);
        if(along<0 || along>hornReach || Mathf.Abs(Vector2.Dot(delta,Vector2.Perpendicular(aim)))>.7f) return;
        if(Blocked(delta.normalized,delta.magnitude)) return;
        clampAt=Time.time;
        arena.sounds.Action("Snap",body.position);
        arena.Hurt(2);
    }
    void RestBee()
    {
        beePhase=BeePhase.Rest;
        phaseEnd=Time.time+hoverTime;
    }
    void BeeMove(Vector2 delta)
    {
        body.linearVelocity=Vector2.zero;
        if(beePhase==BeePhase.Dart)
        {
            if(Time.time>=phaseEnd) RestBee();
            else body.linearVelocity=beeDir*dartSpeed;
            return;
        }
        if(beePhase==BeePhase.Rest)
        {
            if(phaseEnd-Time.time>.32f) return;
            aim=delta.normalized;
            beePhase=BeePhase.Aim;
            arena.sounds.Attack(this,false);
        }
        if(Time.time<phaseEnd) return;
        if(delta.magnitude<14 && !Blocked(aim,Mathf.Min(1,delta.magnitude)))
            arena.Effects.Shoot(body,aim,stingSpeed);
        float advance=Mathf.Clamp((delta.magnitude-5)*.4f,-1,1.6f);
        Vector2 side=Vector2.Perpendicular(delta.normalized)*beeSide;
        beeSide=-beeSide;
        beeDir=(side+advance*delta.normalized).normalized;
        if(Blocked(beeDir,dartSpeed*dartTime)) beeDir=(-side+advance*delta.normalized).normalized;
        phaseEnd=Time.time+dartTime;
        beePhase=BeePhase.Dart;
    }
}
