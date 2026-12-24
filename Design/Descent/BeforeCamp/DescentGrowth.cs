using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public sealed partial class DescentRun
{
    const string Key="DD.Incremental.01.";
    const int Drill=0, Rope=1, Rod=2, Drive=3, Steer=4, Bank=5, Hold=6, Redirect=7,
        Counter=8, Focus=9, Dodge=10, Link=11, Spin=12, Smash=13, Strength=14, Heart=15, Tonic=16;
    static readonly int[] Root={Drill,Rope,Rod};
    static readonly string[] Tools={"드릴","로프","막대"};
    sealed class Node {
        public string label,desc;
        public int price,parent,other;
        public Node(string title,string effect,int cost,int from=-1,int cross=-1){
            label=title;desc=effect;price=cost;parent=from;other=cross;
        }
    }
    static readonly Node[] Nodes={
        new("드릴","전방 짧은 찌르기",0),
        new("로프","정면 부채꼴 발사 · 놓으면 당겨 공격",18),
        new("막대","넓은 휘두르기와 넉백",16),
        new("드릴 돌진","짧은 찌르기를 전진 돌진으로 교체",12,Drill),
        new("선회","돌진 도중 방향 수정",14,Drive),
        new("벽 반사","드릴이 벽에서 한 번 튕김",16,Drive),
        new("드릴 홀드","누른 채 명중 → 고정 · 떼면 재출발",20,Drive),
        new("재돌진","돌진 중 한 번 더 입력해 방향 변경",18,Drive),
        new("로프 돌진","장력 후 버튼을 떼면 드릴 반격",12,Rope),
        new("집중","장력이 생기면 0.85초간 0.25배속",12,Counter),
        new("회피 캐치","로프가 빗나가면 회피 · 궤적으로 캐치",16,Rope),
        new("명중 로프","드릴 돌진 명중 시 연결 · 홀드보다 우선",22,Drive,Rope),
        new("회전","휘두르기 범위를 전 방향으로 확대",12,Rod),
        new("강타","막대 넉백 속도 12 → 21",14,Rod),
        new("공격력","직접 공격 피해 +2 · 최대 8회",8),
        new("체력","최대 체력과 현재 체력 +4 · 최대 8회",8),
        new("회복약","구매 즉시 체력 12 회복",6)
    };
    int money,learned,disabled,tool,Power,hearts,cursor;
    bool menu;
    Font font;
    int MaxHP=>32+4*hearts;
    bool Learned(int i)=>i<0||(learned&(1<<i))!=0;
    bool Own(int i)=>i<0||Learned(i)&&(disabled&(1<<i))==0&&Own(Nodes[i].parent)&&Own(Nodes[i].other);
    void ReadProgress(){
        learned=PlayerPrefs.GetInt(Key+"tree")|1;disabled=PlayerPrefs.GetInt(Key+"off")&~7;
        money=PlayerPrefs.GetInt(Key+"money");Power=PlayerPrefs.GetInt(Key+"power");hearts=PlayerPrefs.GetInt(Key+"hearts");
        font=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Apple SD Gothic Neo","Noto Sans CJK KR","Arial"},24);
    }
    void Save(){
        PlayerPrefs.SetInt(Key+"tree",learned);PlayerPrefs.SetInt(Key+"off",disabled);
        PlayerPrefs.SetInt(Key+"money",money);PlayerPrefs.SetInt(Key+"power",Power);PlayerPrefs.SetInt(Key+"hearts",hearts);
        PlayerPrefs.Save();
    }
    void Earn(int g){money+=g;runGold+=g;Save();}
    int Rank(int i)=>i==Strength?Power:i==Heart?hearts:0;
    int Cost(int i)=>Nodes[i].price+4*Rank(i);
    bool Ready(int i)=>Learned(Nodes[i].parent)&&Learned(Nodes[i].other)&&Rank(i)<8&&(i!=Tonic||hp<MaxHP);
    List<int> Rows(){
        var ids=new List<int>();
        if(shopOpen){
            if(!Learned(Rope))ids.Add(Rope);
            if(!Learned(Rod))ids.Add(Rod);
            ids.Add(Tonic);
        }
        ids.Add(Heart);ids.Add(Strength);
        for(int root=0;root<=2;root++)if(Learned(root)){
            ids.Add(root);
            for(int i=Drive;i<=Smash;i++){
                int parent=Nodes[i].parent;
                while(parent>2)parent=Nodes[parent].parent;
                if(parent==root&&(i!=Link||Learned(Rope)))ids.Add(i);
            }
        }
        return ids;
    }
    void Choose(int id){
        if(Learned(id)){
            if(id<=Rod){tool=id;menu=false;return;}
            disabled^=1<<id;Save();return;
        }
        if(!Ready(id)||money<Cost(id))return;
        money-=Cost(id);
        if(id==Tonic)hp=Min(MaxHP,hp+12);
        else if(id==Heart){hearts++;hp+=4;}
        else if(id==Strength)Power++;
        else{
            learned|=1<<id;
            if(id<=Rod)tool=id;
        }
        Save();cursor=Clamp(cursor,0,Rows().Count-1);
    }
    void MenuInput(){
        var k=Keyboard.current;var g=Gamepad.current;
        if(DungeonInput.Back||DungeonInput.Use){menu=false;return;}
        var rows=Rows();
        if(k?.upArrowKey.wasPressedThisFrame==true||g?.dpad.up.wasPressedThisFrame==true)cursor=(cursor+rows.Count-1)%rows.Count;
        if(k?.downArrowKey.wasPressedThisFrame==true||g?.dpad.down.wasPressedThisFrame==true)cursor=(cursor+1)%rows.Count;
        if(DungeonInput.ConfirmEnd||k?.jKey.wasPressedThisFrame==true)Choose(rows[cursor]);
    }
    void OnGUI(){
        float scale=Min(Screen.width/1152f,Screen.height/720f);
        var matrix=GUI.matrix;
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1152*scale)/2,(Screen.height-720*scale)/2,0),Quaternion.identity,Vector3.one*scale);
        var text=new GUIStyle(GUI.skin.label){font=font,fontSize=18,alignment=TextAnchor.MiddleLeft};
        void Label(float x,float y,string s,Color c,int size=18){
            text.normal.textColor=c;text.fontSize=size;GUI.Label(new Rect(x,y,1100,32),s,text);
        }
        void Panel(float x,float y,float w,float h){
            var old=GUI.color;GUI.color=new Color(.065f,.052f,.095f,.96f);
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=old;
        }
        Panel(16,12,1120,48);
        Label(34,20,$"B{index+1:00}    HP {hp} / {MaxHP}     {money} G     {Tools[tool]}     적 {(!cleared&&!here.locked?here.spawns.Count:foes.Count)}  {(here.locked?"통로 봉쇄":"")}",Gold);
        Label(581,20,"이동 WASD    공격 J / A    도구 Q / RB    성장 E / LT",Color.white,16);
        if(!finished&&!menu){
            string hint=falling?$"착지까지 {TimeToLand:0.00}초    WASD 공중 조향    J / A 구르기    {(roll>0?"구르기 중":rollCooldown>0?"회복 중":"준비")}":
                target!=null?(taut?"장력 발생 · 놓아서 공격":"멀어지면 줄이 팽팽해집니다"):
                here.shop&&Vector2.Distance(pos,XY(here.shop))<2.4f?"E / LT   중간 상점 열기":
                toastTime>0?toast:cleared?"열린 갱도로 이동":pinned!=null?"방향을 잡고 놓아서 재돌진":"붉은 선은 돌진 예고 · 황금색 적은 다음 충돌에 처치";
            if(falling){
                float time=TimeToLand;
                Panel(418,610,316,32);
                var c=GUI.color;GUI.color=time<=.36f?Mint:Gold;
                GUI.DrawTexture(new Rect(426,620,300*Clamp01(time/2.5f),10),Texture2D.whiteTexture);
                GUI.color=c;
                if(time<=.36f)Label(505,566,roll>0?"착지 준비":"지금 구르기",Mint,22);
            }
            if(!falling){
                void Mark(Vector2 p,string label,Color color){
                    var point=cam.WorldToViewportPoint(At(p,depth));
                    var x=(point.x-.5f)*Screen.width/scale;
                    var y=(.5f-point.y)*Screen.height/scale;
                    float factor=Max(1,Abs(x)/505f,Abs(y)/256f);
                    Label(554+x/factor,322+y/factor,label,color,14);
                }
                if(!cleared&&!here.locked)Mark(XY(here.arena),"전투방",Red);
                foreach(var t in here.holes)Mark(XY(t),!OpenExit?"잠김":t.name=="Drop_calm"?"완만":t.name=="Drop_plain"?"하강":"낙석",Gold);
                if(here.shop)Mark(XY(here.shop),"상점",Gold);
                if(here.cache&&here.cache.gameObject.activeSelf)Mark(XY(here.cache),"광맥",Mint);
                foreach(var f in foes)if((f.p-pos).sqrMagnitude>40)Mark(f.p,f.guard?"수문장":"◆",Red);
                Transform dest=here.shop&&Vector2.Distance(pos,XY(here.shop))>=2.4f?here.shop:null;
                if(!dest&&OpenExit&&here.holes.Count==1)dest=here.holes[0];
                if(dest){
                    var d=XY(dest)-pos;
                    hint+=$"    {(dest==here.shop?"상점":"갱도")}  {(d.y>1?"위":d.y< -1?"아래":"")} {(d.x>1?"오른쪽":d.x< -1?"왼쪽":"")} {d.magnitude:0.0}";
                }
            }
            Panel(16,658,1120,46);Label(34,664,hint,Mint);
        }
        if(finished){
            Panel(300,222,552,245);Label(343,258,victory?"심층 돌파":"탐사 종료",Gold,28);
            Label(343,320,$"B{index+1}   처치 {kills}   이번 탐사 +{runGold} G",Color.white);
            Label(343,375,"Enter / A    도구와 성장을 유지하고 재도전",Mint);
        }else if(menu){
            var rows=Rows();Panel(143,67,866,645);
            Label(172,80,shopOpen?"중간 상점    /    성장":"성장    /    도구 전환",Gold,23);
            Label(172,117,"↑ ↓ 선택 · J / A 적용 · E / B 닫기     구입한 능력은 다시 눌러 끄거나 켤 수 있어요.",Mint,15);
            var button=new GUIStyle(GUI.skin.button){font=font,fontSize=15,alignment=TextAnchor.MiddleLeft};
            for(int j=0;j<rows.Count;j++){
                int id=rows[j];var n=Nodes[id];int y=156+j*31;
                string state=Learned(id)?id<=Rod?(tool==id?"장착":"교체"):Own(id)?"사용 중":(disabled&(1<<id))!=0?"꺼짐":"부모 꺼짐":
                    Rank(id)>=8?"MAX":id==Tonic&&hp>=MaxHP?"체력 가득":!Ready(id)?"선행 필요":Cost(id)+" G";
                string title=(id>Rod&&id<=Smash?"    ↳ ":"")+n.label;
                if(id==Strength||id==Heart)title+=" "+Rank(id)+"/8";
                if(GUI.Button(new Rect(172,y,805,29),(j==cursor?" ▶ ":"     ")+title,button)){cursor=j;Choose(id);}
                Sprite icon=id switch {Drill=>artDrill,Rope=>artHook,Rod=>artRod,Tonic=>artTonic,Heart=>artTonic,Strength=>artOre,_=>null};
                if(icon)GUI.DrawTexture(new Rect(322,y+2,32,24),icon.texture,ScaleMode.ScaleToFit,true);
                Label(366,y-2,n.desc,Color.white,15);
                Label(866,y-2,state,Learned(id)?Mint:Ready(id)&&money>=Cost(id)?Gold:Color.gray,15);
            }
        }
        GUI.matrix=matrix;
    }
}
