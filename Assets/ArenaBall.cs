using UnityEngine;
public class ArenaBall : MonoBehaviour
{
    public RopeArena arena;
    public float damageTaken;
    [Min(1)] public int maxHp=2;
    public Expedition.Item byproduct=Expedition.Item.Byproduct;
    bool launched;
    void OnCollisionEnter2D(Collision2D collision)
    {
        if(!arena || collision.contactCount==0 || collision.rigidbody==arena.player) return;
        var other=collision.gameObject.GetComponent<ArenaBall>();
        // Resolve a pair only once, regardless of callback order.
        if(other && transform.GetSiblingIndex()>other.transform.GetSiblingIndex()) return;
        if(!launched && !(other && other.launched)) return;
        var contact=collision.GetContact(0);
        float speed=Mathf.Abs(Vector2.Dot(collision.relativeVelocity,contact.normal));
        if(speed<arena.minImpactSpeed) return;
        float extra=speed*(arena.bounceBoost-1)*(other?.5f:1f);
        ArenaBall receiver=other && launched && (!other.launched || other.body.linearVelocity.sqrMagnitude>body.linearVelocity.sqrMagnitude) ? other : this;
        Boost(contact.normal*extra);
        if(other) other.Boost(-contact.normal*extra);
        arena.Impact(receiver);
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
    void Boost(Vector2 extra)
    {
        launched=true;
        body.linearVelocity=Vector2.ClampMagnitude(body.linearVelocity+extra,arena.maxBounceSpeed);
    }
    Rigidbody2D body;
    Vector2 spawn;
    float flash;
    SpriteRenderer art;
    Color tint;
    void Awake()
    {
        body=GetComponent<Rigidbody2D>();
        spawn=body.position;
        art=GetComponent<SpriteRenderer>();
        tint=art.color;
    }
    public void Hit(Vector2 velocity,float damage)
    {
        if(!gameObject.activeSelf) return;
        launched=true; damageTaken+=damage;
        if(damageTaken>=maxHp)
        {
            arena.GetComponent<ArenaLoot>().Drop(body.position,byproduct);
            gameObject.SetActive(false);
            return;
        }
        body.linearVelocity=velocity;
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
        if(flash>0 && (flash-=Time.deltaTime)<=0) art.color=tint;
    }
    public void ResetBall()
    {
        gameObject.SetActive(true);
        flash=0;
        if(star) star.enabled=false;
        body.position=spawn;
        body.linearVelocity=Vector2.zero;
        launched=false; damageTaken=0;
        art.color=tint;
    }
}

