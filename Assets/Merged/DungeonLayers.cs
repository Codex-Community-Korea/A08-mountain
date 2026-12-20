using UnityEngine;
using UnityEngine.Tilemaps;

public sealed partial class MergedDungeon
{
    public Texture2D postSection;
    [Range(.5f,3f)] public float postHeight=2.2f;
    const int PostSteps=32;
    Sprite postTop,postBody;
    void StackPosts()
    {
        Sprite Slice(int bottom)=>Sprite.Create(postSection,new Rect(24,bottom,16,16),
            Vector2.one*.5f,16,0,SpriteMeshType.FullRect);
        postTop=Slice(43);
        postBody=Slice(25);
        foreach(Transform post in arena.pillars)
        {
            // Center the stack on the lasso pivot. The foot stays on the XY floor.
            foreach(var old in post.GetComponentsInChildren<SpriteRenderer>(true))old.enabled=false;
            for(int i=PostSteps;i>=0;i--)
            {
                float t=i/(float)PostSteps;
                var slice=new GameObject(i==0?"Anchor cap":"Trunk "+i).AddComponent<SpriteRenderer>();
                slice.transform.SetParent(post,false);
                slice.transform.localPosition=Vector3.forward*(postHeight*(t-.5f)/post.lossyScale.z);
                slice.sprite=i==0?postTop:postBody;
                slice.sortingOrder=t<.5f?2-Mathf.FloorToInt(t*6):-2-Mathf.FloorToInt((t-.5f)*12);
                PixelStyle.Apply(slice,16);
                float shade=1-t*.55f;
                slice.color=new Color(shade,shade,shade);
            }
        }
    }
    [SerializeField] Transform floorsRoot;
    [SerializeField] Transform[] layers,postLayouts;
    [SerializeField] ArenaStation[] workbenches;
    [SerializeField] Tilemap[] tiles,walls;
    const int Courses=23;
    readonly SpriteRenderer[] rings=new SpriteRenderer[3*Courses];
    readonly SpriteRenderer[] covers=new SpriteRenderer[3];
    Sprite aperture;
    bool Has(int n,Vector2 p)
    {
        Vector3 local=tiles[n].transform.InverseTransformPoint(p);
        return tiles[n].HasTile(new Vector3Int(Mathf.FloorToInt(local.x),Mathf.FloorToInt(local.y),0));
    }
    void BuildRoutePosts()
    {
        int capacity=arena.pillars.childCount;
        for(int n=1;n<Goal;n++)
        {
            var layout=postLayouts[n];
            // The two old pairs at the side junctions become a pivot and a midway anchor.
            foreach(Transform marker in layout)
            {
                Vector3 p=marker.position;
                if(Mathf.Abs(Mathf.Abs(p.x)-26)>.01f || Mathf.Abs(Mathf.Abs(p.y)-2)>.01f)continue;
                marker.position=new Vector3(p.y>0?p.x:p.x*.5f,0,p.z);
            }
            // Rooms are 26 by 21 units apart. Only use nodes with a clear floor apron.
            for(int row=-2;row<=2;row++)
            for(int col=-4;col<=4;col++)
            {
                if((row&1)!=0 && (col&1)!=0)continue;
                Vector2 p=new(col*13,row*10.5f);
                if(n>1 && Vector2.Distance(p,ShaftOrigin(n-1))<3)continue;
                bool clear=true;
                for(int x=-2;x<=2 && clear;x++)
                for(int y=-2;y<=2;y++)
                    if(!Has(n,p+new Vector2(x,y)*.85f)){clear=false;break;}
                if(!clear)continue;
                foreach(Transform marker in layout)
                    if(Vector2.Distance(marker.position,p)<5){clear=false;break;}
                if(!clear)continue;
                foreach(var board in guides)
                    if(board.layer==n && board.art && Vector2.Distance(board.art.transform.position,p)<2.5f)
                        clear=false;
                if(!clear)continue;
                var node=new GameObject($"Route {col},{row}").transform;
                node.SetParent(layout,false);
                node.position=new Vector3(p.x,p.y,layout.position.z);
            }
            capacity=Mathf.Max(capacity,layout.childCount);
        }
        for(int i=arena.pillars.childCount;i<capacity;i++)
            Instantiate(arena.pillars.GetChild(0),arena.pillars,false).name=$"Route post {i+1}";
    }
    void Build()
    {
        BuildRoutePosts();
        StackPosts();
        foreach(var layer in layers)
        foreach(var prop in layer.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if(!prop.sprite)continue;
            switch(prop.sprite.texture.name)
            {
                case "Cart": case "Rubble": case "Support": case "Lantern": case "Crates": case "Sign":
                    PixelStyle.Apply(prop,26);
                    break;
            }
        }
        PixelStyle.Apply(shop.GetComponent<SpriteRenderer>(),32);
        // Authored grids are the source of truth. Only transient effects are spawned here.
        foreach(var markers in postLayouts)markers.gameObject.SetActive(false);
        foreach(var station in workbenches)
            PixelStyle.Apply(station.GetComponent<SpriteRenderer>(),36);
        foreach(var board in guides)
            if(board.art)PixelStyle.Apply(board.art,32);
        // Tutorial occupies its own editing plane, then shares B01 depth on its branch.
        var practice=layers[11].localPosition;
        layers[11].localPosition=new Vector3(practice.x,practice.y,Height);
        for(int i=0;i<rings.Length;i++)
        {
            var r=rings[i]=Instantiate(course,transform);
            r.transform.localRotation=Quaternion.Euler(0,0,i*137.508f);
            r.sortingOrder=-20-i;
        }
        var tex=new Texture2D(512,512,TextureFormat.Alpha8,false);
        var pixels=new byte[512*512];
        for(int y=0;y<512;y++)for(int x=0;x<512;x++)
            pixels[y*512+x]=(byte)(255*Mathf.SmoothStep(0,1,Mathf.InverseLerp(23,25,new Vector2(x-255.5f,y-255.5f).magnitude)));
        tex.LoadRawTextureData(pixels);tex.Apply(false,true);
        aperture=Sprite.Create(tex,new Rect(0,0,512,512),Vector2.one*.5f,24,0,SpriteMeshType.FullRect);
        for(int i=0;i<covers.Length;i++)
        {
            var c=covers[i]=new GameObject("Shaft shade").AddComponent<SpriteRenderer>();
            c.transform.SetParent(transform,false);
            c.sprite=aperture;c.color=new Color(.014f,.01f,.02f);
            c.sortingOrder=i==0?-5:-48;
        }
    }
    // Keep a constant draw order per stratum, even when a ledge is missed.
    static int LayerOrder(int n)=>-12-40*n;
    static float Fade(float from,float to,float z)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,z));
    static float Visibility(float z)=>Fade(-9,0,z)*Fade(Height+5,Height,z);
    float TunnelBlend
    {
        get
        {
            if(!falling)return 0;
            float local=depth-(target-1)*Height;
            return Fade(0,9,local)*Fade(Height,Height-ShaftClearance,local);
        }
    }
    // Reserve the widest descent view above each walk-out. The two blind
    // shelves in the last shaft are part of a continuous enclosed drop.
    float ShaftClearance=>CameraHeight(FloorView+TunnelZoom);
    void Shade(int index,Vector2 origin,float radius,float z,int order,float opacity)
    {
        var c=covers[index];
        c.enabled=opacity>.001f;
        if(!c.enabled)return;
        c.transform.position=new Vector3(origin.x,origin.y,z);
        c.transform.localScale=Vector3.one*radius;
        c.sortingOrder=order;
        c.color=new Color(.014f,.01f,.02f,opacity);
    }
    void Refresh()
    {
        // Floors, signs and wall courses share the same depth reference as the player.
        // A pass-through keeps the previous ledge in view until it passes overhead.
        floorsRoot.localPosition=Vector3.back*depth;
        int nearest=Mathf.Clamp(Mathf.RoundToInt(depth/Height),0,FinalPlane);
        for(int n=0;n<layers.Length;n++)
        {
            int plane=PlaneOf(n);
            float z=plane*Height-depth;
            bool route=n==0 || (training?n==11:n!=11);
            bool active=route && Mathf.Abs(plane-nearest)<=1;
            if(layers[n].gameObject.activeSelf!=active)layers[n].gameObject.SetActive(active);
            if(!active)continue;
            float alpha=Visibility(z);
            if(n==0 && depth>=9)alpha=0;
            if(plane==1 && floor==0)alpha*=Fade(0,6,depth);
            float brightness=Mathf.Lerp(1,.42f,Fade(0,Height,z));
            var tint=new Color(brightness,brightness,brightness,alpha);
            if(tiles[n].color!=tint)tiles[n].color=tint;
            var wallTint=tint*new Color(1f,.82f,.68f,1);
            if(walls[n].color!=wallTint)walls[n].color=wallTint;
        }
        foreach(var board in guides)
        {
            if(!board.art)continue;
            int plane=PlaneOf(board.layer);
            float z=plane*Height-depth;
            float alpha=Fade(-7,0,z)*Fade(11,0,z);
            board.art.enabled=alpha>.001f;
            board.art.color=new Color(1,1,1,alpha);
        }
        // Each course occupies a fixed position within its shaft. Fade both ends
        // instead of removing a whole ring when it crosses the camera plane.
        int used=0;
        void Shaft(int n,Vector2 center,float radius)
        {
            float top=n*Height-depth;
            if(top>Height+5 || top< -Height-2)return;
            float end=n==9 || n==10 ? Height : Height-ShaftClearance;
            for(int j=0;j<Courses;j++)
            {
                float offset=j*Height/Courses+.05f;
                if(offset>=end)break;
                float z=top+offset;
                float opacity=Fade(-1.6f,.25f,z)*Fade(Height+5,Height-3,z)*Fade(0,11,top+Height);
                if(n==0)opacity*=Fade(9,0,depth) + (center==hole?Fade(0,9,depth):0);
                if(n==1 && floor==0)opacity*=Fade(0,6,depth);
                if(opacity<.001f)continue;
                var r=rings[used++];
                r.enabled=true;
                r.sortingOrder=LayerOrder(n)-2-j;
                r.transform.localRotation=Quaternion.Euler(0,0,j*137.508f);
                r.transform.position=new Vector3(center.x,center.y,z);
                r.transform.localScale=Vector3.one*radius;
                float light=Mathf.Lerp(1,.12f,z/Height);
                r.color=new Color(light,light,light,opacity);
            }
        }
        if(depth<Height)
        {
            Shaft(0,Practice,2.65f);
            Shaft(0,Entry,2.65f);
        }
        if(!training)
            for(int n=1;n<FinalPlane;n++)Shaft(n,ShaftOrigin(n),Radius);
        while(used<rings.Length)rings[used++].enabled=false;

        // Block unrelated rooms in the middle of the shaft. Open the destination
        // gradually during the final stretch, leaving the ledge visible throughout.
        float inner=floor==9?Fade(289,298,depth)*Fade(384,370,depth):0;
        Shade(0,hole,floor==0?2.65f:Radius,0,-4,Mathf.Max(inner,TunnelBlend));
        int next=falling?target:Mathf.RoundToInt(depth/Height)+1;
        for(int i=1;i<covers.Length;i++)
        {
            int n=next+i-1;
            if(n>FinalPlane || (training && n!=1) || (!falling && floor==0))
            {
                covers[i].enabled=false;
                continue;
            }
            float z=n*Height-depth;
            Vector2 origin=n==1?hole:ShaftOrigin(n-1);
            Shade(i,origin,n==1?2.65f:Radius,z,LayerOrder(n)+4,
                Fade(0,14,z)*Fade(Height+5,Height,z)*(n==1?Fade(0,4,depth):1));
        }
    }
}


