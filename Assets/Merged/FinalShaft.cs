using UnityEngine;

public sealed partial class MergedDungeon
{
    readonly SpriteRenderer[] wisps=new SpriteRenderer[9], ash=new SpriteRenderer[34];
    Sprite haze,flake;
    Transform draft;
    SpriteRenderer draught;
    AudioSource wind,echo;
    AudioClip breath,snap,step;
    float nextBreath,bottomTime=-10,stillUntil;
    bool restTaken;
    static readonly Vector2 Rest=new(26,0);

    string FinalRoom=>Pos.y< -16?"지하 10층  ·  착지실":Pos.x< -20?"지하 10층  ·  정비실":
        Pos.x<19?"지하 10층  ·  러시 홀":Pos.x<38?"지하 10층  ·  휴식실":"지하 10층  ·  여왕의 둥지";

    static Sprite Mist(bool mote)
    {
        int n=mote?4:32;
        var t=new Texture2D(n,n,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        var pixels=new Color32[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            float u=(x+.5f)/n*2-1,v=(y+.5f)/n*2-1;
            float r=u*u+v*v;
            if(mote)
            {
                if(r<.72f)pixels[y*n+x]=new Color32(235,222,255,240);
                continue;
            }
            float f=1-r+.13f*Mathf.Sin(u*12+v*7)+.12f*Mathf.Cos(v*15-u*5);
            if(f<=0)continue;
            pixels[y*n+x]=f>.78f?new Color32(190,171,221,148):
                f>.43f?new Color32(134,114,170,110):new Color32(87,76,120,63);
        }
        t.SetPixels32(pixels);t.Apply(false,true);
        return Sprite.Create(t,new Rect(0,0,n,n),Vector2.one*.5f,n,0,SpriteMeshType.FullRect);
    }

    void BuildAbyss()
    {
        draft=new GameObject("B09 | Updraft").transform;
        draft.SetParent(transform,false);
        haze=Mist(false);flake=Mist(true);
        SpriteRenderer Part(string name,Sprite sprite,int order)
        {
            var r=new GameObject(name).AddComponent<SpriteRenderer>();
            r.transform.SetParent(draft,false);r.sprite=sprite;r.sortingOrder=order;
            return r;
        }
        for(int i=0;i<wisps.Length;i++)wisps[i]=Part("Mist",haze,-3);
        for(int i=0;i<ash.Length;i++)ash[i]=Part("Ash",flake,-2);
        draft.gameObject.SetActive(false);
        draught=new GameObject("Rest | Healing").AddComponent<SpriteRenderer>();
        draught.transform.SetParent(layers[Goal],false);
        draught.transform.localPosition=Rest;
        DungeonArt.Fit(draught,"HeartFull",.85f);
        draught.sortingOrder=LayerOrder(FinalPlane)+3;
        draught.enabled=false;
        AudioSource Voice(string key)
        {
            var v=new GameObject(key).AddComponent<AudioSource>();
            v.transform.SetParent(transform,false);
            v.playOnAwake=false;v.spatialBlend=0;v.dopplerLevel=0;
            return v;
        }
        wind=Voice("Abyss air");echo=Voice("Shaft echoes");
        wind.clip=Resources.Load<AudioClip>("DungeonSfx/Murmur");
        wind.loop=true;wind.pitch=.47f;
        breath=Resources.Load<AudioClip>("DungeonSfx/Breath");
        step=Resources.Load<AudioClip>("DungeonSfx/Step2");
        snap=Resources.Load<AudioClip>("DungeonSfx/Snap");
    }

    void ShelfSound(int plane)
    {
        stillUntil=Time.time+(plane==11?1.65f:.25f);
        echo.Stop();echo.clip=plane==11?snap:step;
        echo.pitch=plane==11?.56f:.68f;
        echo.volume=arena.sounds.whispers;
        if(echo.clip)echo.PlayDelayed(.32f);
    }

    void TryRest()
    {
        if(restTaken || Vector2.Distance(Pos,Rest)>1.25f)return;
        restTaken=true;
        draught.enabled=false;
        Run.StorePotion();
        loot.Acquired("HeartFull","회복약");
    }

    void UpdateAbyss()
    {
        if(!draft)return;
        float time=Time.time;
        bool paused=Time.timeScale==0;
        draught.enabled=floor==Goal && !restTaken && !finished;
        if(draught.enabled)draught.transform.localPosition=Rest+Vector2.up*(.14f*Mathf.Sin(time*3));
        float distance=Vector2.Distance(Pos,Abyss);
        bool landing=floor==Goal && time-bottomTime<.75f;
        bool visible=!finished && (floor==9 || landing) && distance<27;
        if(draft.gameObject.activeSelf!=visible)draft.gameObject.SetActive(visible);
        if(!visible || paused)
        {
            if(wind.isPlaying)wind.Stop();
            if(!visible)echo.Stop();
            return;
        }
        float near=Fade(27,11,distance);
        float calm=stillUntil<=0?1:Fade(stillUntil,stillUntil+.55f,time);
        float phase=Mathf.Clamp01((depth-9*Height)/(3*Height));
        float power=near*calm*(1-.6f*phase);
        if(!landing && wind.clip && !wind.isPlaying)wind.Play();
        wind.volume=landing?0:arena.sounds.whispers*power*.48f;
        if(!landing && time>=nextBreath && calm>.9f && near>.35f && !echo.isPlaying)
        {
            nextBreath=time+4.25f+.65f*Mathf.Sin(time*3);
            echo.pitch=.68f-phase*.24f;
            echo.volume=arena.sounds.whispers*near*.92f;
            if(breath)echo.PlayOneShot(breath);
        }
        // The three vents are fixed to the wall. Height is negative world Z.
        for(int i=0;i<wisps.Length;i++)
        {
            var r=wisps[i];
            float u=Mathf.Repeat(time*.31f+i/9f+.13f,1);
            float a=Mathf.PI*.5f+i%3*2.0944f+.11f*Mathf.Sin(time*1.3f+i*2.4f);
            Vector2 p=Abyss+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(10.35f-.9f*u);
            float z=landing?-.1f:Mathf.Lerp(1.2f,-4.9f,u);
            float opacity=Mathf.Sin(Mathf.PI*u)*power*1.48f;
            float width=2.1f+u*2.65f;
            if(landing)
            {
                float f=(time-bottomTime)/.75f;
                p=Pos+new Vector2(Mathf.Cos(i*.698f),Mathf.Sin(i*.698f))*(1+3*f);
                opacity=.7f*(1-f);width=1+f*2;
            }
            if(Vector2.Distance(p,Pos)<1.45f || Mathf.Abs(p.y-Abyss.y)<4)opacity*=.15f;
            r.transform.position=new Vector3(p.x,p.y,z);
            r.transform.localScale=new Vector3(width,width*.74f,1);
            r.transform.rotation=Quaternion.Euler(0,0,i*37+u*47);
            r.color=new Color(1,1,1,opacity);
        }
        for(int i=0;i<ash.Length;i++)
        {
            var r=ash[i];
            float u=Mathf.Repeat(time*(.24f+i%4*.051f)+i*.618f,1);
            float angle=i*2.4f+u*.24f;
            bool inward=i%3==0 && depth<=9*Height;
            float radius=inward?15.5f-u*5:6.5f+3.6f*Mathf.Sin(i*29.3f);
            Vector2 p=Abyss+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;
            r.transform.position=new Vector3(p.x,p.y,inward?-.1f:Mathf.Lerp(3,-5,u));
            r.transform.localScale=Vector3.one*(.13f+.15f*u);
            float alpha=landing?0:Mathf.Sin(Mathf.PI*u)*power;
            if(Vector2.Distance(p,Pos)<1.5f || Mathf.Abs(p.y-Abyss.y)<4)alpha*=.15f;
            r.color=new Color(.8f,.74f,1,alpha);
        }
    }

    void ReleaseAbyss()
    {
        if(haze){Destroy(haze.texture);Destroy(haze);}
        if(flake){Destroy(flake.texture);Destroy(flake);}
    }
}



