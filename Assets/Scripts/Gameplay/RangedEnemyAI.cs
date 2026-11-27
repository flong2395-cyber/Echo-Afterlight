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
    public sealed class RangedEnemyAI : MonoBehaviour, IMagneticPullTarget, ITimePulseTarget
    {
        private enum VisualState
        {
            None,
            Idle1,
            Idle2,
            Walk,
            Attack
        }

        private const float LastKnownPositionArrivalDistance = 0.2f;
        private const float DisengageDuration = 0.6f;
        private const float LostSightGrace = 0.35f;
        private static readonly int Idle1State = Animator.StringToHash("Base Layer.Idle1");
        private static readonly int Idle2State = Animator.StringToHash("Base Layer.Idle2");
        private static readonly int WalkState = Animator.StringToHash("Base Layer.Walk");
        private static readonly int AttackState = Animator.StringToHash("Base Layer.Attack");

        [Header("Target")]
        [SerializeField] private Transform target;

        [Header("Movement")]
        [SerializeField] private float patrolSpeed = 1f;
        [SerializeField] private float patrolDistance = 2f;
        [SerializeField] private float patrolWaitTime = 0.45f;
        [SerializeField] private float detectionRange = 7f;
        [SerializeField] private float loseTargetRange = 9f;
        [SerializeField] private float preferredDistance = 4f;
        [SerializeField] private float tooCloseDistance = 2.5f;
        [SerializeField] private float moveSpeed = 1.75f;
        [SerializeField] private float turnDelay = 0.1f;
        [SerializeField] private float detectionReactionTime = 0.22f;
        [SerializeField] private float alertMemoryTime = 0.75f;
        [SerializeField] private float searchPauseTime = 0.4f;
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
        [SerializeField] private Transform telegraphVisual;
        [SerializeField] private EnemyProjectile projectileTemplate;
        [SerializeField] private float attackCooldown = 1.5f;
        [SerializeField] private float telegraphTime = 0.4f;
        [SerializeField] private float projectileSpawnOffset = 0.35f;
        [SerializeField] private float hitRecoveryTime = 0.12f;

        [Header("Projectile Burst")]
        [SerializeField, Min(1)] private int projectilesPerBurst = 1;
        [SerializeField, Min(0f)] private float burstShotInterval = 0.35f;
        [SerializeField, Min(0f)] private float burstCooldown = 3f;
        [SerializeField] private bool synchronizeBurstAnimationToShots;
        [SerializeField, Min(0f)] private float burstProjectileAnimationTime = 0.5f;

        [Header("Patrol Idle")]
        [SerializeField] private bool enablePatrolIdle;
        [SerializeField, Min(0f)] private float patrolIdleIntervalMin = 4f;
        [SerializeField, Min(0f)] private float patrolIdleIntervalMax = 8f;
        [SerializeField, Min(0f)] private float patrolIdleDurationMin = 2f;
        [SerializeField, Min(0f)] private float patrolIdleDurationMax = 4f;
        [SerializeField, Range(0f, 1f)] private float patrolIdle2Chance = 0.35f;
        [SerializeField] private bool enablePatrolIdleSequence;
        [SerializeField, Range(0f, 1f)] private float patrolIdleSequenceAChance = 0.35f;
        [SerializeField, Min(0f)] private float patrolResumeAccelerationDuration;

        [Header("Visual Animation")]
        [SerializeField] private Animator visualAnimator;
        [SerializeField] private SpriteRenderer visualRenderer;
        [SerializeField, Min(0f)] private float patrolAnimationTransitionDuration = 0.08f;
        [SerializeField, Min(0f)] private float combatAnimationTransitionDuration = 0.08f;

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
        private Vector2 initialPosition;
        private float patrolDirection = 1f;
        private float patrolWaitEndsAt = float.NegativeInfinity;
        private float facingDirection = 1f;
        private float lastMoveDirection;
        private float pendingTurnDirection;
        private float turnDelayEndsAt = float.NegativeInfinity;
        private float detectionReactionEndsAt = float.NegativeInfinity;
        private float alertMemoryEndsAt = float.NegativeInfinity;
        private float searchPauseEndsAt = float.NegativeInfinity;
        private float searchPauseStartedAt = float.NegativeInfinity;
        private float searchInitialFacingDirection = 1f;
        [SerializeField] private float hearingReactionTime = 0.15f;
        private float hearingReactionEndsAt = float.NegativeInfinity;
        private bool hasCurrentLineOfSight;
        private float shotDirection = 1f;
        private float telegraphEndTime;
        private float nextAttackTime;
        private float nextBurstShotTime = float.PositiveInfinity;
        private float burstAnimationStartedAt = float.NegativeInfinity;
        private float nextBurstAnimationRestartTime = float.PositiveInfinity;
        private float burstAnimationFinishTime = float.PositiveInfinity;
        private int burstShotsFired;
        private bool isBurstActive;
        private float hitRecoveryEndsAt = float.NegativeInfinity;
        private float disengageEndsAt = float.NegativeInfinity;
        private float lostSightStartedAt = float.NegativeInfinity;
        private bool isTelegraphing;
        private bool hitRecoveryPending;
        private bool isWaitingToTurn;
        private bool isReactingToDetection;
        private bool isAlerted;
        private bool isSearchingLastKnownPosition;
        private bool isHearingReaction;
        private bool isInvestigatingNoise;
        private NoisePriority currentNoisePriority;
        private float noisePriorityMemoryEndsAt = float.NegativeInfinity;
        private float hearingRetargetAllowedAt = float.NegativeInfinity;
        private bool isWaitingAtPatrolEnd;
        private bool isPatrolIdling;
        private float patrolIdleEndsAt = float.NegativeInfinity;
        private float patrolActiveElapsed;
        private float patrolIdleInterval;
        private bool useSecondaryPatrolIdle;
        private bool usePatrolIdleSequenceA;
        private int patrolIdleSequenceCycle;
        private bool isWaitingForPatrolIdleCycleStart;
        private bool isResumingPatrolFromIdle;
        private float patrolResumeAccelerationElapsed;
        private bool movedThisFixedStep;
        private VisualState currentVisualState;
        private Vector2 lastKnownPlayerPosition;
        private bool hasLastKnownPlayerPosition;
        private bool isDead;
        private Coroutine respawnRoutine;
        private bool isVisuallyAlerted;
        private bool isDisengaging;
        private float suspicion;
        private bool hasDebugNoise;
        private Vector2 debugNoisePosition;
        private float debugNoiseRadius;
        private NoisePriority debugNoisePriority;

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

                if (!isAlerted)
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
            initialPosition = body.position;
            ResetPatrolIdleCycle();

            if (target == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                {
                    target = player.transform;
                }
            }

            HideTelegraph();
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
            CancelAttackSequence();
            CancelPatrolIdle(true);
            SetTimePulseScale(1f);
        }

        private void Update()
        {
            Time.Refresh();
        }

        private void LateUpdate()
        {
            UpdateVisualPresentation();
        }

        private void FixedUpdate()
        {
            Time.Refresh();
            movedThisFixedStep = false;
            if (isDead)
            {
                return;
            }

            bool canSeePlayer = CanSeePlayer();
            if ((isAlerted || isVisuallyAlerted)
                && target != null
                && Vector2.Distance(body.position, target.position) > loseTargetRange)
            {
                ExitCombat();
            }

            if (isDisengaging)
            {
                if (canSeePlayer)
                {
                    ReengageCombat(target.position.x - body.position.x);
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
                CancelAttackSequence();
                CancelPatrolIdle(true);
                return;
            }

            if (damageable.IsStaggered)
            {
                CancelDetectionReaction();
                CancelPatrolWait();
                CancelSearchPause();
                CancelTurnDelay();
                CancelAttackSequence();
                CancelPatrolIdle(true);
                return;
            }

            bool isHitRecovering = UpdateHitRecovery();

            if (target == null)
            {
                if (isVisuallyAlerted)
                {
                    return;
                }

                if (isAlerted
                    || isReactingToDetection
                    || isTelegraphing
                    || isSearchingLastKnownPosition)
                {
                    ExitCombat();
                }

                if (isDisengaging)
                {
                    UpdateDisengage();
                }
                else
                {
                    UpdatePatrol();
                }

                return;
            }

            float actualTargetDeltaX = target.position.x - body.position.x;
            float actualHorizontalDistance = Mathf.Abs(actualTargetDeltaX);
            bool hasLineOfSight = canSeePlayer;

            hasCurrentLineOfSight = hasLineOfSight;
            UpdateSuspicion(hasLineOfSight);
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

            Vector2 targetPosition = GetTargetReferencePosition();
            float targetDeltaX = targetPosition.x - body.position.x;
            float horizontalDistance = Mathf.Abs(targetDeltaX);

            if (isHearingReaction)
            {
                if (Time.unscaledTime < hearingReactionEndsAt)
                {
                    return;
                }

                isHearingReaction = false;
                hearingReactionEndsAt = float.NegativeInfinity;
                return;
            }

            if (isVisuallyAlerted && !hasLineOfSight)
            {
                CancelTelegraph();
                float memoryDirection = Mathf.Sign(targetDeltaX);
                if (!Mathf.Approximately(memoryDirection, 0f)
                    && CanMoveInDirection(memoryDirection)
                    && CanMove(memoryDirection))
                {
                    MoveHorizontally(memoryDirection, moveSpeed * Time.fixedDeltaTime);
                }

                return;
            }

            if (isInvestigatingNoise && !hasLineOfSight)
            {
                if (isSearchingLastKnownPosition)
                {
                    UpdateSearchLookAround();
                    if (Time.unscaledTime >= searchPauseEndsAt)
                    {
                        FinishSearchPause();
                    }

                    return;
                }

                float noiseDirection = Mathf.Sign(targetDeltaX);
                if (horizontalDistance <= LastKnownPositionArrivalDistance
                    || (!Mathf.Approximately(noiseDirection, 0f)
                        && !CanMove(noiseDirection)))
                {
                    StartSearchPause();
                    return;
                }

                if (!Mathf.Approximately(noiseDirection, 0f)
                    && CanMoveInDirection(noiseDirection))
                {
                    MoveHorizontally(noiseDirection, moveSpeed * Time.fixedDeltaTime);
                }

                return;
            }

            if (!isAlerted
                && !isReactingToDetection
                && (!IsWithinInitialDetectionRange(actualTargetDeltaX, actualHorizontalDistance)
                    || !hasLineOfSight))
            {
                if (suspicion > 0f)
                {
                    CancelTurnDelay();
                    CancelTelegraph();
                    UpdatePatrol();
                    return;
                }

                ClearAlertState();
                CancelTurnDelay();
                CancelTelegraph();
                UpdatePatrol();
                return;
            }

            if (!isAlerted && actualHorizontalDistance > detectionRange)
            {
                ClearAlertState();
                CancelTurnDelay();
                CancelTelegraph();
                UpdatePatrol();
                return;
            }

            CancelAlertMemory();

            if (isReactingToDetection)
            {
                if (Time.unscaledTime < detectionReactionEndsAt)
                {
                    return;
                }

                FinishDetectionReaction(targetDeltaX);
            }

            if (isHitRecovering)
            {
                return;
            }

            if (!isAlerted)
            {
                CancelPatrolWait();
                StartDetectionReaction();
                return;
            }

            if (isTelegraphing)
            {
                if (!hasLineOfSight)
                {
                    CancelTelegraph();
                    return;
                }

                if (Time.time >= telegraphEndTime)
                {
                    BeginBurst();
                }

                return;
            }

            if (isBurstActive)
            {
                UpdateBurst();
                return;
            }

            float directionToTarget = Mathf.Sign(targetDeltaX);
            if (!Mathf.Approximately(directionToTarget, 0f))
            {
                facingDirection = directionToTarget;
            }

            if (hasLineOfSight && Time.time >= nextAttackTime)
            {
                StartTelegraph();
                return;
            }

            float moveDirection = !hasLineOfSight && hasLastKnownPlayerPosition
                ? directionToTarget
                : GetMoveDirection(horizontalDistance, directionToTarget);
            if (!Mathf.Approximately(moveDirection, 0f)
                && CanMoveInDirection(moveDirection)
                && CanMove(moveDirection))
            {
                MoveHorizontally(moveDirection, moveSpeed * Time.fixedDeltaTime);
            }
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

        private float GetMoveDirection(float horizontalDistance, float directionToTarget)
        {
            if (horizontalDistance > preferredDistance)
            {
                return directionToTarget;
            }

            if (horizontalDistance < tooCloseDistance)
            {
                return -directionToTarget;
            }

            return 0f;
        }

        private bool IsWithinInitialDetectionRange(float targetDeltaX, float horizontalDistance)
        {
            float multiplier = targetDeltaX * facingDirection >= 0f
                ? frontDetectionMultiplier
                : rearDetectionMultiplier;
            return horizontalDistance <= detectionRange * multiplier;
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

        private void StartTelegraph()
        {
            if (!CanSeePlayer())
            {
                return;
            }

            CancelTurnDelay();
            shotDirection = facingDirection;
            isTelegraphing = true;
            telegraphEndTime = Time.time + telegraphTime;

            if (synchronizeBurstAnimationToShots)
            {
                StartSynchronizedBurstAnimationCycle();
            }

            if (telegraphVisual == null)
            {
                return;
            }

            telegraphVisual.localPosition = new Vector3(
                Mathf.Abs(telegraphVisual.localPosition.x) * shotDirection,
                telegraphVisual.localPosition.y,
                0f);
            telegraphVisual.gameObject.SetActive(true);
        }

        private void BeginBurst()
        {
            if (!CanSeePlayer())
            {
                CancelAttackSequence();
                return;
            }

            isTelegraphing = false;
            isBurstActive = true;
            burstShotsFired = 0;
            if (synchronizeBurstAnimationToShots)
            {
                if (Time.time >= nextBurstAnimationRestartTime)
                {
                    StartSynchronizedBurstAnimationCycle();
                }

                return;
            }

            nextBurstShotTime = Time.time;
            FireNextBurstProjectile();
        }

        private void UpdateBurst()
        {
            if (!CanSeePlayer())
            {
                CancelAttackSequence(true);
                return;
            }

            if (synchronizeBurstAnimationToShots)
            {
                int requiredShots = Mathf.Max(1, projectilesPerBurst);
                if (burstShotsFired >= requiredShots)
                {
                    if (Time.time >= burstAnimationFinishTime)
                    {
                        FinishBurst();
                    }

                    return;
                }

                if (Time.time >= nextBurstAnimationRestartTime)
                {
                    StartSynchronizedBurstAnimationCycle();
                }
            }

            if (Time.time >= nextBurstShotTime)
            {
                FireNextBurstProjectile();
            }
        }

        private void FireNextBurstProjectile()
        {
            if (!CanSeePlayer())
            {
                CancelAttackSequence(true);
                return;
            }

            float targetDirection = Mathf.Sign(target.position.x - body.position.x);
            if (!Mathf.Approximately(targetDirection, 0f))
            {
                facingDirection = targetDirection;
                shotDirection = targetDirection;
            }

            if (projectileTemplate != null)
            {
                Bounds bounds = bodyCollider.bounds;
                Vector2 spawnPosition = new Vector2(
                    bounds.center.x + shotDirection * (bounds.extents.x + projectileSpawnOffset),
                    bounds.center.y);
                EnemyProjectile projectile = Instantiate(
                    projectileTemplate,
                    spawnPosition,
                    Quaternion.identity);
                projectile.Initialize(shotDirection);
                projectile.gameObject.SetActive(true);
            }

            burstShotsFired++;
            if (burstShotsFired >= Mathf.Max(1, projectilesPerBurst))
            {
                if (synchronizeBurstAnimationToShots)
                {
                    nextBurstShotTime = float.PositiveInfinity;
                    nextBurstAnimationRestartTime = float.PositiveInfinity;
                    burstAnimationFinishTime = burstAnimationStartedAt
                        + GetSynchronizedBurstCycleDuration();
                    return;
                }

                FinishBurst();
                return;
            }

            nextBurstShotTime = synchronizeBurstAnimationToShots
                ? float.PositiveInfinity
                : Time.time + burstShotInterval;
        }

        private void StartSynchronizedBurstAnimationCycle()
        {
            burstAnimationStartedAt = Time.time;
            nextBurstShotTime = burstAnimationStartedAt + burstProjectileAnimationTime;
            nextBurstAnimationRestartTime = burstAnimationStartedAt
                + GetSynchronizedBurstCycleDuration();
            burstAnimationFinishTime = float.PositiveInfinity;
            RestartAttackVisual();
        }

        private float GetSynchronizedBurstCycleDuration()
        {
            return Mathf.Max(burstShotInterval, burstProjectileAnimationTime);
        }

        private void FinishBurst()
        {
            isBurstActive = false;
            burstShotsFired = 0;
            nextBurstShotTime = float.PositiveInfinity;
            burstAnimationStartedAt = float.NegativeInfinity;
            nextBurstAnimationRestartTime = float.PositiveInfinity;
            burstAnimationFinishTime = float.PositiveInfinity;
            HideTelegraph();
            nextAttackTime = Time.time + GetAttackCooldown();
        }

        private float GetAttackCooldown()
        {
            return projectilesPerBurst > 1 ? burstCooldown : attackCooldown;
        }

        private void CancelTelegraph()
        {
            CancelAttackSequence();
        }

        private void CancelAttackSequence(bool applyBurstCooldown = false)
        {
            bool wasBursting = isBurstActive;
            isTelegraphing = false;
            isBurstActive = false;
            burstShotsFired = 0;
            nextBurstShotTime = float.PositiveInfinity;
            burstAnimationStartedAt = float.NegativeInfinity;
            nextBurstAnimationRestartTime = float.PositiveInfinity;
            burstAnimationFinishTime = float.PositiveInfinity;
            HideTelegraph();

            if (applyBurstCooldown && wasBursting)
            {
                nextAttackTime = Time.time + GetAttackCooldown();
            }
        }

        private void StartDetectionReaction()
        {
            if (isReactingToDetection)
            {
                return;
            }

            CancelTurnDelay();
            CancelPatrolIdle(true);
            CancelAlertMemory();
            detectionReactionEndsAt = Time.unscaledTime + detectionReactionTime;
            isReactingToDetection = true;
        }

        private void FinishDetectionReaction(float targetDeltaX)
        {
            if (!CanSeePlayer())
            {
                CancelDetectionReaction();
                return;
            }

            isReactingToDetection = false;
            detectionReactionEndsAt = float.NegativeInfinity;
            isVisuallyAlerted = true;
            ClearSuspicion();
            isAlerted = true;
            CancelAlertMemory();
            ResetLostSight();

            float directionToTarget = Mathf.Sign(targetDeltaX);
            if (!Mathf.Approximately(directionToTarget, 0f))
            {
                facingDirection = directionToTarget;
                float moveDirection = GetMoveDirection(
                    Mathf.Abs(targetDeltaX),
                    directionToTarget);
                if (!Mathf.Approximately(moveDirection, 0f))
                {
                    lastMoveDirection = moveDirection;
                }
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
        }

        private void CancelAlertMemory()
        {
            alertMemoryEndsAt = float.NegativeInfinity;
        }

        private void StartSearchPause()
        {
            if (isSearchingLastKnownPosition)
            {
                return;
            }

            CancelTurnDelay();
            CancelTelegraph();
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
            CancelPatrolIdle(true);
            CancelTurnDelay();
            CancelTelegraph();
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
            bool withinDetectionRange = IsWithinInitialDetectionRange(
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

        private void FinishSearchPause()
        {
            ExitCombat();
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
            Gizmos.color = new Color(1f, 0.45f, 0.1f, 1f);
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

        private void ClearAlertState()
        {
            CancelDisengage();
            CancelHitRecovery();
            CancelDetectionReaction();
            CancelAlertMemory();
            CancelSearchPause();
            CancelHearingInvestigation();
            ClearLastKnownPlayerPosition();
            CancelTurnDelay();
            CancelTelegraph();
            lastMoveDirection = 0f;
            hasCurrentLineOfSight = false;
            isAlerted = false;
            isVisuallyAlerted = false;
            ClearSuspicion();
            ResetLostSight();
        }

        private void ExitCombat()
        {
            ClearAlertState();
            CancelPatrolWait();
            isDisengaging = true;
            disengageEndsAt = Time.unscaledTime + DisengageDuration;

            float directionToPatrol = initialPosition.x - body.position.x;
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
            float directionToPatrol = initialPosition.x - body.position.x;
            bool isOutsidePatrol = Mathf.Abs(directionToPatrol) > patrolDistance;
            float returnDirection = isOutsidePatrol
                ? Mathf.Sign(directionToPatrol)
                : patrolDirection;
            patrolDirection = returnDirection;
            facingDirection = returnDirection;

            if (CanMoveInDirection(returnDirection) && CanMove(returnDirection))
            {
                float returnSpeed = Mathf.Lerp(moveSpeed, patrolSpeed, 0.5f);
                MoveHorizontally(returnDirection, returnSpeed * Time.fixedDeltaTime);
            }

            if (Time.unscaledTime >= disengageEndsAt)
            {
                CancelDisengage();
            }
        }

        private void ReengageCombat(float targetDeltaX)
        {
            CancelDisengage();
            isVisuallyAlerted = true;
            isAlerted = true;
            hasCurrentLineOfSight = true;
            UpdateLastKnownPlayerPosition();
            ResetLostSight();

            if (!Mathf.Approximately(targetDeltaX, 0f))
            {
                facingDirection = Mathf.Sign(targetDeltaX);
                lastMoveDirection = GetMoveDirection(
                    Mathf.Abs(targetDeltaX),
                    facingDirection);
            }
        }

        private void CancelDisengage()
        {
            isDisengaging = false;
            disengageEndsAt = float.NegativeInfinity;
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

        private bool UpdateLostSight(bool canSeePlayer)
        {
            if (!isVisuallyAlerted)
            {
                ResetLostSight();
                return false;
            }

            if (canSeePlayer)
            {
                ResetLostSight();
                return false;
            }

            CancelTelegraph();
            if (!IsLosingSight())
            {
                lostSightStartedAt = Time.unscaledTime;
            }

            if (Time.unscaledTime - lostSightStartedAt < LostSightGrace)
            {
                return false;
            }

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

        private void UpdatePatrol()
        {
            if (isPatrolIdling)
            {
                StopPatrolHorizontalMotion();
                if (enablePatrolIdleSequence)
                {
                    if (!UpdatePatrolIdleSequence())
                    {
                        return;
                    }
                }
                else
                {
                    if (Time.unscaledTime < patrolIdleEndsAt)
                    {
                        return;
                    }

                    FinishPatrolIdle();
                }
            }

            if (isWaitingAtPatrolEnd)
            {
                if (Time.unscaledTime < patrolWaitEndsAt)
                {
                    return;
                }

                FinishPatrolWait();
            }

            if (enablePatrolIdle && patrolActiveElapsed >= patrolIdleInterval)
            {
                StartPatrolIdle();
                return;
            }

            float minimumX = initialPosition.x - patrolDistance;
            float maximumX = initialPosition.x + patrolDistance;
            bool reachedLimit = patrolDirection > 0f
                ? body.position.x >= maximumX
                : body.position.x <= minimumX;

            if (reachedLimit || !CanMove(patrolDirection))
            {
                StartPatrolWait();
                return;
            }

            facingDirection = patrolDirection;
            if (!CanMoveInDirection(patrolDirection))
            {
                return;
            }

            float currentPatrolSpeed = GetCurrentPatrolSpeed();
            MoveHorizontally(patrolDirection, currentPatrolSpeed * Time.fixedDeltaTime);
            if (enablePatrolIdle)
            {
                patrolActiveElapsed += Time.fixedDeltaTime;
            }
        }

        private void StartPatrolIdle()
        {
            if (!enablePatrolIdle || isPatrolIdling)
            {
                return;
            }

            CancelTurnDelay();
            CancelPatrolResumeAcceleration();
            StopPatrolHorizontalMotion();
            isPatrolIdling = true;
            if (enablePatrolIdleSequence)
            {
                usePatrolIdleSequenceA = Random.value < patrolIdleSequenceAChance;
                patrolIdleSequenceCycle = 0;
                StartPatrolIdleSequenceCycle();
                return;
            }

            patrolIdleEndsAt = Time.unscaledTime + Random.Range(
                patrolIdleDurationMin,
                patrolIdleDurationMax);
            useSecondaryPatrolIdle = Random.value < patrolIdle2Chance;
        }

        private bool UpdatePatrolIdleSequence()
        {
            if (visualAnimator == null || !visualAnimator.isActiveAndEnabled)
            {
                FinishPatrolIdle();
                return true;
            }

            if (visualAnimator.IsInTransition(0))
            {
                return false;
            }

            VisualState expectedState = GetPatrolIdleSequenceState();
            AnimatorStateInfo stateInfo = visualAnimator.GetCurrentAnimatorStateInfo(0);
            if (stateInfo.fullPathHash != GetVisualStateHash(expectedState))
            {
                return false;
            }

            if (isWaitingForPatrolIdleCycleStart)
            {
                if (stateInfo.normalizedTime >= 1f)
                {
                    return false;
                }

                isWaitingForPatrolIdleCycleStart = false;
            }

            // One normalized unit is exactly one clip cycle and already accounts
            // for the clip length plus Animator/state playback speed.
            if (stateInfo.normalizedTime < 1f)
            {
                return false;
            }

            patrolIdleSequenceCycle++;
            if (patrolIdleSequenceCycle >= 3)
            {
                FinishPatrolIdle();
                return true;
            }

            StartPatrolIdleSequenceCycle();
            return false;
        }

        private void StartPatrolIdleSequenceCycle()
        {
            VisualState state = GetPatrolIdleSequenceState();
            useSecondaryPatrolIdle = state == VisualState.Idle2;
            isWaitingForPatrolIdleCycleStart = true;

            int stateHash = GetVisualStateHash(state);
            if (currentVisualState == state)
            {
                visualAnimator.Play(stateHash, 0, 0f);
            }
            else
            {
                visualAnimator.CrossFadeInFixedTime(
                    stateHash,
                    patrolAnimationTransitionDuration,
                    0,
                    0f);
            }

            currentVisualState = state;
        }

        private VisualState GetPatrolIdleSequenceState()
        {
            return patrolIdleSequenceCycle == 2 && usePatrolIdleSequenceA
                ? VisualState.Idle2
                : VisualState.Idle1;
        }

        private void FinishPatrolIdle()
        {
            isPatrolIdling = false;
            patrolIdleEndsAt = float.NegativeInfinity;
            useSecondaryPatrolIdle = false;
            ResetPatrolIdleSequenceState();
            ResetPatrolIdleCycle();
            StartPatrolResumeAcceleration();
        }

        private void CancelPatrolIdle(bool restartCycle)
        {
            bool wasPatrolIdling = isPatrolIdling;
            isPatrolIdling = false;
            patrolIdleEndsAt = float.NegativeInfinity;
            useSecondaryPatrolIdle = false;
            ResetPatrolIdleSequenceState();
            CancelPatrolResumeAcceleration();
            if (restartCycle && wasPatrolIdling)
            {
                ResetPatrolIdleCycle();
            }
        }

        private void ResetPatrolIdleSequenceState()
        {
            usePatrolIdleSequenceA = false;
            patrolIdleSequenceCycle = 0;
            isWaitingForPatrolIdleCycleStart = false;
        }

        private void ResetPatrolIdleCycle()
        {
            patrolActiveElapsed = 0f;
            patrolIdleInterval = Random.Range(
                patrolIdleIntervalMin,
                patrolIdleIntervalMax);
        }

        private void StartPatrolWait()
        {
            if (isWaitingAtPatrolEnd)
            {
                return;
            }

            CancelTurnDelay();
            CancelPatrolResumeAcceleration();
            patrolWaitEndsAt = Time.unscaledTime + patrolWaitTime;
            isWaitingAtPatrolEnd = true;
        }

        private float GetCurrentPatrolSpeed()
        {
            if (!isResumingPatrolFromIdle || patrolResumeAccelerationDuration <= 0f)
            {
                return patrolSpeed;
            }

            patrolResumeAccelerationElapsed += Time.fixedDeltaTime;
            float accelerationProgress = Mathf.Clamp01(
                patrolResumeAccelerationElapsed / patrolResumeAccelerationDuration);
            if (accelerationProgress >= 1f)
            {
                CancelPatrolResumeAcceleration();
            }

            return patrolSpeed * accelerationProgress;
        }

        private void StartPatrolResumeAcceleration()
        {
            isResumingPatrolFromIdle = patrolResumeAccelerationDuration > 0f;
            patrolResumeAccelerationElapsed = 0f;
        }

        private void CancelPatrolResumeAcceleration()
        {
            isResumingPatrolFromIdle = false;
            patrolResumeAccelerationElapsed = 0f;
        }

        private void StopPatrolHorizontalMotion()
        {
            Vector2 currentVelocity = body.linearVelocity;
            if (!Mathf.Approximately(currentVelocity.x, 0f))
            {
                body.linearVelocity = new Vector2(0f, currentVelocity.y);
            }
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

        private void HideTelegraph()
        {
            if (telegraphVisual != null)
            {
                telegraphVisual.gameObject.SetActive(false);
            }
        }

        private bool CanMove(float direction)
        {
            return !IsWallAhead(direction) && HasGroundAhead(direction);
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

        private void UpdateVisualPresentation()
        {
            if (visualRenderer != null && !Mathf.Approximately(facingDirection, 0f))
            {
                visualRenderer.flipX = facingDirection < 0f;
            }

            if (visualAnimator == null || !visualAnimator.isActiveAndEnabled)
            {
                return;
            }

            VisualState requestedState;
            if (isTelegraphing || isBurstActive)
            {
                requestedState = VisualState.Attack;
            }
            else if (isPatrolIdling)
            {
                requestedState = useSecondaryPatrolIdle
                    ? VisualState.Idle2
                    : VisualState.Idle1;
            }
            else if (movedThisFixedStep)
            {
                requestedState = VisualState.Walk;
            }
            else
            {
                requestedState = VisualState.Idle1;
            }

            if (requestedState == currentVisualState)
            {
                return;
            }

            float transitionDuration = requestedState == VisualState.Attack
                || currentVisualState == VisualState.Attack
                ? combatAnimationTransitionDuration
                : patrolAnimationTransitionDuration;
            currentVisualState = requestedState;
            visualAnimator.CrossFadeInFixedTime(
                GetVisualStateHash(requestedState),
                transitionDuration);
        }

        private void RestartAttackVisual()
        {
            if (visualAnimator == null || !visualAnimator.isActiveAndEnabled)
            {
                return;
            }

            bool wasAlreadyAttacking = currentVisualState == VisualState.Attack;
            currentVisualState = VisualState.Attack;
            if (wasAlreadyAttacking)
            {
                visualAnimator.Play(AttackState, 0, 0f);
                return;
            }

            visualAnimator.CrossFadeInFixedTime(
                AttackState,
                combatAnimationTransitionDuration,
                0,
                0f);
        }

        private static int GetVisualStateHash(VisualState state)
        {
            switch (state)
            {
                case VisualState.Idle2:
                    return Idle2State;
                case VisualState.Walk:
                    return WalkState;
                case VisualState.Attack:
                    return AttackState;
                default:
                    return Idle1State;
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

            CancelPatrolIdle(true);

            if (damageInfo.StaggerDuration > 0f)
            {
                CancelHitRecovery();
                CancelAttackSequence(true);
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
            isAlerted = true;
            ResetLostSight();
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
            ClearAlertState();
            CancelPatrolWait();
            CancelTurnDelay();
            CancelAttackSequence();
            CancelPatrolIdle(true);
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
            patrolDirection = 1f;
            CancelPatrolWait();
            facingDirection = 1f;
            lastMoveDirection = 0f;
            ClearAlertState();
            shotDirection = 1f;
            nextAttackTime = Time.time + attackCooldown;
            ResetPatrolIdleCycle();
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

        private void OnValidate()
        {
            projectilesPerBurst = Mathf.Max(1, projectilesPerBurst);
            burstShotInterval = Mathf.Max(0f, burstShotInterval);
            burstCooldown = Mathf.Max(0f, burstCooldown);
            burstProjectileAnimationTime = Mathf.Clamp(
                burstProjectileAnimationTime,
                0f,
                burstShotInterval);
            patrolIdleIntervalMin = Mathf.Max(0f, patrolIdleIntervalMin);
            patrolIdleIntervalMax = Mathf.Max(patrolIdleIntervalMin, patrolIdleIntervalMax);
            patrolIdleDurationMin = Mathf.Max(0f, patrolIdleDurationMin);
            patrolIdleDurationMax = Mathf.Max(patrolIdleDurationMin, patrolIdleDurationMax);
            patrolIdle2Chance = Mathf.Clamp01(patrolIdle2Chance);
            patrolIdleSequenceAChance = Mathf.Clamp01(patrolIdleSequenceAChance);
            patrolResumeAccelerationDuration = Mathf.Max(0f, patrolResumeAccelerationDuration);
            patrolAnimationTransitionDuration = Mathf.Max(0f, patrolAnimationTransitionDuration);
            combatAnimationTransitionDuration = Mathf.Max(0f, combatAnimationTransitionDuration);
        }
    }
}
