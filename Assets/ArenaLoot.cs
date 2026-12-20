using UnityEngine;
using System.Collections.Generic;

public sealed class ArenaLoot : MonoBehaviour
{
    RopeArena arena;
    Sprite square;
    readonly List<(Transform obj, Expedition.Item item, float born, Vector2 origin)> drops=new();
    public ArenaStation[] Stations {get; private set;}
    public ArenaStation Nearby {get; private set;}
    float messageUntil;
    string message;
    public string Message => Time.time<messageUntil ? message : "";
    void Awake()
    {
        arena=GetComponent<RopeArena>();
        var tex=Texture2D.whiteTexture;
        square=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f),tex.width);
        Stations=FindObjectsByType<ArenaStation>();
        if(Stations.Length==0 && gameObject.scene.name=="ControlTest")
            Stations=new[]{Station(ArenaStation.Kind.Bench,-3),Station(ArenaStation.Kind.Lift,3)};
    }
    Transform Marker(string label,Vector2 pos,Color color,Vector2 size)
    {
        var art=new GameObject(label).AddComponent<SpriteRenderer>();
        art.transform.SetParent(transform,true);
        art.transform.position=pos;
        art.transform.localScale=new Vector3(size.x,size.y,1);
        art.sprite=square;
        art.color=color;
        art.sortingOrder=4;
        return art.transform;
    }
    ArenaStation Station(ArenaStation.Kind type,float x)
    {
        bool bench=type==ArenaStation.Kind.Bench;
        var obj=Marker(type.ToString(),arena.player.position+new Vector2(x,0),
            bench?Color.cyan:new Color(1,.65f,.2f),bench?new Vector2(1.4f,.65f):new Vector2(.22f,1.5f));
        var station=obj.gameObject.AddComponent<ArenaStation>();
        station.type=type;
        return station;
    }
    public void Drop(Vector2 pos,Expedition.Item item)
    {
        var obj=Marker("Byproduct",pos,Color.yellow,Vector2.one*.55f);
        drops.Add((obj,item,Time.time,pos));
    }
    public void ResetDrops()
    {
        foreach(var d in drops) if(d.obj) Destroy(d.obj.gameObject);
        drops.Clear();
        messageUntil=0;
    }
    void Update()
    {
        if(Time.timeScale==0) return;
        Nearby=null;
        if(!arena.isActiveAndEnabled || arena.Run.Dead) return;
        foreach(var station in Stations)
            if(station && station.CanUse(arena)) { Nearby=station; break; }
        for(int i=drops.Count-1;i>=0;i--)
        {
            var d=drops[i];
            if(!d.obj) { drops.RemoveAt(i); continue; }
            float t=Mathf.Clamp01((Time.time-d.born)/.32f);
            d.obj.position=d.origin+Vector2.up*(2.6f*t*(1-t));
            if(t<1 || Vector2.Distance(d.obj.position,arena.player.position)>.95f) continue;
            messageUntil=Time.time+1.3f;
            if(!arena.Run.TryAdd(d.item)) { message="인벤토리 가득 참"; continue; }
            message="부산물 획득  +1";
            Destroy(d.obj.gameObject);
            drops.RemoveAt(i);
        }
    }
    void OnDestroy() { if(square) Destroy(square); }
}
