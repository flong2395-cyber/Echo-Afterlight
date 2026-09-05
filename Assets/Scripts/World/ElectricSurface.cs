using EchoAfterlight.Core;
using EchoAfterlight.Gameplay;
using UnityEngine;

namespace EchoAfterlight.World
{
    [DisallowMultipleComponent]
    public sealed class ElectricSurface : MonoBehaviour
    {
        [SerializeField, Min(1)] private int damage = 1;
        [SerializeField, Min(0f)] private float knockbackForce = 10f;
        [SerializeField] private Color activeColor = new Color(0.2f, 0.9f, 1f, 1f);
        [SerializeField] private Color disabledColor = new Color(0.12f, 0.16f, 0.2f, 1f);

        private SpriteRenderer[] visualRenderers;
        private Collider2D damageCollider;
        private Collider2D solidCollider;

        public bool IsPowered => !CircuitCityPowerState.CircuitCityPowerShutdown;

        private void Awake()
        {
            visualRenderers = GetComponentsInChildren<SpriteRenderer>(true);
            Collider2D[] colliders = GetComponentsInChildren<Collider2D>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i].isTrigger)
                {
                    damageCollider = colliders[i];
                }
                else
                {
                    solidCollider = colliders[i];
                }
            }

            ApplyPowerState(CircuitCityPowerState.CircuitCityPowerShutdown);
        }

        private void OnEnable()
        {
            CircuitCityPowerState.Changed += ApplyPowerState;
            ApplyPowerState(CircuitCityPowerState.CircuitCityPowerShutdown);
        }

        private void OnDisable()
        {
            CircuitCityPowerState.Changed -= ApplyPowerState;
        }

        public void HandleDamageContact(Collider2D other)
        {
            if (!IsPowered || other == null)
            {
                return;
            }

            PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
            if (playerHealth == null || playerHealth.IsDead
                || playerHealth.GetComponent<Rigidbody2D>() == null)
            {
                return;
            }

            Vector2 direction = (Vector2)playerHealth.transform.position
                - (Vector2)transform.position;
            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = transform.up;
            }
            else
            {
                direction.Normalize();
            }

            playerHealth.TryTakeDamage(
                damage,
                direction,
                direction * knockbackForce);
        }

        private void ApplyPowerState(bool shutdown)
        {
            if (damageCollider != null)
            {
                damageCollider.enabled = !shutdown;
            }

            if (solidCollider != null)
            {
                solidCollider.enabled = true;
            }

            Color targetColor = shutdown ? disabledColor : activeColor;
            if (visualRenderers == null)
            {
                return;
            }

            for (int i = 0; i < visualRenderers.Length; i++)
            {
                if (visualRenderers[i] != null)
                {
                    visualRenderers[i].color = targetColor;
                }
            }
        }

        private void OnValidate()
        {
            damage = Mathf.Max(1, damage);
            knockbackForce = Mathf.Max(0f, knockbackForce);
        }
    }
}
