using UnityEngine;

// Both facilities use the same proximity and interaction rules.
public sealed class ArenaStation : MonoBehaviour
{
    public enum Kind { Bench, Lift, Chest }
    public Kind type;
    public float reach=1.8f;
    public string Title => type==Kind.Bench ? "장착대" : type==Kind.Lift ? "부산물 올리기" : "상자";
    public bool CanUse(RopeArena arena) => isActiveAndEnabled && arena.isActiveAndEnabled &&
        !arena.Run.Finished && (type!=Kind.Chest || !arena.Run.HasThunder) && Vector2.Distance(transform.position,arena.player.position)<=reach;
    public bool Use(RopeArena arena,int index) => CanUse(arena) &&
        (type==Kind.Bench ? arena.Run.Attach(index) : type==Kind.Chest ? arena.Run.OpenChest() : arena.Run.Send(index));
}
