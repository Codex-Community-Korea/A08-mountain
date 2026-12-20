using UnityEngine;

// Both facilities use the same proximity and interaction rules.
public sealed class ArenaStation : MonoBehaviour
{
    public enum Kind { Bench, Lift }
    public Kind type;
    public float reach=1.8f;
    public string Title => type==Kind.Bench ? "제작대" : "동앗줄";
    public bool CanUse(RopeArena arena) => isActiveAndEnabled && arena.isActiveAndEnabled &&
        !arena.Run.Dead && Vector2.Distance(transform.position,arena.player.position)<=reach;
    public bool Use(RopeArena arena,int index) => CanUse(arena) &&
        (type==Kind.Bench ? arena.Run.Craft(index) : arena.Run.Send(index));
}
