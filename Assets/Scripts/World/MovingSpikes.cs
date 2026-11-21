using EchoAfterlight.Gameplay;
using UnityEngine;

namespace EchoAfterlight.World
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class MovingSpikes : Spikes
    {
        public enum TrapState
        {
            Idle,
            Telegraph,
            Moving,
            Consumed
        }

        public enum MovementDirection
        {
            Up,
            Down,
            Left,
            Right
        }

        private const float CollisionSkin = 0.01f;

        [Header("Moving Spikes")]
        [SerializeField] private MovementDirection movementDirection = MovementDirection.Down;
        [SerializeField, Min(0f)] private float detectionDistance = 11f;
        [SerializeField, Min(0f)] private float telegraphDuration = 0.15f;
        [SerializeField, Min(0f)] private float moveSpeed = 20f;

        private readonly RaycastHit2D[] detectionHits = new RaycastHit2D[16];
        private readonly RaycastHit2D[] movementHits = new RaycastHit2D[16];
        private Rigidbody2D body;
        private BoxCollider2D solidCollider;
        private ContactFilter2D solidFilter;
        private float telegraphEndsAt;

        public TrapState CurrentState { get; private set; }

        public override void HandleDamageContact(Collider2D other)
        {
            if (CurrentState == TrapState.Consumed || other == null)
            {
                return;
            }

            PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
            if (playerHealth == null || playerHealth.IsDead
                || playerHealth.GetComponent<Rigidbody2D>() == null)
            {
                return;
            }

            // Resolve damage and rebound before consuming the one-shot trap.
            base.HandleDamageContact(other);
            Consume();
        }

        private Vector2 MoveDirection
        {
            get
            {
                return movementDirection switch
                {
                    MovementDirection.Up => Vector2.up,
                    MovementDirection.Down => Vector2.down,
                    MovementDirection.Left => Vector2.left,
                    MovementDirection.Right => Vector2.right,
                    _ => Vector2.down
                };
            }
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            BoxCollider2D[] colliders = GetComponentsInChildren<BoxCollider2D>();
            for (int i = 0; i < colliders.Length; i++)
            {
                if (!colliders[i].isTrigger)
                {
                    solidCollider = colliders[i];
                    break;
                }
            }
            solidFilter = new ContactFilter2D
            {
                useTriggers = false,
                useLayerMask = false,
                useDepth = false
            };

            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.linearVelocity = Vector2.zero;
            CurrentState = TrapState.Idle;
        }

        private void FixedUpdate()
        {
            switch (CurrentState)
            {
                case TrapState.Idle:
                    if (DetectPlayerFirst())
                    {
                        telegraphEndsAt = Time.fixedTime + telegraphDuration;
                        CurrentState = TrapState.Telegraph;
                    }
                    break;

                case TrapState.Telegraph:
                    if (Time.fixedTime >= telegraphEndsAt)
                    {
                        CurrentState = TrapState.Moving;
                    }
                    break;

                case TrapState.Moving:
                    MoveUntilImpact();
                    break;

                case TrapState.Consumed:
                    break;
            }
        }

        private bool DetectPlayerFirst()
        {
            Vector2 direction = MoveDirection;
            Vector2 origin = solidCollider != null
                ? (Vector2)solidCollider.bounds.center
                : body.position;
            int hitCount = Physics2D.Raycast(
                origin,
                direction,
                solidFilter,
                detectionHits,
                detectionDistance);

            Collider2D firstCollider = null;
            float nearestDistance = float.PositiveInfinity;
            for (int i = 0; i < hitCount; i++)
            {
                Collider2D candidate = detectionHits[i].collider;
                if (IsOwnCollider(candidate) || detectionHits[i].distance >= nearestDistance)
                {
                    continue;
                }

                firstCollider = candidate;
                nearestDistance = detectionHits[i].distance;
            }

            if (firstCollider == null)
            {
                return false;
            }

            PlayerHealth player = firstCollider.GetComponentInParent<PlayerHealth>();
            return player != null && !player.IsDead && player.CompareTag("Player");
        }

        private void MoveUntilImpact()
        {
            if (solidCollider == null)
            {
                Consume();
                return;
            }

            Vector2 direction = MoveDirection;
            float requestedDistance = moveSpeed * Time.fixedDeltaTime;
            int hitCount = solidCollider.Cast(
                direction,
                solidFilter,
                movementHits,
                requestedDistance + CollisionSkin);
            float allowedDistance = requestedDistance;
            bool blocked = false;

            for (int i = 0; i < hitCount; i++)
            {
                Collider2D candidate = movementHits[i].collider;
                if (IsOwnCollider(candidate))
                {
                    continue;
                }

                allowedDistance = Mathf.Min(
                    allowedDistance,
                    Mathf.Max(0f, movementHits[i].distance - CollisionSkin));
                blocked = true;
            }

            body.MovePosition(body.position + direction * allowedDistance);
            if (blocked)
            {
                Consume();
            }
        }

        private bool IsOwnCollider(Collider2D candidate)
        {
            return candidate == null
                || candidate.attachedRigidbody == body
                || candidate.transform.IsChildOf(transform);
        }

        private void Consume()
        {
            if (CurrentState == TrapState.Consumed)
            {
                return;
            }

            body.linearVelocity = Vector2.zero;
            CurrentState = TrapState.Consumed;
            Destroy(gameObject);
        }

        private void OnValidate()
        {
            detectionDistance = Mathf.Max(0f, detectionDistance);
            telegraphDuration = Mathf.Max(0f, telegraphDuration);
            moveSpeed = Mathf.Max(0f, moveSpeed);
        }

        private void OnDrawGizmosSelected()
        {
            Vector2 direction = MoveDirection;
            Vector3 origin = transform.position;
            Vector3 end = origin + (Vector3)(direction * detectionDistance);

            Gizmos.color = CurrentState == TrapState.Idle
                ? new Color(1f, 0.75f, 0.1f, 0.9f)
                : new Color(1f, 0.25f, 0.1f, 0.9f);
            Gizmos.DrawLine(origin, end);

            Vector2 perpendicular = new Vector2(-direction.y, direction.x);
            const float arrowSize = 0.25f;
            Gizmos.DrawLine(end, end - (Vector3)((direction + perpendicular) * arrowSize));
            Gizmos.DrawLine(end, end - (Vector3)((direction - perpendicular) * arrowSize));
            Gizmos.DrawWireSphere(end, 0.08f);
        }
    }
}
