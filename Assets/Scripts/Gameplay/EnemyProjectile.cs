using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class EnemyProjectile : MonoBehaviour, ITimePulseTarget
    {
        [SerializeField] private float speed = 6f;
        [SerializeField] private int damage = 1;
        [SerializeField] private float lifetime = 3f;

        private Rigidbody2D body;
        private Vector2 travelDirection = Vector2.right;
        private float lifetimeRemaining;
        private float localTimeScale = 1f;
        private bool hasHitPlayer;

        public bool CanBeAffectedByTimePulse => isActiveAndEnabled && !hasHitPlayer;
        public TimePulseTargetType TargetType => TimePulseTargetType.Projectile;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
        }

        private void OnEnable()
        {
            hasHitPlayer = false;
            lifetimeRemaining = lifetime;
            localTimeScale = 1f;
        }

        private void OnDisable()
        {
            localTimeScale = 1f;
        }

        private void FixedUpdate()
        {
            float localFixedDeltaTime = Time.fixedDeltaTime * localTimeScale;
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
        }

        public void Initialize(float horizontalDirection)
        {
            float direction = Mathf.Sign(horizontalDirection);
            travelDirection = Vector2.right * (Mathf.Approximately(direction, 0f) ? 1f : direction);
        }

        public void Initialize(Vector2 direction)
        {
            travelDirection = direction.sqrMagnitude > Mathf.Epsilon
                ? direction.normalized
                : Vector2.right;
            transform.right = travelDirection;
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
                playerHealth.TakeDamage(damage, travelDirection);
                Destroy(gameObject);
                return;
            }

            if (other.GetComponentInParent<DamageableDummy>() != null || other.isTrigger)
            {
                return;
            }

            Destroy(gameObject);
        }
    }
}
