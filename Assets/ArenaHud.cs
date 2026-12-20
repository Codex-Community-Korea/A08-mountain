using UnityEngine;
using UnityEngine.InputSystem;

// Separate from RopeArena so the shaft HUD survives the combat handoff.
[DefaultExecutionOrder(-100)]
public sealed class ArenaHud : MonoBehaviour
{
    RopeArena arena;
    TemporaryFall shaft;
    bool paused, help, hidden;
    bool inventory;
    ArenaLoot loot;
    ArenaStation station;
    int dragging=-1;
    Vector2 pointer;
    float CenterY => Screen.height/Scale*.5f;
    float slide;
    string note="";
    float Scale => Mathf.Max(.01f,Mathf.Min(Screen.width/1120f,Screen.height/680f));
    float PanelX => Screen.width/Scale-390*Mathf.SmoothStep(0,1,slide);
    float previousScale;
    GUIStyle text;
    Font font;
    static readonly Color Panel = new Color(.04f,.055f,.08f,.87f);
    static readonly Color Mint = new Color(.35f,.95f,.83f);
    static readonly Color Gold = new Color(1,.75f,.32f);

    void Awake()
    {
        arena=GetComponent<RopeArena>();
        shaft=GetComponent<TemporaryFall>();
        loot=GetComponent<ArenaLoot>();
        font=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Apple SD Gothic Neo","Noto Sans CJK KR","Arial"},24);
    }
    void Update()
    {
        slide=Mathf.MoveTowards(slide,inventory?1:0,Time.unscaledDeltaTime*5);
        var k=Keyboard.current;
        if(k==null) return;
        if(arena.Run.Dead) { hidden=help=false; return; }
        if(inventory)
        {
            if(k.escapeKey.wasPressedThisFrame || k.iKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame)
            {
                inventory=false;
                dragging=-1;
                Resume();
            }
            else if(slide>=1 && Mouse.current!=null) InventoryInput(Mouse.current);
            return;
        }
        bool interact=k.eKey.wasPressedThisFrame && loot.Nearby && loot.Nearby.CanUse(arena);
        if((k.iKey.wasPressedThisFrame || interact) && !paused && Time.timeScale>0)
        {
            station=interact ? loot.Nearby : null;
            inventory=true;
            hidden=help=false;
            note="";
            previousScale=Time.timeScale;
            paused=true;
            Time.timeScale=0;
            return;
        }
        if(k.f1Key.wasPressedThisFrame) { help=!help; hidden=false; }
        if(k.f2Key.wasPressedThisFrame) { hidden=!hidden; help=false; }
        if(!k.escapeKey.wasPressedThisFrame) return;
        if(paused) Resume();
        else if(Time.timeScale>0)
        {
            previousScale=Time.timeScale;
            paused=true;
            Time.timeScale=0;
        }
    }
    void Resume()
    {
        if(paused) Time.timeScale=previousScale;
        paused=false;
    }
    void OnDisable()
    {
        dragging=-1;
        inventory=false;
        slide=0;
        Resume();
    }
    void OnDestroy() { if(font) Destroy(font); }

