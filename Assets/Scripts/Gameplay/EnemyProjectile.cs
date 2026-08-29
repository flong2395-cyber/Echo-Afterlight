using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class EnemyProjectile : MonoBehaviour
    {
        [SerializeField] private float speed = 6f;
        [SerializeField] private int damage = 1;
        [SerializeField] private float lifetime = 3f;

        private Rigidbody2D body;
        private Vector2 travelDirection = Vector2.right;
        private float despawnTime;
        private bool hasHitPlayer;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
        }

        private void OnEnable()
        {
            hasHitPlayer = false;
            despawnTime = Time.time + lifetime;
        }

        private void FixedUpdate()
        {
            if (Time.time >= despawnTime)
            {
                Destroy(gameObject);
                return;
            }

            body.MovePosition(body.position + travelDirection * (speed * Time.fixedDeltaTime));
        }

        public void Initialize(float horizontalDirection)
        {
            float direction = Mathf.Sign(horizontalDirection);
            travelDirection = Vector2.right * (Mathf.Approximately(direction, 0f) ? 1f : direction);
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
