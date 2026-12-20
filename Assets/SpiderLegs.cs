using UnityEngine;

// Visual rig only. Physics and rope targeting stay on the central rigidbody.
[DefaultExecutionOrder(30)]
public sealed class SpiderLegs : MonoBehaviour
{
    [Min(.1f)] public float segmentLength=.48f;
    [Min(.1f)] public float stance=.93f;
    [Min(.01f)] public float stepDistance=.32f, stepTime=.115f;
    [System.NonSerialized] public bool folded;
    sealed class Leg
    {
        public Transform upper,lower,foot;

        public Vector2 planted,from,to;
    }
    readonly Leg[] legs=new Leg[8];
    Rigidbody2D body;
    float heading,progress,fold;
    int group;
    bool reset,stepping;
    static Transform Joint(string label,Transform parent)
    {
        var t=new GameObject(label).transform;
        t.SetParent(parent,false);
        return t;
    }
    void Awake()
    {
        body=GetComponent<Rigidbody2D>();
        void Skin(Transform joint,string sprite)
        {
            var renderer=joint.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite=CreatureArt.Get(sprite);
            PixelStyle.Apply(renderer,13);
            renderer.sortingOrder=2;
        }
        for(int i=0;i<8;i++)
        {
            var root=Joint("Leg "+(i+1),transform);
            var leg=legs[i]=new Leg();
            leg.upper=Joint("Upper",root);
            leg.lower=Joint("Lower",root);
            leg.foot=Joint("Foot",root);
            Skin(leg.upper,"UpperLeg");
            Skin(leg.lower,"LowerLeg");
        }
    }
    void OnEnable()
    {
        reset=true;
        stepping=folded=false;
        progress=fold=0;
        group=0;
        foreach(var leg in legs) leg.upper.parent.gameObject.SetActive(true);
    }
    void OnDisable()
    {
        foreach(var leg in legs) if(leg!=null) leg.upper.parent.gameObject.SetActive(false);
    }
    Vector2 Radial(int i)
    {
        float a=(heading+(i<4?1:-1)*(34+(i%4)*37))*Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(a),Mathf.Sin(a));
    }
    static int Group(int i) => (i%2)^(i/4);
    static void Pose(Transform joint,Vector2 a,Vector2 b)
    {
        joint.position=(a+b)*.5f;
        joint.rotation=Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.up,b-a));
        float height=joint.GetComponent<SpriteRenderer>().sprite.bounds.size.y;
        joint.localScale=Vector3.one*((a-b).magnitude*1.16f/height);
    }
    void LateUpdate()
    {
        if(Time.timeScale==0) return;
        Vector2 center=transform.position;
        Vector2 velocity=body.linearVelocity;
        if(velocity.sqrMagnitude>.1f && !folded)
            heading=Mathf.MoveTowardsAngle(heading,Vector2.SignedAngle(Vector2.right,velocity),Time.deltaTime*240);
        fold=Mathf.MoveTowards(fold,folded?1:0,Time.deltaTime*9);
        bool start=false;
        for(int i=0;i<8;i++)
        {
            var leg=legs[i];
            Vector2 home=center+Radial(i)*stance;
            if(reset || folded) leg.planted=home;
            if(!stepping && Group(i)==group && Vector2.Distance(leg.planted,home)>stepDistance) start=true;
        }
        reset=false;
        if(folded) stepping=false;
        if(start)
        {
            stepping=true;
            progress=0;
            for(int i=0;i<8;i++)
            {
                if(Group(i)!=group) continue;
                var leg=legs[i];
                leg.from=leg.planted;
                leg.to=center+Radial(i)*stance+Vector2.ClampMagnitude(velocity*stepTime,.36f);
            }
        }
        if(stepping) progress=Mathf.Min(1,progress+Time.deltaTime/stepTime);
        for(int i=0;i<8;i++)
        {
            var leg=legs[i];
            Vector2 radial=Radial(i);
            if(stepping && Group(i)==group)
                leg.planted=Vector2.Lerp(leg.from,leg.to,Mathf.SmoothStep(0,1,progress))
                    -radial*(.12f*Mathf.Sin(progress*Mathf.PI));
            Vector2 hip=center+radial*.29f;
            Vector2 span=Vector2.Lerp(leg.planted,center+radial*.45f,fold)-hip;
            float length=segmentLength*(1-.47f*fold);
            span=Vector2.ClampMagnitude(span,2*length);
            Vector2 foot=hip+span;
            // Equal-length two-bone IK. Mirror the knee bend on the other flank.
            float bend=Mathf.Sqrt(Mathf.Max(0,length*length-span.sqrMagnitude*.25f));
            Vector2 axis=span.sqrMagnitude<.00001f?radial:span.normalized;
            Vector2 knee=hip+span*.5f+Vector2.Perpendicular(axis)*(i<4?bend:-bend);
            Pose(leg.upper,hip,knee);
            Pose(leg.lower,knee,foot);
            leg.foot.position=foot;
        }
        if(stepping && progress>=1) { stepping=false; group=1-group; }
    }
}
