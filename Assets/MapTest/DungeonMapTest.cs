using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

// MapTest only. Layer spacing is the entire original ControlTest shaft.
public sealed class DungeonMapTest : MonoBehaviour
{
    public FallRush fallRush=new();
    public DungeonSounds sounds=new();
    float footDistance;
    public Transform player, art;
    public Camera view;
    public SpriteRenderer[] floors;
    const float Height=32f, Radius=11f, PlayerRadius=.35f;
    static readonly Vector2 Well=new(-52,0);
    static readonly Vector2[] Chutes={new(58,0),new(60,6),new(58,-6)};
    Expedition run=new();
    int level, next, departure;
    float depth, speed, noticeUntil;
    bool falling, small, overview;
    Vector2 pos, center;
    string notice="";
    GUIStyle style;
    Font font;
    public Tilemap[] ground, walls;
    public Transform[] decor;
    public SpriteRenderer coursePrefab;
    const int Courses=22;
    readonly SpriteRenderer[] bands=new SpriteRenderer[3*2*Courses];
    readonly SpriteRenderer[] backing=new SpriteRenderer[4];
    readonly SpriteRenderer[][] props=new SpriteRenderer[4][];
    readonly Color[][] propTint=new Color[4][];
    Sprite doorway;
    SpriteRenderer shaftShade, landingShade;

    SpriteRenderer MakeShade(string label,Sprite sprite)
    {
        var shade=new GameObject(label).AddComponent<SpriteRenderer>();
        shade.transform.SetParent(transform,false);
        shade.sprite=sprite;
        shade.enabled=false;
        return shade;
    }

    void CreateShaftShades()
    {
        // The near aperture hides the departing room. The far one clips the
        // destination to its ledge, even when looking sideways through a doorway.
        const int size=1024, radius=48;
        var tex=new Texture2D(size,size,TextureFormat.Alpha8,false){wrapMode=TextureWrapMode.Clamp};
        var data=new byte[size*size];
        System.Array.Fill(data,(byte)255);
        for(int y=-60;y<60;y++)
        for(int x=-60;x<60;x++)
        {
            float r=new Vector2(x+.5f,y+.5f).magnitude;
            data[(y+size/2)*size+x+size/2]=(byte)(255*Mathf.SmoothStep(0,1,Mathf.InverseLerp(radius-1,radius+4,r)));
        }
        tex.LoadRawTextureData(data);
        tex.Apply(false,true);
        var sprite=Sprite.Create(tex,new Rect(0,0,size,size),new Vector2(.5f,.5f),radius,0,SpriteMeshType.FullRect);
        shaftShade=MakeShade("Shaft darkness",sprite);
        landingShade=MakeShade("Landing darkness",sprite);
        shaftShade.sortingOrder=-5;
        shaftShade.color=landingShade.color=new Color(.012f,.009f,.019f);
    }
    // Junctions and dead ends, in the same coordinates as the playable corridors.
    static readonly (int floor,Vector2 from,Vector2 to)[] branches={
        (1,new(-64,0),new(-81,0)),
        (3,Well,new(-52,26)), (3,Well,new(-52,-26))
    };

    void DigBranches()
    {
        // Extend the planks across the coping so it cannot read as a closed wall.
        for(int f=1;f<=2;f++)
        {
            int side=f==1?-1:1;
            var g=ground[f];
            var plank=g.GetTile(new Vector3Int((int)Well.x+side*7,0,0));
            for(int y=-4;y<4;y++)
            for(int x=10;x<=13;x++)
            {
                var cell=new Vector3Int((int)Well.x+side*x+(side<0?-1:0),y,0);
                g.SetTile(cell,plank);
                g.SetColor(cell,Color.white);
                walls[f].SetTile(cell,null);
            }
        }
        foreach(var (f,a,b) in branches)
        {
            var g=ground[f];
            var w=walls[f];
            var dirt=g.GetTile(Vector3Int.zero);
            var shade=g.GetColor(Vector3Int.zero);
            TileBase stone=null;
            foreach(var cell in w.cellBounds.allPositionsWithin)
                if(w.HasTile(cell)){stone=w.GetTile(cell);break;}
            var axis=b-a;
            for(int y=-35;y<35;y++)
            for(int x=-90;x<-35;x++)
            {
                var p=new Vector2(x+.5f,y+.5f);
                var cell=new Vector3Int(x,y,0);
                if(g.HasTile(cell))continue;
                float t=Mathf.Clamp01(Vector2.Dot(p-a,axis)/axis.sqrMagnitude);
                float d=Mathf.Min(Vector2.Distance(p,a+axis*t)-3,Vector2.Distance(p,b)-6);
                if(d<=0)
                {
                    w.SetTile(cell,null);
                    g.SetTile(cell,dirt);
                    g.SetColor(cell,shade);
                }
                else if(d<=1.2f && !w.HasTile(cell))w.SetTile(cell,stone);
            }
        }
    }

