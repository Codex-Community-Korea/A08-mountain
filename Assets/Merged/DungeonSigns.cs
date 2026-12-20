using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class MergedDungeon
{
    [System.Serializable]
    sealed class Guide
    {
        [Tooltip("0 지상, 1~10 지하, 11 튜토리얼")]
        [Range(0,11)] public int layer;
        public string title;
        [TextArea(1,3)] public string keyboard;
        [TextArea(1,3)] public string gamepad;
        public SpriteRenderer art;
        public string Text=>string.IsNullOrEmpty(gamepad)?keyboard:DungeonInput.Hint(keyboard,gamepad);
    }
    [SerializeField] Guide[] guides;
    Guide reading;
    [Header("시작 지점")]
    [InspectorName("무기 부품 상자")] public bool starterChestEnabled=true;
    [InspectorName("층 이동 표지판")] public bool travelSignEnabled=true;
    Guide parts,travel;
    int destination,claimed;
    static readonly Expedition.Item[] starterParts={
        Expedition.Item.Byproduct,Expedition.Item.Mushroom,Expedition.Item.Spine
    };
    void BuildStartGuides()
    {
        var template=System.Array.Find(guides,g=>g.layer==0 && g.art);
        if(template==null)return;
        Guide Add(string name,float x)
        {
            var art=Instantiate(template.art,template.art.transform.parent);
            art.name=name;
            art.transform.position=new Vector3(x,-.65f,template.art.transform.position.z);
            var guide=new Guide{art=art,title=name};
            System.Array.Resize(ref guides,guides.Length+1);
            guides[guides.Length-1]=guide;
            return guide;
        }
        parts=Add("무기 부품 상자",-1.85f);
        travel=Add("층 이동 표지판",1.85f);
    }
    void ResetStartGuides()
    {
        claimed=0;
        destination=1;
        if(parts==null)return;
        DungeonArt.Fit(parts.art,"Chest",1.55f);
        SyncStartGuides();
    }
    void SyncStartGuides()
    {
        if(parts==null)return;
        if(parts.art.gameObject.activeSelf!=starterChestEnabled)parts.art.gameObject.SetActive(starterChestEnabled);
        if(travel.art.gameObject.activeSelf!=travelSignEnabled)travel.art.gameObject.SetActive(travelSignEnabled);
    }
    void TakeParts()
    {
        while(claimed<starterParts.Length && Run.TryAdd(starterParts[claimed]))
        {
            var item=starterParts[claimed++];
            loot.Acquired(Expedition.ItemIcons[(int)item],Expedition.ItemNames[(int)item]);
        }
        bool done=claimed==starterParts.Length;
        if(done)DungeonArt.Fit(parts.art,"ChestOpen",1.55f);
        parts.keyboard=done?"파리 날개, 버섯, 가시를 챙겼다.\n[I]로 가방을 열고 부품을 클릭해 보자.":"가방이 꽉 찼다. 한 칸 비우고 다시 열자.";
        parts.gamepad=done?"파리 날개, 버섯, 가시를 챙겼다.\n[RT]로 가방을 열고 [A]로 부품을 달자.":parts.keyboard;
        reading=parts;
    }
    void Travel()
    {
        Vector2 origin=destination==1?Entry:ShaftOrigin(destination-1);
        for(int i=0;i<1600;i++)
        {
            float angle=i*2.399963f;
            Vector2 p=origin+Mathf.Sqrt(i)*.55f*new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
            bool safe=Has(destination,p);
            for(int j=0;safe && j<8;j++)
                safe=Has(destination,p+.8f*new Vector2(Mathf.Cos(j*Mathf.PI/4),Mathf.Sin(j*Mathf.PI/4)));
            if(!safe)continue;
            foreach(Transform post in postLayouts[destination])
                if(Vector2.Distance(p,post.position)<2){safe=false;break;}
            if(!safe)continue;
            arena.StopForFall();
            arena.Effects.ResetFloor();
            foreach(var enemy in arena.Targets)enemy.gameObject.SetActive(false);
            floor=destination;
            target=departure=PlaneOf(floor);
            depth=target*Height;
            hole=origin;
            landings++;
            Run.TravelToFloor(floor);
            Place(p);
            Enter();
            return;
        }
        travel.keyboard=travel.gamepad="안전한 도착 지점을 찾지 못했습니다.";
    }
    GUIStyle signText,signKey;
    readonly GUIContent signContent=new();

    void DrawSign(Guide board,float w,float h,float scale)
    {
        var bounds=board.art.bounds;
        Vector3 anchor=arena.view.WorldToScreenPoint(new Vector3(bounds.center.x,bounds.max.y,bounds.center.z));
        if(anchor.z<=0)return;
        if(signText==null)
        {
            signText=new GUIStyle(label){fontSize=18,wordWrap=true,padding=new RectOffset(),richText=false};
            signText.normal.textColor=new Color32(43,43,46,255);
            signKey=new GUIStyle(signText){fontSize=17,fontStyle=FontStyle.Bold,wordWrap=false};
        }
        bool open=reading==board;
        var style=open?signText:signKey;
        signContent.text=open?board.Text:DungeonInput.Hint("E","LT");
        if(open && board==travel && string.IsNullOrEmpty(travel.keyboard))
            signContent.text=$"지하 {destination}층\n"+DungeonInput.Hint("↑ ↓ 선택   E 이동   Esc 취소","방향패드 ↑ ↓ 선택   LT 이동   B 취소");
        float width=open?Mathf.Clamp(style.CalcSize(signContent).x+38,140,382):DungeonInput.Pad?44:32;
        float height=open?Mathf.Ceil(style.CalcHeight(signContent,width-36))+28:32;
        float center=anchor.x/scale;
        float x=Mathf.Round(Mathf.Clamp(center-width/2,12,w-width-12));
        float y=Mathf.Round(Mathf.Clamp(h-anchor.y/scale-height-(open?24:10),12,h-height-104));
        Color old=GUI.color;
        Color32 edge=new(61,61,65,255),gray=new(187,187,191,255),paper=new(250,250,250,255);
        void Pixel(float left,float top,float dx,float dy,Color color)
        {
            GUI.color=color;
            GUI.DrawTexture(new Rect(left,top,dx,dy),Texture2D.whiteTexture);
        }
        // Stepped corners, a grey bottom edge and a short tail aligned with the sign.
        void Frame(float inset,float bottom,Color color)
        {
            float l=x+inset,t=y+inset,a=width-inset*2,b=height-inset-bottom;
            Pixel(l+6,t,a-12,b,color);
            Pixel(l+3,t+3,a-6,b-6,color);
            Pixel(l,t+6,a,b-12,color);
        }
        Frame(0,0,edge);
        Frame(3,3,gray);
        Frame(3,6,paper);
        if(open)
        {
            float tx=Mathf.Round(Mathf.Clamp(center,x+19,x+width-19));
            for(int i=0;i<4;i++)
            {
                float r=12-3*i;
                Pixel(tx-r,y+height-3+i*3,r*2,3,edge);
                if(i<3)Pixel(tx-r+3,y+height-3+i*3,r*2-6,3,gray);
            }
        }
        GUI.color=Color.white;
        float pad=open?18:3;
        GUI.Label(new Rect(x+pad,y,width-2*pad,height-3),signContent,style);
        GUI.color=old;
    }

    Guide NearestSign()
    {
        if(falling || finished || loot.Nearby || NearShop)return null;
        int active=training?11:floor;
        Guide nearest=null;
        float distance=2.65f*2.65f;
        foreach(var board in guides)
        {
            if(board==parts && claimed==starterParts.Length && reading!=parts)continue;
            if(!board.art || !board.art.enabled || !board.art.gameObject.activeInHierarchy || board.layer!=active)continue;
            float d=((Vector2)board.art.transform.position-Pos).sqrMagnitude;
            if(d>=distance)continue;
            nearest=board;
            distance=d;
        }
        return nearest;
    }
    bool HandleSign()
    {
        if(floor==0)SyncStartGuides();
        var board=NearestSign();
        if(reading!=board)reading=null;
        if(reading!=null && DungeonInput.Back){reading=null;return false;}
        if(reading!=null && reading==travel)
        {
            var k=Keyboard.current;
            var pad=Gamepad.current;
            if(k?.upArrowKey.wasPressedThisFrame==true || pad?.dpad.up.wasPressedThisFrame==true)
                destination=destination==1?Goal:destination-1;
            if(k?.downArrowKey.wasPressedThisFrame==true || pad?.dpad.down.wasPressedThisFrame==true)
                destination=destination%Goal+1;
        }
        if(board==null || !DungeonInput.Use || !Ground(Pos))return false;
        if(board==parts && reading==null){TakeParts();return true;}
        if(board==travel)
        {
            if(reading==travel && string.IsNullOrEmpty(travel.keyboard)){Travel();return true;}
            travel.keyboard=travel.gamepad="";
        }
        reading=reading==null?board:null;
        return true;
    }
}

