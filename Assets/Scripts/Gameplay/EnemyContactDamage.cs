using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(DamageableDummy))]
    public sealed class EnemyContactDamage : MonoBehaviour
    {
        [SerializeField] private int contactDamage = 1;

        private DamageableDummy damageable;

        private void Awake()
        {
            damageable = GetComponent<DamageableDummy>();
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (damageable.IsDead)
            {
                return;
            }

            PlayerHealth playerHealth = collision.collider.GetComponentInParent<PlayerHealth>();
            if (playerHealth == null)
            {
                return;
            }

            float horizontalDirection = Mathf.Sign(
                playerHealth.transform.position.x - transform.position.x);
            if (Mathf.Approximately(horizontalDirection, 0f))
            {
                horizontalDirection = 1f;
            }

            playerHealth.TakeDamage(contactDamage, Vector2.right * horizontalDirection);
        }
    }
}
