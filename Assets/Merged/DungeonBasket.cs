using UnityEngine;

public sealed partial class MergedDungeon
{
    [Header("갱도 바구니 · 위에서 본 단면")]
    [Tooltip("바닥, 몸통, 윗테 순서. 동일한 캔버스와 중앙 피벗을 사용하세요. 몸통과 윗테 중앙은 투명하게 그립니다.")]
    public Texture2D basketSheet;
    public Sprite basketBase, basketBody, basketRim;
    [Range(.4f,1.6f)] public float basketHeight=.95f;
    [Range(1f,3f)] public float basketWidth=1.95f;
    const int BasketSteps=20;
    const float BasketTravel=7.6f;
    const float Descent=1.65f,Ascent=1.3f,Turnaround=.6f;
    float basketTime;
    bool hoisting;
    Transform carrier;
    readonly SpriteRenderer[] sections=new SpriteRenderer[BasketSteps+1];
    readonly Sprite[] slices=new Sprite[5];
    readonly SpriteRenderer[] fittings=new SpriteRenderer[3];
    LineRenderer cord;

    // In source pixels, with the origin at the top left.
    void SliceBasket()
    {
        Sprite Cut(int x,int y,int w,int h,float pivot=.5f)=>Sprite.Create(basketSheet,
            new Rect(x,basketSheet.height-y-h,w,h),new Vector2(.5f,pivot),16,0,SpriteMeshType.FullRect);
        slices[0]=Cut(4,4,22,22);
        slices[1]=Cut(3,30,23,24);
        slices[2]=Cut(33,34,29,30);
        slices[3]=Cut(33,34,29,15,0);
        slices[4]=Cut(42,8,4,4);
    }

    public void DrawBasketIcon(Rect rect)
    {
        if(!basketSheet){DungeonArt.Draw("CargoLift",rect);return;}
        void Paint(int x,int y,int w,int h,Rect box)
        {
            GUI.DrawTextureWithTexCoords(box,basketSheet,new Rect(x/64f,(64-y-h)/64f,w/64f,h/64f));
        }
        Paint(4,4,22,22,new Rect(rect.x+6,rect.y+16,rect.width-12,rect.height-18));
        Paint(33,34,29,30,new Rect(rect.x,rect.y+10,rect.width,rect.height-10));
        Paint(33,34,29,15,new Rect(rect.x+3,rect.y,rect.width-6,rect.height*.52f));
    }

    void CreateBasket()
    {
        SliceBasket();
        lift=loot.CreateLift();
        lift.name="Shaft | Cargo basket";
        lift.reach=2.35f;
        lift.GetComponent<SpriteRenderer>().enabled=false;
        lift.transform.localScale=Vector3.one;
        carrier=new GameObject("Wooden basket").transform;
        carrier.SetParent(lift.transform,false);
        Sprite[] art={basketBase?basketBase:slices[0],basketBody?basketBody:slices[1],basketRim?basketRim:slices[2]};
        for(int i=0;i<=BasketSteps;i++)
        {
            var r=sections[i]=new GameObject("Section "+i).AddComponent<SpriteRenderer>();
            r.transform.SetParent(carrier,false);
            r.sprite=art[i==0?0:i==BasketSteps?2:1];
            float t=i/(float)BasketSteps;
            r.transform.localPosition=Vector3.back*(basketHeight*t);
            r.transform.localScale=Vector3.one*(basketWidth*Mathf.Lerp(.82f,1,t)/r.sprite.bounds.size.x);
            r.sortingOrder=-1;
        }
        for(int i=0;i<3;i++)
        {
            var r=fittings[i]=new GameObject(i==0?"Handle":"Handle pin").AddComponent<SpriteRenderer>();
            r.transform.SetParent(carrier,false);
            r.sprite=slices[i==0?3:4];
            r.transform.localPosition=new Vector3(i==0?0:(i==1?-1:1)*basketWidth*.44f,0,-basketHeight-.02f);
            r.transform.localScale=Vector3.one*((i==0?.97f:.15f)*basketWidth/r.sprite.bounds.size.x);
            if(i==0)r.transform.localRotation=Quaternion.Euler(-60,0,0);
            r.sortingOrder=0;
        }
        var rope=arena.rope.GetComponent<LineRenderer>();
        cord=new GameObject("Hoist rope").AddComponent<LineRenderer>();
        cord.transform.SetParent(carrier,false);
        cord.sharedMaterial=rope.sharedMaterial;
        cord.sortingLayerID=rope.sortingLayerID;
        cord.sortingOrder=0;
        cord.textureMode=LineTextureMode.Tile;
        cord.useWorldSpace=false;
        cord.positionCount=2;
        cord.widthMultiplier=.14f;
    }

    void PlaceLift()
    {
        if(lift)lift.gameObject.SetActive(false);
        if(!basketSheet || training || bossTest || Run.Dead || (floor!=4 && floor!=7 && floor!=9 && floor!=Goal))return;
        if(!lift)CreateBasket();
        lift.transform.position=ShaftOrigin(PlaneOf(floor)-1);
        lift.gameObject.SetActive(true);
        lift.enabled=false;
        basketTime=0;
        hoisting=false;
        arena.sounds.Action("Rope",lift.transform.position,.65f);
        TickBasket(0);
    }

    public void HoistBasket()
    {
        if(!lift || !lift.isActiveAndEnabled)return;
        lift.enabled=false;
        hoisting=true;
        basketTime=0;
        arena.sounds.Action("Rope",lift.transform.position);
    }

    void TickBasket(float dt)
    {
        if(!lift || !lift.gameObject.activeSelf || finished || lift.enabled)return;
        basketTime+=dt;
        if(hoisting && basketTime>=Ascent+Turnaround)
        {
            basketTime-=Ascent+Turnaround;
            hoisting=false;
        }
        float t=hoisting?Mathf.Clamp01(basketTime/Ascent):1-Mathf.Clamp01(basketTime/Descent);
        float rise=Mathf.SmoothStep(0,1,t);
        float alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.62f,1,rise));
        carrier.localPosition=new Vector3(.2f*Mathf.Sin(t*9)*t,0,-rise*BasketTravel);
        var knot=fittings[0].transform.localPosition+fittings[0].transform.localRotation*Vector3.up*(basketWidth*.46f);
        for(int i=0;i<sections.Length;i++)
        {
            float shade=.56f+.44f*i/BasketSteps;
            sections[i].color=new Color(shade,shade,shade,alpha);
        }
        foreach(var part in fittings)part.color=new Color(1,1,1,alpha);
        cord.SetPosition(0,knot);
        cord.SetPosition(1,new Vector3(0,1.55f,-10f+rise*BasketTravel));
        cord.startColor=cord.endColor=new Color(1,1,1,alpha);
        if(!hoisting && t<=0)
        {
            lift.enabled=true;
            arena.sounds.Action("Impact",lift.transform.position,.4f);
        }
    }
    void ReleaseBasket()
    {
        foreach(var art in slices)if(art)Destroy(art);
    }
}
