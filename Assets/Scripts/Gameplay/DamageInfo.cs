using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    public readonly struct DamageInfo
    {
        public DamageInfo(
            int damage,
            Vector2 hitDirection,
            float knockbackMultiplier = 1f,
            float staggerDuration = 0f)
        {
            Damage = damage;
            HitDirection = hitDirection;
            KnockbackMultiplier = knockbackMultiplier;
            StaggerDuration = staggerDuration;
        }

        public int Damage { get; }
        public Vector2 HitDirection { get; }
        public float KnockbackMultiplier { get; }
        public float StaggerDuration { get; }
    }
}
