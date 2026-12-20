using UnityEngine;

// The existing 26x26 mesh contains independent pixel quads.
// Only move the paw quads. The coat, tail and shared asset stay unchanged.
[DefaultExecutionOrder(20)]
public sealed class MoleSteps : MonoBehaviour
{
    MeshFilter body;
    Mesh rest, stride, gather, collar;
    Transform head, neck;
    Vector3 headOrigin;
    float phase;
    MeshRenderer[] pieces;
    MaterialPropertyBlock props;
    static readonly int HitWhite=Shader.PropertyToID("_HitWhite");
    float flashEnd;
    void Awake()
    {
        body=transform.Find("Body").GetComponent<MeshFilter>();
        foreach(var r in GetComponentsInChildren<MeshRenderer>()) PixelStyle.Apply(r,26);
        rest=body.sharedMesh;
        head=transform.Find("Head");
        headOrigin=head.localPosition;
        // A strip of coat sits behind the moving head, hidden at rest.
        neck=new GameObject("Collar").transform;
        neck.SetParent(transform,false);
        collar=new Mesh{name="Collar"};
        var points=new Vector3[4];
        var uv=new Vector2[4];
        for(int j=0;j<4;j++)
        {
            points[j]=new Vector3(j%2==0?-2:3,j<2?-2:4,0)/16;
            uv[j]=new Vector2((j%2==0?11:16)/26f,(j<2?10:12)/26f);
        }
        collar.vertices=points;
        collar.uv=uv;
        collar.colors=new[]{Color.white,Color.white,Color.white,Color.white};
        collar.triangles=new[]{0,1,2,1,3,2};
        neck.gameObject.AddComponent<MeshFilter>().sharedMesh=collar;
        var rNeck=neck.gameObject.AddComponent<MeshRenderer>();
        rNeck.sharedMaterial=body.GetComponent<MeshRenderer>().sharedMaterial;
        rNeck.sortingOrder=4;
        neck.gameObject.SetActive(false);
        stride=Pose(true);
        gather=Pose(false);
        pieces=GetComponentsInChildren<MeshRenderer>(true);
        props=new MaterialPropertyBlock();
    }
    public void FlashWhite()
    {
        flashEnd=Time.time+.16f;
        SetWhite(1);
    }
    public void ClearFlash()
    {
        flashEnd=0;
        SetWhite(0);
    }
    void SetWhite(float amount)
    {
        foreach(var piece in pieces)
        {
            if(!piece)continue;
            piece.GetPropertyBlock(props);
            props.SetFloat(HitWhite,amount);
            piece.SetPropertyBlock(props);
        }
    }
    Mesh Pose(bool extended)
    {
        Mesh pose=Instantiate(rest);
        pose.name=extended?"Stride":"Gather";
        Vector3[] vertices=pose.vertices;
        for(int i=0;i<vertices.Length;i+=4)
        {
            Vector3 center=(vertices[i]+vertices[i+3])*8;
            int x=Mathf.FloorToInt(center.x+13);
            int y=Mathf.FloorToInt(13-center.y);
            if(y<19 || x<7 || x>16 || (y==19 && x>=12)) continue;
            bool front=x<12;
            int dx=extended?(front?-2:0):(front?1:0);
            int dy=extended?(front?1:0):(front?0:1);
            Vector3 shift=new Vector3(dx,dy,0)/16;
            for(int j=0;j<4;j++)
            {
                vertices[i+j]+=shift;
                // Keep the upper paw connected to the coat in both silhouettes.
                if(extended && x==11 && y>=20 && y<=21 && j%2==1)
                    vertices[i+j].x+=3f/16;
                if(!extended && x>=12 && y==21 && j>=2)
                    vertices[i+j].y-=1f/16;
            }
        }
        pose.vertices=vertices;
        pose.RecalculateBounds();
        return pose;
    }
    public void Tick(float distance)
    {
        phase=distance>0?Mathf.Repeat(phase+distance,2):0;
        var frame=distance<=0?rest:phase<1?stride:gather;
        if(body.sharedMesh!=frame) body.sharedMesh=frame;
    }
    void LateUpdate()
    {
        if(flashEnd>0)
        {
            if(Time.time>=flashEnd)ClearFlash();
            else SetWhite(Mathf.Clamp01((flashEnd-Time.time)/.09f));
        }
        Vector3 offset=head.localPosition-headOrigin;
        bool visible=offset.y>.07f;
        if(neck.gameObject.activeSelf!=visible) neck.gameObject.SetActive(visible);
        if(visible) neck.localPosition=new Vector3(Mathf.Round(offset.x*8)/16,Mathf.Round(offset.y*16-4)/16,0);
    }
    void OnDestroy()
    {
        if(body) body.sharedMesh=rest;
        Destroy(collar);
        Destroy(stride);
        Destroy(gather);
    }
}
