using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

public sealed partial class DescentRun {
    static readonly Color Ink=new(.067f,.055f,.104f),Paper=new(.98f,.93f,.82f),
        Slate=new(.18f,.16f,.23f),Muted=new(.75f,.70f,.74f),Lilac=new(.83f,.61f,1);
    [System.Serializable] class Wallet { public Text normal,rare; }
    [System.Serializable] class Tile {
        public Button button;
        public Image background,icon,highlight,edge;
        public Text label,price;
        public Image[] pips;
    }
    [System.Serializable] class TreePage {
        public RectTransform root;
        public Socket[] nodes;
    }
    [SerializeField] Canvas canvas;
    [SerializeField] RectTransform titlePage,hud,store,bench,result;
    [SerializeField] CanvasGroup titleFade;
    [SerializeField] RawImage logo;
    [SerializeField] Image[] rings;
    [SerializeField] Wallet hudWallet,storeWallet,benchWallet;
    [SerializeField] Text floorLabel,life,hintLabel,threats,beltHint,storeStatus,benchStatus,summary,outcome;
    [SerializeField] Image hpBar,rollBar,fallBar,practiceHint;
    [SerializeField] Text[] marks;
    [SerializeField] Tile[] belt,stock;
    [SerializeField] TreePage[] trees;
    [SerializeField] Tile applyNode;
    [SerializeField] Text description,skillPrice;
    float menuAge,uiScale;
    Vector2 logoBase,shopBase,benchBase;
    readonly Vector2[] slotBase=new Vector2[4];
    int markCount;
    Sprite Symbol(int id)=>id switch{Drill=>artDrill,Rope=>artHook,Rod=>artRod,Tonic=>artTonic,Gem=>artJewel,_=>artShard};
    static RectTransform RectOf(Component c)=>(RectTransform)c.transform;
    void BindUI(){
        pages=new[]{titlePage,hud,store,bench,result};
        foreach(var text in canvas.GetComponentsInChildren<Text>(true))if(!text.font||text.font.name=="LegacyRuntime")text.font=font;
        logoBase=logo.rectTransform.anchoredPosition;shopBase=store.anchoredPosition;benchBase=bench.anchoredPosition;
        for(int i=0;i<4;i++){
            int k=i;
            slotBase[k]=RectOf(belt[k].button).anchoredPosition;
            belt[k].button.onClick.AddListener(()=>{if(!Busy&&!falling)Equip(Slots[k]);});
            stock[k].button.onClick.AddListener(()=>{cursor=Stocks[k];Choose(cursor);});
        }
        for(int w=0;w<3;w++){
            foreach(var node in trees[w].nodes){
                node.weapon=w;
                node.button.onClick.AddListener(()=>FocusNode(node,false));
            }
        }
        applyNode.button.onClick.AddListener(ApplySocket);
    }
    static void Cash(Wallet wallet,int coins,int rare){
        wallet.normal.text=coins.ToString();wallet.rare.text=rare.ToString();
    }
    void RefreshUI(){
        uiScale=canvas.scaleFactor;
        var page=title?titlePage:finished?result:menu?shopOpen?store:bench:hud;
        foreach(var t in pages)if(t.gameObject.activeSelf!=(t==page))t.gameObject.SetActive(t==page);
        if(title){
            titleFade.alpha=1-SmoothStep(0,1,intro/.42f);
            logo.rectTransform.anchoredPosition=logoBase+Vector2.up*(90*intro);
            float travel=Repeat(Time.unscaledTime*1.75f+intro*9,1);
            for(int i=0;i<rings.Length;i++){
                float age=i+travel;
                rings[i].rectTransform.localScale=Vector3.one*Exp(age*.235f);
                rings[i].color=new Color(.27f,.18f,.26f,Clamp01(age)*Clamp01(12-age));
            }
        }else if(finished){
            outcome.text=victory?"심층 돌파":"탐사 종료";
            summary.text=$"B{index+1:00}    처치 {kills}    획득 보석 {runGold}";
        }else if(menu){
            page.anchoredPosition=(shopOpen?shopBase:benchBase)-Vector2.up*(32*Exp(-18*menuAge)*Cos(menuAge*17));
            if(shopOpen)Store();else Workbench();
        }else HUD();
    }
    RectTransform[] pages;
    void Marker(Vector2 p,string label,Color color,bool threat=false,int size=16){
        if(markCount>=marks.Length)return;
        var t=marks[markCount++];
        var r=RectOf(t.transform.parent);
        r.gameObject.SetActive(true);
        r.anchoredPosition=new Vector2(p.x-576,360-p.y);
        r.sizeDelta=new Vector2(Max(34,18*label.Length+24),30);
        r.GetComponent<Image>().enabled=!threat;
        t.text=label;t.fontSize=size;t.color=color;
    }
    void Mark(Vector2 p,string label,Color color,bool edgeOnly=false){
        var v=cam.WorldToViewportPoint(At(p,depth));
        var delta=new Vector2((v.x-.5f)*Screen.width,(.5f-v.y)*Screen.height)/uiScale;
        float m=Max(1,Abs(delta.x)/505f,Abs(delta.y)/218f);
        if(!edgeOnly||m>1)Marker(new Vector2(576,348)+delta/m,label,color);
    }
    void MarkThreat(Foe foe){
        Vector3 v=cam.WorldToViewportPoint(At(foe.p,depth));
        if(v.x>=0&&v.x<=1&&v.y>=0&&v.y<=1)return;
        Vector2 offset=new((v.x-.5f)*Screen.width,(.5f-v.y)*Screen.height);
        float x=Screen.width/(2*uiScale)-15,y=Screen.height/(2*uiScale)-12;
        Marker(new Vector2(576,360)+offset/Max(Abs(offset.x)/x,Abs(offset.y)/y),"◆",foe.guard?Gold:Red,true,foe.guard?23:15);
    }
    static void Fill(Image bar,float ratio){
        bar.rectTransform.localScale=new Vector3(Clamp01(ratio),1,1);
    }
    void HUD(){
        Cash(hudWallet,money,gems);markCount=0;
        floorLabel.text=training?"연습":index<0?"지상":$"B{index+1:00}";
        life.text=$"체력    {hp} / {MaxHP}";Fill(hpBar,(float)hp/MaxHP);
        threats.text=here.locked?$"통로 봉쇄    ·    남은 적 {foes.Count}마리":"";
        fallBar.transform.parent.gameObject.SetActive(falling);
        string hint=toastTime>0?toast:"";
        if(falling){
            float t=TimeToLand;Fill(fallBar,t/2.5f);fallBar.color=t<=.36f?Mint:Gold;
            hint=index<0?"이동으로 착지 위치 조절":roll>0?"구르기 준비":t<=.36f?"지금 회피":$"착지까지 {t:0.00}초   ·   K / X   구르기";
        }else{
            if(index==-1){
                foreach(var h in here.holes)Mark(XY(h)+Vector2.down*2.5f,h.name=="PracticeDrop"?"연습":"탐사",Gold);
            }else if(training){
                if(!Busy)Mark(XY(here.exit)+Vector2.up,"지상 복귀",Mint);
                hint="J / A   공격      K / X   회피      표적은 계속 재생됩니다";
            }else{
                if(!cleared&&!here.locked)Mark(XY(here.arena),"전투방",Red,true);
                if(cleared)foreach(var t in here.holes)Mark(XY(t)+Vector2.up*1.4f,t.name=="Drop_calm"?"완만":"하강",Gold);
                if(here.cache&&here.cache.gameObject.activeSelf)Mark(XY(here.cache),"광맥",Mint,true);
                foreach(var f in foes)MarkThreat(f);
            }
            if(here.shop)Mark(XY(here.shop)+Vector2.up*1.55f,"상점",Gold);
            if(here.bench)Mark(XY(here.bench)+Vector2.up*1.5f,"작업대",Mint);
            if(CloseTo(here.shop))hint="E / LT    상점 열기";
            else if(CloseTo(here.bench))hint="E / LT    작업대 사용";
            else if(CloseTo(here.exit))hint="E / LT    지상 복귀";
            else if(pinned!=null)hint=$"고정   × {remaining}     이동 방향으로 이탈";
            else if(target!=null)hint=evadeCatch?"공격으로 반격":"공격을 놓아 로프 돌진";
            else if(hint=="")hint=slot==3?"공격으로 회복약 사용":$"{Tools[tool]}    J / A  공격      K / X  회피";
        }
        for(int i=markCount;i<marks.Length;i++)marks[i].transform.parent.gameObject.SetActive(false);
        practiceHint.enabled=training;hintLabel.text=hint;
        for(int i=0;i<belt.Length;i++){
            var item=belt[i];bool have=i==3?potions>0:Learned(i);
            item.button.image.color=slot==i?Gold:Slate;
            item.background.color=slot==i?new Color(.29f,.20f,.19f):Ink;
            item.icon.enabled=have;item.label.color=have?Paper:Muted;
            if(i==3)item.label.text="4  ×"+potions;
            RectOf(item.button).anchoredPosition=slotBase[i]+Vector2.up*(slot==i?7*Sin(PI*slotPulse/.18f):0);
        }
        beltHint.text=DungeonInput.Hint("1–4  /  휠  선택","LB  /  RB  선택");
        Fill(rollBar,1-evadeLock/.56f);
    }
    void Store(){
        Cash(storeWallet,money,gems);storeStatus.text=status;
        for(int i=0;i<stock.Length;i++){
            var row=stock[i];int id=Stocks[i];bool sold=id<=Rod&&Learned(id);
            row.highlight.enabled=cursor==id;
            row.button.image.color=cursor==id?new Color(.31f,.205f,.19f):new Color(.20f,.14f,.16f);
            row.icon.enabled=!sold;row.price.text=sold?"보유":Cost(id).ToString();
        }
    }
}
