using System;

public sealed class Expedition
{
    public const int MaxHp=10;
    public int Hp { get; private set; }=MaxHp;
    public bool Dead => Hp==0;
    public int LastFloor { get; private set; }
    public int Drop { get; private set; }
    public int LastDamage => DamageFor(Drop);
    public static int DamageFor(int floors) => floors<2 ? 0 : floors*2;
    public const int FinalFloor=4;
    public int Goal {get; private set;}=FinalFloor;
    public void BeginDungeon(int goal,bool startAtGoal=false)
    {
        Goal=Math.Max(1,goal);
        Floor=LastFloor=startAtGoal?Goal:0;
        Drop=0;
    }
    public void LandInDungeon(int floor)
    {
        Land(floor);
        Floor=LastFloor;
    }
    public void TravelToFloor(int destination)
    {
        if(Finished || destination<1 || destination>Goal)return;
        Floor=LastFloor=destination;
        Drop=0;
    }
    public bool Heal(int amount)
    {
        if(Finished || amount<=0 || Hp>=MaxHp)return false;
        Hp=Math.Min(MaxHp,Hp+amount);
        return true;
    }
    public int Floor { get; private set; }=1;
    public bool Won { get; private set; }
    public bool Finished => Dead || Won;
    public int Followers { get; private set; }
    public int EnemyCount => (Floor==1?2:Floor==2?5:Floor==3?7:1)+Followers;
    public void BeginShaft() { LastFloor=Floor-1; Drop=0; }
    public bool EnterFloor(int remaining)
    {
        if(Finished || LastFloor+1<=Floor || LastFloor>=FinalFloor) return false;
        Floor=LastFloor+1;
        Followers=Math.Min(2,Math.Max(0,remaining));
        return true;
    }
    public void DefeatBoss() { if(!Dead && Floor==Goal) Won=true; }
    public void Land(int floor)
    {
        if(Dead || floor<=LastFloor) return;
        Drop=floor-LastFloor;
        LastFloor=floor;
        TakeDamage(LastDamage);
    }
    public event Action Damaged;
    public void TakeDamage(int amount)
    {
        if(Finished || amount<=0)return;
        Hp=Math.Max(0,Hp-amount);
        Damaged?.Invoke();
    }