    void Box(float x,float y,float w,float h,Color color)
    {
        GUI.color=color;
        GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
        GUI.color=Color.white;
    }
    void Label(float x,float y,string value,int size=18)
    {
        text.fontSize=size;
        GUI.Label(new Rect(x,y,540,32),value,text);
    }
    void OnGUI()
    {
        if(Event.current.type!=EventType.Repaint || (hidden&&!paused) || !arena || !arena.player) return;
        if(text==null)
        {
            text=new GUIStyle(GUI.skin.label){font=font,alignment=TextAnchor.MiddleLeft,wordWrap=false};
            text.normal.textColor=Color.white;
        }
        var matrix=GUI.matrix;
        var tint=GUI.color;
        float scale=Scale;
        float w=Screen.width/scale,h=Screen.height/scale;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        GUI.color=Color.white;
        bool falling=shaft && shaft.InShaft;
        if(!hidden && slide<=0)
        {
            if(falling) ShaftInfo(); else Combat(w);
            Health(falling);
            if(!falling) WorldLabels(w,h);
            Box(16,h-52,826,38,Panel);
            Label(733,h-49,"I  인벤토리",16);
            Label(28,h-49,falling ? "WASD  공중 이동     R  시작점 복귀     F1  도움말     F2  UI 숨김     Esc  일시정지" :
                "우클릭  로프     좌클릭  공격     Space  해제     F1  도움말     F2  UI 숨김     Esc  일시정지",16);
        }
        if((paused&&!inventory)||help)
        {
            float x=(w-490)/2,y=(h-292)/2;
            if(paused) Box(0,0,w,h,new Color(0,0,0,.5f));
            Box(x,y,490,292,Panel);
            Label(x+22,y+17,paused ? "일시정지   ·   Esc로 계속" : "조작 안내   ·   F1로 닫기",22);
            string[] lines=falling ? new[]{"WASD로 발판 위에 맞춰 착지","발판 밖으로 걸어 나가면 다시 낙하","깊이 막대의 흰 눈금은 발판 위치","바닥에 도착하면 R로 시작점 복귀"} :
                new[]{"WASD 이동   /   마우스 조준   /   좌클릭 공격","우클릭을 유지하며 로프 길이 조절","기본 길이 이내에서 정지 시 해제, 이동 시 선회","기본 길이 초과 시 돌진만 가능","돌진 중 좌클릭으로 강화 공격 예약","Space 해제   /   G 사거리   /   R 배치 초기화"};
            for(int i=0;i<lines.Length;i++) Label(x+22,y+58+i*34,lines[i]);
        }
        if(slide>0) InventoryPanel(h);
        if(arena.Run.Dead)
        {
            Box(w/2-210,h/2-50,420,100,Panel);
            Label(w/2-183,h/2-32,"탐험 종료   ·   체력 소진",23);
            Label(w/2-183,h/2+6,"R을 눌러 새 탐험 시작");
        }
        GUI.matrix=matrix;
        GUI.color=tint;
    }
    void Health(bool falling)
    {
        var run=arena.Run;
        Box(16,178,328,86,Panel);
        Label(30,184,$"체력   {run.Hp} / {Expedition.MaxHp}",19);
        for(int i=0;i<Expedition.MaxHp;i++)
            Box(32+i*29,219,26,8,i<run.Hp?new Color(1,.37f,.32f):Color.gray);
        string info="봉 끝   "+(run.Equipped.HasValue?Expedition.Tips[(int)run.Equipped.Value]:"기본형");
        if(falling) info=run.Drop==0 ? "한 층씩 착지하면 피해 없음" :
            $"최근 착지   {run.Drop}층 낙하   ·   피해 {run.LastDamage}";
        Label(30,229,info,16);
    }
    void WorldLabels(float w,float h)
    {
        foreach(var obj in loot.Stations)
        {
            if(!obj || !obj.isActiveAndEnabled) continue;
            var screen=arena.view.WorldToScreenPoint(obj.transform.position);
            if(screen.z<=0) continue;
            float x=screen.x/Scale-46,y=h-screen.y/Scale-55;
            Box(x,y,92,30,Panel);
            Label(x+9,y-1,(obj==loot.Nearby?"E  ":"")+obj.Title,16);
        }
        Box(w-235,106,219,45,Panel);
        Label(w-222,112,$"부산물   {arena.Run.Used} / {arena.Run.Capacity}칸",17);
        if(loot.Message!="")
        {
            Box(w/2-110,h-114,220,40,Panel);
            Label(w/2-90,h-110,loot.Message);
        }
    }
    Rect SlotRect(int i) => new Rect(PanelX+64+i%2*140,CenterY-112+i/2*140,122,122);
    Rect RecipeRect(int i) => new Rect(36,CenterY-113+i*86,288,74);
    Rect DropRect => new Rect(36,CenterY-100,288,200);
    void InventoryInput(Mouse mouse)
    {
        var pos=mouse.position.ReadValue();
        pointer=new Vector2(pos.x/Scale,(Screen.height-pos.y)/Scale);
        if(!station) return;
        if(mouse.leftButton.wasPressedThisFrame)
        {
            if(station.type==ArenaStation.Kind.Bench)
            {
                for(int i=0;i<Expedition.Recipes.Length;i++)
                    if(RecipeRect(i).Contains(pointer))
                        note=station.Use(arena,i)?"봉 끝 교체 완료":
                            arena.Run.Equipped==Expedition.Recipes[i].Result?"이미 장착한 형태입니다.":"재료가 부족합니다.";
            }
            else for(int i=0;i<arena.Run.Capacity;i++)
                if(SlotRect(i).Contains(pointer) && arena.Run.At(i).HasValue) dragging=i;
        }
        if(dragging>=0 && !mouse.leftButton.isPressed)
        {
            if(DropRect.Contains(pointer) && station.Use(arena,dragging)) note="지상으로 보냈습니다.";
            dragging=-1;
        }
    }
    void Square(Rect rect,Color color) => Box(rect.x,rect.y,rect.width,rect.height,color);
    void Icon(float x,float y,float size,Color color)
    {
        Box(x-size/2,y-size/2,size,size,color);
    }
    void InventoryPanel(float h)
    {
        var run=arena.Run;
        float x=PanelX;
        Box(x,0,390,h,new Color(.045f,.06f,.09f,1));
        Label(x+38,CenterY-236,"인벤토리",24);
        Label(x+38,CenterY-186,$"{run.Used} / {run.Capacity}칸     I · Esc 닫기",16);
        for(int i=0;i<run.Capacity;i++)
        {
            Rect r=SlotRect(i);
            Square(r,new Color(.16f,.2f,.25f));
            Label(r.x+8,r.y+2,(i+1).ToString(),15);
            if(run.At(i).HasValue && dragging!=i) Icon(r.center.x,r.center.y,54,Color.yellow);
        }
        if(!station) return;
        Box(0,CenterY-233,360,466,new Color(.045f,.06f,.09f,1));
        Label(36,CenterY-200,station.Title,24);
        if(station.type==ArenaStation.Kind.Bench)
        {
            for(int i=0;i<Expedition.Recipes.Length;i++)
            {
                var recipe=Expedition.Recipes[i];
                Rect r=RecipeRect(i);
                Square(r,r.Contains(pointer)?new Color(.23f,.32f,.37f):new Color(.13f,.18f,.23f));
                Icon(r.x+43,r.center.y,46,i==0?Mint:i==1?Gold:new Color(.77f,.59f,1));
                Icon(r.x+166,r.center.y,30,Color.yellow);
                Label(r.x+195,r.center.y-16,"× "+recipe.Cost,21);
            }
        }
        else
        {
            Label(36,CenterY-152,$"지상 전송   {run.Sent}개",17);
            Square(DropRect,dragging>=0&&DropRect.Contains(pointer)?new Color(.12f,.45f,.34f):new Color(.14f,.2f,.27f));
            Label(69,CenterY-18,"여기에 부산물을 끌어 놓기");
            if(dragging>=0) Icon(pointer.x,pointer.y,54,Color.yellow);
        }
        Label(36,CenterY+170,note,16);
    }
    void Combat(float w)
    {
        float d=arena.RopeDistance,max=Mathf.Max(.01f,arena.MaxRange);
        Box(16,16,324,144,Panel);
        Label(30,24,"로프   "+arena.RopeStatus,20);
        Label(30,55,$"길이 {d:0.0} / {max:0.#}     기본 {arena.baseLength:0.#}",16);
        Box(32,92,288,8,Color.gray);
        Box(32,92,288*Mathf.Clamp01(d/max),8,d>arena.baseLength?Gold:Mint);
        Box(32+288*arena.baseLength/max,88,2,16,Color.white);
        Label(30,113,"몽둥이   "+arena.ClubStatus);
        float total=0;
        int count=0;
        foreach(var ball in arena.Targets)
            if(ball && ball.damageTaken>0) { total+=ball.damageTaken; count++; }
        Box(w-235,16,219,84,Panel);
        Label(w-222,23,$"누적 피해   {total:0.##}",20);
        Label(w-222,56,$"타격한 대상   {count} / {arena.Targets.Length}",16);
    }
    void ShaftInfo()
    {
        Vector3 pos=arena.player.transform.position;
        float end=Mathf.Max(.01f,shaft.bottom.transform.position.z);
        var next=shaft.bottom;
        Box(16,16,328,154,Panel);
        Label(30,23,shaft.StandingOn==shaft.bottom ? "바닥 도착" : shaft.StandingOn ? "발판 착지" : "낙하 중",20);
        Label(30,55,$"깊이 {pos.z:0.0} / {end:0.#}     속도 {shaft.FallSpeed:0.0}",16);
        Box(32,94,290,8,Color.gray);
        Box(32,94,290*Mathf.Clamp01(pos.z/end),8,Gold);
        foreach(var ledge in shaft.ledges)
        {
            if(!ledge || !ledge.enabled || !ledge.gameObject.activeInHierarchy) continue;
            float z=ledge.transform.position.z;
            Box(32+290*z/end,89,3,18,Color.white);
            if(z>pos.z && z<next.transform.position.z) next=ledge;
        }
        Bounds b=next.bounds;
        string dir=(pos.y<b.min.y?"위":pos.y>b.max.y?"아래":"")+
            (pos.x<b.min.x?"왼쪽":pos.x>b.max.x?"오른쪽":"");
        Label(30,119,shaft.StandingOn==shaft.bottom ? "R로 시작점 복귀" : next==shaft.bottom ? "다음 착지 지점   바닥" :
            $"다음 발판   {(dir==""?"현재 위치 유지":dir)}   ·   깊이 {next.transform.position.z:0.#}",16);
    }
}

