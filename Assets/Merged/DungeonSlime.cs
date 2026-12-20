using UnityEngine;

public sealed partial class MergedDungeon
{
    // Spider attacks leave short-lived patches. These never start a bridge trap.
    Sprite slimeArt;
    readonly SpriteRenderer[] pools=new SpriteRenderer[4];
    readonly float[] expiry=new float[4];
    int nextPool;

    static Sprite SlimeArt()
    {
        const int size=48;
        var texture=new Texture2D(size,size,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
        var pixels=new Color32[size*size];
        for(int y=0;y<size;y++)for(int x=0;x<size;x++)
        {
            float u=x-23.5f,v=y-23.5f,a=Mathf.Atan2(v,u);
            float d=Mathf.Sqrt(u*u+v*v)+1.5f*Mathf.Sin(5*a)+1.2f*Mathf.Sin(9*a);
            if(d>21)continue;
            bool glint=(u+8)*(u+8)+3*(v-10)*(v-10)<12 || (u-6)*(u-6)+(v+4)*(v+4)<4;
            pixels[y*size+x]=glint?new Color32(230,231,240,220):
                d>19?new Color32(190,185,208,206):new Color32(129,121,159,155);
        }
        texture.SetPixels32(pixels);texture.Apply(false,true);
        return Sprite.Create(texture,new Rect(0,0,size,size),Vector2.one*.5f,15,0,SpriteMeshType.FullRect);
    }
    public void SpillSilk(Vector2 p)
    {
        if(falling || finished || floor==0 || !Ground(p))return;
        if(!slimeArt)slimeArt=SlimeArt();
        int i=nextPool++%pools.Length;
        if(!pools[i])
        {
            var r=pools[i]=new GameObject("Spider | Sticky fluid").AddComponent<SpriteRenderer>();
            r.transform.SetParent(transform,false);
            r.sprite=slimeArt;
            r.sortingOrder=-6;
        }
        pools[i].transform.position=p;
        pools[i].transform.rotation=Quaternion.Euler(0,0,63*i);
        pools[i].enabled=true;
        pools[i].color=Color.white;
        expiry[i]=Time.time+3;
    }
    public bool OnSlime(Vector2 p)
    {
        for(int i=0;i<pools.Length;i++)
            if(pools[i] && expiry[i]>Time.time && (p-(Vector2)pools[i].transform.position).sqrMagnitude<1.96f)return true;
        return false;
    }
    void TickSlime()
    {
        for(int i=0;i<pools.Length;i++)
        {
            var r=pools[i];
            if(!r || !r.enabled)continue;
            float left=expiry[i]-Time.time;
            r.enabled=left>0;
            r.color=new Color(1,1,1,Mathf.Clamp01(left*2));
        }
    }
    void ClearSlime()
    {
        for(int i=0;i<pools.Length;i++)
        {
            expiry[i]=0;
            if(pools[i])pools[i].enabled=false;
        }
    }
}
