using System.Collections.Generic;
using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class MeleeWeaponHitbox : MonoBehaviour
    {
        [SerializeField] private BoxCollider2D hitboxCollider;

        private readonly HashSet<PlayerHealth> attemptedTargets = new HashSet<PlayerHealth>();
        private int damage;
        private Vector2 hitDirection;

        public bool IsArmed => hitboxCollider != null && hitboxCollider.enabled;

        private void Awake()
        {
            if (hitboxCollider == null)
            {
                hitboxCollider = GetComponent<BoxCollider2D>();
            }

            Disarm();
        }

        private void OnDisable()
        {
            Disarm();
        }

        public void Arm(int attackDamage, Vector2 direction)
        {
            if (hitboxCollider == null)
            {
                hitboxCollider = GetComponent<BoxCollider2D>();
            }

            damage = Mathf.Max(0, attackDamage);
            hitDirection = direction.sqrMagnitude > 0f ? direction.normalized : Vector2.right;
            attemptedTargets.Clear();
            hitboxCollider.enabled = damage > 0;
        }

        public void Disarm()
        {
            if (hitboxCollider != null)
            {
                hitboxCollider.enabled = false;
            }

            attemptedTargets.Clear();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryDamage(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryDamage(other);
        }

        private void TryDamage(Collider2D other)
        {
            if (!IsArmed || other == null)
            {
                return;
            }

            PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
            if (playerHealth == null)
            {
                return;
            }

            if (!attemptedTargets.Add(playerHealth))
            {
                return;
            }

            playerHealth.TryTakeDamage(damage, hitDirection, null);
        }
    }
}
