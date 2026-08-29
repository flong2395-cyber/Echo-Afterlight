using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    public readonly struct DamageInfo
    {
        public DamageInfo(int damage, Vector2 hitDirection)
        {
            Damage = damage;
            HitDirection = hitDirection;
        }

        public int Damage { get; }
        public Vector2 HitDirection { get; }
    }
}
