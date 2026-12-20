using UnityEngine;
using System.Collections.Generic;

// Shared per sprite so every creature uses the same pixel grid across poses.
static class PixelStyle
{
    static readonly Dictionary<(Object,int),Material> styles=new();
    static Material Style(Object key,Texture texture,Rect crop,int rows)
    {
        if(styles.TryGetValue((key,rows),out var m) && m) return m;
        m=new Material(Resources.Load<Shader>("SelectiveOutline"));
        m.name=key.name+" Selout";
        m.mainTexture=texture;
        m.SetVector("_Crop",new Vector4(crop.x/texture.width,crop.y/texture.height,crop.xMax/texture.width,crop.yMax/texture.height));
        m.SetVector("_Grid",new Vector4(Mathf.Max(1,Mathf.Round(rows*crop.width/crop.height)),rows,0,0));
        // Reuse the miner's plum contours, warm reds and cool workwear shadows.
        void Ramp(int shade,int mid,int lit,float weight)
        {
            Color Tone(int rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            m.SetColor("_Shade",Tone(shade));
            m.SetColor("_Mid",Tone(mid));
            m.SetColor("_Lit",Tone(lit));
            m.SetFloat("_Grade",weight);
        }
        switch(key.name.Split('_')[0])
        {
            case "ScarfBee": case "Bee": Ramp(0x6e3028,0xc7772d,0xeabd79,.68f); break;
            case "Wing": case "FlyWing": Ramp(0x393454,0x737299,0xa9adc6,.77f); break;
            case "Spider": case "UpperLeg": case "LowerLeg": Ramp(0x58273b,0x8b4555,0xf1a24a,.78f); break;
            case "Shell": Ramp(0x712927,0x9e412e,0xcb7548,.85f); break;
            case "Left jaw": case "Right jaw": case "Mandibles": Ramp(0x7e302d,0xd06233,0xfabc66,.72f); break;
            case "Cricket head": Ramp(0x594729,0x9c873a,0xe1bc63,.72f); break;
            case "Cricket": case "Cricket thorax": Ramp(0x403720,0x72652e,0xa28a43,.81f); break;
            case "Mushroom": Ramp(0x77312c,0xb85e3b,0xf5c18b,.74f); break;
            case "Cart": case "Rubble": Ramp(0x412731,0x745044,0x997261,.74f); break;
            case "Support": case "Workbench": case "Sign": case "NoticeBoard": case "Crates":
                Ramp(0x532725,0x8d492d,0xc57841,.81f); break;
            case "Lantern": case "Chest": case "ChestOpen": Ramp(0x722c21,0xb75a2e,0xf6b94c,.51f); break;
            case "Backpack": Ramp(0x302039,0x644044,0xd18a47,.40f); break;
            case "IronRod": case "WoodRod": case "OakRod": case "Battery": case "Thorn": case "Silk":
                m.SetFloat("_Blend",0); break;
        }
        styles[(key,rows)]=m;
        return m;
    }
    public static void Apply(SpriteRenderer r,int rows)
    {
        var s=r.sprite;
        r.sharedMaterial=Style(s,s.texture,s.rect,rows);
    }
    public static void DrawIcon(Sprite s,Rect dst)
    {
        var t=s.texture;
        var c=s.rect;
        var uv=new Rect(c.x/t.width,c.y/t.height,c.width/t.width,c.height/t.height);
        var style=Style(s,t,c,Mathf.Min(26,Mathf.RoundToInt(c.height)));
        Graphics.DrawTexture(dst,t,uv,0,0,0,0,GUI.color,style);
    }
    public static void Apply(MeshRenderer r,int rows)
    {
        var t=r.sharedMaterial.mainTexture;
        r.sharedMaterial=Style(t,t,new Rect(0,0,t.width,t.height),rows);
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset()
    {
        styles.Clear();
        Application.quitting-=Dispose;
        Application.quitting+=Dispose;
    }
    static void Dispose()
    {
        foreach(var m in styles.Values) if(m) Object.Destroy(m);
        styles.Clear();
    }
}
