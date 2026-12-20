using UnityEngine;
using UnityEngine.InputSystem;

// Arena coordinates use positive Y down, matching the GUI.
public sealed class RopeArena : MonoBehaviour
{
    readonly Vector2[] start = { new(0,0), new(3,0), new(6,0), new(-2,3), new(4,-3), new(-5,-2), new(1,2) };
    const int Balls = 5;
    readonly Vector2[] p = new Vector2[7], v = new Vector2[7];
    readonly int[] damage = new int[Balls];
    Vector2 player, aim, move;
    int anchor;
    enum Mode { Free, Hooked, Dash, Swing }
    Mode mode;
    float radius, spin, cooldown, flash;
    bool charged, pending;
    Texture2D disk;
    float Scale => Mathf.Min(Screen.width / 21f, Screen.height / 13f);
    Vector2 Center => new(Screen.width*.5f, Screen.height*.5f);

    void Awake()
    {
        disk = new Texture2D(96,96);
        for(int y=0;y<96;y++)
            for(int x=0;x<96;x++)
                disk.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(48-(new Vector2(x,y)-Vector2.one*47.5f).magnitude)));
        disk.Apply();
        Restart();
    }
    void OnDestroy() => Destroy(disk);
    void Restart()
    {
        start.CopyTo(p,0);
        System.Array.Clear(v,0,v.Length);
        System.Array.Clear(damage,0,Balls);
        player = new Vector2(-6,0);
        cooldown = flash = 0;
        Release();
    }
    void Release() { anchor=-1; mode=Mode.Free; pending=false; }
    void Rope()
    {
        if(mode==Mode.Free)
        {
            float best=30;
            for(int i=0;i<p.Length;i++)
            {
                Vector2 d=p[i]-player;
                float t=Vector2.Dot(d,aim);
                if(t>0 && t<best && (d-t*aim).magnitude<.62f) { best=t; anchor=i; }
            }
            if(anchor>=0) mode=Mode.Hooked;
        }
        else if(mode==Mode.Hooked)
        {
            Vector2 d=player-p[anchor];
            radius=d.magnitude;
            spin=Mathf.Sign(Vector2.Dot(move,Vector2.Perpendicular(d)));
            mode=move==Vector2.zero ? Mode.Dash : Mode.Swing;
        }
        else Release();
    }
    void Strike(bool power)
    {
        cooldown=.24f;
        flash=.13f;
        charged=power;
        for(int i=0;i<Balls;i++)
        {
            Vector2 d=p[i]-player;
            if(d.magnitude>2.15f || Vector2.Dot(aim,d.normalized)<.58f) continue;
            v[i]=aim*(power?21:12);
            damage[i]+=power?2:1;
            if(anchor==i) Release();
        }
    }
    void Update()
    {
        var k=Keyboard.current;
        var m=Mouse.current;
        if(k==null || m==null) return;
        if(k.rKey.wasPressedThisFrame) Restart();
        move=new Vector2(k.dKey.ReadValue()-k.aKey.ReadValue(), k.sKey.ReadValue()-k.wKey.ReadValue()).normalized;
        Vector2 cursor=m.position.ReadValue();
        cursor.y=Screen.height-cursor.y;
        aim=((cursor-Center)/Scale-player).normalized;
        if(k.spaceKey.wasPressedThisFrame) Release();
        if(m.rightButton.wasPressedThisFrame) Rope();
        if(m.leftButton.wasPressedThisFrame && cooldown<=0)
        {
            if(mode==Mode.Dash) pending=true;
            else Strike(false);
        }
        float dt=Mathf.Min(Time.deltaTime,.08f);
        cooldown-=dt;
        flash-=dt;
        int steps=Mathf.CeilToInt(dt*120);
        for(int i=0;i<steps;i++) Step(dt/steps);
    }
    static Vector2 Bounds(Vector2 a) => new(Mathf.Clamp(a.x,-9,9),Mathf.Clamp(a.y,-4.5f,4.5f));
    void Step(float dt)
    {
        Vector2 prev=player;
        if(mode==Mode.Dash)
        {
            Vector2 d=p[anchor]-player;
            aim=d.normalized;
            player+=aim*Mathf.Min(17*dt,Mathf.Max(0,d.magnitude-1));
            float gap=(p[anchor]-player).magnitude;
            if(pending && gap<=1.65f) { Strike(true); Release(); }
            else if(gap<=1.001f) Release();
        }
        else if(mode==Mode.Swing)
        {
            float a=spin*9*dt/Mathf.Max(1,radius);
            Vector2 d=(player-p[anchor]).normalized*radius;
            player=p[anchor]+d*Mathf.Cos(a)+Vector2.Perpendicular(d)*Mathf.Sin(a);
        }
        else player+=move*(dt*5);
        for(int i=0;i<Balls;i++)
        {
            p[i]+=v[i]*dt;
            v[i]*=Mathf.Exp(-.85f*dt);
        }
        for(int i=0;i<Balls;i++)
        {
            for(int j=i+1;j<p.Length;j++)
            {
                Vector2 d=p[j]-p[i];
                if(d.sqrMagnitude>=1) continue;
                Vector2 n=d.sqrMagnitude<.000001f?Vector2.right:d.normalized;
                bool fixedPost=j>=Balls;
                float overlap=(1-d.magnitude)*(fixedPost?1:.5f);
                float impulse=Mathf.Max(0,Vector2.Dot(v[i]-v[j],n))*(fixedPost?1.9f:.95f);
                p[i]-=n*overlap;
                v[i]-=n*impulse;
                if(!fixedPost) { p[j]+=n*overlap; v[j]+=n*impulse; }
            }
            Vector2 b=Bounds(p[i]);
            if(b.x!=p[i].x) v[i].x*=-.92f;
            if(b.y!=p[i].y) v[i].y*=-.92f;
            p[i]=b;
        }
        Vector2 intended=player;
        foreach(Vector2 pos in p)
        {
            Vector2 d=player-pos;
            if(d.sqrMagnitude<1) player=pos+(d.sqrMagnitude<.000001f?(prev-pos).normalized:d.normalized);
        }
        player=Bounds(player);
        if((mode==Mode.Swing || mode==Mode.Dash) && (player-intended).magnitude>.01f) Release();
    }
    void Box(Vector2 pos,float w,float h,Color color,bool round=false)
    {
        Vector2 c=Center+pos*Scale;
        GUI.color=color;
        GUI.DrawTexture(new Rect(c.x-w*Scale/2,c.y-h*Scale/2,w*Scale,h*Scale),round?disk:Texture2D.whiteTexture);
    }
    void Line(Vector2 a,Vector2 b,float width,Color color)
    {
        Matrix4x4 old=GUI.matrix;
        GUIUtility.RotateAroundPivot(Vector2.SignedAngle(Vector2.right,b-a),Center+a*Scale);
        Box(a+Vector2.right*((b-a).magnitude/2),(b-a).magnitude,width,color);
        GUI.matrix=old;
    }
    void OnGUI()
    {
        if(Event.current.type!=EventType.Repaint) return;
        GUI.color=new Color(.035f,.06f,.1f);
        GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
        Box(Vector2.zero,19.4f,10.4f,new Color(.38f,.55f,.68f));
        Box(Vector2.zero,19,10,new Color(.07f,.14f,.19f));
        Color gold=new Color(1,.8f,.25f);
        if(anchor>=0) Line(player,p[anchor],.06f,gold);
        for(int i=0;i<p.Length;i++)
        {
            if(i==anchor) Box(p[i],1.16f,1.16f,gold,true);
            Box(p[i],1,1,i<Balls?new Color(1,.35f,.27f):new Color(.58f,.69f,.76f),true);
            if(i>=Balls) Box(p[i],.65f,.65f,Color.gray,true);
            else if(damage[i]>0)
            {
                GUI.color=Color.white;
                Vector2 c=Center+p[i]*Scale;
                GUI.Label(new Rect(c.x-6,c.y-10,50,25),damage[i].ToString());
            }
        }
        Line(player,player+aim*(flash>0?1.75f:1.12f),flash>0?.22f:.12f,flash>0&&charged?gold:Color.white);
        Box(player,.96f,.96f,Color.cyan,true);
        GUI.color=Color.white;
        GUI.Label(new Rect(12,4,Screen.width,24),"ROPE LAB    /    "+mode+"    |    WASD move    RMB hook / dash / swing    LMB strike    Space release    R reset");
    }
}
