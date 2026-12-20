using UnityEngine;

// A transparent screen-space pass. No camera redirection or render-pipeline dependencies.
[System.Serializable]
public sealed class FallRush
{
    [Range(0,1.5f)] public float streaks=1;
    [Range(0,1.5f)] public float bend=1;
    [Range(0,1.5f)] public float vignette=1;
    static Material ink;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset()
    {
        Application.quitting-=Dispose;
        Application.quitting+=Dispose;
        Dispose();
    }
    static void Dispose()
    {
        if(ink) Object.Destroy(ink);
        ink=null;
    }
    public void Draw(float speed,int missed,float beyond)
    {
        if(speed<=14 || Event.current.type!=EventType.Repaint || Screen.height<1) return;
        if(!ink)
        {
            var shader=Resources.Load<Shader>("FallRush");
            if(!shader || !shader.isSupported) return;
            ink=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
        }
        Configure(ink,speed,missed,beyond,Time.time);
        Graphics.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture,ink);
    }
    public void Configure(Material material,float speed,int missed,float beyond,float time)
    {
        float rush=Mathf.SmoothStep(0,1,Mathf.InverseLerp(14,32,speed));
        float hazard=1-Mathf.Pow(.52f,Mathf.Max(0,missed));
        // A single pulse tied to depth, so pausing cannot replay a crossing.
        float pulse=missed>0?Mathf.Exp(-Mathf.Max(0,beyond)*.34f):0;
        material.SetVector("_Fall",new Vector4(rush,hazard,pulse,time));
        material.SetVector("_Style",new Vector4(streaks,bend,vignette,0));
    }
}
