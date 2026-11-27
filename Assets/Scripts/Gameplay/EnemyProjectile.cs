using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class EnemyProjectile : MonoBehaviour, ITimePulseTarget
    {
        private static readonly int FlyState = Animator.StringToHash("Base Layer.Fly");
        private static readonly int HitState = Animator.StringToHash("Base Layer.Hit");

        [SerializeField] private float speed = 6f;
        [SerializeField] private int damage = 1;
        [SerializeField] private float lifetime = 3f;

        [Header("Optional Animated Visual")]
        [SerializeField] private Animator visualAnimator;
        [SerializeField] private Collider2D damageCollider;
        [SerializeField, Min(0f)] private float successfulHitDuration = 0.2f;
        [SerializeField] private bool orientToTravelDirection;

        private Rigidbody2D body;
        private Vector2 travelDirection = Vector2.right;
        private float lifetimeRemaining;
        private float successfulHitTimeRemaining;
        private float localTimeScale = 1f;
        private bool hasHitPlayer;
        private bool isPlayingSuccessfulHit;

        public bool CanBeAffectedByTimePulse => isActiveAndEnabled && !hasHitPlayer;
        public TimePulseTargetType TargetType => TimePulseTargetType.Projectile;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            if (damageCollider == null)
            {
                damageCollider = GetComponent<Collider2D>();
            }
        }

        private void OnEnable()
        {
            hasHitPlayer = false;
            isPlayingSuccessfulHit = false;
            lifetimeRemaining = lifetime;
            successfulHitTimeRemaining = 0f;
            localTimeScale = 1f;
            if (damageCollider != null)
            {
                damageCollider.enabled = true;
            }

            if (visualAnimator != null)
            {
                visualAnimator.speed = 1f;
                visualAnimator.Play(FlyState, 0, 0f);
            }
        }

        private void OnDisable()
        {
            localTimeScale = 1f;
            isPlayingSuccessfulHit = false;
            if (visualAnimator != null)
            {
                visualAnimator.speed = 1f;
            }
        }

        private void FixedUpdate()
        {
            float localFixedDeltaTime = Time.fixedDeltaTime * localTimeScale;
            if (isPlayingSuccessfulHit)
            {
                successfulHitTimeRemaining -= localFixedDeltaTime;
                if (successfulHitTimeRemaining <= 0f)
                {
                    Destroy(gameObject);
                }

                return;
            }

            lifetimeRemaining -= localFixedDeltaTime;
            if (lifetimeRemaining <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            body.MovePosition(body.position + travelDirection * (speed * localFixedDeltaTime));
        }

        public void SetTimePulseScale(float timeScale)
        {
            localTimeScale = Mathf.Max(0.01f, timeScale);
            if (visualAnimator != null)
            {
                visualAnimator.speed = localTimeScale;
            }
        }

        public void Initialize(float horizontalDirection)
        {
            float direction = Mathf.Sign(horizontalDirection);
            travelDirection = Vector2.right * (Mathf.Approximately(direction, 0f) ? 1f : direction);
            ApplyTravelOrientation();
        }

        public void Initialize(Vector2 direction)
        {
            travelDirection = direction.sqrMagnitude > Mathf.Epsilon
                ? direction.normalized
                : Vector2.right;
            ApplyTravelOrientation();
        }

        private void ApplyTravelOrientation()
        {
            if (orientToTravelDirection)
            {
                transform.right = travelDirection;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (hasHitPlayer)
            {
                return;
            }

            PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
            if (playerHealth != null)
            {
                hasHitPlayer = true;
                bool damageApplied = playerHealth.TryTakeDamage(
                    damage,
                    travelDirection,
                    null);
                if (damageApplied && visualAnimator != null)
                {
                    BeginSuccessfulHit(other);
                }
                else
                {
                    Destroy(gameObject);
                }

                return;
            }

            if (other.GetComponentInParent<DamageableDummy>() != null || other.isTrigger)
            {
                return;
            }

            Destroy(gameObject);
        }

        private void BeginSuccessfulHit(Collider2D playerCollider)
        {
            isPlayingSuccessfulHit = true;
            successfulHitTimeRemaining = successfulHitDuration;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;

            Vector2 impactPoint = playerCollider.ClosestPoint(body.position);
            body.position = impactPoint;
            transform.position = impactPoint;

            if (damageCollider != null)
            {
                damageCollider.enabled = false;
            }

            visualAnimator.Play(HitState, 0, 0f);
            if (successfulHitDuration <= 0f)
            {
                Destroy(gameObject);
            }
        }

        private void OnValidate()
        {
            speed = Mathf.Max(0f, speed);
            damage = Mathf.Max(0, damage);
            lifetime = Mathf.Max(0f, lifetime);
            successfulHitDuration = Mathf.Max(0f, successfulHitDuration);
        }
    }
}