    public enum Item { Byproduct, Mushroom, Spine, Silk, Battery }
    public static readonly string[] ItemNames={"파리 날개","버섯","가시","거미줄","배터리"};
    public static readonly string[] ItemIcons={"FlyWing","Mushroom","Thorn","Silk","Battery"};
    public static readonly string[] Benefits={"이동 거리 +35%","넉백 +65%","피해 +60%","이동 거리 +20%","연쇄 감전"};
    public static readonly int[] Life={20,18,16,20,10};
    public enum Quick { Empty, Basic, Wood, Iron, Potion }
    public static readonly string[] RodNames={"","나무막대","강화 나무막대","철막대","회복약"};
    static readonly string[] RodIcons={null,"WoodRod","OakRod","IronRod","HeartFull"};
    readonly Quick[] quick={Quick.Basic,Quick.Empty,Quick.Empty,Quick.Empty};
    struct Charm
    {
        public Item kind;
        public int life;
        public Charm(Item item){kind=item;life=Life[(int)item];}
    }
    readonly Charm?[] tips=new Charm?[4];
    public int WeaponSlot=>weaponSlot;
    public string WeaponIcon=>SlotIcon(weaponSlot);
    public string WeaponName=>RodNames[(int)quick[weaponSlot]];
    public Item? Equipped=>tips[weaponSlot]?.kind;
    public int Durability(int slot)=>tips[slot]?.life??0;
    public string CharmIcon(int slot)=>tips[slot] is Charm c?ItemIcons[(int)c.kind]:null;
    public float Knockback=>(quick[weaponSlot] switch {Quick.Wood=>1.25f,Quick.Iron=>1.4f,_=>1f})*
        (Equipped==Item.Mushroom?1.65f:1f);
    public float Travel=>Equipped==Item.Byproduct?1.35f:Equipped==Item.Silk?1.2f:1;
    public float Power=>(quick[weaponSlot] switch {Quick.Wood=>1.25f,Quick.Iron=>1.5f,_=>1f})*
        (Equipped==Item.Spine?1.6f:Equipped==Item.Battery?1.8f:1f);
    public bool HasThunder {get;private set;} // One chest reward per expedition.
    public int SelectedSlot {get; private set;}
    public int PotionCount {get; private set;}
    int weaponSlot;
    public Quick SlotAt(int i)=>quick[i];
    public bool Owns(Quick item)=>Array.IndexOf(quick,item)>=0;
    public bool EquipOwned(Quick item)=>SelectSlot(Array.IndexOf(quick,item));
    public string SlotIcon(int i)=>RodIcons[(int)quick[i]];
    public bool BuyRod(Quick kind)
    {
        if(Finished || (kind!=Quick.Wood && kind!=Quick.Iron) || Array.IndexOf(quick,kind)>=0)return false;
        return SelectSlot(Register(kind));
    }
    int Register(Quick kind)
    {
        int i=Array.IndexOf(quick,kind);
        if(i<0){i=Array.IndexOf(quick,Quick.Empty);quick[i]=kind;}
        return i;
    }
    public int StorePotion()
    {
        PotionCount++;
        return Register(Quick.Potion);
    }
    public bool SelectSlot(int i)
    {
        if(i<0 || i>=quick.Length || quick[i]==Quick.Empty)return false;
        SelectedSlot=i;
        if(quick[i]!=Quick.Potion)
        {
            weaponSlot=i;
        }
        return true;
    }
    public bool SelectPotion()=>SelectSlot(Array.IndexOf(quick,Quick.Potion));
    public bool PotionSelected=>quick[SelectedSlot]==Quick.Potion;
    public bool DrinkPotion()
    {
        if(!PotionSelected || PotionCount==0 || !Heal(4))return false;
        if(--PotionCount==0)
        {
            quick[SelectedSlot]=Quick.Empty;
            SelectSlot(weaponSlot);
        }
        return true;
    }
    public void NextWeapon()
    {
        for(int n=1;n<=quick.Length;n++)
        {
            int i=(SelectedSlot+n)%quick.Length;
            if(quick[i]!=Quick.Potion && SelectSlot(i))return;
        }
    }
    public bool OpenChest()
    {
        if(Finished || HasThunder || !TryAdd(Item.Battery))return false;
        HasThunder=true;
        return true;
    }
    public bool WearCharm()
    {
        if(!(tips[weaponSlot] is Charm charm))return false;
        if(--charm.life>0){tips[weaponSlot]=charm;return false;}
        tips[weaponSlot]=null;
        return true;
    }
    Charm?[] slots=new Charm?[4];
    readonly System.Collections.Generic.List<Item> sent=new System.Collections.Generic.List<Item>();
    public int Capacity=>slots.Length;
    public int Used {get{int n=0;foreach(var c in slots)if(c.HasValue)n++;return n;}}
    public int Sent=>sent.Count;
    public Item SentItem(int index)=>sent[index];
    public static int SalePrice(Item item)=>item switch
    {
        Item.Byproduct=>1, Item.Mushroom=>2, Item.Spine=>3, Item.Silk=>4, _=>0
    };
    public int SaleGold {get; private set;}
    public Item? At(int index)=>slots[index]?.kind;
    public int Remaining(int index)=>slots[index]?.life??0;
    public void Expand(int amount)
    {
        if(amount>0)Array.Resize(ref slots,checked(slots.Length+amount));
    }
    public bool TryAdd(Item item)
    {
        int index=Array.IndexOf(slots,null);
        if(index<0)return false;
        slots[index]=new Charm(item);
        return true;
    }
    public bool Attach(int index)
    {
        if(Finished || index<0 || index>=Capacity || !slots[index].HasValue)return false;
        (slots[index],tips[weaponSlot])=(tips[weaponSlot],slots[index]);
        return SelectSlot(weaponSlot);
    }
    public bool Detach()
    {
        int i=Array.IndexOf(slots,null);
        if(i<0 || !Equipped.HasValue)return false;
        slots[i]=tips[weaponSlot];
        tips[weaponSlot]=null;
        return true;
    }
    public bool Send(int index)
    {
        if(Finished || index<0 || index>=Capacity || !slots[index].HasValue)return false;
        var item=slots[index].Value.kind;
        int price=SalePrice(item);
        if(price==0)return false;
        sent.Add(item);
        SaleGold+=price;
        slots[index]=null;
        return true;
    }
    public int Count(Item item)
    {
        int count=0;
        foreach(var value in slots)if(value?.kind==item)count++;
        return count;
    }
}
