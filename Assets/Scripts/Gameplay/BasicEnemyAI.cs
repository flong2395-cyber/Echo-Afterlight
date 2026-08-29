using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(DamageableDummy))]
    public sealed class BasicEnemyAI : MonoBehaviour
    {
        private enum EnemyState
        {
            Patrol,
            Chase,
            Stop
        }

        [Header("Target")]
        [SerializeField] private Transform target;

        [Header("Movement")]
        [SerializeField] private float patrolSpeed = 1.5f;
        [SerializeField] private float patrolDistance = 2.5f;
        [SerializeField] private float detectionRange = 5f;
        [SerializeField] private float loseTargetRange = 7f;
        [SerializeField] private float chaseSpeed = 2.75f;
        [SerializeField] private float stopDistance = 1.1f;

        [Header("Checks")]
        [SerializeField] private float wallCheckDistance = 0.05f;
        [SerializeField] private float edgeLookAhead = 0.15f;
        [SerializeField] private float groundCheckDistance = 0.25f;
        [SerializeField] private LayerMask worldLayerMask = ~0;

        private readonly RaycastHit2D[] movementHits = new RaycastHit2D[4];
        private readonly RaycastHit2D[] groundHits = new RaycastHit2D[4];
        private Rigidbody2D body;
        private Collider2D bodyCollider;
        private DamageableDummy damageable;
        private EnemyState state;
        private float patrolCenterX;
        private float patrolDirection = 1f;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            damageable = GetComponent<DamageableDummy>();
            patrolCenterX = transform.position.x;

            if (target == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                {
                    target = player.transform;
                }
            }
        }

        private void FixedUpdate()
        {
            if (damageable.IsInKnockback)
            {
                return;
            }

            UpdateState();

            if (state == EnemyState.Stop)
            {
                return;
            }

            float direction = state == EnemyState.Chase
                ? Mathf.Sign(target.position.x - body.position.x)
                : patrolDirection;

            if (Mathf.Approximately(direction, 0f))
            {
                return;
            }

            if (ShouldTurnAround(direction))
            {
                if (state == EnemyState.Patrol)
                {
                    patrolDirection *= -1f;
                }

                return;
            }

            float speed = state == EnemyState.Chase ? chaseSpeed : patrolSpeed;
            MoveHorizontally(direction, speed * Time.fixedDeltaTime);
        }

        private void UpdateState()
        {
            if (target == null)
            {
                state = EnemyState.Patrol;
                return;
            }

            float horizontalDistance = Mathf.Abs(target.position.x - body.position.x);

            if (horizontalDistance <= stopDistance)
            {
                state = EnemyState.Stop;
                return;
            }

            if (state == EnemyState.Chase || state == EnemyState.Stop)
            {
                state = horizontalDistance > loseTargetRange ? EnemyState.Patrol : EnemyState.Chase;
                return;
            }

            if (horizontalDistance <= detectionRange)
            {
                state = EnemyState.Chase;
            }
        }

        private bool ShouldTurnAround(float direction)
        {
            if (state == EnemyState.Patrol)
            {
                float distanceFromCenter = body.position.x - patrolCenterX;
                if (Mathf.Abs(distanceFromCenter) >= patrolDistance && Mathf.Sign(distanceFromCenter) == Mathf.Sign(direction))
                {
                    return true;
                }
            }

            return IsWallAhead(direction) || !HasGroundAhead(direction);
        }

        private void MoveHorizontally(float direction, float distance)
        {
            float allowedDistance = GetAllowedHorizontalDistance(direction, distance);
            body.MovePosition(body.position + Vector2.right * (direction * allowedDistance));
        }

        private float GetAllowedHorizontalDistance(float direction, float distance)
        {
            int hitCount = bodyCollider.Cast(Vector2.right * direction, CreateWorldFilter(), movementHits, distance);
            float allowedDistance = distance;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit2D hit = movementHits[i];
                if (hit.collider == bodyCollider)
                {
                    continue;
                }

                bool blocksMovement = Vector2.Dot(hit.normal, Vector2.right * direction) < -0.5f;
                if (blocksMovement)
                {
                    allowedDistance = Mathf.Min(allowedDistance, Mathf.Max(0f, hit.distance));
                }
            }

            return allowedDistance;
        }

        private bool IsWallAhead(float direction)
        {
            return GetAllowedHorizontalDistance(direction, wallCheckDistance) < wallCheckDistance;
        }

        private bool HasGroundAhead(float direction)
        {
            Bounds bounds = bodyCollider.bounds;
            Vector2 origin = new Vector2(
                bounds.center.x + direction * (bounds.extents.x + edgeLookAhead),
                bounds.min.y + 0.05f);

            int hitCount = Physics2D.Raycast(origin, Vector2.down, CreateWorldFilter(), groundHits, groundCheckDistance);
            for (int i = 0; i < hitCount; i++)
            {
                if (groundHits[i].collider != bodyCollider)
                {
                    return true;
                }
            }

            return false;
        }

        private ContactFilter2D CreateWorldFilter()
        {
            return new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = worldLayerMask,
                useTriggers = false
            };
        }
    }
}
