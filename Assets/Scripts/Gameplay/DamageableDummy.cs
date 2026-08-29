using System;
using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class DamageableDummy : MonoBehaviour, IDamageable
    {
        [SerializeField] private int maxHealth = 5;
        [SerializeField] private float hitFlashSeconds = 0.06f;
        [SerializeField] private Color hitColor = Color.white;
        [SerializeField] private float knockbackDistance = 0.5f;
        [SerializeField] private float knockbackVerticalDistance = 0.25f;
        [SerializeField] private float knockbackDuration = 0.1f;
        [SerializeField] private bool deactivateOnDeath = true;

        private readonly RaycastHit2D[] movementHits = new RaycastHit2D[4];
        private int currentHealth;
        private Rigidbody2D body;
        private Collider2D bodyCollider;
        private SpriteRenderer spriteRenderer;
        private Color defaultColor;
        private Vector2 knockbackStartPosition;
        private Vector2 knockbackTargetPosition;
        private float flashEndTime;
        private float knockbackElapsedTime;
        private float staggerEndTime = float.NegativeInfinity;
        private bool isKnockingBack;

        public bool IsInKnockback => isKnockingBack;
        public bool IsStaggered => Time.time < staggerEndTime;
        public bool IsDead => currentHealth <= 0;
        public event Action Died;
        public event Action<DamageInfo> Damaged;

        private void Awake()
        {
            currentHealth = maxHealth;
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

            if (spriteRenderer != null)
            {
                defaultColor = spriteRenderer.color;
            }
        }

        private void Update()
        {
            if (flashEndTime > 0f && Time.unscaledTime >= flashEndTime)
            {
                RestoreDefaultColor();
            }
        }

        private void OnDisable()
        {
            RestoreDefaultColor();
        }

        private void FixedUpdate()
        {
            if (!isKnockingBack)
            {
                return;
            }

            knockbackElapsedTime += Time.fixedDeltaTime;
            float progress = Mathf.Clamp01(knockbackElapsedTime / knockbackDuration);
            float verticalOffset = 4f * progress * (1f - progress) * knockbackVerticalDistance;
            Vector2 desiredPosition = Vector2.Lerp(knockbackStartPosition, knockbackTargetPosition, progress)
                + Vector2.up * verticalOffset;

            MoveToward(desiredPosition);

            if (progress >= 1f)
            {
                isKnockingBack = false;
            }
        }

        public bool TakeDamage(DamageInfo damageInfo)
        {
            if (damageInfo.Damage <= 0 || currentHealth <= 0)
            {
                return false;
            }

            currentHealth = Mathf.Max(0, currentHealth - damageInfo.Damage);
            FlashHit();
            ApplyKnockback(damageInfo.HitDirection, damageInfo.KnockbackMultiplier);
            ApplyStagger(damageInfo.StaggerDuration);
            Damaged?.Invoke(damageInfo);

            if (currentHealth == 0)
            {
                Died?.Invoke();

                if (deactivateOnDeath)
                {
                    gameObject.SetActive(false);
                }
            }

            return true;
        }

        public void RestoreFullHealth()
        {
            currentHealth = maxHealth;
            isKnockingBack = false;
            knockbackElapsedTime = 0f;
            staggerEndTime = float.NegativeInfinity;
            RestoreDefaultColor();
        }

        private void FlashHit()
        {
            if (spriteRenderer == null)
            {
                return;
            }

            spriteRenderer.color = hitColor;
            flashEndTime = Time.unscaledTime + hitFlashSeconds;
        }

        private void RestoreDefaultColor()
        {
            flashEndTime = 0f;
            if (spriteRenderer != null)
            {
                spriteRenderer.color = defaultColor;
            }
        }

        private void ApplyStagger(float duration)
        {
            if (duration > 0f)
            {
                staggerEndTime = Time.time + duration;
            }
        }

        private void ApplyKnockback(Vector2 hitDirection, float knockbackMultiplier)
        {
            if (body == null)
            {
                return;
            }

            float horizontalDirection = Mathf.Sign(hitDirection.x);
            if (Mathf.Approximately(horizontalDirection, 0f))
            {
                horizontalDirection = 1f;
            }

            knockbackMultiplier = Mathf.Max(0f, knockbackMultiplier);
            float baseY = isKnockingBack ? knockbackStartPosition.y : body.position.y;
            knockbackStartPosition = new Vector2(body.position.x, baseY);
            knockbackTargetPosition = knockbackStartPosition
                + Vector2.right * (horizontalDirection * knockbackDistance * knockbackMultiplier);
            knockbackElapsedTime = 0f;
            isKnockingBack = knockbackDuration > 0f && knockbackDistance > 0f;
        }

        private void MoveToward(Vector2 desiredPosition)
        {
            Vector2 delta = desiredPosition - body.position;
            if (delta.sqrMagnitude <= Mathf.Epsilon)
            {
                return;
            }

            Vector2 allowedDelta = GetAllowedMovement(Vector2.right, delta.x)
                + GetAllowedMovement(Vector2.up, delta.y);
            body.MovePosition(body.position + allowedDelta);
        }

        private Vector2 GetAllowedMovement(Vector2 axis, float signedDistance)
        {
            if (Mathf.Approximately(signedDistance, 0f))
            {
                return Vector2.zero;
            }

            float directionSign = Mathf.Sign(signedDistance);
            Vector2 direction = axis * directionSign;
            float allowedDistance = GetAllowedDistance(direction, Mathf.Abs(signedDistance));
            return direction * allowedDistance;
        }

        private float GetAllowedDistance(Vector2 direction, float distance)
        {
            ContactFilter2D filter = new ContactFilter2D
            {
                useTriggers = false
            };

            int hitCount = bodyCollider.Cast(direction, filter, movementHits, distance);
            float allowedDistance = distance;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit2D hit = movementHits[i];
                bool blocksMovement = Vector2.Dot(hit.normal, direction) < -0.5f;

                if (blocksMovement)
                {
                    allowedDistance = Mathf.Min(allowedDistance, Mathf.Max(0f, hit.distance));
                }
            }

            return allowedDistance;
        }
    }
}
