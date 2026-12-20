using UnityEngine;

public sealed partial class MergedDungeon
{
    const int BreakHits=4;
    public bool InWeb {get;private set;}
    Sprite silkSprite;
    Transform webRoot;
    readonly SpriteRenderer[] strands=new SpriteRenderer[3];
    readonly Transform[] climbers=new Transform[2];
    readonly SpriteRenderer[] bodies=new SpriteRenderer[2];
    readonly SpiderLegs[] legs=new SpiderLegs[2];
    readonly SpriteRenderer[][] skins=new SpriteRenderer[2][];
    readonly Vector3[] released=new Vector3[2];
    Vector2 anchorA,anchorB,snag;
    float webTime,biteAt,twitch;
    int webHits;
    float webDepth;

    // Pixel lattice with two load-bearing cords, loose loops and dangling ends.
    static Sprite Weave()
    {
        const int w=192,h=48;
        var tex=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        var px=new Color32[w*h];
        void Dot(int x,int y,byte alpha)
        {
            if(x>=0 && x<w && y>=0 && y<h)px[y*w+x]=new Color32(202,199,218,alpha);
        }
        for(int x=0;x<w;x++)
        {
            float t=x/(w-1f),bow=4*t*(1-t);
            int top=39-Mathf.RoundToInt(6*bow);
            int bottom=top-3-Mathf.RoundToInt(12*bow);
            int tooth=x%24;
            int arc=tooth*(24-tooth)/24;
            Dot(x,top,234);Dot(x,top+1,115);Dot(x,bottom-arc,210);
            Dot(x,top-arc,155);
            Dot(x,Mathf.RoundToInt(Mathf.Lerp(top,bottom,Mathf.PingPong(x/12f,1))),150);
            if(tooth==0 || tooth==1)
                for(int y=bottom-(tooth==0?6+x/24%3*4:0);y<=top;y++)Dot(x,y,173);
        }
        tex.SetPixels32(px);tex.Apply(false,true);
        return Sprite.Create(tex,new Rect(0,0,w,h),new Vector2(.5f,.65f),32,0,SpriteMeshType.FullRect);
    }

    void ClearWeb()
    {
        if(webRoot){webRoot.gameObject.SetActive(false);Destroy(webRoot.gameObject);}
        webRoot=null;
        InWeb=false;
        webHits=0;webTime=twitch=0;
    }

    void BuildWeb()
    {
        if(!falling || training || (target!=3 && target!=6 && target!=9))return;
        webDepth=(target-.5f)*Height;
        Vector2 axis=new Vector2(1,target==6?-.45f:.45f).normalized;
        anchorA=hole-axis*Radius;
        anchorB=hole+axis*Radius;
        webRoot=new GameObject("Shaft | Silk bridge").transform;
        webRoot.SetParent(transform,false);
        if(!silkSprite)silkSprite=Weave();
        for(int i=0;i<3;i++)
        {
            var r=strands[i]=new GameObject(i==0?"Web span":"Trailing silk").AddComponent<SpriteRenderer>();
            r.transform.SetParent(webRoot,false);
            r.sprite=silkSprite;
            r.sortingOrder=i==0?2:1;
        }
        Span(0,anchorA,anchorB,1,1);
        for(int i=0;i<2;i++)
        {
            var t=climbers[i]=new GameObject("Climbing spider").transform;
            t.SetParent(webRoot,false);
            t.gameObject.SetActive(false);
            t.gameObject.AddComponent<Rigidbody2D>().simulated=false;
            var body=bodies[i]=new GameObject("Spider").AddComponent<SpriteRenderer>();
            body.transform.SetParent(t,false);
            CreatureArt.Set(body,"Spider",.92f);
            body.sortingOrder=4;
            legs[i]=t.gameObject.AddComponent<SpiderLegs>();
            legs[i].stance=.77f;
            legs[i].segmentLength=.4f;
            skins[i]=t.GetComponentsInChildren<SpriteRenderer>(true);
        }
        webRoot.position=Vector3.forward*(webDepth-depth);
    }

