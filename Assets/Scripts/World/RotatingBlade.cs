using EchoAfterlight.Gameplay;
using UnityEngine;

namespace EchoAfterlight.World
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CircleCollider2D))]
    public sealed class RotatingBlade : MonoBehaviour
    {
        [SerializeField] private float rotationSpeed = 180f;
        [SerializeField, Min(0f)] private float reboundForce = 12f;

        private void Update()
        {
            transform.Rotate(0f, 0f, rotationSpeed * Time.deltaTime, Space.Self);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            HandlePlayerContact(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            HandlePlayerContact(other);
        }

        private void HandlePlayerContact(Collider2D other)
        {
            PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
            if (playerHealth == null || playerHealth.IsDead)
            {
                return;
            }

            Vector2 hitDirection = (Vector2)playerHealth.transform.position - (Vector2)transform.position;
            if (hitDirection.sqrMagnitude <= 0.0001f)
            {
                hitDirection = Vector2.up;
            }
            else
            {
                hitDirection.Normalize();
            }

            Vector2 reboundVelocity = hitDirection * reboundForce;
            playerHealth.TryDepleteCurrentHealth(hitDirection, reboundVelocity);
        }

        private void OnValidate()
        {
            reboundForce = Mathf.Max(0f, reboundForce);

            CircleCollider2D damageTrigger = GetComponent<CircleCollider2D>();
            if (damageTrigger != null)
            {
                damageTrigger.isTrigger = true;
            }
        }

        private void OnDrawGizmosSelected()
        {
            CircleCollider2D damageTrigger = GetComponent<CircleCollider2D>();
            if (damageTrigger == null)
            {
                return;
            }

            Gizmos.color = new Color(1f, 0.2f, 0.1f, 0.9f);
            Matrix4x4 previousMatrix = Gizmos.matrix;
            Gizmos.matrix = damageTrigger.transform.localToWorldMatrix;
            Gizmos.DrawWireSphere(damageTrigger.offset, damageTrigger.radius);
            Gizmos.matrix = previousMatrix;
        }
    }
}
