using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class ArenaEffects
{
    Sprite fluid,needle;
    float shake;
    readonly List<(SpriteRenderer art,Rigidbody2D owner,Vector2 velocity,float expiry)> shots=new();
    readonly RaycastHit2D[] contacts=new RaycastHit2D[24];
    public void Shake(float strength) => shake=Mathf.Max(shake,strength);
    public Vector3 CameraOffset()
    {
        shake=Mathf.MoveTowards(shake,0,Time.deltaTime*5);
        float t=Time.time*100;
        return new Vector3(Mathf.Sin(t),Mathf.Cos(t*1.37f),0)*(arena.shakeAmount*shake);
    }
    static Sprite Mask(bool dart)
    {
        const int n=32;
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        Color32[] pixels=new Color32[n*n];
        for(int y=0;y<n;y++) for(int x=0;x<n;x++)
        {
            float dx=x-15.5f,dy=y-15.5f;
            if(dart)
            {
                float edge=(31-x)*.16f;
                if(x<2 || Mathf.Abs(dy)>edge+.7f) continue;
                pixels[y*n+x]=Mathf.Abs(dy)>edge || x<6?new Color32(84,38,31,255):
                    dy>0?new Color32(255,249,171,255):new Color32(255,166,35,255);
            }
            else
            {
                float a=Mathf.Atan2(dy,dx);
                float d=Mathf.Sqrt(dx*dx+dy*dy);
                float edge=8+2*Mathf.Sin(5*a)+1.8f*Mathf.Cos(9*a)+1.2f*Mathf.Cos(13*a);
                if(d<=edge) pixels[y*n+x]=d<edge-2?Color.white:new Color(.63f,.63f,.63f,.9f);
                else if(d>12 && d<15 && Mathf.Sin(11*a)>.93f) pixels[y*n+x]=Color.white;
            }
        }
        tex.SetPixels32(pixels);tex.Apply(false,true);
        return Sprite.Create(tex,new Rect(0,0,n,n),Vector2.one*.5f,n,0,SpriteMeshType.FullRect);
    }
    public void Shoot(Rigidbody2D owner,Vector2 dir,float speed)
    {
        if(dir.sqrMagnitude<.01f) return;
        arena.sounds.Action("Sting",owner.position,.83f);
        var r=Renderer("Bee sting",transient,8);
        r.sprite=needle;
        r.transform.position=owner.position;
        r.transform.rotation=Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.right,dir));
        r.transform.localScale=Vector3.one*.77f;
        shots.Add((r,owner,dir*speed,Time.time+2));
    }
    void FixedUpdate()
    {
        for(int i=shots.Count-1;i>=0;i--)
        {
            var shot=shots[i];
            Vector2 p=shot.art.transform.position;
            Vector2 step=shot.velocity*Time.fixedDeltaTime;
            bool stop=!arena.enabled || arena.Run.Finished || Time.time>=shot.expiry;
            if(!stop)
            {
                int count=Physics2D.CircleCast(p,.095f,step.normalized,new ContactFilter2D{useTriggers=false},contacts,step.magnitude);
                for(int j=0;j<count;j++)
                {
                    var hit=contacts[j];
                    if(hit.rigidbody==shot.owner || hit.collider.GetComponent<ArenaBall>()) continue;
                    if(hit.rigidbody==arena.player) arena.Hurt(1);
                    Footfall(hit.point);
                    stop=true;
                    break;
                }
            }
            if(!stop) shot.art.transform.position=p+step;
            else { Destroy(shot.art.gameObject); shots.RemoveAt(i); }
        }
    }
    public void Footfall(Vector2 p) => StartCoroutine(Puff(p));
    IEnumerator Puff(Vector2 p)
    {
        var r=Renderer("Step dust",transient,1);
        r.sprite=dustNear;
        r.transform.position=p;
        r.transform.localScale=Vector3.one*.65f;
        yield return new WaitForSeconds(.065f);
        r.sprite=dustFar;
        r.transform.localScale=Vector3.one*.94f;
        r.color=new Color(1,1,1,.55f);
        yield return new WaitForSeconds(.09f);
        Destroy(r.gameObject);
    }
    public void Shatter(ArenaBall victim,Vector2 impulse)
    {
        Shake(.95f);
        var mark=Renderer("Ichor",transient,0);
        mark.sprite=fluid;
        mark.transform.position=victim.transform.position;
        mark.transform.rotation=Quaternion.Euler(0,0,Time.frameCount*137f);
        mark.transform.localScale=Vector3.one*(2.3f*victim.transform.lossyScale.x);
        mark.color=victim.IsBeast?new Color(.58f,.055f,.09f,.85f):victim.Species switch
        {
            ArenaBall.Kind.Mushroom=>new Color(.85f,.28f,.14f,.78f),
            ArenaBall.Kind.Bee=>new Color(.95f,.59f,.12f,.78f),
            ArenaBall.Kind.Spider=>new Color(.61f,.28f,.68f,.82f),
            _=>new Color(.48f,.66f,.16f,.76f)
        };
        int index=0;
        foreach(var source in victim.GetComponentsInChildren<Renderer>())
        {
            if(!source.enabled || source.name=="Impact Star" || source.name=="Section") continue;
            if(source is SpriteRenderer sr && sr.sprite)
            {
                // Split single-piece bodies into quadrants, preserving their atlas UVs.
                bool split=sr.name=="Creature body" && victim.Species!=ArenaBall.Kind.Cricket;
                int count=split?4:1;
                for(int j=0;j<count;j++)
                {
                    var piece=Renderer("Fragment",transient,7);
                    piece.sprite=sr.sprite;
                    piece.sharedMaterial=sr.sharedMaterial;
                    piece.flipX=sr.flipX;
                    Vector3 offset=Vector3.zero;
                    if(split)
                    {
                        string key=victim.Species==ArenaBall.Kind.Beetle?"Shell":victim.Species.ToString();
                        piece.sprite=CreatureArt.Slice(key,key+" part "+j,(j%2)*.5f,(j/2)*.5f,.5f,.5f);
                        PixelStyle.Apply(piece,11);
                        var size=sr.sprite.bounds.size;
                        offset=new Vector3((j%2-.5f)*size.x*.5f*(sr.flipX?-1:1),(j/2-.5f)*size.y*.5f,0);
                    }
                    Scatter(piece.transform,sr.transform,offset,index++,impulse);
                }
            }
            else if(source is MeshRenderer mesh && mesh.TryGetComponent<MeshFilter>(out var filter))
            {
                var part=new GameObject("Fragment");
                part.transform.SetParent(transient,false);
                part.AddComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
                var r=part.AddComponent<MeshRenderer>();
                r.sharedMaterial=mesh.sharedMaterial;
                r.sortingOrder=7;
                Scatter(part.transform,mesh.transform,Vector3.zero,index++,impulse);
            }
        }
    }
    void Scatter(Transform piece,Transform source,Vector3 offset,int index,Vector2 impulse)
    {
        piece.SetPositionAndRotation(source.TransformPoint(offset),source.rotation);
        piece.localScale=source.lossyScale;
        float angle=index*2.4f+Time.time;
        var scatter=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(.65f+index%4*.34f);
        StartCoroutine(Tumble(piece,scatter+Vector2.ClampMagnitude(impulse*.045f,.85f),index));
    }
    IEnumerator Tumble(Transform piece,Vector2 delta,int index)
    {
        Vector3 start=piece.position, size=piece.localScale;
        for(float t=0;t<1;t+=Time.deltaTime/.64f)
        {
            float h=4*t*(1-t);
            piece.position=start+(Vector3)delta*(t*(2-t))+new Vector3(0,.45f,-.65f)*h;
            piece.Rotate(0,0,Time.deltaTime*(index%2==0?440:-500));
            piece.localScale=size*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.65f,1,t)));
            yield return null;
        }
        Destroy(piece.gameObject);
    }
}
