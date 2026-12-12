using System.Collections;
using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(DamageableDummy))]
    public sealed class BasicEnemyMeleeAI : MonoBehaviour, IMagneticPullTarget, ITimePulseTarget
    {
        public enum MeleeState
        {
            Idle,
            Patrol,
            Chase,
            Attack,
            Recovery,
            Return,
            Hurt,
            Death
        }

        [Header("Patrol Settings")]
        [SerializeField, Min(0f)] private float patrolSpeed = 1.5f;
        [SerializeField, Min(0.1f)] private float patrolDistance = 2.5f;
        [SerializeField, Min(0f)] private float idleDurationMin = 2f;
        [SerializeField, Min(0f)] private float idleDurationMax = 4f;
        [SerializeField, Min(0f)] private float patrolDurationMin = 3f;
        [SerializeField, Min(0f)] private float patrolDurationMax = 6f;
        [SerializeField, Min(0.01f)] private float wallCheckDistance = 0.08f;
        [SerializeField, Min(0f)] private float edgeLookAhead = 0.12f;
        [SerializeField, Min(0.01f)] private float groundCheckDistance = 0.2f;

        [Header("Detection Settings")]
        [SerializeField, Min(0f)] private float detectionRange = 5f;
        [SerializeField, Min(0f)] private float loseTargetRange = 7f;
        [SerializeField, Min(0f)] private float lineOfSightGrace = 0.35f;
        [SerializeField] private LayerMask obstacleMask = ~0;

        [Header("Chase Settings")]
        [SerializeField, Min(0f)] private float chaseSpeed = 3.5f;
        [SerializeField, Min(0f)] private float returnSpeed = 1.5f;
        [SerializeField, Min(0f)] private float blockedReturnDelay = 0.6f;

        [Header("Optional tactical attack check")]
        [SerializeField] private bool requireVisibleTargetToStartAttack = false;

        [Header("Optional encounter coordination")]
        [SerializeField] private bool useAttackSlots = false;
        [SerializeField] private EnemyCombatCoordinator combatCoordinator;

        [Header("Combat Settings")]
        [SerializeField, Min(0f)] private float attackRange = 1.1f;
        [SerializeField, Min(0f)] private float attackCooldown = 1.5f;
        [SerializeField, Min(0)] private int attackDamage = 1;
        [SerializeField, Min(0f)] private float attackWindup = 0.25f;
        [SerializeField, Min(0.01f)] private float attackActiveDuration = 0.08333334f;
        [SerializeField, Min(0.01f)] private float attackDuration = 0.4166667f;
        [SerializeField, Min(0f)] private float hurtDuration = 0.2f;
        [SerializeField, Min(0f)] private float deathDelay = 0.35f;
        [SerializeField, Min(0f)] private float respawnDelay = 2f;
        [SerializeField] private MeleeWeaponHitbox weaponHitbox;
        [SerializeField] private Transform weaponHitboxTransform;

        [Header("Animation Settings")]
        [SerializeField] private Animator animator;
        [SerializeField] private SpriteRenderer visualRenderer;
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private bool spriteFacesRightByDefault = true;
        [SerializeField] private string idleState = "Idle";
        [SerializeField] private string walkState = "Walk";
        [SerializeField] private string runState = "Run";
        [SerializeField] private string attackState = "Attack";
        [SerializeField] private string recoveryState = "Recovery";
        [SerializeField] private string hurtState = "Hurt";
        [SerializeField] private string deathState = "Death";

        [Header("Optional Special Idle")]
        [SerializeField] private bool enableSpecialIdle;
        [SerializeField, Min(0f)] private float specialIdleDelay = 4f;
        [SerializeField, Min(0.01f)] private float specialIdleDuration = 7.8f;
        [SerializeField] private string specialIdleState = "Idle2";

        private readonly EnemyLocalClock localClock = new EnemyLocalClock();
        private readonly RaycastHit2D[] castHits = new RaycastHit2D[12];
        private Rigidbody2D body;
        private Collider2D bodyCollider;
        private DamageableDummy damageable;
        private Transform target;
        private PlayerHealth targetHealth;
        private MeleeState state;
        private Vector2 spawnPosition;
        private float patrolCenterX;
        private float stateEndsAt;
        private float lastSightTime;
        private float blockedSince = float.PositiveInfinity;
        private float initialWeaponOffsetX;
        private int facingDirection = -1;
        private int lastAnimationHash;
        private bool attackWindowOpened;
        private bool playingSpecialIdle;
        private bool specialIdlePlayedThisIdle;
        private float idleStartedAt;
        private float specialIdleEndsAt;
        private bool isDead;
        private Coroutine respawnRoutine;

        public MeleeState CurrentState => state;
        public bool IsSwordHitboxActive => weaponHitbox != null && weaponHitbox.IsArmed;
        public bool CanBeMagneticallyPulled => isActiveAndEnabled && !isDead && damageable != null && damageable.CanStartMagneticPull;
        public bool CanBeAffectedByTimePulse => isActiveAndEnabled && !isDead;
        public TimePulseTargetType TargetType => TimePulseTargetType.Enemy;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            damageable = GetComponent<DamageableDummy>();
            if (visualRoot == null && animator != null)
            {
                visualRoot = animator.gameObject;
            }

            if (weaponHitboxTransform == null && weaponHitbox != null)
            {
                weaponHitboxTransform = weaponHitbox.transform;
            }

            initialWeaponOffsetX = weaponHitboxTransform != null
                ? Mathf.Abs(weaponHitboxTransform.localPosition.x)
                : 0f;
            spawnPosition = body.position;
            patrolCenterX = body.position.x;
            localClock.Initialize();
            weaponHitbox?.Disarm();
            SetFacing(facingDirection);
        }

        private void OnEnable()
        {
            damageable.Died += HandleDeath;
            damageable.Damaged += HandleDamage;
            EnterIdle();
        }

        private void OnDisable()
        {
            combatCoordinator?.Release(this);
            if (damageable != null)
            {
                damageable.Died -= HandleDeath;
                damageable.Damaged -= HandleDamage;
                damageable.SetTimePulseScale(1f);
            }

            weaponHitbox?.Disarm();
            localClock.SetTimeScale(1f);
            if (animator != null)
            {
                animator.speed = 1f;
            }
        }

        private void Update()
        {
            localClock.Refresh();
            if (isDead)
            {
                return;
            }

            RefreshTarget();
            if ((state == MeleeState.Idle || state == MeleeState.Patrol || state == MeleeState.Return)
                && CanDetectTarget())
            {
                EnterState(MeleeState.Chase);
            }

            switch (state)
            {
                case MeleeState.Idle:
                    UpdateIdle();
                    break;
                case MeleeState.Patrol:
                    if (localClock.unscaledTime >= stateEndsAt) EnterIdle();
                    break;
                case MeleeState.Chase:
                    UpdateChaseDecision();
                    break;
                case MeleeState.Attack:
                    UpdateAttack();
                    break;
                case MeleeState.Recovery:
                    UpdateRecovery();
                    break;
                case MeleeState.Return:
                    UpdateReturnDecision();
                    break;
                case MeleeState.Hurt:
                    if (localClock.unscaledTime >= stateEndsAt) ResumeAfterInterruption();
                    break;
            }
        }

        private void FixedUpdate()
        {
            if (isDead || damageable == null || damageable.IsDead || damageable.IsInKnockback || damageable.IsStaggered)
            {
                return;
            }

            switch (state)
            {
                case MeleeState.Patrol:
                    UpdatePatrolMovement();
                    break;
                case MeleeState.Chase:
                    MoveTowardTarget(chaseSpeed, true);
                    break;
                case MeleeState.Return:
                    MoveTowardPatrolCenter();
                    break;
            }
        }

        public bool TryBeginMagneticPull(Transform source, Collider2D sourceCollider, float distance, float duration, float minimumSeparation)
        {
            if (!CanBeMagneticallyPulled)
            {
                return false;
            }

            CancelAttack();
            return damageable.TryBeginMagneticPull(source, sourceCollider, distance, duration, minimumSeparation);
        }

        public void SetTimePulseScale(float timeScale)
        {
            localClock.SetTimeScale(timeScale);
            damageable?.SetTimePulseScale(timeScale);
            if (animator != null)
            {
                animator.speed = Mathf.Max(0f, timeScale);
            }
        }

        public void AnimationEvent_OpenSwordHitbox()
        {
            if (state != MeleeState.Attack || attackWindowOpened)
            {
                return;
            }

            attackWindowOpened = true;
            weaponHitbox?.Arm(attackDamage, Vector2.right * facingDirection);
        }

        public void AnimationEvent_CloseSwordHitbox()
        {
            weaponHitbox?.Disarm();
        }

        public void AnimationEvent_CompleteSwordAttack()
        {
            if (state == MeleeState.Attack)
            {
                EnterRecovery();
            }
        }

        public void AnimationEvent_CompleteSpecialIdle()
        {
            if (state == MeleeState.Idle && playingSpecialIdle)
            {
                CompleteSpecialIdle();
            }
        }

        private void UpdateIdle()
        {
            if (playingSpecialIdle)
            {
                if (localClock.unscaledTime >= specialIdleEndsAt)
                {
                    CompleteSpecialIdle();
                }
                return;
            }

            if (enableSpecialIdle
                && !specialIdlePlayedThisIdle
                && localClock.unscaledTime - idleStartedAt >= specialIdleDelay)
            {
                playingSpecialIdle = true;
                specialIdlePlayedThisIdle = true;
                specialIdleEndsAt = localClock.unscaledTime + specialIdleDuration;
                PlayState(specialIdleState);
                return;
            }

            if (localClock.unscaledTime >= stateEndsAt)
            {
                EnterPatrol();
            }
        }

        private void CompleteSpecialIdle()
        {
            playingSpecialIdle = false;
            idleStartedAt = localClock.unscaledTime;
            stateEndsAt = localClock.unscaledTime + Random.Range(idleDurationMin, idleDurationMax);
            PlayState(idleState);
        }

        private void RefreshTarget()
        {
            if (target != null && target.gameObject.activeInHierarchy && targetHealth != null && !targetHealth.IsDead)
            {
                return;
            }

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            target = player != null ? player.transform : null;
            targetHealth = player != null ? player.GetComponentInParent<PlayerHealth>() : null;
        }

        private bool HasValidTarget()
        {
            return target != null && target.gameObject.activeInHierarchy && targetHealth != null && !targetHealth.IsDead;
        }

        private bool CanDetectTarget()
        {
            return HasValidTarget()
                && Vector2.Distance(body.position, target.position) <= detectionRange
                && HasLineOfSight();
        }

        private bool HasLineOfSight()
        {
            if (!HasValidTarget())
            {
                return false;
            }

            Vector2 origin = bodyCollider.bounds.center;
            Vector2 destination = target.position;
            Vector2 delta = destination - origin;
            float distance = delta.magnitude;
            if (distance <= Mathf.Epsilon)
            {
                return true;
            }

            int hitCount = Physics2D.RaycastNonAlloc(origin, delta / distance, castHits, distance, obstacleMask);
            for (int i = 0; i < hitCount; i++)
            {
                Collider2D hit = castHits[i].collider;
                if (hit == null || hit.isTrigger || hit.transform.IsChildOf(transform) || hit.transform.IsChildOf(target))
                {
                    continue;
                }

                return false;
            }

            return true;
        }

        private void UpdateChaseDecision()
        {
            if (!HasValidTarget() || Vector2.Distance(body.position, target.position) > loseTargetRange)
            {
                EnterState(MeleeState.Return);
                return;
            }

            bool targetVisible = HasLineOfSight();
            if (targetVisible)
            {
                lastSightTime = localClock.unscaledTime;
            }
            else if (localClock.unscaledTime - lastSightTime > lineOfSightGrace)
            {
                EnterState(MeleeState.Return);
                return;
            }

            if (Vector2.Distance(body.position, target.position) <= attackRange && (!requireVisibleTargetToStartAttack || targetVisible))
            {
                EnterAttack();
            }
        }

        private void UpdateAttack()
        {
            float elapsed = localClock.unscaledTime - (stateEndsAt - attackDuration);
            if (!attackWindowOpened && elapsed >= attackWindup)
            {
                AnimationEvent_OpenSwordHitbox();
            }

            if (attackWindowOpened && elapsed >= attackWindup + attackActiveDuration)
            {
                AnimationEvent_CloseSwordHitbox();
            }

            if (localClock.unscaledTime >= stateEndsAt)
            {
                AnimationEvent_CompleteSwordAttack();
            }
        }

        private void UpdateRecovery()
        {
            if (localClock.unscaledTime < stateEndsAt)
            {
                return;
            }

            if (!HasValidTarget() || Vector2.Distance(body.position, target.position) > loseTargetRange || !HasLineOfSight())
            {
                EnterState(MeleeState.Return);
            }
            else if (Vector2.Distance(body.position, target.position) <= attackRange)
            {
                EnterAttack();
            }
            else
            {
                EnterState(MeleeState.Chase);
            }
        }

        private void UpdateReturnDecision()
        {
            if (Mathf.Abs(body.position.x - patrolCenterX) <= 0.05f)
            {
                EnterIdle();
            }
        }

        private void UpdatePatrolMovement()
        {
            float distanceFromCenter = body.position.x - patrolCenterX;
            bool reachedBoundary = Mathf.Abs(distanceFromCenter) >= patrolDistance
                && Mathf.Sign(distanceFromCenter) == facingDirection;
            if (!reachedBoundary && !IsBlocked(facingDirection))
            {
                blockedSince = float.PositiveInfinity;
                MoveHorizontally(facingDirection, patrolSpeed * localClock.fixedDeltaTime);
                return;
            }

            int oppositeDirection = -facingDirection;
            if (!IsBlocked(oppositeDirection))
            {
                SetFacing(oppositeDirection);
                blockedSince = float.PositiveInfinity;
            }
            else if (float.IsPositiveInfinity(blockedSince))
            {
                // Stay in Patrol without oscillating if both sides are temporarily blocked.
                blockedSince = localClock.unscaledTime;
            }
        }

        private void MoveTowardTarget(float speed, bool abandonIfBlocked)
        {
            if (!HasValidTarget())
            {
                return;
            }

            float delta = target.position.x - body.position.x;
            int direction = delta >= 0f ? 1 : -1;
            SetFacing(direction);
            if (IsBlocked(direction))
            {
                if (float.IsPositiveInfinity(blockedSince)) blockedSince = localClock.unscaledTime;
                if (abandonIfBlocked && localClock.unscaledTime - blockedSince >= blockedReturnDelay)
                {
                    EnterState(MeleeState.Return);
                }
                return;
            }

            blockedSince = float.PositiveInfinity;
            MoveHorizontally(direction, speed * localClock.fixedDeltaTime);
        }

        private void MoveTowardPatrolCenter()
        {
            float delta = patrolCenterX - body.position.x;
            if (Mathf.Abs(delta) <= 0.05f)
            {
                return;
            }

            int direction = delta >= 0f ? 1 : -1;
            SetFacing(direction);
            if (IsBlocked(direction))
            {
                if (float.IsPositiveInfinity(blockedSince)) blockedSince = localClock.unscaledTime;
                if (localClock.unscaledTime - blockedSince >= blockedReturnDelay)
                {
                    patrolCenterX = body.position.x;
                    EnterIdle();
                }
                return;
            }

            blockedSince = float.PositiveInfinity;
            MoveHorizontally(direction, returnSpeed * localClock.fixedDeltaTime);
        }

        private bool IsBlocked(int direction)
        {
            return GetAllowedHorizontalDistance(direction, wallCheckDistance) < wallCheckDistance
                || !HasGroundAhead(direction);
        }

        private float GetAllowedHorizontalDistance(int direction, float distance)
        {
            ContactFilter2D filter = new ContactFilter2D();
            filter.SetLayerMask(obstacleMask);
            filter.useTriggers = false;
            int count = bodyCollider.Cast(Vector2.right * direction, filter, castHits, distance);
            float allowed = distance;
            for (int i = 0; i < count; i++)
            {
                RaycastHit2D castHit = castHits[i];
                Collider2D hit = castHit.collider;
                if (hit == null || hit.transform.IsChildOf(transform) || (target != null && hit.transform.IsChildOf(target)))
                {
                    continue;
                }

                // A horizontal body cast also reports the floor while the collider is resting on it.
                // Only a surface facing against travel is a wall that blocks horizontal movement.
                if (Vector2.Dot(castHit.normal, Vector2.right * direction) < -0.5f)
                {
                    allowed = Mathf.Min(allowed, Mathf.Max(0f, castHit.distance - 0.01f));
                }
            }

            return allowed;
        }

        private bool HasGroundAhead(int direction)
        {
            Bounds bounds = bodyCollider.bounds;
            Vector2 origin = new Vector2(bounds.center.x + direction * (bounds.extents.x + edgeLookAhead), bounds.min.y + 0.03f);
            int count = Physics2D.RaycastNonAlloc(origin, Vector2.down, castHits, groundCheckDistance, obstacleMask);
            for (int i = 0; i < count; i++)
            {
                Collider2D hit = castHits[i].collider;
                if (hit != null
                    && !hit.isTrigger
                    && !hit.transform.IsChildOf(transform)
                    && (target == null || !hit.transform.IsChildOf(target)))
                {
                    return true;
                }
            }

            return false;
        }

        private void MoveHorizontally(int direction, float distance)
        {
            float allowed = GetAllowedHorizontalDistance(direction, distance);
            if (allowed > 0f)
            {
                body.MovePosition(body.position + Vector2.right * direction * allowed);
            }
        }

        private void EnterIdle()
        {
            playingSpecialIdle = false;
            specialIdlePlayedThisIdle = false;
            idleStartedAt = localClock.unscaledTime;
            EnterState(MeleeState.Idle);
            stateEndsAt = localClock.unscaledTime + Random.Range(idleDurationMin, idleDurationMax);
        }

        private void EnterPatrol()
        {
            EnterState(MeleeState.Patrol);
            stateEndsAt = localClock.unscaledTime + Random.Range(patrolDurationMin, patrolDurationMax);
        }

        private void EnterAttack()
        {
            if (!HasValidTarget())
            {
                EnterState(MeleeState.Return);
                return;
            }

            if (useAttackSlots && combatCoordinator != null && !combatCoordinator.Request(this)) return;

            SetFacing(target.position.x >= body.position.x ? 1 : -1);
            attackWindowOpened = false;
            weaponHitbox?.Disarm();
            EnterState(MeleeState.Attack);
            stateEndsAt = localClock.unscaledTime + attackDuration;
        }

        private void EnterRecovery()
        {
            weaponHitbox?.Disarm();
            EnterState(MeleeState.Recovery);
            stateEndsAt = localClock.unscaledTime + attackCooldown;
        }

        private void EnterState(MeleeState nextState)
        {
            if (state == MeleeState.Death && nextState != MeleeState.Idle)
            {
                return;
            }

            if (state == MeleeState.Attack && nextState != MeleeState.Attack)
            {
                combatCoordinator?.Release(this);
                weaponHitbox?.Disarm();
            }

            if (nextState != MeleeState.Idle)
            {
                playingSpecialIdle = false;
            }

            state = nextState;
            blockedSince = float.PositiveInfinity;
            switch (state)
            {
                case MeleeState.Idle: PlayState(idleState); break;
                case MeleeState.Patrol: PlayState(walkState); break;
                case MeleeState.Chase:
                    lastSightTime = localClock.unscaledTime;
                    PlayState(runState);
                    break;
                case MeleeState.Attack: PlayState(attackState); break;
                case MeleeState.Recovery: PlayState(recoveryState); break;
                case MeleeState.Return: PlayState(walkState); break;
                case MeleeState.Hurt: PlayState(hurtState); break;
                case MeleeState.Death: PlayState(deathState); break;
            }
        }

        private void ResumeAfterInterruption()
        {
            if (CanDetectTarget()) EnterState(MeleeState.Chase);
            else EnterState(MeleeState.Return);
        }

        private void CancelAttack()
        {
            combatCoordinator?.Release(this);
            attackWindowOpened = false;
            weaponHitbox?.Disarm();
        }

        private void HandleDamage(DamageInfo damageInfo)
        {
            if (isDead || damageInfo.Damage <= 0)
            {
                return;
            }

            CancelAttack();
            if (damageInfo.Attacker != null)
            {
                SetFacing(damageInfo.Attacker.position.x >= body.position.x ? 1 : -1);
            }

            EnterState(MeleeState.Hurt);
            stateEndsAt = localClock.unscaledTime + Mathf.Max(hurtDuration, damageInfo.StaggerDuration);
        }

        private void HandleDeath()
        {
            if (isDead)
            {
                return;
            }

            isDead = true;
            CancelAttack();
            EnterState(MeleeState.Death);
            respawnRoutine = StartCoroutine(DeathAndRespawnRoutine());
        }

        private IEnumerator DeathAndRespawnRoutine()
        {
            yield return new WaitForSeconds(deathDelay);
            if (visualRoot != null) visualRoot.SetActive(false);
            bodyCollider.enabled = false;
            yield return new WaitForSeconds(respawnDelay);
            body.position = spawnPosition;
            patrolCenterX = spawnPosition.x;
            damageable.RestoreFullHealth();
            bodyCollider.enabled = true;
            if (visualRoot != null) visualRoot.SetActive(true);
            isDead = false;
            respawnRoutine = null;
            EnterIdle();
        }

        private void SetFacing(int direction)
        {
            if (direction == 0) return;
            facingDirection = direction > 0 ? 1 : -1;
            if (visualRenderer != null)
            {
                visualRenderer.flipX = spriteFacesRightByDefault
                    ? facingDirection < 0
                    : facingDirection > 0;
            }

            if (weaponHitboxTransform != null)
            {
                Vector3 localPosition = weaponHitboxTransform.localPosition;
                localPosition.x = initialWeaponOffsetX * facingDirection;
                weaponHitboxTransform.localPosition = localPosition;
            }
        }

        private void PlayState(string stateName)
        {
            if (animator == null || string.IsNullOrWhiteSpace(stateName))
            {
                return;
            }

            int shortHash = Animator.StringToHash(stateName);
            int fullPathHash = Animator.StringToHash($"Base Layer.{stateName}");
            int playableHash = animator.HasState(0, shortHash)
                ? shortHash
                : animator.HasState(0, fullPathHash)
                    ? fullPathHash
                    : 0;
            if (playableHash == 0 || playableHash == lastAnimationHash)
            {
                return;
            }

            lastAnimationHash = playableHash;
            float transitionDuration = state == MeleeState.Idle || state == MeleeState.Patrol
                ? 0.1f
                : 0.05f;
            animator.CrossFadeInFixedTime(playableHash, transitionDuration);
        }

        private void OnValidate()
        {
            patrolSpeed = Mathf.Max(0f, patrolSpeed);
            chaseSpeed = Mathf.Max(patrolSpeed, chaseSpeed);
            returnSpeed = Mathf.Max(0f, returnSpeed);
            idleDurationMin = Mathf.Max(0f, idleDurationMin);
            idleDurationMax = Mathf.Max(idleDurationMin, idleDurationMax);
            patrolDurationMin = Mathf.Max(0f, patrolDurationMin);
            patrolDurationMax = Mathf.Max(patrolDurationMin, patrolDurationMax);
            detectionRange = Mathf.Max(0f, detectionRange);
            loseTargetRange = Mathf.Max(detectionRange, loseTargetRange);
            attackRange = Mathf.Clamp(attackRange, 0f, detectionRange);
            attackCooldown = Mathf.Max(0f, attackCooldown);
            attackDamage = Mathf.Max(0, attackDamage);
            attackWindup = Mathf.Max(0f, attackWindup);
            attackActiveDuration = Mathf.Max(0.01f, attackActiveDuration);
            attackDuration = Mathf.Max(attackWindup + attackActiveDuration, attackDuration);
            specialIdleDelay = Mathf.Max(0f, specialIdleDelay);
            specialIdleDuration = Mathf.Max(0.01f, specialIdleDuration);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectionRange);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, attackRange);
            Gizmos.color = Color.gray;
            Gizmos.DrawWireSphere(transform.position, loseTargetRange);
        }
    }
}
