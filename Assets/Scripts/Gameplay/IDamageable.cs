using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    public interface IDamageable
    {
        bool TakeDamage(DamageInfo damageInfo);
    }

    public interface IMagneticPullTarget
    {
        bool CanBeMagneticallyPulled { get; }

        bool TryBeginMagneticPull(
            Transform source,
            Collider2D sourceCollider,
            float distance,
            float duration,
            float minimumSeparation);
    }
}
