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
    public void BeginShaft() { LastFloor=Drop=0; }
    public void Land(int floor)
    {
        if(Dead || floor<=LastFloor) return;
        Drop=floor-LastFloor;
        LastFloor=floor;
        TakeDamage(LastDamage);
    }
    public void TakeDamage(int amount)
    {
        if(amount>0) Hp=Math.Max(0,Hp-amount);
    }

    public enum Item { Byproduct }
    public enum Tip { A, B, C }
    public static readonly string[] Tips={"A형","B형","C형"};
    public readonly struct Recipe
    {
        public readonly Tip Result;
        public readonly Item Material;
        public readonly int Cost;
        public Recipe(Tip result,Item material,int cost)
        { Result=result; Material=material; Cost=cost; }
    }
    public static readonly Recipe[] Recipes={
        new Recipe(Tip.A,Item.Byproduct,1),
        new Recipe(Tip.B,Item.Byproduct,2),
        new Recipe(Tip.C,Item.Byproduct,3)
    };
    public Tip? Equipped { get; private set; }
    Item?[] slots=new Item?[4];
    readonly System.Collections.Generic.List<Item> sent=new System.Collections.Generic.List<Item>();
    public int Capacity => slots.Length;
    public int Used { get { int n=0; foreach(var slot in slots) if(slot.HasValue) n++; return n; } }
    public int Sent => sent.Count;
    public Item? At(int index) => slots[index];
    public void Expand(int amount)
    {
        if(amount>0) Array.Resize(ref slots,checked(slots.Length+amount));
    }
    public bool TryAdd(Item item)
    {
        int index=Array.IndexOf(slots,null);
        if(index<0) return false;
        slots[index]=item;
        return true;
    }
    public bool Send(int index)
    {
        if(index<0 || index>=Capacity || !slots[index].HasValue) return false;
        sent.Add(slots[index].Value);
        slots[index]=null;
        return true;
    }
    public int Count(Item item)
    {
        int count=0;
        foreach(var value in slots) if(value==item) count++;
        return count;
    }
    public bool Craft(int index)
    {
        if(index<0 || index>=Recipes.Length) return false;
        var recipe=Recipes[index];
        if(Equipped==recipe.Result || Count(recipe.Material)<recipe.Cost) return false;
        int left=recipe.Cost;
        for(int i=0;i<Capacity && left>0;i++)
            if(slots[i]==recipe.Material) { slots[i]=null; left--; }
        Equipped=recipe.Result;
        return true;
    }
}

