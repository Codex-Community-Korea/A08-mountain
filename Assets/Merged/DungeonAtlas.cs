using UnityEngine;
using System.Collections.Generic;

public sealed partial class MergedDungeon
{
    Texture2D atlas;
    readonly HashSet<Vector2Int> explored=new();
    readonly HashSet<Vector2Int> visited=new();
    Vector2Int atlasOrigin;
    bool dirtyMap;

    void ClearSurvey()
    {
        explored.Clear();
        visited.Clear();
        dirtyMap=true;
    }

    void Survey()
    {
        if(falling)return;
        var here=Vector2Int.FloorToInt(Pos);
        if(!visited.Add(here))return;
        // Flood only connected ground within sight. Walls and holes stop discovery.
        var queue=new Queue<Vector2Int>();
        var seen=new HashSet<Vector2Int>{here};
        queue.Enqueue(here);
        void Visit(Vector2Int cell)
        {
            if((cell-here).sqrMagnitude<=81 && seen.Add(cell) && Ground((Vector2)cell+Vector2.one*.5f))
                queue.Enqueue(cell);
        }
        while(queue.Count>0)
        {
            var cell=queue.Dequeue();
            dirtyMap|=explored.Add(cell);
            Visit(cell+Vector2Int.left); Visit(cell+Vector2Int.right);
            Visit(cell+Vector2Int.up); Visit(cell+Vector2Int.down);
        }
    }

    public void PrepareMap()
    {
        if(falling)return;
        Survey();
        if(!dirtyMap && atlas)return;
        var min=Vector2Int.FloorToInt(Pos);
        var max=min;
        foreach(var p in explored){min=Vector2Int.Min(min,p);max=Vector2Int.Max(max,p);}
        atlasOrigin=min-Vector2Int.one*3;
        var size=max-min+Vector2Int.one*7;
        if(atlas)Destroy(atlas);
        atlas=new Texture2D(size.x,size.y,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        var pixels=new Color32[size.x*size.y];
        foreach(var p in explored)
        {
            var q=p-atlasOrigin;
            pixels[q.y*size.x+q.x]=new Color32(168,151,136,255);
        }
        atlas.SetPixels32(pixels);
        atlas.Apply(false,true);
        dirtyMap=false;
    }

    public void DrawSurvey(Rect area)
    {
        if(!atlas || falling)return;
        float scale=Mathf.Min(21,Mathf.Min(area.width/atlas.width,area.height/atlas.height));
        var rect=new Rect(Vector2.zero,new Vector2(atlas.width,atlas.height)*scale);
        rect.center=area.center;
        GUI.DrawTexture(rect,atlas);
        void Pin(Vector2 point,Color color,float width)
        {
            Vector2 local=point-(Vector2)atlasOrigin;
            var center=new Vector2(rect.x+local.x*scale,rect.yMax-local.y*scale);
            var marker=new Rect(0,0,width+4,width+4){center=center};
            GUI.color=new Color(.1f,.08f,.12f);
            GUI.DrawTexture(marker,Texture2D.whiteTexture);
            marker.size=Vector2.one*width;marker.center=center;
            GUI.color=color;
            GUI.DrawTexture(marker,Texture2D.whiteTexture);
            GUI.color=Color.white;
        }
        if(bench && explored.Contains(Vector2Int.FloorToInt(bench.transform.position)))
            Pin(bench.transform.position,new Color(1,.75f,.32f),10);
        if(lift && lift.isActiveAndEnabled && explored.Contains(Vector2Int.FloorToInt(lift.transform.position)))
            Pin(lift.transform.position,Color.white,10);
        Pin(Pos,new Color(.35f,.95f,.83f),12);
    }
}
