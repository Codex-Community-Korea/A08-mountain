using UnityEngine;
using System.Collections.Generic;

public sealed class ArenaLoot : MonoBehaviour
{
    RopeArena arena;

    readonly List<(Transform obj, Expedition.Item item, float born, Vector2 origin)> drops=new();
    public ArenaStation[] Stations {get; private set;}
    public ArenaStation Nearby {get; private set;}
    float messageUntil;
    string message;
    readonly List<(string icon,string title,float born)> cards=new();
    Texture2D gradient;
    GUIStyle cardText;
    Font cardFont;
    public void Acquired(string icon,string title)
    {
        if(cards.Count>=4)cards.RemoveAt(0);
        cards.Add((icon,title,Time.time));
    }
    public void ClearCards()=>cards.Clear();
    void OnDestroy()
    {
        if(gradient)Destroy(gradient);
        if(cardFont)Destroy(cardFont);
    }
    void OnGUI()
    {
        if(Event.current.type!=EventType.Repaint || cards.Count==0 || Time.timeScale==0 ||
            arena.Run.Finished || GetComponent<ArenaHud>().Hidden)return;
        if(!gradient)
        {
            gradient=new Texture2D(128,1,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int i=0;i<128;i++)
            {
                float t=i/127f;
                float gray=Mathf.Lerp(.36f,.14f,t);
                gradient.SetPixel(i,0,new Color(gray,gray,gray,.76f*Mathf.SmoothStep(0,1,t*4)));
            }
            gradient.Apply(false,true);
            cardFont=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Apple SD Gothic Neo","Arial"},20);
            cardText=new GUIStyle(GUI.skin.label){font=cardFont,fontSize=17,alignment=TextAnchor.MiddleLeft};
            cardText.normal.textColor=Color.white;
        }
        var old=GUI.matrix;
        var tint=GUI.color;
        float scale=Mathf.Min(Screen.width/1120f,Screen.height/680f);
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        int row=0;
        for(int i=cards.Count-1;i>=0;i--)
        {
            var card=cards[i];
            float age=Time.time-card.born;
            if(age>=3.4f){cards.RemoveAt(i);continue;}
            float fade=Mathf.SmoothStep(0,1,age/.14f)*Mathf.Clamp01((3.4f-age)/.55f);
            float x=Screen.width/scale-256+22*(1-fade),y=Screen.height/scale-(arena.Dungeon?166:72)-row++*54;
            GUI.color=new Color(1,1,1,fade);
            GUI.DrawTexture(new Rect(x,y,240,48),gradient);
            DungeonArt.Draw(card.icon,new Rect(x+42,y+6,36,36));
            GUI.Label(new Rect(x+90,y,146,48),card.title+"  +1",cardText);
        }
        GUI.color=tint;GUI.matrix=old;
    }
    public string Message => Time.time<messageUntil ? message : "";
    void Awake()
    {
        arena=GetComponent<RopeArena>();
        var list=new List<ArenaStation>(FindObjectsByType<ArenaStation>());
        if(gameObject.scene.name=="ControlTest")
        {
            void Add(ArenaStation.Kind type,Vector2 offset,string key)
            {
                if(list.Exists(s=>s.type==type)) return;
                var s=Marker(key,arena.player.position+offset,1.55f).gameObject.AddComponent<ArenaStation>();
                s.type=type;
                list.Add(s);
            }
            Add(ArenaStation.Kind.Bench,Vector2.left*3,"Workbench");
            Add(ArenaStation.Kind.Lift,Vector2.right*3,"CargoLift");
            Add(ArenaStation.Kind.Chest,Vector2.down*3,"Chest");
        }
        Stations=list.ToArray();
    }
    Transform Marker(string key,Vector2 pos,float size)
    {
        var r=new GameObject(key).AddComponent<SpriteRenderer>();
        r.transform.SetParent(transform,true);
        r.transform.position=pos;
        DungeonArt.Fit(r,key,size);
        r.sortingOrder=4;
        return r.transform;
    }
    public void CharmBroken(Expedition.Item item)
    {
        message=Expedition.ItemNames[(int)item]+" 파손";
        messageUntil=Time.time+1.6f;
    }
    public ArenaStation CreateLift()=>CreateStation(ArenaStation.Kind.Lift,"CargoLift",2f);
    public ArenaStation CreateChest()=>CreateStation(ArenaStation.Kind.Chest,"Chest",1.55f);
    ArenaStation CreateStation(ArenaStation.Kind type,string icon,float size)
    {
        var station=Marker(icon,Vector2.zero,size).gameObject.AddComponent<ArenaStation>();
        station.type=type;
        var list=new List<ArenaStation>(Stations){station};
        Stations=list.ToArray();
        return station;
    }
    public void OpenChest()
    {
        if(!Nearby || Nearby.type!=ArenaStation.Kind.Chest) return;
        if(!Nearby.Use(arena,0)){message="가방에 빈칸이 필요합니다";messageUntil=Time.time+2;return;}
        DungeonArt.Fit(Nearby.GetComponent<SpriteRenderer>(),"ChestOpen",1.55f);
        Nearby=null;
        Acquired("Battery","배터리");
    }
    public void Drop(Vector2 pos,Expedition.Item item)
    {
        var obj=Marker(Expedition.ItemIcons[(int)item],pos,.65f);
        drops.Add((obj,item,Time.time,pos));
    }
    public void ResetDrops()
    {
        foreach(var d in drops) if(d.obj) Destroy(d.obj.gameObject);
        drops.Clear();
        Nearby=null;
        foreach(var s in Stations)
            if(s && s.type==ArenaStation.Kind.Chest)
            {
                if(!arena.Dungeon)s.gameObject.SetActive(!arena.Run.HasThunder);
                DungeonArt.Fit(s.GetComponent<SpriteRenderer>(),"Chest",1.55f);
            }
        messageUntil=0;
    }
    void Update()
    {
        if(Time.timeScale==0) return;
        Nearby=null;
        if(!arena.isActiveAndEnabled || arena.Run.Dead) return;
        foreach(var station in Stations)
            if(station && station.CanUse(arena) && (!Nearby ||
                Vector2.Distance(station.transform.position,arena.player.position) <
                Vector2.Distance(Nearby.transform.position,arena.player.position))) Nearby=station;
        for(int i=drops.Count-1;i>=0;i--)
        {
            var d=drops[i];
            if(!d.obj) { drops.RemoveAt(i); continue; }
            float t=Mathf.Clamp01((Time.time-d.born)/.32f);
            d.obj.position=d.origin+Vector2.up*(2.6f*t*(1-t));
            if(t<1 || Vector2.Distance(d.obj.position,arena.player.position)>.95f) continue;
            if(!arena.Run.TryAdd(d.item)) { message="인벤토리 가득 참";messageUntil=Time.time+1.3f;continue; }
            messageUntil=0;
            Acquired(Expedition.ItemIcons[(int)d.item],Expedition.ItemNames[(int)d.item]);
            Destroy(d.obj.gameObject);
            drops.RemoveAt(i);
        }
    }

}
