using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class ArenaHud
{
    enum Page { Map, Controls, Shop }
    Page page;
    static readonly string[] pages={"지도","조작법","상점"};
    int shopIndex,cargoStart;
    int PageCount=>arena.Dungeon.NearShop?3:2;
    static readonly (Expedition.Quick slot,string icon,string effect,int cost)[] products={
        (Expedition.Quick.Wood,"OakRod","공격력 +25%   넉백 +25%",5),
        (Expedition.Quick.Potion,"HeartFull","체력 +4",5),
        (Expedition.Quick.Iron,"IronRod","공격력 +50%   넉백 +40%",15),
        (Expedition.Quick.Basic,"WoodRod","기본 지급",0)
    };
    string receipt;
    Rect ShopRow(int index)=>new Rect(26,CenterY-136+index*87,338,80);
    void DrawShop(float h)
    {
        DungeonArt.Draw("PanelSteel",new Rect(0,0,390,h),26);
        Label(38,CenterY-237,"지상 상점",24);
        Label(38,CenterY-195,$"보유 금화   {arena.Dungeon.GoldBalance}",17);
        var right=new GUIStyle(text){alignment=TextAnchor.MiddleRight,fontSize=15};
        for(int i=0;i<products.Length;i++)
        {
            var item=products[i];
            var row=ShopRow(i);
            DungeonArt.Draw(shopIndex==i?"SlotSelected":"SlotNormal",row,19);
            DungeonArt.Draw(item.icon,new Rect(row.x+16,row.y+18,44,44));
            Label(row.x+70,row.y+10,Expedition.RodNames[(int)item.slot],17);
            Label(row.x+70,row.y+36,item.effect,14);
            bool owned=item.slot!=Expedition.Quick.Potion && arena.Run.Owns(item.slot);
            bool equipped=arena.Run.SlotAt(arena.Run.WeaponSlot)==item.slot;
            string price=equipped?"장착 중":owned?"장착":$"{item.cost} 금화";
            right.normal.textColor=owned?Mint:arena.Dungeon.GoldBalance>=item.cost?Gold:new Color(1,.58f,.5f);
            GUI.Label(new Rect(row.xMax-104,row.y+10,85,32),price,right);
        }
        Label(36,CenterY+219,receipt,16);
        Label(36,CenterY+260,DungeonInput.Hint("클릭 또는 ↑ ↓ · Enter로 구매 및 장착","방향키 선택   ·   A 구매 및 장착"),15);
    }

    void SelectPage(Page next)
    {
        page=next;
        dragging=-1;
        slide=0;
        if(page==Page.Map)arena.Dungeon.PrepareMap();
    }

    void UpdateMenu()
    {
        var k=Keyboard.current;
        var pad=Gamepad.current;
        bool toggle=k?.tabKey.wasPressedThisFrame==true || pad?.startButton.wasPressedThisFrame==true;
        if(arena.Run.Finished)return;
        if(!paused)
        {
            if(Time.timeScale<=0)return;
            if(k?.f2Key.wasPressedThisFrame==true || pad?.dpad.left.wasPressedThisFrame==true)hidden=!hidden;
            bool interact=!arena.Dungeon.InShaft && DungeonInput.Use && loot.Nearby && loot.Nearby.CanUse(arena);
            bool bagShortcut=DungeonInput.Bag;
            bool mapShortcut=DungeonInput.Map;
            bool shop=arena.Dungeon.NearShop && DungeonInput.Use;
            if(!toggle && !interact && !bagShortcut && !mapShortcut && !shop)return;
            if(interact && loot.Nearby.type==ArenaStation.Kind.Chest){loot.OpenChest();return;}
            station=interact?loot.Nearby:null;
            cargoStart=arena.Run.Sent;
            previousScale=Time.timeScale;
            paused=true;
            hidden=false;
            Time.timeScale=0;
            selected=0;
            note="";
            shopIndex=0;
            receipt="";
            inventory=bagShortcut || interact;
            slide=0;
            if(inventory)
            {
                stickHeld=pad!=null && pad.leftStick.ReadValue().sqrMagnitude>.32f;
                pointer=SlotRect(0).center;
            }
            else SelectPage(!mapShortcut && arena.Dungeon.NearShop?Page.Shop:Page.Map);
            return;
        }
        if(toggle || DungeonInput.Back || (inventory?DungeonInput.Bag:page==Page.Map && DungeonInput.Map))
        {
            if(inventory && Sending && arena.Run.Sent>cargoStart)arena.Dungeon.HoistBasket();
            station=null;
            inventory=false;
            dragging=-1;
            slide=0;
            arena.BlockMenuExit();
            Resume();
            return;
        }
        if(inventory)
        {
            slide=Mathf.MoveTowards(slide,1,Time.unscaledDeltaTime*5);
            bool padAction=pad!=null && (DungeonInput.Pad || pad.dpad.ReadValue().sqrMagnitude>.1f ||
                pad.leftStick.ReadValue().sqrMagnitude>.25f || pad.buttonSouth.wasPressedThisFrame ||
                pad.buttonWest.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame);
            if(padAction)PadInventory(pad);
            else if(Mouse.current!=null)InventoryInput(Mouse.current);
            return;
        }
        bool left=k?.leftArrowKey.wasPressedThisFrame==true || pad?.leftShoulder.wasPressedThisFrame==true || pad?.leftTrigger.wasPressedThisFrame==true;
        bool right=k?.rightArrowKey.wasPressedThisFrame==true || pad?.rightShoulder.wasPressedThisFrame==true || pad?.rightTrigger.wasPressedThisFrame==true;
        if(left!=right)SelectPage((Page)(((int)page+(left?-1:1)+PageCount)%PageCount));
        if(page==Page.Shop)
        {
            if(k?.upArrowKey.wasPressedThisFrame==true || pad?.dpad.up.wasPressedThisFrame==true)shopIndex=(shopIndex+products.Length-1)%products.Length;
            if(k?.downArrowKey.wasPressedThisFrame==true || pad?.dpad.down.wasPressedThisFrame==true)shopIndex=(shopIndex+1)%products.Length;
            bool buy=DungeonInput.ConfirmEnd;
            var mouse=Mouse.current;
            if(mouse!=null && (mouse.leftButton.wasPressedThisFrame || mouse.delta.ReadValue().sqrMagnitude>0))
            {
                var raw=mouse.position.ReadValue();
                var cursor=new Vector2(raw.x/Scale,(Screen.height-raw.y)/Scale);
                for(int i=0;i<products.Length;i++)
                {
                    if(!ShopRow(i).Contains(cursor))continue;
                    shopIndex=i;
                    buy|=mouse.leftButton.wasPressedThisFrame;
                    break;
                }
            }
            if(buy)receipt=arena.Dungeon.Purchase(shopIndex);
        }
    }

    void DrawMenu()
    {
        if(text==null)text=new GUIStyle(GUI.skin.label){font=font,alignment=TextAnchor.MiddleLeft,wordWrap=false};
        var old=GUI.matrix;
        var tint=GUI.color;
        float w=Screen.width/Scale,h=Screen.height/Scale,c=w*.5f;
        GUI.matrix=Matrix4x4.Scale(Vector3.one*Scale);
        GUI.color=Color.white;
        Box(0,0,w,h,new Color(.045f,.036f,.06f,(inventory || page==Page.Shop)?.48f:.96f));
        if(inventory){InventoryPanel(h);GUI.matrix=old;GUI.color=tint;return;}
        if(page==Page.Shop)DrawShop(h);
        var centered=new GUIStyle(text){alignment=TextAnchor.MiddleCenter};
        void Caption(float x,float y,string title,int size,Color color,float width=420)
        {
            centered.fontSize=size;
            centered.normal.textColor=color;
            GUI.Label(new Rect(x-width*.5f,y,width,36),title,centered);
        }
        Box(0,0,w,56,new Color(.065f,.05f,.075f,.99f));
        Caption(126,10,DungeonInput.Hint("←   →    탭 이동","LB / RB   ·   LT / RT"),16,Color.white);
        Caption(w-119,10,DungeonInput.Hint("Tab / Esc    닫기","Start / B    닫기"),16,Color.white);
        for(int i=0;i<PageCount;i++)
        {
            float x=c+(i-(PageCount-1)*.5f)*148;
            bool active=i==(int)page;
            Caption(x,10,pages[i],20,active?Gold:Color.white);
            if(active)Box(x-48,52,96,3,Gold);
        }
        if(page==Page.Map)
        {
            if(arena.Dungeon.InShaft)Caption(c,h*.5f,"착지하면 지도를 확인할 수 있습니다",19,Color.white);
            else
            {
                Caption(c,81,arena.Dungeon.Location,23,Gold);
                arena.Dungeon.DrawSurvey(new Rect(55,130,w-110,h-218));
                Caption(c-128,h-63,"■   내 위치",16,Mint);
                Caption(c,h-63,"■   작업대",16,Gold);
                Caption(c+128,h-63,"■   바구니",16,Color.white);
            }
        }
        if(page==Page.Controls)
        {
            Caption(c,h*.5f-245,"조작법",25,Gold);
            void Row(int n,string action,string key,string controller)
            {
                float y=h*.5f-190+n*38;
                Caption(c-240,y,action,18,Color.white);
                Caption(c,y,key,18,Mint);
                Caption(c+240,y,controller,18,Gold);
            }
            Row(0,"동작","키보드 · 마우스","게임패드");
            Row(1,"이동 · 조준","W A S D · 마우스","왼쪽 스틱");
            Row(2,"로프 발사 / 해제","우클릭 / Space","A / B");
            Row(3,"공격 · 선택한 회복약 사용","좌클릭","X");
            Row(4,"상호작용","E","LT");
            Row(5,"장비 변경 / 회복약 선택","Q / 슬롯 1~4","Y / LB");
            Row(6,"로프 사거리","G","RB");
            Row(7,"메뉴 열기 · 닫기","Tab","Start");
            Row(8,"탭 이동","← / →","LB / RB 또는 LT / RT");
            Row(9,"가방 / 지도","I / M","RT / View");
            Row(10,"가방 장착 / 해제","좌클릭 / 우클릭","A / X");
            Row(11,"로프 돌진","줄을 늘리고 우클릭 놓기","A 유지 중 왼스틱 놓기");
        }
        GUI.matrix=old;
        GUI.color=tint;
    }
}
