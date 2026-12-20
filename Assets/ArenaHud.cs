using UnityEngine;
using UnityEngine.InputSystem;

// Separate from RopeArena so the shaft HUD survives the combat handoff.
[DefaultExecutionOrder(-100)]
public sealed partial class ArenaHud : MonoBehaviour
{
    RopeArena arena;
    TemporaryFall shaft;
    bool paused, showPad, hidden;
    Texture2D keyboardDiagram, padDiagram;
    public bool Hidden=>hidden || (paused && !inventory);
    bool inventory;
    ArenaLoot loot;
    ArenaStation station;
    int dragging=-1,selected;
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
        if(arena.Dungeon){UpdateMenu();return;}
        slide=Mathf.MoveTowards(slide,inventory?1:0,Time.unscaledDeltaTime*5);
        var k=Keyboard.current;
        var pad=Gamepad.current;
        if(arena.Run.Finished) { hidden=false; return; }
        if(inventory)
        {
            if(DungeonInput.Back || DungeonInput.Bag || k?.eKey.wasPressedThisFrame==true)
            {
                inventory=false;
                dragging=-1;
                Resume();
            }
            else if(slide>=1 && DungeonInput.Pad) PadInventory(pad);
            else if(slide>=1 && Mouse.current!=null) InventoryInput(Mouse.current);
            return;
        }
        bool interact=DungeonInput.Use && loot.Nearby && loot.Nearby.CanUse(arena);
        if((DungeonInput.Bag || interact) && !paused && Time.timeScale>0)
        {
            if(interact && loot.Nearby.type==ArenaStation.Kind.Chest) { loot.OpenChest(); return; }
            station=interact ? loot.Nearby : null;
            selected=0;
            inventory=true;
            hidden=false;
            note="";
            previousScale=Time.timeScale;
            paused=true;
            Time.timeScale=0;
            return;
        }
        bool guide=k?.f1Key.wasPressedThisFrame==true || pad?.dpad.up.wasPressedThisFrame==true;
        bool menu=k?.escapeKey.wasPressedThisFrame==true || pad?.startButton.wasPressedThisFrame==true;
        if(paused)
        {
            if(guide || menu || DungeonInput.Back){ Resume(); return; }
            if(k?.tabKey.wasPressedThisFrame==true)showPad=!showPad;
            if(k?.leftArrowKey.wasPressedThisFrame==true || pad?.leftShoulder.wasPressedThisFrame==true || pad?.dpad.left.wasPressedThisFrame==true)showPad=false;
            if(k?.rightArrowKey.wasPressedThisFrame==true || pad?.rightShoulder.wasPressedThisFrame==true || pad?.dpad.right.wasPressedThisFrame==true)showPad=true;
            var mouse=Mouse.current;
            if(mouse?.leftButton.wasPressedThisFrame==true)
            {
                Vector2 cursor=mouse.position.ReadValue();
                var rect=DiagramRect();
                Vector2 uv=Rect.PointToNormalized(rect,new Vector2(cursor.x,Screen.height-cursor.y));
                if(uv.y<.12f && uv.x>.27f && uv.x<.73f)showPad=uv.x>.5f;
            }
            return;
        }
        if(k?.f2Key.wasPressedThisFrame==true || pad?.dpad.left.wasPressedThisFrame==true)hidden=!hidden;
        if((guide || menu) && Time.timeScale>0)
        {
            showPad=DungeonInput.Pad;
            previousScale=Time.timeScale;
            paused=true;
            Time.timeScale=0;
        }
    }
    static Rect DiagramRect()
    {
        float width=Mathf.Min(Screen.width,Screen.height*16f/9);
        float height=width*9/16;
        return new Rect((Screen.width-width)/2,(Screen.height-height)/2,width,height);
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
        if(color==Panel) { DungeonArt.Draw("PanelWood",new Rect(x,y,w,h),h>100?19:10); return; }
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
        if(Event.current.type!=EventType.Repaint || !arena || !arena.player) return;
        if(arena.Dungeon && paused){DrawMenu();return;}
        if(arena.Dungeon && arena.Dungeon.InShaft)return;
        if(paused && !inventory)
        {
            if(!keyboardDiagram)keyboardDiagram=Resources.Load<Texture2D>("Controls_keys");
            if(!padDiagram)padDiagram=Resources.Load<Texture2D>("Controls_controller");
            Box(0,0,Screen.width,Screen.height,Color.black);
            GUI.DrawTexture(DiagramRect(),showPad?padDiagram:keyboardDiagram);
            return;
        }
        if(shaft && shaft.isActiveAndEnabled) shaft.DrawRush();
        if(hidden&&!paused) return;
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
        if(arena.Dungeon && !Hidden && !paused && slide<=0)
        {
            var run=arena.Run;
            for(int i=0;i<Expedition.MaxHp;i++)
                DungeonArt.Draw(i<run.Hp?"HeartFull":"HeartEmpty",new Rect(18+i*21,18,20,20));
            Label(20,40,arena.Dungeon.Location,16);
            if(loot.Nearby)
            {
                var q=arena.view.WorldToScreenPoint(loot.Nearby.transform.position);
                float x=q.x/Scale-47,y=h-q.y/Scale-58;
                Box(x,y,loot.Nearby.type==ArenaStation.Kind.Lift?160:94,32,new Color(.06f,.045f,.065f,.8f));
                Label(x+10,y,DungeonInput.Hint("E  ","LT  ")+loot.Nearby.Title,16);
            }
            Label(20,68,arena.RopeDistance>0?arena.RopeStatus:DungeonInput.Hint("Tab  메뉴    I  가방","Start  메뉴    RT  가방"),15);
            if(loot.Message!="")Label(w/2-83,h-155,loot.Message,16);
        }
        else if(!arena.Dungeon && !hidden && slide<=0)
        {
            if(falling) ShaftInfo(); else Combat(w);
            Health(falling);
            if(!falling) WorldLabels(w,h);
            Box(16,h-52,826,38,Panel);
            DungeonArt.Draw("Backpack",new Rect(700,h-47,26,26));
            Label(733,h-49,DungeonInput.Hint("I  인벤토리","RT  인벤토리"),16);
            Label(28,h-49,DungeonInput.Pad ? (falling?"LS 공중 이동   LT 층 진입   Start 일시정지":
                "A 로프    X 공격    B 해제    RB 사거리    ↑ 도움말    Start 일시정지") : falling ? "WASD  공중 이동     E  층 진입     F1  도움말     Esc  일시정지" :
                "우클릭  로프     좌클릭  공격     Space  해제     F1  도움말     F2  UI 숨김     Esc  일시정지",16);
        }
        if(slide>0) InventoryPanel(h);
        if(arena.Run.Finished)
        {
            Box(w/2-210,h/2-74,420,148,Panel);
            Label(w/2-183,h/2-55,arena.Run.Won?"탐험 성공   ·   4층 보스 처치":"탐험 종료   ·   체력 소진",23);
            Label(w/2-183,h/2-14,$"전투 층   {arena.Run.Floor}층     지상 전송   {arena.Run.Sent}개");
            Label(w/2-183,h/2+25,DungeonInput.Hint("Enter  새 탐험","A  새 탐험"));
        }
        GUI.matrix=matrix;
        GUI.color=tint;
    }
    void Health(bool falling)
    {
        var run=arena.Run;
        Box(16,178,328,110,Panel);
        Label(30,184,$"체력   {run.Hp} / {Expedition.MaxHp}",19);
        for(int i=0;i<Expedition.MaxHp;i++)
            DungeonArt.Draw(i<run.Hp?"HeartFull":"HeartEmpty",new Rect(33+i*29,216,25,25));
        string info=run.WeaponName+(run.Equipped is Expedition.Item charm?$" + {Expedition.ItemNames[(int)charm]}  {run.Durability(run.WeaponSlot)}":"");
        if(falling) info=run.Drop==0 ? "한 층씩 착지하면 피해 없음" :
            $"최근 착지   {run.Drop}층 낙하   ·   피해 {run.LastDamage}";
        DungeonArt.Draw(run.WeaponIcon,new Rect(31,244,30,30));
        Label(68,243,info,16);
    }
    void WorldLabels(float w,float h)
    {
        foreach(var obj in loot.Stations)
        {
            if(!obj || !obj.isActiveAndEnabled || (obj.type==ArenaStation.Kind.Chest && arena.Run.HasThunder)) continue;
            var screen=arena.view.WorldToScreenPoint(obj.transform.position);
            if(screen.z<=0) continue;
            float x=screen.x/Scale-46,y=h-screen.y/Scale-55;
            Box(x,y,92,30,Panel);
            Label(x+9,y-1,(obj==loot.Nearby?DungeonInput.Hint("E  ","LT  "):"")+obj.Title,16);
        }
        Box(w-235,106,219,45,Panel);
        DungeonArt.Draw("Backpack",new Rect(w-220,114,28,28));
        Label(w-185,112,$"전리품   {arena.Run.Used} / {arena.Run.Capacity}칸",17);
        if(loot.Message!="")
        {
            Box(w/2-110,h-114,220,40,Panel);
            Label(w/2-90,h-110,loot.Message);
        }
    }
    Rect SlotRect(int i) => new Rect(PanelX+64+i%2*140,CenterY-112+i/2*140,122,122);
    Rect DropRect=>new Rect(36,CenterY-100,288,200);
    bool Sending=>station && station.type==ArenaStation.Kind.Lift;
    void SendCargo(int index)
    {
        if(arena.Run.At(index) is not Expedition.Item item){note="빈칸입니다";return;}
        int price=Expedition.SalePrice(item);
        if(price==0){note="부산물만 보낼 수 있습니다";return;}
        note=station.Use(arena,index)?$"{Expedition.ItemNames[(int)item]} 담음   ·   +{price} 금화 예정":"전송할 수 없습니다";
    }
    void ChangeTip(int index)
    {
        var run=arena.Run;
        if(index<0)
            note=!run.Equipped.HasValue?"장신구 없음":run.Detach()?"장신구 해제":"가방에 빈칸이 필요합니다";
        else note=run.Attach(index)?"장신구 장착":"빈칸입니다";
    }
    bool stickHeld;
    void PadInventory(Gamepad pad)
    {
        dragging=-1;
        int count=arena.Run.Capacity;
        var stick=pad.leftStick.ReadValue();
        if(stick.sqrMagnitude<.09f)stickHeld=false;
        bool flick=!stickHeld && stick.sqrMagnitude>.32f;
        if(flick)stickHeld=true;
        bool horizontal=Mathf.Abs(stick.x)>Mathf.Abs(stick.y);
        if(pad.dpad.up.wasPressedThisFrame || (flick && !horizontal && stick.y>0))selected-=2;
        else if(pad.dpad.down.wasPressedThisFrame || (flick && !horizontal && stick.y<0))selected+=2;
        else if(pad.dpad.left.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame || (flick && horizontal))selected^=1;
        selected=(selected+count)%count;
        pointer=SlotRect(selected).center;
        if(!Sending && pad.buttonNorth.wasPressedThisFrame)arena.Run.NextWeapon();
        if(!Sending && pad.buttonWest.wasPressedThisFrame)ChangeTip(-1);
        if(!pad.buttonSouth.wasPressedThisFrame)return;
        if(Sending)SendCargo(selected);
        else ChangeTip(selected);
    }
    void InventoryInput(Mouse mouse)
    {
        var pos=mouse.position.ReadValue();
        pointer=new Vector2(pos.x/Scale,(Screen.height-pos.y)/Scale);
        if(!Sending)
        {
            if(Keyboard.current?.qKey.wasPressedThisFrame==true)arena.Run.NextWeapon();
            if(mouse.rightButton.wasPressedThisFrame)ChangeTip(-1);
        }
        if(mouse.leftButton.wasPressedThisFrame)
        {
            for(int i=0;i<arena.Run.Capacity;i++)
                if(SlotRect(i).Contains(pointer))
                {
                    if(!Sending)ChangeTip(i);
                    else if(arena.Run.At(i).HasValue)dragging=i;
                }
        }
        if(dragging>=0 && !mouse.leftButton.isPressed)
        {
            if(Sending && DropRect.Contains(pointer))SendCargo(dragging);
            dragging=-1;
        }
    }
    void InventoryPanel(float h)
    {
        var run=arena.Run;
        float x=PanelX;
        DungeonArt.Draw("PanelSteel",new Rect(x,0,390,h),26);
        DungeonArt.Draw("Backpack",new Rect(x+285,CenterY-240,60,60));
        Label(x+38,CenterY-236,"가방",24);
        DungeonArt.Draw(run.WeaponIcon,new Rect(x+46,CenterY+174,52,52));
        string title=run.WeaponName;
        if(run.Equipped is Expedition.Item charm)
        {
            DungeonArt.Draw(run.CharmIcon(run.WeaponSlot),new Rect(x+73,CenterY+168,30,30));
            title+=" + "+Expedition.ItemNames[(int)charm];
            Label(x+108,CenterY+199,$"{Expedition.Benefits[(int)charm]}   {run.Durability(run.WeaponSlot)}/{Expedition.Life[(int)charm]}",15);
        }
        else Label(x+108,CenterY+199,$"공격력 ×{run.Power:0.##}   ·   넉백 ×{run.Knockback:0.##}",15);
        Label(x+108,CenterY+170,title,17);
        Label(x+38,CenterY-186,$"{run.Used} / {run.Capacity}칸    "+(arena.Dungeon?DungeonInput.Hint("I · Esc 닫기","스틱 / 방향키 선택 · B 닫기"):DungeonInput.Hint("I · Esc 닫기","방향키 선택 · B 닫기")),16);
        if(!Sending)Label(x+38,CenterY-153,DungeonInput.Hint("좌클릭 장착   우클릭 해제   Q 막대 변경","A 장착   X 해제   Y 막대 변경"),15);
        for(int i=0;i<run.Capacity;i++)
        {
            Rect r=SlotRect(i);
            DungeonArt.Draw(r.Contains(pointer)?"SlotSelected":"SlotNormal",r,22);
            Label(r.x+16,r.y+10,(i+1).ToString(),15);
            if(run.At(i) is Expedition.Item item && dragging!=i)
            {
                DungeonArt.Draw(Expedition.ItemIcons[(int)item],new Rect(r.x+31,r.y+20,60,60));
                string detail=Sending?(Expedition.SalePrice(item)>0?$"{Expedition.SalePrice(item)}G":"판매 불가"):run.Remaining(i).ToString();
                Label(r.x+10,r.y+77,$"{Expedition.ItemNames[(int)item]}  {detail}",14);
            }
        }
        if(!Sending)
        {
            Label(x+38,CenterY+244,note,15);
            for(int i=0;i<run.Capacity;i++)
                if(SlotRect(i).Contains(pointer) && run.At(i) is Expedition.Item hover)
                    Label(x+38,CenterY-280,Expedition.Benefits[(int)hover],16);
            return;
        }
        Box(0,CenterY-233,360,466,Panel);
        Label(36,CenterY-200,station.Title,24);
        {
            Label(36,CenterY-152,$"누적 {run.Sent}개    ·    판매 예정 {run.SaleGold} 금화",17);
            DungeonArt.Draw(dragging>=0&&DropRect.Contains(pointer)?"SlotSelected":"SlotNormal",DropRect,25);
            if(arena.Dungeon)arena.Dungeon.DrawBasketIcon(new Rect(132,CenterY-70,96,96));
            else DungeonArt.Draw("CargoLift",new Rect(132,CenterY-70,96,96));
            Label(65,CenterY+34,DungeonInput.Hint("부산물을 여기로 끌어 놓기","방향키로 선택 후 A로 담기"),17);
            if(dragging>=0 && run.At(dragging) is Expedition.Item held) DungeonArt.Draw(Expedition.ItemIcons[(int)held],new Rect(pointer.x-27,pointer.y-27,54,54));
        }
        if(arena.Dungeon)
            {
                int count=run.Sent-cargoStart;
                for(int i=0;i<count;i++)
                    DungeonArt.Draw(Expedition.ItemIcons[(int)run.SentItem(cargoStart+i)],new Rect(180-count*21+i*42,CenterY-12,38,38));
                Label(36,CenterY+107,"닫으면 지상으로 전송 · 탐험 종료 시 판매",15);
            }
            else Label(36,CenterY+120,"지상으로 전송",16);
        Label(36,CenterY+170,note,16);
    }
    void Combat(float w)
    {
        float d=arena.RopeDistance,max=Mathf.Max(.01f,arena.MaxRange);
        Box(16,16,324,144,Panel);
        DungeonArt.Draw("Lasso",new Rect(30,25,30,30));
        Label(66,24,"로프   "+arena.RopeStatus,20);
        Label(30,55,$"길이 {d:0.0} / {max:0.#}     기본 {arena.baseLength:0.#}",16);
        Box(32,92,288,8,Color.gray);
        Box(32,92,288*Mathf.Clamp01(d/max),8,d>arena.baseLength?Gold:Mint);
        Box(32+288*arena.baseLength/max,88,2,16,Color.white);
        Label(30,113,"몽둥이   "+arena.ClubStatus);
        int count=arena.Remaining;
        var boss=arena.Boss;
        Box(w-235,16,219,84,Panel);
        DungeonArt.Draw(boss?"Boss":"Fly",new Rect(w-78,35,46,46));
        Label(w-222,23,$"지하 {arena.Run.Floor}층  /  4층",20);
        Label(w-222,56,count==0?"층 클리어":$"남은 적   {count}마리",16);
        DungeonArt.Draw(boss?"PanelBoss":"PanelWood",new Rect(w/2-198,16,396,48),14);
        Label(w/2-182,24,boss ? $"보스 체력   {Mathf.Max(0,boss.maxHp-boss.damageTaken):0.#} / {boss.maxHp}     {(boss.Warning?"돌진 임박!":"보스를 처치하세요")}" :
            count==0 ? "층 클리어   ·   정비 후 위쪽 갱도로 이동" :
            $"적 처치 또는 위쪽 갱도로 도주   ·   추격 {Mathf.Min(2,count)}마리",17);
        if(arena.SafeUntil>Time.time) Label(176,184,"피격 보호",15);
    }
    void ShaftInfo()
    {
        Vector3 pos=arena.player.transform.position;
        float end=Mathf.Max(.01f,shaft.bottom.transform.position.z);
        var next=shaft.bottom;
        Box(16,16,328,154,Panel);
        DungeonArt.Draw("Descend",new Rect(30,24,30,30));
        Label(68,23,shaft.StandingOn==shaft.bottom ? "바닥 도착" : shaft.StandingOn ? "발판 착지" : "낙하 중",20);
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
        Label(30,119,shaft.CanEnter ? DungeonInput.Hint("E","LT")+$"   지하 {arena.Run.LastFloor+1}층 진입" : next==shaft.bottom ? "다음 착지 지점   바닥" :
            $"다음 발판   {(dir==""?"현재 위치 유지":dir)}   ·   깊이 {next.transform.position.z:0.#}",16);
    }
}

