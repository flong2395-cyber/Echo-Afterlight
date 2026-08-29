using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class DamageableDummy : MonoBehaviour, IDamageable
    {
        [SerializeField] private int maxHealth = 3;
        [SerializeField] private float hitFlashSeconds = 0.08f;
        [SerializeField] private Color hitColor = Color.red;
        [SerializeField] private float knockbackDistance = 0.3f;
        [SerializeField] private float knockbackDuration = 0.1f;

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
        private bool isKnockingBack;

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
            if (spriteRenderer != null && flashEndTime > 0f && Time.time >= flashEndTime)
            {
                spriteRenderer.color = defaultColor;
                flashEndTime = 0f;
            }
        }

        private void FixedUpdate()
        {
            if (!isKnockingBack)
            {
                return;
            }

            knockbackElapsedTime += Time.fixedDeltaTime;
            float progress = Mathf.Clamp01(knockbackElapsedTime / knockbackDuration);
            Vector2 desiredPosition = Vector2.Lerp(knockbackStartPosition, knockbackTargetPosition, progress);
            MoveHorizontally(desiredPosition.x - body.position.x);

            if (progress >= 1f || Mathf.Approximately(body.position.x, knockbackTargetPosition.x))
            {
                isKnockingBack = false;
            }
        }

        public void TakeDamage(DamageInfo damageInfo)
        {
            if (damageInfo.Damage <= 0 || currentHealth <= 0)
            {
                return;
            }

            currentHealth = Mathf.Max(0, currentHealth - damageInfo.Damage);
            FlashHit();
            ApplyKnockback(damageInfo.HitDirection);

            if (currentHealth == 0)
            {
                gameObject.SetActive(false);
            }
        }

        private void FlashHit()
        {
            if (spriteRenderer == null)
            {
                return;
            }

            spriteRenderer.color = hitColor;
            flashEndTime = Time.time + hitFlashSeconds;
        }

        private void ApplyKnockback(Vector2 hitDirection)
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

            knockbackStartPosition = body.position;
            knockbackTargetPosition = knockbackStartPosition + Vector2.right * (horizontalDirection * knockbackDistance);
            knockbackElapsedTime = 0f;
            isKnockingBack = knockbackDuration > 0f && knockbackDistance > 0f;
        }

        private void MoveHorizontally(float deltaX)
        {
            if (Mathf.Approximately(deltaX, 0f))
            {
                return;
            }

            float direction = Mathf.Sign(deltaX);
            float allowedDistance = GetAllowedHorizontalDistance(direction, Mathf.Abs(deltaX));
            body.MovePosition(body.position + Vector2.right * (direction * allowedDistance));
        }

        private float GetAllowedHorizontalDistance(float direction, float distance)
        {
            ContactFilter2D filter = new ContactFilter2D
            {
                useTriggers = false
            };

            int hitCount = bodyCollider.Cast(Vector2.right * direction, filter, movementHits, distance);
            float allowedDistance = distance;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit2D hit = movementHits[i];
                bool blocksHorizontalMovement = Vector2.Dot(hit.normal, Vector2.right * direction) < -0.5f;

                if (blocksHorizontalMovement)
                {
                    allowedDistance = Mathf.Min(allowedDistance, Mathf.Max(0f, hit.distance));
                }
            }

            return allowedDistance;
        }
    }
}
