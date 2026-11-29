using UnityEngine;

namespace SquadRush.Core
{
    /// <summary>
    /// Anything bullets can hit: gates, barrels, enemies, boss (Phases 2–3).
    /// Put the implementing component on the collider's GameObject or one of its parents.
    /// </summary>
    public interface IDamageable
    {
        bool IsAlive { get; }
        void TakeDamage(float amount, Vector3 hitPoint);
    }
}