    Sprite OpenCourse()
    {
        // Preserve the stone texture, cutting an eight-unit passage through the west face.
        var source=coursePrefab.sprite;
        int width=source.texture.width, height=source.texture.height;
        int half=Mathf.RoundToInt(4*source.pixelsPerUnit/Radius);
        var pixels=source.texture.GetPixels32();
        for(int y=height/2-half;y<height/2+half;y++)
            System.Array.Clear(pixels,y*width,width/2);
        var tex=new Texture2D(width,height,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
        tex.SetPixels32(pixels);
        tex.Apply(false,true);
        return Sprite.Create(tex,source.rect,new Vector2(.5f,.5f),source.pixelsPerUnit,0,SpriteMeshType.FullRect);
    }

    void Awake()
    {
        sounds.Init(player);
        DigBranches();
        CreateShaftShades();
        doorway=OpenCourse();
        // Fixed depth planes. Openings expose the actual floor below, including its ledges.
        for(int f=0;f<4;f++)
        {
            floors[f].transform.localPosition=Vector3.forward*(f*Height);
            floors[f].enabled=false;
            int order=-10-32*f;
            ground[f].gameObject.SetActive(true);
            walls[f].gameObject.SetActive(true);
            decor[f].gameObject.SetActive(true);
            ground[f].GetComponent<TilemapRenderer>().sortingOrder=order;
            walls[f].GetComponent<TilemapRenderer>().sortingOrder=order+1;
            props[f]=decor[f].GetComponentsInChildren<SpriteRenderer>();
            propTint[f]=new Color[props[f].Length];
            for(int k=0;k<props[f].Length;k++)
            {
                props[f][k].sortingOrder=order+2;
                propTint[f][k]=props[f][k].color;
            }
            backing[f]=MakeBedrock(f,order-1);
            if(f==3) continue;
            for(int hole=0;hole<2;hole++)
            for(int j=0;j<Courses;j++)
            {
                var ring=Instantiate(coursePrefab,floors[f].transform);
                bands[(2*f+hole)*Courses+j]=ring;
                var origin=hole==0?Well:Chutes[f];
                ring.transform.localPosition=new Vector3(origin.x,origin.y,.05f+j*(Height/Courses));
                ring.transform.localScale=Vector3.one*(hole==0?Radius:3.3f);
                ring.transform.localRotation=Quaternion.Euler(0,0,j*137.508f);
                if(hole==0 && f<2 && j>=Courses-5)
                {
                    ring.sprite=doorway;
                    ring.transform.localRotation=Quaternion.Euler(0,0,f*180);
                }
                ring.sortingOrder=order-2-j;
            }
        }
        font=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Apple SD Gothic Neo","Arial"},22);
        Warp(0);
        DrawWorld(1);
    }
    SpriteRenderer MakeBedrock(int f,int order)
    {
        // Keep distant rooms from leaking through the unexcavated space around this floor.
        var tex=new Texture2D(256,128,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
        var mask=new Color32[256*128];
        for(int y=-64;y<64;y++)
        for(int x=-128;x<128;x++)
        {
            var p=new Vector2(x+.5f,y+.5f);
            if(f<3 && ((p-Well).sqrMagnitude<144 || (p-Chutes[f]).sqrMagnitude<20))continue;
            mask[(y+64)*256+x+128]=new Color32(255,255,255,255);
        }
        tex.SetPixels32(mask);
        tex.Apply(false,true);
        var rock=new GameObject("Bedrock").AddComponent<SpriteRenderer>();
        rock.transform.SetParent(floors[f].transform,false);
        rock.sprite=Sprite.Create(tex,new Rect(0,0,256,128),new Vector2(.5f,.5f),1,0,SpriteMeshType.FullRect);
        rock.sortingOrder=order;
        return rock;
    }
    void OnDestroy()
    {
        if(shaftShade && shaftShade.sprite){Destroy(shaftShade.sprite.texture);Destroy(shaftShade.sprite);}
        if(doorway){Destroy(doorway.texture);Destroy(doorway);}
        foreach(var rock in backing)
            if(rock && rock.sprite){Destroy(rock.sprite.texture);Destroy(rock.sprite);}
        if(font)Destroy(font);
    }
    void Warp(int index)
    {
        footDistance=0;
        sounds.Clear();
        level=index;
        depth=Height*level;
        pos=Vector2.zero;
        falling=overview=false;
        speed=noticeUntil=0;
    }
    bool Soil(int index,Vector2 p) => ground[index].HasTile(new Vector3Int(Mathf.FloorToInt(p.x),Mathf.FloorToInt(p.y),0));
    bool Opening(Vector2 p) => level<3 &&
        ((p-Well).sqrMagnitude<(Radius+.75f)*(Radius+.75f) || (p-Chutes[level]).sqrMagnitude<16);
    bool Clear(Vector2 p) => Soil(level,p) || Opening(p);
    bool Fits(Vector2 p) => Clear(p) && Clear(p+Vector2.right*PlayerRadius) &&
        Clear(p-Vector2.right*PlayerRadius) && Clear(p+Vector2.up*PlayerRadius) && Clear(p-Vector2.up*PlayerRadius);

    void Walk(Vector2 step)
    {
        Vector2 before=pos;
        if(Fits(pos+Vector2.right*step.x)) pos.x+=step.x;
        if(Fits(pos+Vector2.up*step.y)) pos.y+=step.y;
        footDistance+=Vector2.Distance(before,pos);
        if(footDistance>=1.2f){footDistance%=1.2f;sounds.Step();}
        if(Soil(level,pos) || !Opening(pos)) return;
        departure=level;
        next=level+1;
        small=Vector2.Distance(pos,Well)>Radius+1;
        center=small?Chutes[level]:Well;
        falling=true;
        speed=0;
        noticeUntil=0;
    }
    void Fall(Vector2 input,float dt)
    {
        float bound=small?1.95f:Radius-.85f;
        // Ease past the lip instead of snapping the player inward on the first falling frame.
        Vector2 desired=pos+input*(small?2.5f:7.5f)*dt;
        float limit=Mathf.Max(bound,Vector2.Distance(pos,center)-dt*3f);
        pos=center+Vector2.ClampMagnitude(desired-center,limit);
        const float gravity=Height/4f; // Keep the original steering window per floor.
        depth+=speed*dt+gravity*dt*dt*.5f;
        speed+=gravity*dt;
        if(depth<next*Height) return;
        if(!small && next<3 && !Soil(next,pos)) { next++; return; }
        level=next;
        depth=Height*level;
        speed=0;
        falling=false;
        int drop=level-departure;
        sounds.Land(drop);
        int damage=Expedition.DamageFor(drop);
        run.TakeDamage(damage);
        notice=$"{drop}층 낙하   /   피해 {damage}";
        noticeUntil=Time.time+2;
    }
    void Update()
    {
        var k=Keyboard.current;
        if(k?.digit1Key.wasPressedThisFrame==true) ResetTest(0);
        if(k?.digit2Key.wasPressedThisFrame==true) ResetTest(1);
        if(k?.digit3Key.wasPressedThisFrame==true) ResetTest(2);
        if(k?.digit4Key.wasPressedThisFrame==true) ResetTest(3);
        if(DungeonInput.Map || (overview && DungeonInput.Back)) overview=!overview;
        Vector2 input=DungeonInput.Move;
        if(!overview && !run.Dead)
        {
            if(input.x!=0) art.localScale=new Vector3(input.x>0?-1:1,1,1);
            float left=Time.deltaTime;
            while(left>0 && !run.Dead)
            {
                float dt=Mathf.Min(left,1f/100);
                if(falling) Fall(input,dt);
                else Walk(input*(k?.leftShiftKey.isPressed==true || Gamepad.current?.rightTrigger.isPressed==true?14:7)*dt);
                left-=dt;
            }
        }
        DrawWorld(1-Mathf.Exp(-Time.unscaledDeltaTime*12));
    }
    void ResetTest(int index)
    {
        run=new Expedition();
        Warp(index);
        DrawWorld(1);
    }
    void DrawWorld(float blend)
    {
        player.position=new Vector3(pos.x,pos.y,depth);
        // The camera follows the same world-space path on soil and in free fall.
        float distance=Vector2.Distance(pos,Well);
        float look=Mathf.SmoothStep(0,1,Mathf.InverseLerp(19,10,distance));
        float last=Mathf.Clamp01((3*Height-depth)/Height);
        Vector2 focus=Vector2.Lerp(pos,Well,look*.36f*last);
        float size=10.5f+2.9f*look*last;
        Vector2 eye=Vector2.Lerp((Vector2)view.transform.position,focus,blend);
        float cameraHeight=Mathf.Min(Height-4f,size/Mathf.Tan(view.fieldOfView*Mathf.Deg2Rad*.5f));
        view.transform.position=new Vector3(eye.x,eye.y,depth-cameraHeight);
        shaftShade.enabled=landingShade.enabled=falling;
        if(falling)
        {
            float aperture=small?3.3f:Radius;
            shaftShade.transform.position=new Vector3(center.x,center.y,depth);
            shaftShade.transform.localScale=Vector3.one*aperture;
            landingShade.transform.position=new Vector3(center.x,center.y,next*Height);
            landingShade.transform.localScale=Vector3.one*(aperture*.94f);
            landingShade.sortingOrder=-10-32*next+3;
        }
        for(int i=0;i<4;i++)
        {
            float dz=i*Height-depth;
            float alpha=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-11,-1,dz));
            float light=Mathf.Lerp(1,.49f,Mathf.Clamp01(dz/Height))*
                Mathf.SmoothStep(0,1,Mathf.InverseLerp(Height+1,Height,dz));
            var tint=new Color(light,light,light,alpha);
            if(ground[i].color!=tint) ground[i].color=walls[i].color=tint;
            backing[i].color=new Color(.032f,.024f,.052f,alpha);
            for(int k=0;k<props[i].Length;k++) props[i][k].color=propTint[i][k]*tint;
        }
        foreach(var ring in bands)
        {
            float dz=ring.transform.position.z-depth;
            // Overhead courses must clear the destination floor by touchdown.
            ring.enabled=dz>-1.4f && dz<Height;
            if(!ring.enabled)continue;
            float v=Mathf.Lerp(1f,.13f,Mathf.Clamp01(dz/Height));
            ring.color=new Color(v,v,v,Mathf.SmoothStep(0,1,Mathf.InverseLerp(-1.4f,0,dz)));
        }
    }
    void RectFill(Rect r,Color c)
    {
        GUI.color=c;
        GUI.DrawTexture(r,Texture2D.whiteTexture);
        GUI.color=Color.white;
    }
    int VisibleFloor => Mathf.Clamp(Mathf.FloorToInt(depth / Height), 0, 3);

