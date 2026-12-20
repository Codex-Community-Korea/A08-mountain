using UnityEngine;
using System.Collections.Generic;

// Shared short samples, local voice pool. No listener or system volume changes.
[System.Serializable]
public sealed class DungeonSounds
{
    [Range(0,1)] public float footsteps=.47f;
    [Range(0,1)] public float creatures=.55f;
    [Range(0,1)] public float whispers=.22f;
    [Range(0,1)] public float actions=.36f;
    [Range(0,1)] public float ropeStrain=.43f;
    AudioSource strain;
    [Range(4,30)] public float hearingRange=14;
    readonly Dictionary<string,AudioClip> bank=new();
    readonly Dictionary<string,float> cooldown=new();
    readonly AudioSource[] pool=new AudioSource[10];
    readonly System.Random rng=new System.Random();
    static readonly string[] Steps={"Step0","Step1","Step2","Step3","Step4","Step5"};
    static readonly string[] Calls={"Fly","Spider","Cricket","Beetle","Mushroom","Bee"};
    Transform listener;
    float nextStep,nextBreath;
    int last=-1,foot;
    public void Init(Transform player)
    {
        listener=player;
        foreach(var clip in Resources.LoadAll<AudioClip>("DungeonSfx")) bank[clip.name]=clip;
        var root=new GameObject("Dungeon sounds").transform;
        root.SetParent(player,false);
        strain=root.gameObject.AddComponent<AudioSource>();
        strain.playOnAwake=false;
        strain.loop=true;
        strain.volume=0;
        if(bank.TryGetValue("RopeStrain",out var creak))strain.clip=creak;
        for(int i=0;i<pool.Length;i++)
        {
            var voice=pool[i]=root.gameObject.AddComponent<AudioSource>();
            voice.playOnAwake=false;
            voice.spatialBlend=0;
            voice.dopplerLevel=0;
        }
        Clear();
    }
    public void Clear()
    {
        if(strain){strain.Stop();strain.volume=0;}
        foreach(var source in pool) if(source) source.Stop();
        cooldown.Clear();
        nextStep=0;
        nextBreath=Time.time+2.8f;
    }
    public void Pull(float stretch)
    {
        if(!strain || !strain.clip)return;
        float load=Mathf.Clamp01(stretch);
        float gain=Time.timeScale>0 && load>.003f
            ? actions*ropeStrain*Mathf.Lerp(.28f,1f,Mathf.Sqrt(load)) : 0;
        strain.volume=Mathf.MoveTowards(strain.volume,gain,Time.unscaledDeltaTime*4);
        if(strain.volume<=0){if(strain.isPlaying)strain.Stop();return;}
        strain.pitch=Mathf.Lerp(.78f,1.18f,load);
        if(!strain.isPlaying)strain.Play();
    }
    float Variation() => (float)rng.NextDouble();
    void Play(string key,Vector2 delta,float gain,float pitch,int priority,float gap=0)
    {
        if(!listener || Time.timeScale==0 || gain<=0 || !bank.TryGetValue(key,out var clip)) return;
        if(cooldown.TryGetValue(key,out float until) && Time.time<until) return;
        float distance=delta.magnitude;
        if(distance>=hearingRange)return;
        float volume=gain*(1-Mathf.SmoothStep(0,1,distance/hearingRange));
        if(volume<.008f)return;
        AudioSource channel=null;
        foreach(var voice in pool)
        {
            if(!voice.isPlaying) { channel=voice; break; }
            if(voice.priority>priority && (!channel || voice.priority>channel.priority)) channel=voice;
        }
        if(!channel)return;
        channel.Stop();
        channel.clip=clip;
        channel.priority=priority;
        channel.pitch=pitch*(.955f+.09f*Variation());
        channel.volume=volume;
        channel.panStereo=Mathf.Clamp(delta.x/8,-.8f,.8f);
        channel.Play();
        cooldown[key]=Time.time+gap;
    }
    public void Step()
    {
        if(Time.time<nextStep)return;
        nextStep=Time.time+.14f;
        int choice=rng.Next(last<0?Steps.Length:Steps.Length-1);
        if(last>=0 && choice>=last)choice++;
        last=choice;
        Play(Steps[choice],Vector2.zero,footsteps*(.8f+.2f*Variation()),(++foot%2==0?1.01f:.94f),100);
    }
    public void Land(int drop)
    {
        nextStep=Time.time+.15f;
        Play("Landing",Vector2.zero,footsteps*(drop>1?1.2f:.89f),drop>1?.82f:1,38,.15f);
    }
    public void Action(string key,Vector2 where,float strength=1)
    {
        Play(key,where-(Vector2)listener.position,actions*strength,1,90,.055f);
    }
    public void Attack(ArenaBall b,bool boss)
    {
        Play(boss?"Boss":Calls[(int)b.Species],b.transform.position-listener.position,creatures,boss?.89f:.96f,24,.11f);
    }
    public void Death(ArenaBall b,bool boss)
    {
        Play("Death",b.transform.position-listener.position,creatures*.81f,boss?.58f:
            b.Species==ArenaBall.Kind.Beetle?.73f:b.Species==ArenaBall.Kind.Fly?.96f:.88f,70,.095f);
    }
    public void Ambience(RopeArena arena)
    {
        if(Time.time<nextBreath || arena.Run.Finished || Time.timeScale==0)return;
        nextBreath=Time.time+3.5f+Variation()*3;
        ArenaBall nearest=null;
        float best=hearingRange*hearingRange;
        foreach(var b in arena.Targets)
        {
            if(!b.isActiveAndEnabled) continue;
            if(b.Warning || b.Charging)return;
            float d=(b.transform.position-listener.position).sqrMagnitude;
            if(d<best){best=d;nearest=b;}
        }
        if(nearest)
        {
            var kind=nearest.Species;
            string key=kind==ArenaBall.Kind.Spider || kind==ArenaBall.Kind.Cricket?"Chitter":
                kind==ArenaBall.Kind.Mushroom || kind==ArenaBall.Kind.Beetle?"Murmur":"Breath";
            Play(key,nearest.transform.position-listener.position,whispers,.76f+Variation()*.2f,190);
        }
        else if(arena.Dungeon && arena.Dungeon.CurrentFloor>0)
            Play(Variation()<.5f?"Murmur":"Breath",Vector2.right*(Variation()*10-5),whispers*.56f,.84f,210);
    }
}
