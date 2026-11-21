using System.Collections;
using EchoAfterlight.Core;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace EchoAfterlight.Gameplay
{
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(DamageableDummy))]
    public sealed class BasicEnemyAI : MonoBehaviour, IMagneticPullTarget, ITimePulseTarget
    {
        private static readonly int IsMovingAnimatorParameter = Animator.StringToHash("IsMoving");
        private const float LastKnownPositionArrivalDistance = 0.2f;
        private const float DisengageDuration = 0.6f;
        private const float LostSightGrace = 0.35f;

        private enum EnemyState
        {
            Patrol,
            Chase,
            Stop,
            Disengage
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
        [SerializeField] private float turnDelay = 0.1f;
        [SerializeField] private float patrolWaitTime = 0.35f;
        [SerializeField] private float detectionReactionTime = 0.18f;
        [SerializeField] private float alertMemoryTime = 0.75f;
        [SerializeField] private float searchPauseTime = 0.4f;
        [SerializeField] private float hearingReactionTime = 0.15f;
        [SerializeField] private float suspicionBuildTime = 0.35f;
        [SerializeField] private float suspicionDecayTime = 0.6f;

        [Header("Vision")]
        [SerializeField] private float frontDetectionMultiplier = 1f;
        [SerializeField] private float rearDetectionMultiplier = 0.55f;

        [Header("Checks")]
        [SerializeField] private float wallCheckDistance = 0.05f;
        [SerializeField] private float edgeLookAhead = 0.15f;
        [SerializeField] private float groundCheckDistance = 0.25f;
        [SerializeField] private float contactSeparationDistance = 0.05f;
        [SerializeField] private LayerMask worldLayerMask = ~0;
        [SerializeField] private float noisePriorityMemory = 0.5f;
        [SerializeField] private float hearingRetargetCooldown = 0.2f;

        [Header("Debug")]
        [SerializeField] private bool showPerceptionDebug = true;

        [Header("Attack")]
        [SerializeField] private Transform attackVisual;
        [SerializeField] private SpriteRenderer attackVisualRenderer;
        [SerializeField] private int attackDamage = 1;
        [SerializeField] private float attackRange = 1.25f;
        [SerializeField] private float attackHeight = 1f;
        [SerializeField] private float attackCooldown = 1f;
        [SerializeField] private float telegraphTime = 0.3f;
        [SerializeField] private float attackActiveTime = 0.12f;
        [SerializeField] private float recoveryTime = 0.45f;
        [SerializeField] private float hitRecoveryTime = 0.12f;
        [SerializeField] private Vector2 attackVisualLocalPosition = new Vector2(0.9f, 0.05f);
        [SerializeField] private Vector2 attackVisualLocalScale = new Vector2(1.25f, 0.18f);
        [SerializeField] private float telegraphVisualScaleMultiplier = 0.75f;
        [SerializeField] private Color telegraphColor = new Color(1f, 0.85f, 0.15f, 0.7f);
        [SerializeField] private Color activeAttackColor = new Color(1f, 0.25f, 0.15f, 0.85f);
        [SerializeField] private LayerMask playerLayerMask = ~0;

        [Header("Visual")]
        [SerializeField] private Animator animator;
        [SerializeField] private SpriteRenderer visualRenderer;

        [Header("Death")]
        [SerializeField] private Transform enemyVisual;
        [SerializeField] private float deathDelay = 0.35f;
        [SerializeField] private float respawnDelay = 2f;

        private readonly RaycastHit2D[] movementHits = new RaycastHit2D[4];
        private readonly RaycastHit2D[] groundHits = new RaycastHit2D[4];
        private readonly RaycastHit2D[] lineOfSightHits = new RaycastHit2D[8];
        private readonly RaycastHit2D[] noiseOcclusionHits = new RaycastHit2D[16];
        private readonly EnemyLocalClock enemyLocalClock = new EnemyLocalClock();
        private Rigidbody2D body;
        private Collider2D bodyCollider;
        private DamageableDummy damageable;
        private PlayerHealth targetHealth;
        private EnemyState state;
        private float patrolCenterX;
        private float patrolDirection = 1f;
        private float facingDirection = 1f;
        private float lastMoveDirection;
        private float pendingTurnDirection;
        private float turnDelayEndsAt = float.NegativeInfinity;
        private float patrolWaitEndsAt = float.NegativeInfinity;
        private float detectionReactionEndsAt = float.NegativeInfinity;
        private float alertMemoryEndsAt = float.NegativeInfinity;
        private float searchPauseEndsAt = float.NegativeInfinity;
        private float searchPauseStartedAt = float.NegativeInfinity;
        private float searchInitialFacingDirection = 1f;
        private float hearingReactionEndsAt = float.NegativeInfinity;
        private bool hasCurrentLineOfSight;
        private float nextAttackTime;
        private float telegraphEndTime;
        private float attackEndTime;
        private float recoveryEndTime;
        private float disengageEndsAt = float.NegativeInfinity;
        private float lostSightStartedAt = float.NegativeInfinity;
        private float hitRecoveryEndsAt = float.NegativeInfinity;
        private float attackDirection = 1f;
        private bool isTelegraphing;
        private bool isAttacking;
        private bool isRecovering;
        private bool hitRecoveryPending;
        private bool isWaitingToTurn;
        private bool isWaitingAtPatrolEnd;
        private bool isReactingToDetection;
        private bool isRememberingAlert;
        private bool isSearchingLastKnownPosition;
        private bool isHearingReaction;
        private bool isInvestigatingNoise;
        private NoisePriority currentNoisePriority;
        private float noisePriorityMemoryEndsAt = float.NegativeInfinity;
        private float hearingRetargetAllowedAt = float.NegativeInfinity;
        private bool hitPlayerThisAttack;
        private Vector2 lastKnownPlayerPosition;
        private bool hasLastKnownPlayerPosition;
        private Vector2 initialPosition;
        private Coroutine respawnRoutine;
        private bool isDead;
        private bool isVisuallyAlerted;
        private float suspicion;
        private bool hasDebugNoise;
        private Vector2 debugNoisePosition;
        private float debugNoiseRadius;
        private NoisePriority debugNoisePriority;
        private bool movedThisFixedStep;
        private bool isWalkAnimationActive;

        private EnemyLocalClock Time => enemyLocalClock;

        public EnemyPerceptionState PerceptionState
        {
            get
            {
                if (isDead)
                {
                    return EnemyPerceptionState.None;
                }

                if (isSearchingLastKnownPosition)
                {
                    return EnemyPerceptionState.SearchPause;
                }

                if (isHearingReaction)
                {
                    return EnemyPerceptionState.DetectionReaction;
                }

                if (isInvestigatingNoise)
                {
                    return EnemyPerceptionState.AlertedLastKnownPosition;
                }

                if (isReactingToDetection)
                {
                    return EnemyPerceptionState.DetectionReaction;
                }

                if (!isVisuallyAlerted && suspicion > 0f)
                {
                    return EnemyPerceptionState.Suspicious;
                }

                if (state == EnemyState.Patrol || state == EnemyState.Disengage)
                {
                    return EnemyPerceptionState.None;
                }

                return hasCurrentLineOfSight
                    ? EnemyPerceptionState.AlertedWithLineOfSight
                    : EnemyPerceptionState.AlertedLastKnownPosition;
            }
        }

        private void Awake()
        {
            Time.Initialize();
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            damageable = GetComponent<DamageableDummy>();
            patrolCenterX = transform.position.x;
            initialPosition = body.position;

            if (enemyVisual != null)
            {
                animator ??= enemyVisual.GetComponent<Animator>();
                visualRenderer ??= enemyVisual.GetComponent<SpriteRenderer>();
            }

            if (target == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                {
                    target = player.transform;
                }
            }

            if (target != null)
            {
                targetHealth = target.GetComponent<PlayerHealth>();
            }

            HideAttackVisual();
        }

        private void OnEnable()
        {
            Time.Refresh();
            damageable.Died += HandleDeath;
            damageable.Damaged += HandleDamage;
            NoiseEmitter.NoiseEmitted += HandleNoise;
        }

        private void OnDisable()
        {
            damageable.Died -= HandleDeath;
            damageable.Damaged -= HandleDamage;
            NoiseEmitter.NoiseEmitted -= HandleNoise;
            CancelHitRecovery();
            SetTimePulseScale(1f);
        }

        private void Update()
        {
            Time.Refresh();
        }

        private void FixedUpdate()
        {
            movedThisFixedStep = false;
            UpdateMovement();
            UpdateVisuals();
        }

        private void UpdateMovement()
        {
            Time.Refresh();
            if (isDead)
            {
                return;
            }

            if (ShouldExitCombat())
            {
                Debug.Log("[BasicEnemy] LostSight -> Disengage");
                ExitCombat();
            }

            bool canSeePlayer = CanSeePlayer();
            if (state == EnemyState.Disengage)
            {
                if (canSeePlayer)
                {
                    ReengageCombat();
                }
                else
                {
                    hasCurrentLineOfSight = false;
                    UpdateDisengage();
                    return;
                }
            }

            if (UpdateLostSight(canSeePlayer))
            {
                UpdateDisengage();
                return;
            }

            if (damageable.IsBeingMagneticallyPulled)
            {
                return;
            }

            if (damageable.IsInKnockback)
            {
                CancelDetectionReaction();
                CancelPatrolWait();
                CancelSearchPause();
                CancelTurnDelay();
                CancelAttack();
                return;
            }

            if (damageable.IsStaggered)
            {
                CancelDetectionReaction();
                CancelPatrolWait();
                CancelSearchPause();
                CancelTurnDelay();
                CancelAttack();
                return;
            }

            bool isHitRecovering = UpdateHitRecovery();

            if (isRecovering)
            {
                CancelDetectionReaction();
                CancelPatrolWait();
                CancelTurnDelay();
                UpdateRecovery();
                if (isRecovering)
                {
                    return;
                }
            }

            hasCurrentLineOfSight = canSeePlayer;
            UpdateSuspicion(canSeePlayer);
            UpdateState(canSeePlayer);

            if (state == EnemyState.Disengage)
            {
                UpdateDisengage();
                return;
            }

            if (isReactingToDetection)
            {
                return;
            }

            if (isSearchingLastKnownPosition)
            {
                UpdateSearchLookAround();
                if (Time.unscaledTime < searchPauseEndsAt)
                {
                    return;
                }

                FinishSearchPause();
                return;
            }

            if (state != EnemyState.Patrol)
            {
                CancelPatrolWait();
            }

            if (isWaitingAtPatrolEnd)
            {
                if (Time.unscaledTime < patrolWaitEndsAt)
                {
                    return;
                }

                FinishPatrolWait();
            }

            if (isHitRecovering)
            {
                return;
            }

            if (canSeePlayer)
            {
                UpdateAttack();
            }
            else
            {
                CancelAttack();
            }

            if (isTelegraphing || isAttacking || isRecovering || state == EnemyState.Stop)
            {
                return;
            }

            float direction = patrolDirection;
            if (state == EnemyState.Chase)
            {
                float movementTargetX = !hasCurrentLineOfSight && hasLastKnownPlayerPosition
                    ? lastKnownPlayerPosition.x
                    : target.position.x;
                direction = Mathf.Sign(movementTargetX - body.position.x);
            }

            if (Mathf.Approximately(direction, 0f))
            {
                return;
            }

            facingDirection = Mathf.Sign(direction);
            if (ShouldTurnAround(direction))
            {
                if (state == EnemyState.Patrol)
                {
                    StartPatrolWait();
                }

                return;
            }

            if (!CanMoveInDirection(direction))
            {
                return;
            }

            float speed = state == EnemyState.Chase ? chaseSpeed : patrolSpeed;
            MoveHorizontally(direction, speed * Time.fixedDeltaTime);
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

        private void HandleDamage(DamageInfo damageInfo)
        {
            if (isDead || damageInfo.Damage <= 0)
            {
                return;
            }

            if (damageInfo.Attacker != null)
            {
                FaceAttacker(damageInfo.Attacker);
            }

            if (damageInfo.StaggerDuration > 0f)
            {
                CancelHitRecovery();
                hitRecoveryPending = true;
            }

            if (isVisuallyAlerted)
            {
                return;
            }

            if (!CanSeePlayer())
            {
                return;
            }

            ClearSuspicion();
            CancelHearingInvestigation();
            CancelSearchPause();
            CancelPatrolWait();
            CancelDetectionReaction();
            CancelDisengage();
            UpdateLastKnownPlayerPosition();
            isVisuallyAlerted = true;
            state = EnemyState.Chase;
            ResetLostSight();
            Debug.Log("[BasicEnemy] Patrol -> Combat");
        }

        private bool UpdateHitRecovery()
        {
            if (hitRecoveryPending)
            {
                hitRecoveryPending = false;
                hitRecoveryEndsAt = Time.unscaledTime + hitRecoveryTime;
                return true;
            }

            if (Time.unscaledTime < hitRecoveryEndsAt)
            {
                return true;
            }

            hitRecoveryEndsAt = float.NegativeInfinity;
            return false;
        }

        private void CancelHitRecovery()
        {
            hitRecoveryPending = false;
            hitRecoveryEndsAt = float.NegativeInfinity;
        }

        private void FaceAttacker(Transform attacker)
        {
            float attackerDeltaX = attacker.position.x - transform.position.x;
            if (Mathf.Approximately(attackerDeltaX, 0f))
            {
                return;
            }

            float attackerDirection = Mathf.Sign(attackerDeltaX);
            facingDirection = attackerDirection;
            lastMoveDirection = attackerDirection;
            CancelTurnDelay();
        }

        private void HandleDeath()
        {
            if (respawnRoutine != null)
            {
                return;
            }

            isDead = true;
            isRecovering = false;
            CancelHitRecovery();
            CancelDetectionReaction();
            CancelAlertMemory();
            CancelSearchPause();
            CancelHearingInvestigation();
            ClearLastKnownPlayerPosition();
            CancelPatrolWait();
            CancelTurnDelay();
            CancelAttack();
            ResetLostSight();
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
            state = EnemyState.Patrol;
            patrolCenterX = initialPosition.x;
            patrolDirection = 1f;
            facingDirection = 1f;
            lastMoveDirection = 0f;
            CancelDetectionReaction();
            CancelAlertMemory();
            CancelSearchPause();
            CancelHearingInvestigation();
            ClearLastKnownPlayerPosition();
            CancelPatrolWait();
            ResetLostSight();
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

        private void UpdateState(bool hasLineOfSight)
        {
            if (target == null)
            {
                return;
            }

            float horizontalDistance = Mathf.Abs(target.position.x - body.position.x);
            if (hasLineOfSight)
            {
                UpdateLastKnownPlayerPosition();
                CancelSearchPause();
                CancelHearingInvestigation();

                if (!isVisuallyAlerted && !isReactingToDetection)
                {
                    if (suspicion < 1f)
                    {
                        return;
                    }

                    StartDetectionReaction();
                    return;
                }
            }

            if (isReactingToDetection)
            {
                if (!hasLineOfSight)
                {
                    CancelDetectionReaction();
                    state = EnemyState.Patrol;
                    return;
                }

                if (Time.unscaledTime >= detectionReactionEndsAt)
                {
                    FinishDetectionReaction();
                }

                return;
            }

            if (isHearingReaction)
            {
                if (Time.unscaledTime < hearingReactionEndsAt)
                {
                    return;
                }

                isHearingReaction = false;
                hearingReactionEndsAt = float.NegativeInfinity;
                state = EnemyState.Chase;
                return;
            }

            if (isVisuallyAlerted && !hasLineOfSight)
            {
                state = EnemyState.Chase;
                return;
            }

            if (isInvestigatingNoise && !hasLineOfSight)
            {
                float noiseDistance = Mathf.Abs(lastKnownPlayerPosition.x - body.position.x);
                if (noiseDistance <= LastKnownPositionArrivalDistance)
                {
                    StartSearchPause();
                    state = EnemyState.Stop;
                    return;
                }

                state = EnemyState.Chase;
                return;
            }

            if (state == EnemyState.Patrol
                && IsWithinInitialDetectionRange(target.position.x - body.position.x, horizontalDistance)
                && hasLineOfSight)
            {
                StartDetectionReaction();
                return;
            }

            if (state == EnemyState.Chase || state == EnemyState.Stop)
            {
                bool shouldRememberTarget = !hasLineOfSight || horizontalDistance > loseTargetRange;
                if (shouldRememberTarget)
                {
                    if (!isRememberingAlert)
                    {
                        StartAlertMemory();
                    }

                    if (Time.unscaledTime >= alertMemoryEndsAt
                        && (hasLineOfSight || !hasLastKnownPlayerPosition)
                        && !isVisuallyAlerted)
                    {
                        CancelAlertMemory();
                        CancelSearchPause();
                        ClearLastKnownPlayerPosition();
                        state = EnemyState.Patrol;
                        return;
                    }
                }
                else
                {
                    CancelAlertMemory();
                }

                Vector2 targetPosition = GetTargetReferencePosition();
                float targetDistance = Mathf.Abs(targetPosition.x - body.position.x);
                if (targetDistance <= Mathf.Max(stopDistance, attackRange))
                {
                    facingDirection = Mathf.Sign(targetPosition.x - body.position.x);
                    state = EnemyState.Stop;
                    return;
                }

                state = EnemyState.Chase;
                return;
            }

        }

        private bool IsWithinInitialDetectionRange(float targetDeltaX, float horizontalDistance)
        {
            float multiplier = targetDeltaX * facingDirection >= 0f
                ? frontDetectionMultiplier
                : rearDetectionMultiplier;
            return horizontalDistance <= detectionRange * multiplier;
        }

        private void HandleNoise(NoiseEvent noise)
        {
            if (isDead || damageable.IsInKnockback || damageable.IsStaggered
                || hasCurrentLineOfSight
                || CanSeePlayer())
            {
                return;
            }

            if ((noise.Position - body.position).sqrMagnitude > noise.Radius * noise.Radius)
            {
                return;
            }

            if (IsNoiseOccluded(noise.Position))
            {
                return;
            }

            if (isInvestigatingNoise
                && Time.unscaledTime < noisePriorityMemoryEndsAt
                && (int)noise.Priority < (int)currentNoisePriority)
            {
                return;
            }

            bool wasInvestigatingNoise = isInvestigatingNoise;
            bool samePriority = wasInvestigatingNoise && noise.Priority == currentNoisePriority;
            float now = Time.unscaledTime;
            bool higherPriority = wasInvestigatingNoise
                && (int)noise.Priority > (int)currentNoisePriority;
            bool restartHearingReaction = !wasInvestigatingNoise
                || higherPriority
                || (!samePriority && now >= hearingRetargetAllowedAt);

            lastKnownPlayerPosition = noise.Position;
            hasLastKnownPlayerPosition = true;
            ClearSuspicion();
            hasDebugNoise = true;
            debugNoisePosition = noise.Position;
            debugNoiseRadius = noise.Radius;
            debugNoisePriority = noise.Priority;
            isInvestigatingNoise = true;
            currentNoisePriority = noise.Priority;
            noisePriorityMemoryEndsAt = now + noisePriorityMemory;
            if (restartHearingReaction)
            {
                isHearingReaction = true;
                hearingReactionEndsAt = now + hearingReactionTime;
                hearingRetargetAllowedAt = now + hearingRetargetCooldown;
            }

            CancelSearchPause();
            CancelPatrolWait();
            CancelTurnDelay();
            CancelAttack();
            CancelDisengage();
        }

        private bool IsNoiseOccluded(Vector2 noisePosition)
        {
            Vector2 origin = bodyCollider.bounds.center;
            Vector2 offset = noisePosition - origin;
            float distance = offset.magnitude;
            if (Mathf.Approximately(distance, 0f))
            {
                return false;
            }

            int hitCount = Physics2D.Raycast(
                origin,
                offset / distance,
                CreateWorldFilter(),
                noiseOcclusionHits,
                distance);

            for (int i = 0; i < hitCount; i++)
            {
                Collider2D collider = noiseOcclusionHits[i].collider;
                if (collider == bodyCollider
                    || collider.transform == transform
                    || collider.transform.IsChildOf(transform)
                    || IsTargetCollider(collider))
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        private void CancelHearingInvestigation()
        {
            isHearingReaction = false;
            isInvestigatingNoise = false;
            hearingReactionEndsAt = float.NegativeInfinity;
            currentNoisePriority = default;
            noisePriorityMemoryEndsAt = float.NegativeInfinity;
            hearingRetargetAllowedAt = float.NegativeInfinity;
        }

        private void UpdateSuspicion(bool hasLineOfSight)
        {
            bool withinDetectionRange = target != null
                && IsWithinInitialDetectionRange(
                    target.position.x - body.position.x,
                    Mathf.Abs(target.position.x - body.position.x));
            bool canBuildSuspicion = hasLineOfSight
                && !isVisuallyAlerted
                && !isReactingToDetection
                && withinDetectionRange;
            float duration = canBuildSuspicion ? suspicionBuildTime : suspicionDecayTime;
            float direction = canBuildSuspicion ? 1f : -1f;
            if (duration <= 0f)
            {
                suspicion = canBuildSuspicion ? 1f : 0f;
                return;
            }

            suspicion = Mathf.Clamp01(
                suspicion + direction * (Time.unscaledDeltaTime / duration));
        }

        private void ClearSuspicion()
        {
            suspicion = 0f;
        }

        private void ClearNoiseDebugData()
        {
            hasDebugNoise = false;
            debugNoisePosition = Vector2.zero;
            debugNoiseRadius = 0f;
            debugNoisePriority = default;
        }

        private void UpdateLastKnownPlayerPosition()
        {
            lastKnownPlayerPosition = target.position;
            hasLastKnownPlayerPosition = true;
        }

        private Vector2 GetTargetReferencePosition()
        {
            return hasLastKnownPlayerPosition
                ? lastKnownPlayerPosition
                : (Vector2)target.position;
        }

        private void ClearLastKnownPlayerPosition()
        {
            hasLastKnownPlayerPosition = false;
            lastKnownPlayerPosition = Vector2.zero;
            isVisuallyAlerted = false;
            ClearNoiseDebugData();
        }

        private bool HasLineOfSightToTarget()
        {
            Vector2 origin = bodyCollider.bounds.center;
            Collider2D targetCollider = target.GetComponentInChildren<Collider2D>();
            Vector2 targetPoint = targetCollider != null
                ? (Vector2)targetCollider.bounds.center
                : (Vector2)target.position;
            Vector2 offset = targetPoint - origin;
            float distance = offset.magnitude;
            if (distance <= Mathf.Epsilon)
            {
                return true;
            }

            int hitCount = Physics2D.Raycast(
                origin,
                offset / distance,
                CreateWorldFilter(),
                lineOfSightHits,
                distance);

            Collider2D nearestCollider = null;
            float nearestDistance = float.PositiveInfinity;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit2D hit = lineOfSightHits[i];
                if (ShouldIgnoreLineOfSightHit(hit.collider))
                {
                    continue;
                }

                if (hit.distance < nearestDistance)
                {
                    nearestDistance = hit.distance;
                    nearestCollider = hit.collider;
                }
            }

            return nearestCollider != null && IsTargetCollider(nearestCollider);
        }

        private bool ShouldIgnoreLineOfSightHit(Collider2D collider)
        {
            if (collider == null
                || collider == bodyCollider
                || collider.transform == transform
                || collider.transform.IsChildOf(transform))
            {
                return true;
            }

            return collider.GetComponentInParent<DamageableDummy>() != null
                && !IsTargetCollider(collider);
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
            if (Mathf.Approximately(allowedDistance, 0f))
            {
                return;
            }

            body.MovePosition(body.position + Vector2.right * (direction * allowedDistance));
            movedThisFixedStep = true;
        }

        private void UpdateVisuals()
        {
            if (animator != null && isWalkAnimationActive != movedThisFixedStep)
            {
                isWalkAnimationActive = movedThisFixedStep;
                animator.SetBool(IsMovingAnimatorParameter, isWalkAnimationActive);
            }

            if (visualRenderer != null && !Mathf.Approximately(facingDirection, 0f))
            {
                // The source artwork faces right; flip it only when the AI faces left.
                visualRenderer.flipX = facingDirection < 0f;
            }
        }

        private void UpdateAttack()
        {
            if (isTelegraphing)
            {
                if (IsTargetClearlyOutOfRange())
                {
                    CancelAttack();
                    return;
                }

                if (Time.time >= telegraphEndTime)
                {
                    BeginActiveAttack();
                }

                return;
            }

            if (isAttacking)
            {
                if (Time.time >= attackEndTime)
                {
                    FinishAttack();
                    return;
                }

                HitPlayerInRange();
                return;
            }

            if (state == EnemyState.Stop && Time.time >= nextAttackTime)
            {
                StartTelegraph();
            }
        }

        private void StartTelegraph()
        {
            if (!CanSeePlayer())
            {
                return;
            }

            CancelDetectionReaction();
            CancelPatrolWait();
            CancelTurnDelay();
            float directionToTarget = target != null
                ? Mathf.Sign(GetTargetReferencePosition().x - body.position.x)
                : facingDirection;
            attackDirection = Mathf.Approximately(directionToTarget, 0f)
                ? facingDirection
                : directionToTarget;
            facingDirection = attackDirection;
            isTelegraphing = true;
            hitPlayerThisAttack = false;
            telegraphEndTime = Time.time + telegraphTime;
            ShowAttackVisual(telegraphColor, telegraphVisualScaleMultiplier);
        }

        private void BeginActiveAttack()
        {
            isTelegraphing = false;
            isAttacking = true;
            attackEndTime = Time.time + attackActiveTime;
            ShowAttackVisual(activeAttackColor, 1f);
            HitPlayerInRange();
        }

        private void FinishAttack()
        {
            isAttacking = false;
            CancelDetectionReaction();
            CancelPatrolWait();
            CancelTurnDelay();
            HideAttackVisual();
            isRecovering = recoveryTime > 0f;
            recoveryEndTime = Time.time + recoveryTime;
            nextAttackTime = Time.time + Mathf.Max(attackCooldown, recoveryTime);
        }

        private void UpdateRecovery()
        {
            if (Time.time >= recoveryEndTime)
            {
                isRecovering = false;
            }
        }

        private void CancelAttack()
        {
            isTelegraphing = false;
            isAttacking = false;
            hitPlayerThisAttack = false;
            HideAttackVisual();
        }

        private void StartDetectionReaction()
        {
            if (isReactingToDetection)
            {
                return;
            }

            CancelPatrolWait();
            CancelTurnDelay();
            detectionReactionEndsAt = Time.unscaledTime + detectionReactionTime;
            isReactingToDetection = true;
        }

        private void FinishDetectionReaction()
        {
            if (!CanSeePlayer())
            {
                CancelDetectionReaction();
                state = EnemyState.Patrol;
                return;
            }

            isReactingToDetection = false;
            detectionReactionEndsAt = float.NegativeInfinity;
            isVisuallyAlerted = true;
            ClearSuspicion();
            state = EnemyState.Chase;
            ResetLostSight();
            Debug.Log("[BasicEnemy] Patrol -> Combat");

            float directionToTarget = Mathf.Sign(GetTargetReferencePosition().x - body.position.x);
            if (!Mathf.Approximately(directionToTarget, 0f))
            {
                facingDirection = directionToTarget;
                lastMoveDirection = directionToTarget;
            }

            CancelTurnDelay();
        }

        private void CancelDetectionReaction()
        {
            isReactingToDetection = false;
            detectionReactionEndsAt = float.NegativeInfinity;
        }

        private void StartAlertMemory()
        {
            alertMemoryEndsAt = Time.unscaledTime + alertMemoryTime;
            isRememberingAlert = true;
        }

        private void CancelAlertMemory()
        {
            isRememberingAlert = false;
            alertMemoryEndsAt = float.NegativeInfinity;
        }

        private void StartSearchPause()
        {
            if (isSearchingLastKnownPosition)
            {
                return;
            }

            CancelTurnDelay();
            CancelAttack();
            searchPauseStartedAt = Time.unscaledTime;
            searchInitialFacingDirection = Mathf.Abs(lastMoveDirection) > 0.5f
                ? Mathf.Sign(lastMoveDirection)
                : Mathf.Sign(facingDirection);
            searchPauseEndsAt = Time.unscaledTime + searchPauseTime;
            isSearchingLastKnownPosition = true;
        }

        private void UpdateSearchLookAround()
        {
            float elapsed = Time.unscaledTime - searchPauseStartedAt;
            facingDirection = elapsed < searchPauseTime * 0.5f
                ? searchInitialFacingDirection
                : -searchInitialFacingDirection;
        }

        private void CancelSearchPause()
        {
            isSearchingLastKnownPosition = false;
            searchPauseEndsAt = float.NegativeInfinity;
            searchPauseStartedAt = float.NegativeInfinity;
        }

        private void FinishSearchPause()
        {
            ExitCombat();
        }

        private void ExitCombat()
        {
            state = EnemyState.Disengage;
            disengageEndsAt = Time.unscaledTime + DisengageDuration;
            isRecovering = false;
            recoveryEndTime = float.NegativeInfinity;
            CancelHitRecovery();
            CancelDetectionReaction();
            CancelAlertMemory();
            CancelSearchPause();
            CancelHearingInvestigation();
            ClearLastKnownPlayerPosition();
            CancelPatrolWait();
            CancelTurnDelay();
            CancelAttack();
            ClearSuspicion();
            hasCurrentLineOfSight = false;
            lastMoveDirection = 0f;
            ResetLostSight();

            float directionToPatrol = patrolCenterX - body.position.x;
            if (Mathf.Abs(directionToPatrol) > patrolDistance
                && !Mathf.Approximately(directionToPatrol, 0f))
            {
                patrolDirection = Mathf.Sign(directionToPatrol);
            }
            else if (!Mathf.Approximately(facingDirection, 0f))
            {
                patrolDirection = Mathf.Sign(facingDirection);
            }
        }

        private void UpdateDisengage()
        {
            float directionToPatrol = patrolCenterX - body.position.x;
            bool isOutsidePatrol = Mathf.Abs(directionToPatrol) > patrolDistance;
            float returnDirection = isOutsidePatrol
                ? Mathf.Sign(directionToPatrol)
                : patrolDirection;
            patrolDirection = returnDirection;
            facingDirection = returnDirection;

            if (!ShouldTurnAround(returnDirection)
                && CanMoveInDirection(returnDirection))
            {
                float returnSpeed = Mathf.Lerp(chaseSpeed, patrolSpeed, 0.5f);
                MoveHorizontally(returnDirection, returnSpeed * Time.fixedDeltaTime);
            }

            if (Time.unscaledTime >= disengageEndsAt)
            {
                CancelDisengage();
            }
        }

        private bool CanSeePlayer()
        {
            if (target == null || !HasLineOfSightToTarget())
            {
                return false;
            }

            float targetDeltaX = target.position.x - body.position.x;
            float horizontalDistance = Mathf.Abs(targetDeltaX);
            return isVisuallyAlerted
                ? horizontalDistance <= detectionRange
                : IsWithinInitialDetectionRange(targetDeltaX, horizontalDistance);
        }

        private void ReengageCombat()
        {
            disengageEndsAt = float.NegativeInfinity;
            state = EnemyState.Chase;
            isVisuallyAlerted = true;
            hasCurrentLineOfSight = true;
            UpdateLastKnownPlayerPosition();
            ResetLostSight();
            Debug.Log("[BasicEnemy] LostSight -> Combat");

            float directionToTarget = target.position.x - body.position.x;
            if (!Mathf.Approximately(directionToTarget, 0f))
            {
                facingDirection = Mathf.Sign(directionToTarget);
                lastMoveDirection = facingDirection;
            }
        }

        private void CancelDisengage()
        {
            disengageEndsAt = float.NegativeInfinity;
            if (state == EnemyState.Disengage)
            {
                state = EnemyState.Patrol;
                Debug.Log("[BasicEnemy] Disengage -> Patrol");
            }
        }

        private bool ShouldExitCombat()
        {
            bool hasCombatAction = isVisuallyAlerted
                || isReactingToDetection
                || isTelegraphing
                || isAttacking
                || isRecovering;
            return hasCombatAction
                && target != null
                && Vector2.Distance(body.position, target.position) > loseTargetRange;
        }

        private bool UpdateLostSight(bool canSeePlayer)
        {
            if (!isVisuallyAlerted)
            {
                ResetLostSight();
                return false;
            }

            if (canSeePlayer)
            {
                if (IsLosingSight())
                {
                    Debug.Log("[BasicEnemy] LostSight -> Combat");
                }

                ResetLostSight();
                return false;
            }

            CancelAttack();
            if (!IsLosingSight())
            {
                lostSightStartedAt = Time.unscaledTime;
                Debug.Log("[BasicEnemy] Combat -> LostSight");
            }

            if (Time.unscaledTime - lostSightStartedAt < LostSightGrace)
            {
                return false;
            }

            Debug.Log("[BasicEnemy] LostSight -> Disengage");
            ExitCombat();
            return true;
        }

        private bool IsLosingSight()
        {
            return !float.IsNegativeInfinity(lostSightStartedAt);
        }

        private void ResetLostSight()
        {
            lostSightStartedAt = float.NegativeInfinity;
        }

        private void OnDrawGizmosSelected()
        {
            if (!showPerceptionDebug)
            {
                return;
            }

            Vector3 enemyPosition = transform.position;
            Gizmos.color = new Color(1f, 0.85f, 0.15f, 1f);
            Gizmos.DrawWireSphere(enemyPosition, detectionRange);
            Gizmos.color = new Color(1f, 0.35f, 0.15f, 1f);
            Gizmos.DrawWireSphere(enemyPosition, loseTargetRange);

            if (hasDebugNoise)
            {
                Gizmos.color = new Color(0.95f, 0.45f, 0.15f, 1f);
                Gizmos.DrawWireSphere(debugNoisePosition, debugNoiseRadius);
                Gizmos.DrawWireSphere(debugNoisePosition, 0.12f);
            }

            if (hasLastKnownPlayerPosition)
            {
                Gizmos.color = new Color(0.25f, 0.75f, 1f, 1f);
                Gizmos.DrawWireSphere(lastKnownPlayerPosition, 0.12f);
                Gizmos.DrawLine(enemyPosition, lastKnownPlayerPosition);
            }

            if (target != null)
            {
                Gizmos.color = hasCurrentLineOfSight ? Color.green : Color.red;
                Gizmos.DrawLine(enemyPosition, target.position);
            }

#if UNITY_EDITOR
            string label = $"State: {PerceptionState}";
            if (hasDebugNoise)
            {
                label += $"\nNoise: {debugNoisePriority}";
            }

            if (suspicion > 0f)
            {
                label += $"\nSuspicion: {Mathf.RoundToInt(suspicion * 100f)}%";
            }

            Handles.Label(enemyPosition + Vector3.up * 1.5f, label);
#endif
        }

        private void StartPatrolWait()
        {
            if (isWaitingAtPatrolEnd)
            {
                return;
            }

            CancelTurnDelay();
            patrolWaitEndsAt = Time.unscaledTime + patrolWaitTime;
            isWaitingAtPatrolEnd = true;
        }

        private void FinishPatrolWait()
        {
            isWaitingAtPatrolEnd = false;
            patrolWaitEndsAt = float.NegativeInfinity;
            patrolDirection *= -1f;
            facingDirection = patrolDirection;
            lastMoveDirection = patrolDirection;
            CancelTurnDelay();
        }

        private void CancelPatrolWait()
        {
            isWaitingAtPatrolEnd = false;
            patrolWaitEndsAt = float.NegativeInfinity;
        }

        private bool CanMoveInDirection(float direction)
        {
            direction = Mathf.Sign(direction);

            if (isWaitingToTurn)
            {
                if (!Mathf.Approximately(direction, pendingTurnDirection))
                {
                    StartTurnDelay(direction);
                }

                if (Time.unscaledTime < turnDelayEndsAt)
                {
                    return false;
                }

                isWaitingToTurn = false;
                lastMoveDirection = pendingTurnDirection;
                return true;
            }

            if (Mathf.Approximately(lastMoveDirection, 0f)
                || Mathf.Approximately(direction, lastMoveDirection)
                || turnDelay <= 0f)
            {
                lastMoveDirection = direction;
                return true;
            }

            StartTurnDelay(direction);
            return false;
        }

        private void StartTurnDelay(float direction)
        {
            pendingTurnDirection = direction;
            turnDelayEndsAt = Time.unscaledTime + turnDelay;
            isWaitingToTurn = true;
        }

        private void CancelTurnDelay()
        {
            isWaitingToTurn = false;
            pendingTurnDirection = 0f;
            turnDelayEndsAt = float.NegativeInfinity;
        }

        private bool IsTargetClearlyOutOfRange()
        {
            if (target == null)
            {
                return true;
            }

            const float cancelPadding = 0.25f;
            float cancelRange = Mathf.Max(attackRange, stopDistance) + cancelPadding;
            return Mathf.Abs(GetTargetReferencePosition().x - body.position.x) > cancelRange;
        }

        private void HitPlayerInRange()
        {
            if (hitPlayerThisAttack)
            {
                return;
            }

            Collider2D[] hits = Physics2D.OverlapBoxAll(GetAttackCenter(), GetAttackSize(), 0f, playerLayerMask);
            foreach (Collider2D hit in hits)
            {
                if (hit == bodyCollider)
                {
                    continue;
                }

                if (targetHealth != null && hit.transform.IsChildOf(targetHealth.transform))
                {
                    targetHealth.TakeDamage(attackDamage, Vector2.right * attackDirection);
                    hitPlayerThisAttack = true;
                    return;
                }
            }
        }

        private Vector2 GetAttackCenter()
        {
            Bounds bounds = bodyCollider.bounds;
            float xOffset = attackDirection * (bounds.extents.x + attackRange * 0.5f);
            return new Vector2(bounds.center.x + xOffset, bounds.center.y);
        }

        private Vector2 GetAttackSize()
        {
            return new Vector2(attackRange, attackHeight);
        }

        private void ShowAttackVisual(Color color, float scaleMultiplier)
        {
            if (attackVisual == null)
            {
                return;
            }

            attackVisual.localPosition = new Vector3(
                Mathf.Abs(attackVisualLocalPosition.x) * attackDirection,
                attackVisualLocalPosition.y,
                0f);
            attackVisual.localScale = new Vector3(
                Mathf.Abs(attackVisualLocalScale.x) * scaleMultiplier,
                attackVisualLocalScale.y * scaleMultiplier,
                1f);

            if (attackVisualRenderer != null)
            {
                attackVisualRenderer.color = color;
            }

            attackVisual.gameObject.SetActive(true);
        }

        private void HideAttackVisual()
        {
            if (attackVisual != null)
            {
                attackVisual.gameObject.SetActive(false);
            }
        }

        private float GetAllowedHorizontalDistance(float direction, float distance)
        {
            float castDistance = distance + contactSeparationDistance;
            int hitCount = bodyCollider.Cast(
                Vector2.right * direction,
                CreateWorldFilter(),
                movementHits,
                castDistance);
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
                    float separation = IsTargetCollider(hit.collider)
                        ? contactSeparationDistance
                        : 0f;
                    allowedDistance = Mathf.Min(
                        allowedDistance,
                        Mathf.Max(0f, hit.distance - separation));
                }
            }

            return allowedDistance;
        }

        private bool IsTargetCollider(Collider2D collider)
        {
            return target != null && collider.transform.IsChildOf(target);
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
