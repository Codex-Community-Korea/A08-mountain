using UnityEngine;
using System.Collections.Generic;

// One shared lookup for world renderers and the immediate-mode HUD.
public sealed class DungeonArt : ScriptableObject
{
    public Sprite[] sprites;
    static readonly Dictionary<string,Sprite> cache=new();
    public static Sprite Get(string key)
    {
        if(key=="Mushroom" || key=="LowerLeg") return CreatureArt.Get(key);
        if(cache.TryGetValue(key,out var s) && s) return s;
        if(key=="WoodRod" || key=="OakRod" || key=="IronRod" || key=="Thorn" || key=="Silk" || key=="Battery")
            return cache[key]=GearSprite(key);
        foreach(var entry in Resources.Load<DungeonArt>("DungeonArt").sprites)
            if(entry) cache[entry.name]=entry;
        return cache[key];
    }
    // The hand, shaft and charm socket share the player's 26-cell diagonal.
    static Sprite GearSprite(string key)
    {
        const int n=26;
        Color32[] pixels=new Color32[n*n];
        Color32 C(uint v)=>new Color32((byte)(v>>16),(byte)(v>>8),(byte)v,255);
        Color32 ink=C(0x300e29), grip=C(0x7f302e),gold=C(0xf6ac37);
        if(key.EndsWith("Rod"))
        {
            bool iron=key=="IronRod", oak=key=="OakRod";
            Color32 dark=C(iron?0x363557u:oak?0x702f30u:0x883b2au);
            Color32 mid=C(iron?0x777999u:oak?0xad4e27u:0xc46532u);
            Color32 lit=C(iron?0xbabacfU:oak?0xf49639u:0xf29c58u);
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                int along=x+y, across=y-x;
                int width=along>=39?3:4;
                if(along<3 || along>47 || Mathf.Abs(across)>width)continue;
                bool rim=Mathf.Abs(across)>=width-1 || along<=4 || along>=46;
                bool band=along==15 || along==16 || ((oak||iron) && (along==36 || along==37));
                pixels[y*n+x]=rim?ink:band?gold:along<15?
                    ((along%5==0 || across<0)?grip:C(0xb45c37)):
                    across<0?dark:across>=2?lit:mid;
            }
        }
        else
        {
            string[] rows=key switch
            {
                "Battery"=>new[]{"....###....","...#ggg#...","..#######..",".#wwwwwww#.",".#bbbbbbs#.",".#bssswss#.",".#bsswwss#.",".#bswwwss#.",".#bwwwgss#.",".#bssggss#.",".#bssgsss#.",".#bbbbbbs#.",".#ggggggg#.","..#######.."},
                "Thorn"=>new[]{"..........##",".........#w#","........#ww#","...##..#wws#","...#w##wwss#","...#wwwbss#.","...#wwbbss#.","..#wwbbs###.","..#wbss#....",".#gbss#.....","#gg###......","###........."},
                _=>new[]{"...#####...","..#wwwww#..",".#wb###sw#.","#ww#...#bs#","#w#..##.#s#","#w#.##w##s#","#wb#wwb#bs#",".#wwbbsbs#.","..#bbsss#..","...#####..."}
            };
            for(int j=0;j<rows.Length;j++)for(int i=0;i<rows[j].Length;i++)
            {
                char ch=rows[j][i];
                Color32 color=ch switch {'#'=>ink,'g'=>gold,'w'=>C(0xffdfae),
                    'b'=>C(key=="Battery"?0x52d2e8u:0xb18378u),'s'=>C(0x414270),_=>default};
                int x=i+(n-rows[j].Length)/2,y=n-1-j-(n-rows.Length)/2;
                pixels[y*n+x]=color;
            }
        }
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,false){name=key,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        tex.SetPixels32(pixels);
        tex.Apply(false,true);
        var crop=key.EndsWith("Rod")?new Rect(0,0,n,n):new Rect(6,5,14,16);
        var result=Sprite.Create(tex,crop,Vector2.one*.5f,16,0,SpriteMeshType.FullRect);
        result.name=key;
        return result;
    }
    public static void Draw(string key,Rect dest,float border=0)
    {
        var s=Get(key);
        var r=s.rect;
        var tex=s.texture;
        void Paint(Rect dst,Rect src)
        {
            GUI.DrawTextureWithTexCoords(dst,tex,new Rect(src.x/tex.width,src.y/tex.height,src.width/tex.width,src.height/tex.height));
        }
        if(border<=0 || s.border.x==0)
        {
            float scale=Mathf.Min(dest.width/r.width,dest.height/r.height);
            Vector2 size=r.size*scale;
            PixelStyle.DrawIcon(s,new Rect(dest.center-size*.5f,size));
            return;
        }
        Color old=GUI.color;
        GUI.color*=key=="SlotSelected"?new Color(1,.89f,.69f):new Color(.86f,.79f,.76f);
        border=Mathf.Min(border,Mathf.Min(dest.width,dest.height)*.48f);
        float edge=s.border.x;
        for(int y=0;y<3;y++) for(int x=0;x<3;x++)
        {
            var dst=new Rect(x==0?dest.x:x==1?dest.x+border:dest.xMax-border,
                y==0?dest.y:y==1?dest.y+border:dest.yMax-border,
                x==1?dest.width-2*border:border,y==1?dest.height-2*border:border);
            var src=new Rect(x==0?r.x:x==1?r.x+edge:r.xMax-edge,
                y==0?r.yMax-edge:y==1?r.y+edge:r.y,
                x==1?r.width-2*edge:edge,y==1?r.height-2*edge:edge);
            Paint(dst,src);
        }
        GUI.color=old;
    }
    public static void Fit(SpriteRenderer r,string key,float size)
    {
        var sprite=Get(key);
        if(r.sprite!=sprite)
        {
            r.sprite=sprite;
            PixelStyle.Apply(r,key=="Workbench"?36:Mathf.Min(26,(int)sprite.rect.height));
        }
        var b=r.sprite.bounds.size;
        r.transform.localScale=Vector3.one*(size/Mathf.Max(b.x,b.y));
    }
}
