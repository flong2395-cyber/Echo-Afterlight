using System.Collections;
using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(DamageableDummy))]
    public sealed class FlyingEnemyAI : MonoBehaviour, IMagneticPullTarget, ITimePulseTarget
    {
        private enum FlightState
        {
            Patrol,
            Chase,
            ReturnToPatrol
        }

        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField] private float targetLookupInterval = 1f;

        [Header("Movement")]
        [SerializeField] private float patrolSpeed = 1.5f;
        [SerializeField] private float chaseSpeed = 2.5f;
        [SerializeField] private float patrolDistance = 2.5f;
        [SerializeField] private float detectionRange = 6f;
        [SerializeField] private float loseTargetRange = 8f;
        [SerializeField] private float minimumTargetDistance = 1.25f;
        [SerializeField] private float returnTolerance = 0.1f;

        [Header("Collision")]
        [SerializeField] private float contactSeparationDistance = 0.02f;
        [SerializeField] private LayerMask worldLayerMask = ~0;

        [Header("Death")]
        [SerializeField] private Transform enemyVisual;
        [SerializeField] private float deathDelay = 0.35f;
        [SerializeField] private float respawnDelay = 2f;

        private readonly RaycastHit2D[] movementHits = new RaycastHit2D[8];
        private readonly EnemyLocalClock enemyLocalClock = new EnemyLocalClock();
        private Rigidbody2D body;
        private Collider2D bodyCollider;
        private DamageableDummy damageable;
        private Vector2 initialPosition;
        private Vector3 initialVisualScale;
        private FlightState state;
        private float patrolDirection = 1f;
        private float nextTargetLookupTime;
        private bool isDead;
        private Coroutine respawnRoutine;

        private EnemyLocalClock Time => enemyLocalClock;

        public EnemyPerceptionState PerceptionState => isDead
            ? EnemyPerceptionState.None
            : state switch
            {
                FlightState.Chase => EnemyPerceptionState.AlertedWithLineOfSight,
                FlightState.ReturnToPatrol => EnemyPerceptionState.AlertedLastKnownPosition,
                _ => EnemyPerceptionState.None
            };

        private void Awake()
        {
            Time.Initialize();
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            damageable = GetComponent<DamageableDummy>();
            initialPosition = body.position;
            initialVisualScale = enemyVisual != null ? enemyVisual.localScale : Vector3.one;
            ResolveTarget();
        }

        private void OnEnable()
        {
            Time.Refresh();
            damageable.Died += HandleDeath;
            damageable.Damaged += HandleDamage;
        }

        private void OnDisable()
        {
            if (damageable != null)
            {
                damageable.Died -= HandleDeath;
                damageable.Damaged -= HandleDamage;
                damageable.SetTimePulseScale(1f);
            }

            Time.SetTimeScale(1f);
        }

        private void Update()
        {
            Time.Refresh();
        }

        private void FixedUpdate()
        {
            Time.Refresh();
            if (isDead
                || damageable.IsBeingMagneticallyPulled
                || damageable.IsInKnockback
                || damageable.IsStaggered)
            {
                return;
            }

            TryResolveMissingTarget();
            UpdateFlight();
        }

        public bool CanBeMagneticallyPulled => isActiveAndEnabled
            && !isDead
            && damageable.CanStartMagneticPull;

        public bool TryBeginMagneticPull(
            Transform source,
            Collider2D sourceCollider,
            float distance,
            float duration,
            float minimumSeparation)
        {
            return isActiveAndEnabled && !isDead && damageable.TryBeginMagneticPull(
                source,
                sourceCollider,
                distance,
                duration,
                minimumSeparation);
        }

        public bool CanBeAffectedByTimePulse => isActiveAndEnabled && !isDead;
        public TimePulseTargetType TargetType => TimePulseTargetType.Enemy;

        public void SetTimePulseScale(float timeScale)
        {
            Time.SetTimeScale(timeScale);
            damageable.SetTimePulseScale(timeScale);
        }

        private void UpdateFlight()
        {
            if (target != null)
            {
                float targetDistance = Vector2.Distance(body.position, target.position);
                if (state == FlightState.Chase)
                {
                    if (targetDistance <= loseTargetRange)
                    {
                        UpdateChase(targetDistance);
                        return;
                    }

                    state = FlightState.ReturnToPatrol;
                }
                else if (targetDistance <= detectionRange)
                {
                    state = FlightState.Chase;
                    UpdateChase(targetDistance);
                    return;
                }
            }
            else if (state == FlightState.Chase)
            {
                state = FlightState.ReturnToPatrol;
            }

            if (state == FlightState.ReturnToPatrol)
            {
                UpdateReturnToPatrol();
                return;
            }

            UpdatePatrol();
        }

        private void UpdateChase(float targetDistance)
        {
            if (targetDistance <= minimumTargetDistance)
            {
                return;
            }

            Vector2 direction = ((Vector2)target.position - body.position).normalized;
            float distance = Mathf.Min(
                chaseSpeed * Time.fixedDeltaTime,
                targetDistance - minimumTargetDistance);
            FaceDirection(direction.x);
            MoveSafely(direction, distance);
        }

        private void UpdateReturnToPatrol()
        {
            Vector2 offset = initialPosition - body.position;
            float distanceToOrigin = offset.magnitude;
            if (distanceToOrigin <= returnTolerance)
            {
                body.MovePosition(initialPosition);
                state = FlightState.Patrol;
                patrolDirection = 1f;
                FaceDirection(patrolDirection);
                return;
            }

            Vector2 direction = offset / distanceToOrigin;
            float distance = Mathf.Min(chaseSpeed * Time.fixedDeltaTime, distanceToOrigin);
            FaceDirection(direction.x);
            MoveSafely(direction, distance);
        }

        private void UpdatePatrol()
        {
            float patrolTargetX = initialPosition.x + patrolDirection * patrolDistance;
            float remainingDistance = Mathf.Abs(patrolTargetX - body.position.x);
            if (remainingDistance <= returnTolerance)
            {
                patrolDirection *= -1f;
                return;
            }

            float requestedDistance = Mathf.Min(patrolSpeed * Time.fixedDeltaTime, remainingDistance);
            FaceDirection(patrolDirection);
            float movedDistance = MoveSafely(Vector2.right * patrolDirection, requestedDistance);
            if (movedDistance + Mathf.Epsilon < requestedDistance)
            {
                patrolDirection *= -1f;
            }
        }

        private float MoveSafely(Vector2 direction, float distance)
        {
            if (distance <= Mathf.Epsilon || direction.sqrMagnitude <= Mathf.Epsilon)
            {
                return 0f;
            }

            direction.Normalize();
            float castDistance = distance + contactSeparationDistance;
            int hitCount = bodyCollider.Cast(
                direction,
                CreateWorldFilter(),
                movementHits,
                castDistance);
            float allowedDistance = distance;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit2D hit = movementHits[i];
                if (hit.collider == null
                    || hit.collider == bodyCollider
                    || hit.transform == transform
                    || hit.transform.IsChildOf(transform))
                {
                    continue;
                }

                if (Vector2.Dot(hit.normal, direction) < -0.1f)
                {
                    allowedDistance = Mathf.Min(
                        allowedDistance,
                        Mathf.Max(0f, hit.distance - contactSeparationDistance));
                }
            }

            if (allowedDistance > Mathf.Epsilon)
            {
                body.MovePosition(body.position + direction * allowedDistance);
            }

            return allowedDistance;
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

        private void FaceDirection(float horizontalDirection)
        {
            if (enemyVisual == null || Mathf.Approximately(horizontalDirection, 0f))
            {
                return;
            }

            float facing = Mathf.Sign(horizontalDirection);
            enemyVisual.localScale = new Vector3(
                Mathf.Abs(initialVisualScale.x) * facing,
                initialVisualScale.y,
                initialVisualScale.z);
        }

        private void TryResolveMissingTarget()
        {
            if (target != null || UnityEngine.Time.unscaledTime < nextTargetLookupTime)
            {
                return;
            }

            ResolveTarget();
            nextTargetLookupTime = UnityEngine.Time.unscaledTime + Mathf.Max(0.1f, targetLookupInterval);
        }

        private void ResolveTarget()
        {
            if (target != null)
            {
                return;
            }

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                target = player.transform;
            }
        }

        private void HandleDamage(DamageInfo damageInfo)
        {
            if (isDead || damageInfo.Damage <= 0)
            {
                return;
            }

            TryResolveMissingTarget();
            if (target != null)
            {
                state = FlightState.Chase;
            }
        }

        private void HandleDeath()
        {
            if (respawnRoutine != null)
            {
                return;
            }

            isDead = true;
            respawnRoutine = StartCoroutine(RespawnAfterDeath());
        }

        private IEnumerator RespawnAfterDeath()
        {
            yield return new WaitForSecondsRealtime(deathDelay);

            SetEnemyVisible(false);
            bodyCollider.enabled = false;

            yield return new WaitForSecondsRealtime(respawnDelay);

            body.position = initialPosition;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            damageable.RestoreFullHealth();
            bodyCollider.enabled = true;
            SetEnemyVisible(true);
            state = FlightState.Patrol;
            patrolDirection = 1f;
            FaceDirection(patrolDirection);
            isDead = false;
            respawnRoutine = null;
        }

        private void SetEnemyVisible(bool visible)
        {
            if (enemyVisual != null)
            {
                enemyVisual.gameObject.SetActive(visible);
            }
        }
    }
}
