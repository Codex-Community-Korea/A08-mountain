using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class FlyWings : MonoBehaviour
{
    public MeshRenderer torso, leftWing, rightWing;
    [Range(1,16)] public float beatsPerSecond=7;
    [Range(0,50)] public float sweep=24;
    [Range(.3f,1)] public float foldedWidth=.62f;
    SpriteRenderer body;
    MaterialPropertyBlock tint;
    Color previous;
    float phase;
    void Awake()
    {
        body=GetComponent<SpriteRenderer>();
        PixelStyle.Apply(torso,32);
        PixelStyle.Apply(leftWing,32);
        PixelStyle.Apply(rightWing,32);
        tint=new MaterialPropertyBlock();
        phase=Mathf.Repeat(transform.GetSiblingIndex()*.618034f,1);
        Pose(phase);
    }
    void LateUpdate()
    {
        phase=Mathf.Repeat(phase+Time.deltaTime*beatsPerSecond,1);
        Pose(phase);
    }
    void Pose(float cycle)
    {
        float a=cycle*Mathf.PI*2;
        float angle=Mathf.Sin(a)*sweep;
        float width=Mathf.Lerp(foldedWidth,1,(1+Mathf.Cos(a))*.5f);
        leftWing.transform.localRotation=Quaternion.Euler(0,0,-angle);
        rightWing.transform.localRotation=Quaternion.Euler(0,0,angle);
        leftWing.transform.localScale=rightWing.transform.localScale=new Vector3(width,1,1);
        if(previous==body.color) return;
        previous=body.color;
        tint.SetColor("_Color",previous);
        torso.SetPropertyBlock(tint);
        leftWing.SetPropertyBlock(tint);
        rightWing.SetPropertyBlock(tint);
    }
}
