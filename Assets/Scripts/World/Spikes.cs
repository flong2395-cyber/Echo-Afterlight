using EchoAfterlight.Gameplay;
using UnityEngine;

namespace EchoAfterlight.World
{
    public class Spikes : MonoBehaviour
    {
        [SerializeField, Min(1)] private int damage = 1;
        [SerializeField, Min(0f)] private float reboundForce = 12f;
        [SerializeField, Min(0f)] private float minimumImpactSpeed = 0.1f;

        public virtual void HandleDamageContact(Collider2D other)
        {
            PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
            if (playerHealth == null || playerHealth.IsDead)
            {
                return;
            }

            Rigidbody2D playerBody = playerHealth.GetComponent<Rigidbody2D>();
            if (playerBody == null)
            {
                return;
            }

            Vector2 incomingVelocity = playerBody.linearVelocity;
            Vector2 reboundDirection = GetReboundDirection(playerHealth.transform, incomingVelocity);
            int healthBefore = playerHealth.CurrentHealth;
            playerHealth.TakeDamage(damage, reboundDirection);
            if (playerHealth.CurrentHealth == healthBefore)
            {
                return;
            }

            playerBody.linearVelocity = reboundDirection * reboundForce;
        }

        private Vector2 GetReboundDirection(Transform player, Vector2 incomingVelocity)
        {
            if (incomingVelocity.sqrMagnitude >= minimumImpactSpeed * minimumImpactSpeed)
            {
                return -incomingVelocity.normalized;
            }

            Vector2 relativePosition = (Vector2)player.position - (Vector2)transform.position;
            if (relativePosition.sqrMagnitude > 0.0001f)
            {
                return relativePosition.normalized;
            }

            return Vector2.up;
        }

        private void OnValidate()
        {
            damage = Mathf.Max(1, damage);
            reboundForce = Mathf.Max(0f, reboundForce);
            minimumImpactSpeed = Mathf.Max(0f, minimumImpactSpeed);
        }

        private void OnDrawGizmosSelected()
        {
            DrawColliderGizmo(GetComponentInChildren<BoxCollider2D>(), new Color(0.2f, 0.8f, 1f, 0.85f));
            BoxCollider2D damageCollider = GetComponentInChildren<SpikesDamageTrigger>()?.GetComponent<BoxCollider2D>();
            DrawColliderGizmo(damageCollider, new Color(1f, 0.2f, 0.1f, 0.95f));
        }

        private static void DrawColliderGizmo(BoxCollider2D collider, Color color)
        {
            if (collider == null)
            {
                return;
            }

            Gizmos.color = color;
            Matrix4x4 previousMatrix = Gizmos.matrix;
            Gizmos.matrix = collider.transform.localToWorldMatrix;
            Gizmos.DrawWireCube(collider.offset, collider.size);
            Gizmos.matrix = previousMatrix;
        }
    }
}
