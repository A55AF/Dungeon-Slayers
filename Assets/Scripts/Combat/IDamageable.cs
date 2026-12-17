using UnityEngine;

namespace DungeonSlayers.Combat
{
    /// <summary>
    /// Common combat interface for Monsters, Bosses, and Training Dummies.
    /// </summary>
    public interface IDamageable
    {
        bool IsAlive { get; }
        Transform Transform { get; }
        float SurfaceRadius { get; }

        void TakeDamage(float amount, bool isCrit);
        void ApplyStun(float duration);
    }
}
