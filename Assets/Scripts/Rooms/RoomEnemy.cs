using UnityEngine;

/// <summary>
/// The link between an enemy and the room that spawned it.
/// The room adds this to every monster and boss it spawns.
///
/// For the monster / boss scripts: when the enemy's HP reaches 0,
/// call GetComponent&lt;RoomEnemy&gt;().Die(). That is the only thing you need.
/// Read Difficulty (1, 2 or 3) to pick stats from the low or high end of the ranges.
/// </summary>
public class RoomEnemy : MonoBehaviour
{
    public RoomController Room { get; private set; }
    public int Difficulty { get; private set; }
    public bool IsBoss { get; private set; }
    public bool IsDead { get; private set; }

    /// <summary>Called by the room right after spawning this enemy.</summary>
    public void Setup(RoomController room, int difficulty, bool isBoss)
    {
        Room = room;
        Difficulty = difficulty;
        IsBoss = isBoss;
    }

    /// <summary>Tell the room this enemy is dead, then remove it.</summary>
    public void Die()
    {
        // Only count a death once, even if Die() is called twice.
        if (IsDead) return;
        IsDead = true;

        if (Room != null)
        {
            if (IsBoss) Room.BossDied(this);
            else Room.MonsterDied(this);
        }

        // The object may already be gone if the room was restarted.
        if (this == null) return;
        if (Application.isPlaying) Destroy(gameObject);
        else DestroyImmediate(gameObject);
    }
}
