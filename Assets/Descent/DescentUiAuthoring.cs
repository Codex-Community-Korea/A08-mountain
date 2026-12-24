#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;

public sealed partial class DescentRun {
    static RectTransform Box(Transform parent,string name,float x,float y,float w,float h){
        var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
        r.gameObject.layer=5;r.SetParent(parent,false);r.sizeDelta=new Vector2(w,h);
        if(parent.GetComponent<Canvas>()==null){
            var offset=RectOf(parent).sizeDelta*.5f;
            r.anchoredPosition=new Vector2(x+w/2-offset.x,offset.y-y-h/2);
        }
        return r;
    }
    static Image Panel(Transform parent,string name,float x,float y,float w,float h,Color c,Sprite sprite=null){
        var img=Box(parent,name,x,y,w,h).gameObject.AddComponent<Image>();
        img.sprite=sprite;img.color=c;img.preserveAspect=sprite!=null;img.raycastTarget=false;return img;
    }
    static Text Label(Transform parent,string value,float x,float y,float w,float h,Color color,int size=18,TextAnchor align=TextAnchor.MiddleCenter){
        var t=Box(parent,value,x,y,w,h).gameObject.AddComponent<Text>();
        t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.fontSize=size;t.alignment=align;
        t.verticalOverflow=VerticalWrapMode.Overflow;t.color=color;t.text=value;t.raycastTarget=false;return t;
    }
    static Button Click(Image img){
        img.raycastTarget=true;var b=img.gameObject.AddComponent<Button>();
        b.targetGraphic=img;b.navigation=new Navigation{mode=Navigation.Mode.None};b.transition=Selectable.Transition.None;return b;
    }
    static Image Bar(Transform parent,string name,float x,float y,float w,float h,Color color){
        var bg=Panel(parent,name,x,y,w,h,Slate);
        var fill=Panel(bg.transform,"Fill",0,0,w,h,color);
        fill.rectTransform.pivot=new Vector2(0,.5f);fill.rectTransform.anchoredPosition=Vector2.left*w/2;return fill;
    }
    Wallet MakeWallet(Transform parent,float x,float y){
        var r=Box(parent,"Wallet",x,y,215,32);
        Panel(r,"Gem",0,2,27,27,Color.white,artShard);
        Panel(r,"Jewel",118,2,27,27,Color.white,artJewel);
        return new Wallet{normal=Label(r,"120",34,0,82,32,Mint,21,TextAnchor.MiddleLeft),rare=Label(r,"0",152,0,65,32,Lilac,21,TextAnchor.MiddleLeft)};
    }
    void AuthorUI(){
        RectTransform Page(string n)=>Box(canvas.transform,n,0,0,1152,720);
        titlePage=Page("Title");hud=Page("HUD");store=Page("Shop");bench=Page("Workbench");result=Page("Result");
        titleFade=titlePage.gameObject.AddComponent<CanvasGroup>();
        Panel(titlePage,"Backdrop",-800,-800,2752,2320,Ink);
        rings=new Image[12];
        for(int i=0;i<12;i++){
            rings[i]=Panel(titlePage,"Shaft "+i,436,205,280,280,new Color(.27f,.18f,.26f),artBoreStone);
            rings[i].transform.localScale=Vector3.one*Mathf.Exp(i*.235f);
        }
        logo=Box(titlePage,"Logo",231,128,690,360).gameObject.AddComponent<RawImage>();logo.texture=titleLogo;
        logo.gameObject.AddComponent<AspectRatioFitter>().aspectMode=AspectRatioFitter.AspectMode.None;
        float aspect=(float)titleLogo.width/titleLogo.height;
        logo.rectTransform.sizeDelta=new Vector2(Mathf.Min(690,360*aspect),Mathf.Min(360,690/aspect));
        Label(titlePage,"아무 키나 눌러 시작",0,520,1152,48,Paper,26);
        Label(titlePage,"WASD   이동      J   공격      K   회피      E   상호작용",0,585,1152,30,Muted,17);
        var hpPanel=Panel(hud,"Health",26,24,310,65,Ink).transform;
        floorLabel=Label(hpPanel,"지상",14,10,70,40,Gold,22);
        life=Label(hpPanel,"체력    32 / 32",87,4,190,33,Paper,17,TextAnchor.MiddleLeft);
        hpBar=Bar(hpPanel,"HP",86,39,197,10,Red);
        hudWallet=MakeWallet(Panel(hud,"Currency",901,24,226,55,Ink).transform,18,12);
        threats=Label(hud,"통로 봉쇄",436,31,280,37,Gold);
        fallBar=Bar(hud,"Landing",430,537,292,8,Gold);
        practiceHint=Panel(hud,"Training",310,555,532,38,new Color(.06f,.045f,.09f,.86f));
        hintLabel=Label(hud,"안내",125,555,902,38,Paper);
        var row=Box(hud,"Quick slots",406,606,340,77);
        belt=new Tile[4];
        for(int i=0;i<4;i++){
            var outer=Panel(row,Tools[i],87*i,0,79,77,i==0?Gold:Slate);
            var r=outer.transform;
            belt[i]=new Tile{button=Click(outer),background=Panel(r,"Inset",3,3,73,71,Ink),
                icon=Panel(r,"Icon",18,10,44,36,Color.white,Symbol(Slots[i])),
                label=Label(r,$"{i+1}  "+(i==3?"×0":Tools[i]),0,46,79,25,Paper,14)};
        }
        beltHint=Label(hud,"1–4  /  휠  선택",764,626,210,34,Muted,16,TextAnchor.MiddleLeft);
        rollBar=Bar(hud,"Dodge",427,691,298,4,Mint);
        var pool=Box(hud,"World labels",0,0,1152,720);
        marks=new Text[32];
        for(int i=0;i<marks.Length;i++){
            var m=Panel(pool,"Marker "+i,0,0,80,30,new Color(.06f,.045f,.09f,.84f));
            marks[i]=Label(m.transform,"위치", -35,0,150,30,Paper,16);
            m.gameObject.SetActive(false);
        }
        Panel(result,"Backdrop",262,213,628,294,Ink);
        outcome=Label(result,"탐사 종료",262,250,628,52,Gold,32);
        summary=Label(result,"기록",262,325,628,48,Paper,22);
        Label(result,"Enter / A    지상으로 복귀",262,410,628,38,Mint);
        Panel(store,"Backdrop",46,42,1060,636,new Color(.145f,.095f,.12f));
        Panel(store,"Accent",46,42,1060,5,Gold);
        Panel(store,"Trader",80,66,73,78,Color.white,artTrader);
        Label(store,"광부의 상점",176,68,420,45,Gold,30,TextAnchor.MiddleLeft);
        Label(store,"장비와 소모품   /   모두 일반 보석으로 결제",177,112,550,28,Paper,17,TextAnchor.MiddleLeft);
        storeWallet=MakeWallet(store,876,84);
        stock=new Tile[4];
        for(int i=0;i<4;i++){
            int id=Stocks[i];var n=Nodes[id];var bg=Panel(store,n.label,80,163+i*106,990,94,Slate);
            var r=bg.transform;
            Panel(r,"Item",28,16,65,60,Color.white,Symbol(id));
            Label(r,n.label,120,8,450,33,Paper,22,TextAnchor.MiddleLeft);
            Label(r,n.desc,120,41,630,46,Muted,16,TextAnchor.MiddleLeft);
            stock[i]=new Tile{button=Click(bg),highlight=Panel(r,"Focus",0,0,5,94,Gold),
                icon=Panel(r,"Gem",857,32,28,28,Color.white,artShard),
                price=Label(r,n.price.ToString(),883,24,96,44,Mint,22)};
        }
        storeStatus=Label(store,"거래 결과",84,601,490,44,Gold,19,TextAnchor.MiddleLeft);
        Label(store,"↑ ↓  선택     J / A  구입     E / B  닫기",574,601,490,44,Paper,17,TextAnchor.MiddleRight);
        AuthorWorkbench();LayoutRadial();
        foreach(var p in new[]{titlePage,store,bench,result})p.gameObject.SetActive(false);
    }
    [UnityEditor.MenuItem("Dungeon Deep/Place skill board #F3")]
    static void PlaceBoard(){
        var scene=UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
        var run=FindAnyObjectByType<DescentRun>();
        if(!run||scene.isDirty||Application.isPlaying||scene.path!="Assets/Scenes/IncrementalDescent.unity")return;
        if(run.board){
            if(run.board.content.name=="Branch Map")return;
            run.LayoutRadial();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            return;
        }
        var original=run.bench;
        run.bench=Box(run.canvas.transform,"Workbench",0,0,1152,720);
        run.AuthorWorkbench();run.LayoutRadial();
        run.bench.gameObject.SetActive(false);
        DestroyImmediate(original.gameObject);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
    }
    void LayoutRadial(){
        board.content.name="Branch Map";
        board.content.anchoredPosition=Vector2.zero;
        void Place(Component c,float x,float y,float w,float h,float scale=1){
            var t=RectOf(c);
            t.sizeDelta=new Vector2(w,h);
            t.anchoredPosition=new Vector2(x+w*scale/2-576,360-y-h*scale/2);
            t.localScale=Vector3.one*scale;
        }
        Place(bench.Find("Backdrop"),14,14,1124,692);
        Place(board.viewport,25,51,867,619);
        Place(bench.Find("Details"),900,144,278,526,.82f);
        Place(bench.Find("Wallet"),945,19,215,32,.82f);
        var legend=new[]{"보유","강화","해금","잠김"};
        foreach(var t in bench.GetComponentsInChildren<Text>(true)){
            if(t.transform.parent!=bench)continue;
            int index=System.Array.IndexOf(legend,t.text);
            if(index>=0){Place(t,660+index*56,17,56,32);t.fontSize=14;}
            if(t.text=="작업대"){Place(t,36,17,140,32);t.fontSize=18;}
            if(t.text.StartsWith("드래그")){
                Place(t,30,671,1092,33);t.fontSize=14;
                t.text="드래그   이동      방향키 / 스틱   선택      Q · Tab / LB · RB   도구 찾기      J / A   적용      E / B   닫기";
            }
        }
        for(int w=0;w<3;w++){
            var shortcut=bench.Find("Focus "+Tools[w]);
            if(shortcut)DestroyImmediate(shortcut.gameObject);
            var tree=trees[w];
            tree.root.gameObject.SetActive(true);
            tree.root.anchoredPosition=Vector2.zero;
            Vector2 axis=Dir(w*120*Mathf.Deg2Rad),up=Vector2.Perpendicular(axis);
            int Index(int id,int level)=>System.Array.FindIndex(tree.nodes,n=>n.id==id&&n.level==level);
            void Path(int id,int from,int tier,params (int x,int y)[] points){
                int parent=Index(from,tier);
                if(parent<0||points.Length!=Nodes[id].cap)throw new System.InvalidOperationException(Nodes[id].label);
                for(int i=0;i<points.Length;i++){
                    int k=Index(id,i+1);
                    var n=tree.nodes[k];
                    n.parent=parent;
                    RectOf(n.button).anchoredPosition=54*(axis*points[i].x+up*points[i].y);
                    parent=k;
                }
            }
            RectOf(tree.nodes[0].button).anchoredPosition=54*up;
            Path(Heart,w,1,(0,2),(0,3),(0,4),(0,5),(0,6),(1,7),(1,8),(1,9));
            if(w==Drill){
                Path(Ticks,w,1,(-1,2),(-2,3),(-2,4),(-2,5),(-3,6));
                Path(Bite,w,1,(1,2),(2,3),(2,4),(2,5),(3,6),(3,7),(4,8),(5,8));
                Path(Strength,Ticks,2,(-3,3),(-4,3),(-5,4),(-6,4),(-7,5),(-8,5),(-8,6),(-8,7));
                Path(Range,Bite,2,(3,3),(4,3),(5,4),(6,4),(7,5),(8,5),(8,6),(8,7));
                Path(Steer,Strength,2,(-4,4));
                Path(Redirect,Ticks,4,(-1,6));
                Path(Bank,Bite,3,(3,4));
            }else{
                Path(Strength,w,1,(-1,2),(-2,3),(-3,3),(-4,4),(-5,4),(-6,5),(-7,5),(-8,6));
                Path(Range,w,1,(1,2),(2,3),(3,3),(4,4),(5,4),(6,5),(7,5),(8,6));
                Path(w==Rope?Dodge:Spin,Strength,2,(-2,4));
                Path(w==Rope?Focus:Smash,Range,3,(4,3));
                if(w==Rope)Path(Link,Heart,4,(1,5));
            }
            foreach(var n in tree.nodes){
                n.weapon=w;
                RectOf(n.button).localScale=Vector3.one*(n.id<=Rod?.65f:Skill(n.id)?.64f:.60f);
                n.selected.enabled=n.id==Drill;
                n.icon.color=n.id<=Rod?Color.white:Skill(n.id)?Lilac:Mint;
                if(n.parent>=0)Line(n,tree.nodes[n.parent],Locked);
            }
        }
        FitBoard();
    }
    static DescentGlyph Glyph(Transform parent,int id,float x,float y,float size){
        var g=Box(parent,"Symbol",x,y,size,size).gameObject.AddComponent<DescentGlyph>();
        g.kind=id;g.raycastTarget=false;g.color=Mint;return g;
    }
    void AuthorWorkbench(){
        Panel(bench,"Backdrop",14,18,1124,684,Ink);
        Label(bench,"작업대",48,36,116,48,Paper,26,TextAnchor.MiddleLeft);
        benchWallet=MakeWallet(bench,888,44);
        trees=new TreePage[3];
        var view=Panel(bench,"Viewport",34,105,794,526,new Color(.092f,.083f,.145f));
        view.raycastTarget=true;
        view.gameObject.AddComponent<RectMask2D>();
        board=view.gameObject.AddComponent<ScrollRect>();board.viewport=view.rectTransform;
        board.content=Box(view.transform,"Pan",0,0,1610,1250);board.content.anchoredPosition=Vector2.zero;
        board.movementType=ScrollRect.MovementType.Clamped;board.decelerationRate=.045f;board.scrollSensitivity=28;
        for(int w=0;w<3;w++){
            var root=Box(board.content,"Tree "+Tools[w],0,0,1610,1250);
            var list=new System.Collections.Generic.List<Socket>();
            void Add(int id,int tier,int parent){
                int size=id<=Rod?74:Skill(id)?62:55;
                var p=Vector2.zero;
                var rim=Panel(root,Nodes[id].label+" "+tier,0,0,size,size,Locked);
                rim.rectTransform.anchoredPosition=p;
                var t=rim.transform;
                var n=new Socket{id=id,level=tier,parent=parent,button=Click(rim)};
                n.selected=Panel(t,"Focus",-5,-5,size+10,size+10,Paper);
                n.selected.enabled=id==w;
                var inset=Panel(t,"Face",3,3,size-6,size-6,Slate);
                n.fill=inset;
                if(id<=Rod)n.icon=Panel(t,"Tool",9,9,size-18,size-18,Color.white,Symbol(id));
                else n.icon=Glyph(t,id,(size-36)*.5f,(size-36)*.5f,36);
                if(parent>=0){
                    n.edge=Panel(root,"Path "+id+"."+tier,0,0,1,4,Locked);
                    n.edge.transform.SetAsFirstSibling();Line(n,list[parent],Locked);
                }
                list.Add(n);
            }
            Add(w,1,-1);
            for(int id=3;id<Tonic;id++){
                if(Nodes[id].parent>=0&&Nodes[id].parent!=w)continue;
                int parent=0;
                for(int tier=1;tier<=Nodes[id].cap;tier++){
                    Add(id,tier,parent);
                    parent=list.Count-1;
                }
            }
            trees[w]=new TreePage{root=root,nodes=list.ToArray()};

        }
        var pane=Panel(bench,"Details",840,105,278,526,new Color(.152f,.135f,.205f)).transform;
        applyNode=new Tile{icon=Panel(pane,"Icon",100,43,78,70,Color.white,artDrill),
            label=Label(pane,"드릴",10,133,258,40,Paper,25)};
        detailGlyph=Glyph(pane,0,103,42,72);detailGlyph.enabled=false;
        detailRank=Label(pane,"기본 도구",10,178,258,30,Gold,16);
        description=Label(pane,Nodes[0].desc,22,214,234,103,Paper,17);
        skillPrice=Label(pane,"가격",10,326,258,44,Mint,20);
        applyNode.button=Click(Panel(pane,"Apply",24,384,230,58,Mint));
        applyNode.price=Label(applyNode.button.transform,"장착",0,0,230,58,Ink,20);
        benchStatus=Label(pane,"",10,453,258,50,Gold,16);benchStatus.name="Status";
        Label(bench,"드래그   이동      방향키   선택      Q · Tab / LB · RB   무기      J / A   적용      E / B   닫기",32,643,1088,43,Muted,16);
        for(int i=0;i<4;i++){
            var c=new[]{Gold,Mint,Lilac,Muted}[i];
            Label(bench,new[]{"보유","강화","해금","잠김"}[i],622+59*i,40,57,38,c,15);
        }
    }
}
#endif
