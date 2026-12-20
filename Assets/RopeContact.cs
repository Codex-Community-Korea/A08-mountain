using UnityEngine;

// Physics messages arrive on Player, while RopeArena lives on GameManager.
public sealed class RopeContact : MonoBehaviour
{
    public RopeArena arena;
    void OnCollisionEnter2D(Collision2D collision)
    {
        if(arena && arena.isActiveAndEnabled) arena.RopeCollision(collision.transform);
    }
}
