using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    public readonly struct DamageInfo
    {
        public DamageInfo(int damage, Vector2 hitDirection, float knockbackMultiplier = 1f)
        {
            Damage = damage;
            HitDirection = hitDirection;
            KnockbackMultiplier = knockbackMultiplier;
        }

        public int Damage { get; }
        public Vector2 HitDirection { get; }
        public float KnockbackMultiplier { get; }
    }
}
