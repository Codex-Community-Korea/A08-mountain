using UnityEngine;
using System.Collections.Generic;

static class CreatureArt
{
    static readonly Dictionary<string,Sprite> sprites=new();
    public static Sprite Get(string name)
    {
        if(sprites.TryGetValue(name,out var sprite) && sprite) return sprite;
        foreach(var s in Resources.LoadAll<Sprite>("CaveCreatures")) sprites[s.name]=s;
        sprites["Bee"]=Resources.Load<Sprite>("ScarfBee");
        return sprites[name];
    }
    // Reuse the atlas UVs for movable parts without copying texture data.
    public static Sprite Slice(string source,string part,float x,float y,float width,float height)
    {
        if(sprites.TryGetValue(part,out var cached) && cached) return cached;
        var original=Get(source);
        var r=original.rect;
        var rect=new Rect(r.x+x*r.width,r.y+y*r.height,r.width*width,r.height*height);
        var s=Sprite.Create(original.texture,rect,Vector2.one*.5f,original.pixelsPerUnit,0,SpriteMeshType.FullRect);
        s.name=part;
        return sprites[part]=s;
    }
    public static void Set(SpriteRenderer r,string key,float height)
    {
        r.sprite=Get(key);
        PixelStyle.Apply(r,key switch {"Wing"=>14,"Mandibles"=>19,"Shell"=>16,"Bee"=>28,_=>23});
        r.transform.localScale=Vector3.one*(height/r.sprite.bounds.size.y);
    }
}