    void Span(int i,Vector3 a,Vector3 b,float width,float alpha)
    {
        var r=strands[i];
        r.transform.position=(a+b)*.5f;
        r.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg);
        r.transform.localScale=new Vector3(((Vector2)(b-a)).magnitude/6,width,1);
        r.color=new Color(1,1,1,alpha);
    }

    public void TearWeb()
    {
        if(!InWeb)return;
        webHits++;
        twitch=.18f;
        arena.sounds.Action("Impact",Pos,.6f);
        if(webHits<BreakHits)return;
        InWeb=false;
        webTime=0;
        for(int i=0;i<2;i++)
        {
            released[i]=climbers[i].position;
            legs[i].folded=true;
        }
        strands[0].enabled=false;
        arena.sounds.Action("BoneBreak",Pos,.8f);
    }

    void TickWeb(float dt)
    {
        if(!webRoot)return;
        webTime+=dt;
        if(webHits==BreakHits)
        {
            float t=Mathf.Clamp01(webTime/.75f);
            for(int i=0;i<2;i++)
            {
                var p=released[i]+new Vector3((i==0?-1:1)*t,-4*t*t,14*t*t);
                climbers[i].position=p;
                climbers[i].localScale=Vector3.one*(1-t);
                legs[i].segmentLength=.4f*(1-t);
                foreach(var part in skins[i])part.color=Color.Lerp(Color.white,Color.clear,t);
                Span(i+1,i==0?anchorA:anchorB,p,.45f,1-t);
            }
            if(t>=1)ClearWeb();
            return;
        }
        var axis=anchorB-anchorA;
        if(!InWeb)
        {
            float distance=webDepth-depth;
            webRoot.position=Vector3.forward*distance;
            if(distance<-.4f){ClearWeb();return;}
            float f=Mathf.Clamp01(Vector2.Dot(Pos-anchorA,axis)/axis.sqrMagnitude);
            var closest=anchorA+axis*f;
            for(int i=0;i<2;i++)
            {
                Vector2 from=Vector2.Lerp(anchorA,anchorB,i==0?.3f:.7f);
                Vector3 startPoint=(Vector3)from+Vector3.forward*distance;
                Span(i+1,startPoint,startPoint+new Vector3(.15f*Mathf.Sin(webTime*2+i),-2.1f,1.2f),.48f,.78f);
            }
            if(distance>0)return;
            if(Vector2.Distance(closest,Pos)>1.05f){ClearWeb();return;}
            depth=webDepth;speed=0;webRoot.position=Vector3.zero;
            InWeb=true;
            snag=Pos;
            arena.sounds.Action("Spider",snag);
            webTime=0;biteAt=2.1f;
            foreach(var t in climbers)t.gameObject.SetActive(true);
        }
        twitch=Mathf.Max(0,twitch-dt);
        float shake=twitch*Mathf.Sin(webTime*78);
        Span(0,anchorA,anchorB,1-webHits*.19f+shake,1-.14f*webHits);
        for(int i=0;i<2;i++)
        {
            float side=i==0?-1:1;
            Vector3 end=snag+new Vector2(.72f*side,.18f);
            var start=end+new Vector3(side*.92f,-2.85f,2.2f);
            float climb=Mathf.SmoothStep(0,1,webTime/(1.7f+i*.26f));
            Span(i+1,start,end,.57f+shake,.9f);
            climbers[i].position=Vector3.Lerp(start,end,climb)+Vector3.right*(.05f*Mathf.Sin(webTime*23)+shake);
            bodies[i].transform.localRotation=Quaternion.Euler(0,0,side*22);
        }
        if(webTime>=biteAt)
        {
            Run.TakeDamage(1);
            arena.sounds.Action("Impact",Pos);
            biteAt=webTime+1.5f;
            if(Run.Dead)Finish();
        }
    }
}
