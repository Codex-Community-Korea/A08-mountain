using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

public sealed partial class DescentRun {
    [System.Serializable] class Socket {
        public int id,level,parent;
        [System.NonSerialized] public int weapon;
        public Button button;
        public Image fill,edge,selected;
        public Graphic icon;
        public Vector2 Position=>RectOf(button).anchoredPosition;
    }
    [SerializeField] ScrollRect board;
    [SerializeField] DescentGlyph detailGlyph;
    [SerializeField] Text detailRank;
    Socket focused;
    static readonly Color Locked=new(.22f,.205f,.29f),Dim=new(.49f,.46f,.56f),Ready=new(.32f,.97f,.8f);
    Socket FindSocket(int id,int level)=>System.Array.Find(trees[branch].nodes,n=>n.id==id&&n.level==level);
    int NodeRank(Socket n)=>ranks[RankSlot(n.id,n.weapon)];
    bool Paid(Socket n)=>Stat(n.id)?NodeRank(n)>=n.level:Learned(n.id);
    Socket ParentOf(Socket n)=>n.parent<0?null:trees[n.weapon].nodes[n.parent];
    bool PathReady(Socket n)=>n.parent<0||Paid(ParentOf(n));
    bool OnPath(Socket n){
        for(var t=focused;t!=null;t=ParentOf(t))if(n==t)return true;
        return false;
    }
    bool Next(Socket n)=>Learned(n.weapon)&&PathReady(n)&&(Stat(n.id)?NodeRank(n)+1==n.level:!Learned(n.id));
    bool Affordable(Socket n)=>Next(n)&&(Skill(n.id)?gems:money)>=Nodes[n.id].price+4*NodeRank(n);
    void FocusNode(Socket node,bool center){
        tracking=false;branch=node.weapon;cursor=node.id;focused=node;status="";
        if(center)PanTo(node);
    }
    void FitBoard(){
        Vector2 extent=board.viewport.rect.size*.5f;
        foreach(var tree in trees)foreach(var node in tree.nodes){
            var p=BoardPos(node);
            extent=Vector2.Max(extent,new Vector2(Abs(p.x),Abs(p.y))+Vector2.one*72);
        }
        board.content.sizeDelta=extent*2;
    }
    Vector2 BoardPos(Socket n)=>n.Position+trees[n.weapon].root.anchoredPosition;
    bool tracking;
    Vector2 followBoard;
    void TrackFocus(){
        board.StopMovement();
        var p=BoardPos(focused);
        var margin=board.viewport.rect.size*.5f-Vector2.one*84;
        var limit=(board.content.rect.size-board.viewport.rect.size)*.5f;
        var current=board.content.anchoredPosition;
        followBoard=new Vector2(
            Clamp(Clamp(current.x,-p.x-margin.x,-p.x+margin.x),-limit.x,limit.x),
            Clamp(Clamp(current.y,-p.y-margin.y,-p.y+margin.y),-limit.y,limit.y));
        tracking=true;
    }
    void UpdateTracking(float dt,bool dragging){
        if(!tracking)return;
        if(dragging){tracking=false;return;}
        board.StopMovement();
        var p=Vector2.Lerp(board.content.anchoredPosition,followBoard,1-Exp(-23*dt));
        tracking=(p-followBoard).sqrMagnitude>.25f;
        board.content.anchoredPosition=tracking?p:followBoard;
    }
    void PanTo(Socket n){
        board.StopMovement();
        var max=(board.content.rect.size-board.viewport.rect.size)*.5f;
        var p=-BoardPos(n);
        board.content.anchoredPosition=new Vector2(Clamp(p.x,-max.x,max.x),Clamp(p.y,-max.y,max.y));
    }
    Socket Neighbor(Socket from,Vector2 dir){
        Socket pick=null;
        float best=float.MaxValue;
        foreach(var tree in trees)foreach(var n in tree.nodes){
            var v=BoardPos(n)-BoardPos(from);
            float along=Vector2.Dot(dir,v);
            if(along<Max(1,.54f*v.magnitude))continue;
            float score=v.magnitude+1.25f*Abs(Vector2.Dot(Vector2.Perpendicular(dir),v));
            if(score<best){best=score;pick=n;}
        }
        return pick;
    }
    Vector2 stickAxis;
    float stickDelay;
    void StickNavigate(Vector2 value,float dt){
        // Require a return to neutral before rearming. A deliberate turn responds immediately.
        if(value.sqrMagnitude<.30f*.30f){stickAxis=Vector2.zero;stickDelay=0;return;}
        if(value.sqrMagnitude<.55f*.55f)return;
        var direction=value.normalized;
        bool turn=Vector2.Dot(stickAxis,direction)<.78f;
        stickDelay-=dt;
        if(!turn&&stickDelay>0)return;
        stickAxis=direction;stickDelay=turn?.34f:.14f;
        MoveSocket(direction);
    }
    void MoveSocket(Vector2 dir){
        board.StopMovement();
        var pick=Neighbor(focused,dir);
        if(pick!=null){
            FocusNode(pick,false);
            TrackFocus();
        }
    }
    void ApplySocket(){
        if(!menu||shopOpen||focused==null||!Learned(branch))return;
        if(Stat(cursor)&&!Next(focused))return;
        Choose(cursor);
        if(Stat(cursor)&&Rank(cursor)==focused.level&&Rank(cursor)<Nodes[cursor].cap){
            focused=FindSocket(cursor,Rank(cursor)+1);
            TrackFocus();
        }
    }
    static void Line(Socket node,Socket parent,Color color){
        var r=node.edge.rectTransform;
        Vector2 d=node.Position-parent.Position;
        r.anchoredPosition=(node.Position+parent.Position)*.5f;
        r.localRotation=Quaternion.Euler(0,0,Angle(d));r.sizeDelta=new Vector2(d.magnitude,2.8f);
        node.edge.color=color;
    }
    void Workbench(){
        var mouse=UnityEngine.InputSystem.Mouse.current;
        UpdateTracking(Time.unscaledDeltaTime,mouse!=null&&(mouse.leftButton.isPressed||mouse.scroll.ReadValue().sqrMagnitude>0));
        Cash(benchWallet,money,gems);
        foreach(var tree in trees)foreach(var n in tree.nodes){
            bool paid=Paid(n),ready=Affordable(n),special=Skill(n.id);
            var accent=paid?Gold:ready?special?Lilac:Ready:Next(n)?Muted:Locked;
            n.selected.enabled=n==focused;
            n.button.image.color=accent;
            n.fill.color=paid?new Color(.28f,.19f,.145f):ready?special?new Color(.23f,.15f,.32f):new Color(.08f,.25f,.24f):Slate;
            n.icon.color=n.id<=Rod?Color.white:paid?Own(n.id)||Stat(n.id)?Gold:Muted:ready?accent:Next(n)?Paper:special?new Color(.72f,.55f,.88f):Dim;
            if(n.parent>=0)Line(n,tree.nodes[n.parent],OnPath(n)?Paper:paid?Gold:Next(n)?accent:Locked);
        }
        var skill=Nodes[cursor];
        bool stat=Stat(cursor),root=cursor<=Rod,owned=Paid(focused);
        bool available=Learned(branch)&&(root||owned&&!stat||Affordable(focused));
        var currency=Skill(cursor)?Lilac:Mint;
        applyNode.icon.enabled=root;detailGlyph.enabled=!root;
        if(root)applyNode.icon.sprite=Symbol(cursor);
        if(detailGlyph.kind!=cursor){detailGlyph.kind=cursor;detailGlyph.SetVerticesDirty();}
        detailGlyph.color=owned?Gold:currency;
        applyNode.label.text=skill.label;
        detailRank.text=(cursor==Heart?"공통":Tools[branch])+"  ·  "+(stat?$"{focused.level} / {skill.cap}":root?"기본 도구":"특수 기술");
        description.text=skill.desc;
        skillPrice.color=currency;
        skillPrice.text=owned||!Learned(branch)?"":(Skill(cursor)?"고급 보석   ":"일반 보석   ")+(skill.price+4*(focused.level-1));
        applyNode.button.interactable=available;
        applyNode.price.text=!Learned(branch)?"상점에서 도구 구매":root?tool==cursor?"장착 중":"장착":owned?stat?"강화 완료":Own(cursor)?"끄기":"켜기":
            !Next(focused)?"이전 단계 필요":!available?"보석 부족":stat?"강화":"해금";
        applyNode.button.image.color=available?currency:Locked;
        applyNode.price.color=available?Ink:Muted;
        benchStatus.text=status;
        if(status!=""&&stat)benchStatus.text="강화 완료";
        if(!owned&&Learned(branch)&&!PathReady(focused)){
            var parent=ParentOf(focused);
            benchStatus.text=$"선행   {Nodes[parent.id].label} {parent.level}단계";
        }
    }
}
