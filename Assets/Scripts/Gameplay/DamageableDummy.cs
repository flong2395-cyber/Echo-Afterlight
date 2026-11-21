using System;
using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class DamageableDummy : MonoBehaviour, IDamageable
    {
        private const float MagneticPullCollisionSkin = 0.02f;

        [SerializeField] private int maxHealth = 5;
        [SerializeField] private float hitFlashSeconds = 0.06f;
        [SerializeField] private Color hitColor = Color.white;
        [SerializeField] private float knockbackDistance = 0.5f;
        [SerializeField] private float knockbackVerticalDistance = 0.25f;
        [SerializeField] private float knockbackDuration = 0.1f;
        [SerializeField] private bool deactivateOnDeath = true;
        [SerializeField, Min(0f)] private float essenceReward = 10f;

        private readonly RaycastHit2D[] movementHits = new RaycastHit2D[16];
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
        private float localTimeScale = 1f;
        private bool isKnockingBack;
        private Transform magneticPullSource;
        private Collider2D magneticPullSourceCollider;
        private float magneticPullDistanceRemaining;
        private float magneticPullDuration;
        private float magneticPullElapsedTime;
        private float magneticPullMinimumSeparation;
        private bool isBeingMagneticallyPulled;

        public bool IsInKnockback => isKnockingBack;
        public bool IsBeingMagneticallyPulled => isBeingMagneticallyPulled;
        public bool CanStartMagneticPull => currentHealth > 0
            && body != null
            && bodyCollider != null
            && !isKnockingBack
            && !isBeingMagneticallyPulled;
        public bool IsStaggered => Time.time < staggerEndTime;
        public bool IsDead => currentHealth <= 0;
        public float EssenceReward => Mathf.Max(0f, essenceReward);
        public event Action Died;
        public event Action<DamageInfo> Damaged;
        public static event Action<DamageableDummy, DamageInfo> Defeated;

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
            CancelMagneticPull();
            SetTimePulseScale(1f);
            RestoreDefaultColor();
        }

        private void FixedUpdate()
        {
            float localFixedDeltaTime = Time.fixedDeltaTime * localTimeScale;
            if (isBeingMagneticallyPulled)
            {
                UpdateMagneticPull(localFixedDeltaTime);
                return;
            }

            if (!isKnockingBack)
            {
                return;
            }

            knockbackElapsedTime += localFixedDeltaTime;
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
                Defeated?.Invoke(this, damageInfo);
                Died?.Invoke();

                if (deactivateOnDeath)
                {
                    gameObject.SetActive(false);
                }
            }

            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDefeatedEvent()
        {
            Defeated = null;
        }

        public void RestoreFullHealth()
        {
            currentHealth = maxHealth;
            CancelMagneticPull();
            isKnockingBack = false;
            knockbackElapsedTime = 0f;
            staggerEndTime = float.NegativeInfinity;
            localTimeScale = 1f;
            RestoreDefaultColor();
        }

        public void SetTimePulseScale(float timeScale)
        {
            float newTimeScale = Mathf.Max(0.01f, timeScale);
            if (Mathf.Approximately(localTimeScale, newTimeScale))
            {
                return;
            }

            if (Time.time < staggerEndTime)
            {
                float remainingLocalTime = (staggerEndTime - Time.time) * localTimeScale;
                staggerEndTime = Time.time + remainingLocalTime / newTimeScale;
            }

            localTimeScale = newTimeScale;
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
                staggerEndTime = Time.time + duration / localTimeScale;
            }
        }

        private void ApplyKnockback(Vector2 hitDirection, float knockbackMultiplier)
        {
            if (body == null)
            {
                return;
            }

            CancelMagneticPull();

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

        public bool TryBeginMagneticPull(
            Transform source,
            Collider2D sourceCollider,
            float distance,
            float duration,
            float minimumSeparation)
        {
            if (!CanStartMagneticPull
                || source == null
                || sourceCollider == null
                || distance <= 0f
                || duration <= 0f)
            {
                return false;
            }

            magneticPullSource = source;
            magneticPullSourceCollider = sourceCollider;
            magneticPullDistanceRemaining = distance;
            magneticPullDuration = duration;
            magneticPullElapsedTime = 0f;
            magneticPullMinimumSeparation = Mathf.Max(0f, minimumSeparation);
            isBeingMagneticallyPulled = true;
            body.linearVelocity = Vector2.zero;
            return true;
        }

        private void UpdateMagneticPull(float localFixedDeltaTime)
        {
            if (magneticPullSource == null
                || magneticPullSourceCollider == null
                || !magneticPullSourceCollider.enabled)
            {
                CancelMagneticPull();
                return;
            }

            magneticPullElapsedTime += localFixedDeltaTime;
            Bounds sourceBounds = magneticPullSourceCollider.bounds;
            Bounds targetBounds = bodyCollider.bounds;
            float horizontalDelta = sourceBounds.center.x - targetBounds.center.x;
            if (Mathf.Approximately(horizontalDelta, 0f))
            {
                CancelMagneticPull();
                return;
            }

            Vector2 direction = Vector2.right * Mathf.Sign(horizontalDelta);
            float availableSeparation = Mathf.Max(
                0f,
                Mathf.Abs(horizontalDelta)
                    - sourceBounds.extents.x
                    - targetBounds.extents.x
                    - magneticPullMinimumSeparation);
            float pullSpeed = magneticPullDistanceRemaining / Mathf.Max(
                localFixedDeltaTime,
                magneticPullDuration - magneticPullElapsedTime + localFixedDeltaTime);
            float requestedDistance = Mathf.Min(
                pullSpeed * localFixedDeltaTime,
                magneticPullDistanceRemaining,
                availableSeparation);

            if (requestedDistance > Mathf.Epsilon)
            {
                float allowedDistance = GetAllowedMagneticPullDistance(direction, requestedDistance);
                if (allowedDistance > Mathf.Epsilon)
                {
                    body.MovePosition(new Vector2(
                        body.position.x + direction.x * allowedDistance,
                        body.position.y));
                    magneticPullDistanceRemaining -= allowedDistance;
                }
            }

            if (magneticPullElapsedTime >= magneticPullDuration
                || magneticPullDistanceRemaining <= Mathf.Epsilon
                || availableSeparation <= Mathf.Epsilon)
            {
                CancelMagneticPull();
            }
        }

        private float GetAllowedMagneticPullDistance(Vector2 direction, float distance)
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
                if (hit.collider == null
                    || hit.transform == transform
                    || hit.transform.IsChildOf(transform)
                    || hit.transform == magneticPullSource
                    || hit.transform.IsChildOf(magneticPullSource))
                {
                    continue;
                }

                bool blocksHorizontalMovement = Vector2.Dot(hit.normal, direction) < -0.5f;
                if (!blocksHorizontalMovement)
                {
                    continue;
                }

                allowedDistance = Mathf.Min(
                    allowedDistance,
                    Mathf.Max(0f, hit.distance - MagneticPullCollisionSkin));
            }

            return allowedDistance;
        }

        private void CancelMagneticPull()
        {
            isBeingMagneticallyPulled = false;
            magneticPullSource = null;
            magneticPullSourceCollider = null;
            magneticPullDistanceRemaining = 0f;
            magneticPullDuration = 0f;
            magneticPullElapsedTime = 0f;
            magneticPullMinimumSeparation = 0f;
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
