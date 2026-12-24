using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public sealed partial class DescentRun
{
    const string Key="DD.Incremental.01.";
    // Original flags stay stable for existing tools and optional abilities.
    const int Drill=0,Rope=1,Rod=2,Ticks=3,Steer=4,Bank=5,Bite=6,Redirect=7,
        Range=8,Focus=9,Dodge=10,Link=11,Spin=12,Smash=13,Strength=14,Heart=15,Tonic=16,Gem=17;
    static readonly string[] Tools={"드릴","로프","막대","회복약"};
    sealed class Node {
        public string label,desc;
        public int price,parent,cap;
        public Node(string name,string text,int cost,int from,int max){
            label=name;desc=text;price=cost;parent=from;cap=max;
        }
    }
    // Stable ability IDs. Range and Strength use separate rank slots per weapon.
    static readonly Node[] Nodes={
        new("드릴","돌진 후 적을 고정합니다. 마지막 타격에 이동 방향으로 튕겨 나갑니다.",0,-1,1),
        new("로프","길게 눌러 포획하고 놓아 돌진합니다. 이동으로 반격 각도를 조절합니다.",18,-1,1),
        new("막대","전방을 넓게 휘두릅니다. 약하게 밀쳐 연속 타격하기 쉽습니다.",16,-1,1),
        new("고정 횟수","드릴 고정 피해 1회 추가",8,Drill,5),
        new("선회","드릴 돌진 중 이동 방향으로 궤도를 틉니다.",1,Drill,1),
        new("벽 반사","드릴로 벽에 닿으면 한 번 반사됩니다.",1,Drill,1),
        new("고정 피해","고정 타격마다 피해 1 증가",8,Drill,8),
        new("재돌진","드릴 이탈 중 공격하면 다시 돌진합니다.",2,Drill,1),
        new("범위","이 무기의 공격 거리 8% 증가",8,-1,8),
        new("집중","로프 장력이 생기면 0.85초간 시간이 느려집니다.",1,Rope,1),
        new("회피 포획","회피 궤적에 돌진하거나 튕겨 온 적을 포획합니다.",1,Rope,1),
        new("연결","로프 돌진이 적중할 때 공격을 누르면 다시 연결합니다.",2,Rope,1),
        new("회피 회전","막대를 들고 회피하면 몸을 중심으로 한 바퀴 공격합니다.",1,Rod,1),
        new("끝치기","막대 바깥 30%로 맞힌 적에게 두 배 피해를 줍니다.",1,Rod,1),
        new("공격력","이 무기의 직접 피해 2 증가",8,-1,8),
        new("체력","최대 체력과 현재 체력 2 증가",8,-1,8),
        new("회복약","한 병을 보관합니다. 하단에서 선택해 사용하면 체력 8 회복",6,-1,1),
        new("고급 보석","작업대에서 보라색 특수 기술을 해금합니다.",20,-1,1)
    };
    static readonly int[] Stocks={Rope,Rod,Tonic,Gem};
    static readonly int[] Slots={Drill,Rope,Rod,Tonic};
    int money,learned,disabled,tool,cursor,gems,potions,slot;
    readonly int[] ranks=new int[22];
    int branch;
    static int RankSlot(int id,int weapon)=>weapon==Drill||id!=Strength&&id!=Range?id:18+2*(weapon-1)+(id==Range?1:0);
    int Rank(int id)=>ranks[RankSlot(id,branch)];
    void SelectTree(int id){
        stickDelay=0;stickAxis=Vector2.zero;
        FitBoard();FocusNode(trees[id].nodes[0],true);
    }
    bool menu;
    Font font;
    int Power=>ranks[RankSlot(Strength,tool)];
    int MaxHP=>20+2*ranks[Heart];
    float Reach=>1+.08f*ranks[RankSlot(Range,tool)];
    bool Learned(int id)=>id<0||(learned&(1<<id))!=0;
    bool Own(int id)=>Learned(id)&&(disabled&(1<<id))==0;
    bool Stat(int id)=>Nodes[id].cap>1;
    bool Skill(int id)=>id>Rod&&id<Tonic&&!Stat(id);
    bool Visible(int id)=>id<Tonic&&Learned(branch)&&(id<=Rod?id==branch:Nodes[id].parent<0||Nodes[id].parent==branch);
    int Cost(int id)=>Nodes[id].price+4*Rank(id);
    void ReadProgress(){
        learned=PlayerPrefs.GetInt(Key+"tree")|1;
        disabled=PlayerPrefs.GetInt(Key+"off")&~7;
        money=PlayerPrefs.GetInt(Key+"money");
        gems=PlayerPrefs.GetInt(Key+"gems");potions=PlayerPrefs.GetInt(Key+"potions");
        for(int i=0;i<Nodes.Length;i++)if(Stat(i))
            ranks[i]=Clamp(PlayerPrefs.GetInt(Key+"rank"+i),0,Nodes[i].cap);
        if(!PlayerPrefs.HasKey(Key+"camp")){
            ranks[Strength]=PlayerPrefs.GetInt(Key+"power");ranks[Heart]=PlayerPrefs.GetInt(Key+"hearts");
            // Formerly purchased base moves are now included in the weapon.
            money+=(Learned(Ticks)?12:0)+(Learned(Bite)?20:0)+(Learned(Range)?12:0);
            learned&=~((1<<Ticks)|(1<<Bite)|(1<<Range));
        }
        for(int w=Rope;w<=Rod;w++)foreach(int id in new[]{Range,Strength}){
            int key=RankSlot(id,w);
            ranks[key]=Clamp(PlayerPrefs.GetInt(Key+"rank"+key,ranks[id]),0,Nodes[id].cap);
        }
        if(!PlayerPrefs.HasKey(Key+"rank18"))Save();
        font=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Apple SD Gothic Neo","Noto Sans CJK KR","Arial"},24);
    }
    bool simulation;
    void Save(){
        if(simulation)return;
        PlayerPrefs.SetInt(Key+"camp",1);
        PlayerPrefs.SetInt(Key+"tree",learned);PlayerPrefs.SetInt(Key+"off",disabled);
        PlayerPrefs.SetInt(Key+"money",money);PlayerPrefs.SetInt(Key+"gems",gems);
        PlayerPrefs.SetInt(Key+"potions",potions);
        for(int i=0;i<Nodes.Length;i++)if(Stat(i))PlayerPrefs.SetInt(Key+"rank"+i,ranks[i]);
        for(int i=18;i<ranks.Length;i++)PlayerPrefs.SetInt(Key+"rank"+i,ranks[i]);
        PlayerPrefs.Save();
    }
    void Earn(int amount){money+=amount;runGold+=amount;Save();}
    string status;
    void Choose(int id){
        status="";
        if(shopOpen){
            if(System.Array.IndexOf(Stocks,id)<0)return;
            if(id<=Rod&&Learned(id)){status="이미 보유한 무기";return;}
        }else{
            if(!Visible(id))return;
            if(id<=Rod){Equip(id);status="장착 완료";return;}
            if(Skill(id)&&Learned(id)){disabled^=1<<id;Save();status=Own(id)?"활성화":"비활성화";return;}
            if(Stat(id)&&Rank(id)>=Nodes[id].cap){status="최대 단계";return;}
            if(!PathReady(FindSocket(id,Stat(id)?Rank(id)+1:1)))return;
        }
        int cost=Cost(id);
        if(Skill(id)){
            if(gems<cost){status="고급 보석 부족";return;}
            gems-=cost;
        }else{
            if(money<cost){status="일반 보석 부족";return;}
            money-=cost;
        }
        if(id==Tonic)potions++;
        else if(id==Gem)gems++;
        else if(Stat(id)){ranks[RankSlot(id,branch)]++;if(id==Heart)hp+=2;}
        else{learned|=1<<id;disabled&=~(1<<id);if(id<=Rod)Equip(id);}
        Save();status=Nodes[id].label+(shopOpen?" 구매 완료":Stat(id)?" 강화 완료":" 해금 완료");
    }
    void Equip(int id){
        if((id==Tonic?potions<=0:!Learned(id))||Busy)return;
        slotPulse=.18f;
        slot=System.Array.IndexOf(Slots,id);
        if(id!=Tonic)tool=id;
    }
    void UsePotion(){
        if(hp==MaxHP){Say("체력이 가득 찼습니다");return;}
        if(potions>0){hp=Min(MaxHP,hp+8);potions--;Save();Say("회복약 사용");}
        slot=tool;
    }
    void BeltInput(Keyboard k,Gamepad g){
        if(Busy)return;
        if(k!=null)for(int i=0;i<4;i++)if(k[(UnityEngine.InputSystem.Key)((int)UnityEngine.InputSystem.Key.Digit1+i)].wasPressedThisFrame)Equip(Slots[i]);
        int delta=(k?.qKey.wasPressedThisFrame==true||g?.rightShoulder.wasPressedThisFrame==true)?1:
                  g?.leftShoulder.wasPressedThisFrame==true?-1:0;
        if(Mouse.current!=null)delta-=(int)System.Math.Sign(Mouse.current.scroll.y.ReadValue());
        if(delta==0)return;
        for(int i=1;i<=4;i++){
            int next=(slot+i*(delta>0?1:-1)+4)%4;
            if(next==3?potions>0:Learned(next)){Equip(Slots[next]);return;}
        }
    }
    void MenuInput(){
        var k=Keyboard.current;var g=Gamepad.current;
        if(DungeonInput.Back||DungeonInput.Use){menu=false;return;}
        if(!shopOpen){
            int delta=k?.qKey.wasPressedThisFrame==true||g?.leftShoulder.wasPressedThisFrame==true?-1:
                k?.tabKey.wasPressedThisFrame==true||g?.rightShoulder.wasPressedThisFrame==true?1:0;
            if(delta!=0){SelectTree((branch+3+delta)%3);return;}
        }
        bool U=k?.upArrowKey.wasPressedThisFrame==true||g?.dpad.up.wasPressedThisFrame==true;
        bool D=k?.downArrowKey.wasPressedThisFrame==true||g?.dpad.down.wasPressedThisFrame==true;
        bool L=k?.leftArrowKey.wasPressedThisFrame==true||g?.dpad.left.wasPressedThisFrame==true;
        bool R=k?.rightArrowKey.wasPressedThisFrame==true||g?.dpad.right.wasPressedThisFrame==true;
        if(U||D||L||R){
            status="";
            if(shopOpen)cursor=Stocks[(System.Array.IndexOf(Stocks,cursor)+(U||L?3:1))%4];
            else{
                MoveSocket(U?Vector2.up:D?Vector2.down:L?Vector2.left:Vector2.right);
            }
        }
        else if(!shopOpen)StickNavigate(g?.leftStick.ReadValue()??Vector2.zero,Time.unscaledDeltaTime);
        if(DungeonInput.ConfirmEnd||k?.jKey.wasPressedThisFrame==true){if(shopOpen)Choose(cursor);else ApplySocket();}
    }
}