    void Map(Rect area,int index)
    {
        RectFill(area,new Color(.045f,.04f,.06f,.97f));
        Vector2 Point(Vector2 v)=>new(area.x+(v.x+92)*area.width/172,area.y+(40-v.y)*area.height/80);
        void Edge(Vector2 a,Vector2 b)
        {
            var p=Point(a);var q=Point(b);
            RectFill(new Rect(Mathf.Min(p.x,q.x)-1.5f,Mathf.Min(p.y,q.y)-1.5f,
                Mathf.Abs(p.x-q.x)+3,Mathf.Abs(p.y-q.y)+3),new Color(.55f,.52f,.49f));
        }
        void Node(Vector2 a,float radius,Color color)
        {
            var p=Point(a);
            float r=radius*area.width/520;
            GUI.DrawTexture(new Rect(p.x-r,p.y-r,2*r,2*r),Texture2D.whiteTexture,
                ScaleMode.StretchToFill,true,0,color,0,r);
        }
        var room=new Color(.72f,.67f,.59f);
        var east=new Vector2(56,0);
        Edge(Well,east);
        foreach(var (f,a,b) in branches)
        {
            if(f!=index)continue;
            Edge(Well,b);Node(b,11,room);
        }
        if(index==1){Edge(Vector2.zero,new(0,22));Node(new(0,22),12,room);}
        if(index>=2)
        {
            float y=index==2?-20:20;
            Edge(new(-26,0),new(-26,y));Edge(new(-26,y),new(0,y));Edge(new(0,y),Vector2.zero);
            Edge(new(26,0),new(26,20));
            if(index==3)
            {
                Edge(new(0,20),new(26,20));Edge(Vector2.zero,new(0,-20));
                Edge(new(0,-20),new(26,-20));Edge(new(26,-20),new(26,0));
                Node(new(0,-20),11,room);Node(new(26,-20),11,room);
            }
            Node(new(-26,y),11,room);Node(new(0,y),11,room);Node(new(26,20),11,room);
        }
        Node(Vector2.zero,17,room);Node(east,21,room);Node(Well,39,room);
        if(index<3)
        {
            Node(Well,31,Color.black);Node(Chutes[index],9,Color.black);
            if(index==1 || index==2)Edge(Well+Vector2.right*(index==1?-12:12),Well+Vector2.right*(index==1?-4:4));
        }
        if(index==VisibleFloor)
        {
            Vector2 p=Point(pos);
            RectFill(new Rect(p.x-4,p.y-4,8,8),Color.white);
        }
    }
    void OnGUI()
    {
        if(Event.current.type!=EventType.Repaint) return;
        if(falling && !overview) fallRush.Draw(speed,next-departure-1,depth-(next-1)*Height);
        if(style==null)
        {
            style=new GUIStyle(GUI.skin.label){font=font,fontSize=18,alignment=TextAnchor.MiddleLeft};
            style.normal.textColor=Color.white;
        }
        var old=GUI.matrix;
        float scale=Mathf.Max(.01f,Mathf.Min(Screen.width/1100f,Screen.height/680f));
        GUI.matrix=Matrix4x4.Scale(Vector3.one*scale);
        float w=Screen.width/scale,h=Screen.height/scale;
        if(overview)
        {
            RectFill(new Rect(0,0,w,h),new Color(.02f,.02f,.04f,.98f));
            for(int i=0;i<4;i++)
            {
                float x=w/2-530+i%2*540,y=h/2-290+i/2*290;
                GUI.Label(new Rect(x,y,520,32),$"지하 {i+1}층   "+new[]{"입구","서쪽 발판 · 샘","동쪽 발판 · 광맥","갱도 바닥 · 종착실"}[i],style);
                Map(new Rect(x,y+34,520,250),i);
            }
        }
        else
        {
            Map(new Rect(w-316,16,300,150),VisibleFloor);
            RectFill(new Rect(16,16,403,92),new Color(.02f,.02f,.04f,.87f));
            string title=falling?$"지하 {next+1}층으로 낙하 중":$"지하 {level+1}층   /   4층";
            GUI.Label(new Rect(30,25,385,32),$"{title}     깊이 {depth:0.0}     체력 {run.Hp}",style);
            string hint=falling?(small?"작은 구멍   ·   한 층 하강":next==1?"A로 왼쪽 발판에 착지":next==2?"D로 오른쪽 발판에 착지":"4층 바닥으로 하강"):
                Time.time<noticeUntil?notice:level==3?"4층 종착   ·   동쪽 끝방까지 탐색":Vector2.Distance(pos,Well)<12 && level>0?"발판에서 바깥으로 걸어 나가세요":"서쪽 큰 갱도   /   동쪽 작은 구멍";
            GUI.Label(new Rect(30,63,385,32),hint,style);
        }
        RectFill(new Rect(16,h-53,825,40),new Color(.02f,.02f,.04f,.9f));
        GUI.Label(new Rect(30,h-50,810,32),"WASD 이동    Shift 달리기    M 전체 지도    1~4 층별 시작    R 처음으로",style);
        GUI.matrix=old;
    }
}

