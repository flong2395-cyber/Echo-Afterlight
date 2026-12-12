using System.Collections;
using System.Reflection;
using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(DamageableDummy))]
    public sealed class ForestAssassinAI : MonoBehaviour, IMagneticPullTarget, ITimePulseTarget
    {
        public enum AssassinState
        {
            Idle,
            Patrol,
            Chase,
            Blink,
            Attack,
            Recovery,
            Hurt,
            Death
        }

        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField, Min(0.05f)] private float targetRetryInterval = 0.5f;

        [Header("Patrol")]
        [SerializeField, Min(0f)] private float patrolSpeed = 1.5f;
        [SerializeField, Min(0.1f)] private float patrolDistance = 3f;
        [SerializeField, Min(0f)] private float idleDurationMin = 1.25f;
        [SerializeField, Min(0f)] private float idleDurationMax = 2.5f;
        [SerializeField, Min(0f)] private float patrolDurationMin = 2.5f;
        [SerializeField, Min(0f)] private float patrolDurationMax = 5f;

        [Header("Detection And Chase")]
        [SerializeField, Min(0f)] private float detectionRange = 20f;
        [SerializeField, Min(0f)] private float loseTargetRange = 26f;
        [SerializeField, Min(0f)] private float chaseSpeed = 9f;
        [SerializeField, Min(0f)] private float minimumPhysicalChaseTime = 0.15f;

        [Header("Blink")]
        [SerializeField, Min(0f)] private float blinkActivationRange = 4f;
        [SerializeField, Min(0.1f)] private float blinkBehindOffset = 0.85f;
        [SerializeField, Min(0f)] private float blinkDuration = 0.1f;
        [SerializeField, Min(0f)] private float blinkCooldown = 2.5f;
        [SerializeField, Min(0f)] private float blinkFailureRetry = 0.25f;
        [SerializeField, Min(0f)] private float blinkAlternativeSpacing = 0.3f;
        [SerializeField, Min(0f)] private float playerAvoidancePadding = 0.08f;
        [SerializeField, Min(0f)] private float groundSearchUp = 1.5f;
        [SerializeField, Min(0f)] private float groundSearchDown = 3f;
        [SerializeField, Min(0f)] private float placementSkin = 0.02f;
        [SerializeField] private Color blinkFlashColor = new Color(0.2f, 1f, 0.95f, 0.35f);

        [Header("Movement Validation")]
        [SerializeField, Min(0.01f)] private float wallCheckDistance = 0.08f;
        [SerializeField, Min(0f)] private float edgeLookAhead = 0.12f;
        [SerializeField, Min(0.01f)] private float groundCheckDistance = 0.3f;
        [SerializeField] private LayerMask worldLayerMask = ~0;

        [Header("Attack")]
        [SerializeField, Min(0f)] private float attackRange = 1.15f;
        [SerializeField, Min(0f)] private float attackWindup = 0.15f;
        [SerializeField, Min(0.01f)] private float attackActiveDuration = 0.35f;
        [SerializeField, Min(0.01f)] private float attackDuration = 0.6f;
        [SerializeField, Min(0f)] private float attackCooldown = 0.8f;
        [SerializeField, Min(0f)] private float recoveryDuration = 0.18f;
        [SerializeField, Min(0)] private int attackDamage = 1;
        [SerializeField] private MeleeWeaponHitbox weaponHitbox;
        [SerializeField] private Transform weaponHitboxTransform;

        [Header("Animation")]
        [SerializeField] private Animator animator;
        [SerializeField] private SpriteRenderer visualRenderer;
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private bool spriteFacesRightByDefault = true;
        [SerializeField] private string idleState = "Idle";
        [SerializeField] private string walkState = "Walk";
        [SerializeField] private string runState = "Run";
        [SerializeField] private string attackState = "Attack";

        [Header("Hurt And Death")]
        [SerializeField, Min(0f)] private float hurtDuration = 0.2f;
        [SerializeField, Min(0f)] private float deathDelay = 0.35f;
        [SerializeField, Min(0f)] private float respawnDelay = 2f;

        private readonly EnemyLocalClock localClock = new EnemyLocalClock();
        private readonly RaycastHit2D[] castHits = new RaycastHit2D[16];
        private readonly Collider2D[] overlapHits = new Collider2D[16];
        private Rigidbody2D body;
        private Collider2D bodyCollider;
        private DamageableDummy damageable;
        private PlayerHealth targetHealth;
        private Component targetController;
        private PropertyInfo targetFacingProperty;
        private Vector2 spawnPosition;
        private float patrolCenterX;
        private float stateEndsAt;
        private float nextTargetSearchTime;
        private float nextBlinkTime;
        private float chaseStartedAt;
        private float initialHitboxOffsetX;
        private int facingDirection = 1;
        private int lastAnimationHash;
        private bool attackWindowOpened;
        private bool isDead;
        private Color initialVisualColor = Color.white;
        private Coroutine respawnRoutine;
        private Vector2 predictedBlinkDestination;
        private bool hasPredictedBlinkDestination;

        public AssassinState CurrentState { get; private set; }
        public bool IsAttackHitboxActive => weaponHitbox != null && weaponHitbox.IsArmed;
        public float LastBlinkTargetFacing { get; private set; }
        public Vector2 LastBlinkDestination { get; private set; }
        public bool CanBeMagneticallyPulled => isActiveAndEnabled && !isDead && damageable != null && damageable.CanStartMagneticPull;
        public bool CanBeAffectedByTimePulse => isActiveAndEnabled && !isDead;
        public TimePulseTargetType TargetType => TimePulseTargetType.Enemy;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            damageable = GetComponent<DamageableDummy>();
            spawnPosition = body.position;
            patrolCenterX = body.position.x;
            localClock.Initialize();

            if (visualRoot == null && animator != null) visualRoot = animator.gameObject;
            if (visualRenderer != null) initialVisualColor = visualRenderer.color;
            if (weaponHitboxTransform == null && weaponHitbox != null) weaponHitboxTransform = weaponHitbox.transform;
            initialHitboxOffsetX = weaponHitboxTransform != null ? Mathf.Abs(weaponHitboxTransform.localPosition.x) : 0f;
            weaponHitbox?.Disarm();
            AcquireTarget();
            SetFacing(facingDirection);
        }

        private void OnEnable()
        {
            if (damageable != null)
            {
                damageable.Died += HandleDeath;
                damageable.Damaged += HandleDamage;
            }

            EnterIdle();
        }

        private void OnDisable()
        {
            if (damageable != null)
            {
                damageable.Died -= HandleDeath;
                damageable.Damaged -= HandleDamage;
                damageable.SetTimePulseScale(1f);
            }

            CancelOffensiveActions();
            localClock.SetTimeScale(1f);
            if (animator != null) animator.speed = 1f;
        }

        private void Update()
        {
            localClock.Refresh();
            if (isDead) return;

            RefreshTarget();
            UpdatePredictedBlinkDestination();
            if ((CurrentState == AssassinState.Idle || CurrentState == AssassinState.Patrol) && CanDetectTarget())
            {
                EnterChase();
            }

            switch (CurrentState)
            {
                case AssassinState.Idle:
                    if (localClock.unscaledTime >= stateEndsAt) EnterPatrol();
                    break;
                case AssassinState.Patrol:
                    if (localClock.unscaledTime >= stateEndsAt) EnterIdle();
                    break;
                case AssassinState.Chase:
                    UpdateChaseDecision();
                    break;
                case AssassinState.Blink:
                    UpdateBlink();
                    break;
                case AssassinState.Attack:
                    UpdateAttack();
                    break;
                case AssassinState.Recovery:
                    UpdateRecovery();
                    break;
                case AssassinState.Hurt:
                    if (localClock.unscaledTime >= stateEndsAt) ResumeAfterInterruption();
                    break;
            }
        }

        private void FixedUpdate()
        {
            if (isDead || damageable == null || damageable.IsDead || damageable.IsBeingMagneticallyPulled || damageable.IsInKnockback || damageable.IsStaggered)
            {
                return;
            }

            if (CurrentState == AssassinState.Patrol) UpdatePatrolMovement();
            else if (CurrentState == AssassinState.Chase) MoveTowardTarget(chaseSpeed);
        }

        public bool TryBeginMagneticPull(Transform source, Collider2D sourceCollider, float distance, float duration, float minimumSeparation)
        {
            if (!CanBeMagneticallyPulled) return false;
            CancelOffensiveActions();
            EnterState(AssassinState.Hurt);
            stateEndsAt = localClock.unscaledTime + hurtDuration;
            return damageable.TryBeginMagneticPull(source, sourceCollider, distance, duration, minimumSeparation);
        }

        public void SetTimePulseScale(float timeScale)
        {
            localClock.SetTimeScale(timeScale);
            damageable?.SetTimePulseScale(timeScale);
            if (animator != null) animator.speed = Mathf.Max(0f, timeScale);
        }

        public void AnimationEvent_OpenAttackHitbox()
        {
            if (CurrentState != AssassinState.Attack || attackWindowOpened) return;
            attackWindowOpened = true;
            weaponHitbox?.Arm(attackDamage, Vector2.right * facingDirection);
        }

        public void AnimationEvent_CloseAttackHitbox()
        {
            weaponHitbox?.Disarm();
        }

        public void AnimationEvent_CompleteAttack()
        {
            if (CurrentState == AssassinState.Attack) EnterRecovery();
        }

        private void RefreshTarget()
        {
            if (HasValidTarget()) return;
            ClearTargetCache();
            if (localClock.unscaledTime < nextTargetSearchTime) return;
            nextTargetSearchTime = localClock.unscaledTime + targetRetryInterval;
            AcquireTarget();
        }

        private void AcquireTarget()
        {
            if (target == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) target = player.transform;
            }

            if (target == null) return;
            targetHealth = target.GetComponentInParent<PlayerHealth>();
            MonoBehaviour[] behaviours = target.GetComponentsInParent<MonoBehaviour>();
            for (int i = 0; i < behaviours.Length; i++)
            {
                PropertyInfo property = behaviours[i].GetType().GetProperty("FacingDirection", BindingFlags.Instance | BindingFlags.Public);
                if (property != null && property.PropertyType == typeof(float))
                {
                    targetController = behaviours[i];
                    targetFacingProperty = property;
                    break;
                }
            }
        }

        private void ClearTargetCache()
        {
            targetHealth = null;
            targetController = null;
            targetFacingProperty = null;
        }

        private bool HasValidTarget()
        {
            return target != null && target.gameObject.activeInHierarchy && targetHealth != null && !targetHealth.IsDead;
        }

        private bool CanDetectTarget()
        {
            return HasValidTarget() && Vector2.Distance(body.position, target.position) <= detectionRange;
        }

        private void UpdateChaseDecision()
        {
            if (!HasValidTarget() || Vector2.Distance(body.position, target.position) > loseTargetRange)
            {
                EnterIdle();
                return;
            }

            float distance = Vector2.Distance(body.position, target.position);
            bool chasedFirst = localClock.unscaledTime - chaseStartedAt >= minimumPhysicalChaseTime;
            if (chasedFirst && distance <= blinkActivationRange && localClock.unscaledTime >= nextBlinkTime)
            {
                BeginBlink();
                return;
            }

            if (distance <= attackRange && localClock.unscaledTime < nextBlinkTime)
            {
                EnterAttack();
            }
        }

        private void BeginBlink()
        {
            CancelAttack();
            EnterState(AssassinState.Blink);
            stateEndsAt = localClock.unscaledTime + blinkDuration;
            SetBlinkVisual(true);
            body.linearVelocity = Vector2.zero;
        }

        private void UpdateBlink()
        {
            SetBlinkVisual(Mathf.FloorToInt(localClock.unscaledTime * 30f) % 2 == 0);
            if (localClock.unscaledTime < stateEndsAt) return;

            SetBlinkVisual(false);
            // Recalculate only now so player position and facing are current at reappearance.
            if (!HasValidTarget() || !TryFindBlinkDestination(out Vector2 destination))
            {
                nextBlinkTime = localClock.unscaledTime + blinkFailureRetry;
                EnterChase();
                return;
            }

            body.position = destination;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            SetFacing(target.position.x >= body.position.x ? 1 : -1);
            nextBlinkTime = localClock.unscaledTime + blinkCooldown;
            EnterAttack();
        }

        private void UpdateAttack()
        {
            float elapsed = localClock.unscaledTime - (stateEndsAt - attackDuration);
            // The opening animation event is authoritative. These guards can only close a stale hitbox.
            if (attackWindowOpened && elapsed >= attackWindup + attackActiveDuration) AnimationEvent_CloseAttackHitbox();
            if (localClock.unscaledTime >= stateEndsAt) AnimationEvent_CompleteAttack();
        }

        private void EnterAttack()
        {
            if (!HasValidTarget())
            {
                EnterIdle();
                return;
            }

            SetFacing(target.position.x >= body.position.x ? 1 : -1);
            attackWindowOpened = false;
            weaponHitbox?.Disarm();
            EnterState(AssassinState.Attack);
            stateEndsAt = localClock.unscaledTime + attackDuration;
        }

        private void EnterRecovery()
        {
            CancelAttack();
            EnterState(AssassinState.Recovery);
            stateEndsAt = localClock.unscaledTime + Mathf.Max(recoveryDuration, attackCooldown);
        }

        private void UpdateRecovery()
        {
            if (localClock.unscaledTime < stateEndsAt) return;
            if (!HasValidTarget() || Vector2.Distance(body.position, target.position) > loseTargetRange) EnterIdle();
            else EnterChase();
        }

        private void EnterIdle()
        {
            CancelOffensiveActions();
            EnterState(AssassinState.Idle);
            stateEndsAt = localClock.unscaledTime + Random.Range(idleDurationMin, idleDurationMax);
        }

        private void EnterPatrol()
        {
            EnterState(AssassinState.Patrol);
            stateEndsAt = localClock.unscaledTime + Random.Range(patrolDurationMin, patrolDurationMax);
        }

        private void EnterChase()
        {
            SetBlinkVisual(false);
            EnterState(AssassinState.Chase);
            chaseStartedAt = localClock.unscaledTime;
        }

        private void EnterState(AssassinState nextState)
        {
            if (CurrentState == AssassinState.Death && nextState != AssassinState.Idle) return;
            if (CurrentState == AssassinState.Attack && nextState != AssassinState.Attack) CancelAttack();
            CurrentState = nextState;
            switch (CurrentState)
            {
                case AssassinState.Idle: PlayState(idleState); break;
                case AssassinState.Patrol: PlayState(walkState); break;
                case AssassinState.Chase: PlayState(runState); break;
                case AssassinState.Blink: PlayState(idleState); break;
                case AssassinState.Attack: PlayState(attackState); break;
                case AssassinState.Recovery: PlayState(idleState); break;
                case AssassinState.Hurt: PlayState(idleState); break;
                case AssassinState.Death: PlayState(idleState); break;
            }
        }

        private void UpdatePatrolMovement()
        {
            float fromCenter = body.position.x - patrolCenterX;
            bool reachedBoundary = Mathf.Abs(fromCenter) >= patrolDistance && Mathf.Sign(fromCenter) == facingDirection;
            if (reachedBoundary || IsBlocked(facingDirection))
            {
                int opposite = -facingDirection;
                if (!IsBlocked(opposite)) SetFacing(opposite);
                else return;
            }

            MoveHorizontally(facingDirection, patrolSpeed * localClock.fixedDeltaTime);
        }

        private void MoveTowardTarget(float speed)
        {
            if (!HasValidTarget()) return;
            int direction = target.position.x >= body.position.x ? 1 : -1;
            SetFacing(direction);
            if (!IsBlocked(direction)) MoveHorizontally(direction, speed * localClock.fixedDeltaTime);
        }

        private bool IsBlocked(int direction)
        {
            return GetAllowedHorizontalDistance(direction, wallCheckDistance) < wallCheckDistance || !HasGroundAhead(direction);
        }

        private void MoveHorizontally(int direction, float distance)
        {
            float allowed = GetAllowedHorizontalDistance(direction, distance);
            if (allowed > Mathf.Epsilon) body.MovePosition(body.position + Vector2.right * (direction * allowed));
        }

        private float GetAllowedHorizontalDistance(int direction, float distance)
        {
            int count = bodyCollider.Cast(Vector2.right * direction, CreateWorldFilter(), castHits, distance);
            float allowed = distance;
            for (int i = 0; i < count; i++)
            {
                RaycastHit2D hit = castHits[i];
                if (hit.collider == null || hit.collider == bodyCollider || hit.transform.IsChildOf(transform) || (target != null && hit.transform.IsChildOf(target))) continue;
                if (Vector2.Dot(hit.normal, Vector2.right * direction) < -0.5f)
                {
                    allowed = Mathf.Min(allowed, Mathf.Max(0f, hit.distance - 0.01f));
                }
            }

            return allowed;
        }

        private bool HasGroundAhead(int direction)
        {
            Bounds bounds = bodyCollider.bounds;
            Vector2 origin = new Vector2(bounds.center.x + direction * (bounds.extents.x + edgeLookAhead), bounds.min.y + 0.03f);
            int count = SpatialQueries.Raycast(origin, Vector2.down, CreateWorldFilter(), castHits, groundCheckDistance);
            for (int i = 0; i < count; i++) if (IsSolidWorldCollider(castHits[i].collider)) return true;
            return false;
        }

        private void UpdatePredictedBlinkDestination()
        {
            hasPredictedBlinkDestination = HasValidTarget() && TryFindBlinkDestination(out predictedBlinkDestination);
        }

        private bool TryFindBlinkDestination(out Vector2 destination)
        {
            destination = default;
            if (!HasValidTarget()) return false;
            LastBlinkTargetFacing = GetTargetFacingDirection();
            float behindDirection = -LastBlinkTargetFacing;
            float distance0 = blinkBehindOffset;
            float distance1 = blinkBehindOffset + blinkAlternativeSpacing;
            float distance2 = Mathf.Max(0.2f, blinkBehindOffset - blinkAlternativeSpacing);
            float distance3 = blinkBehindOffset + blinkAlternativeSpacing * 2f;
            float distance4 = Mathf.Max(0.2f, blinkBehindOffset - blinkAlternativeSpacing * 2f);

            for (int i = 0; i < 5; i++)
            {
                float distance = i == 0 ? distance0 : i == 1 ? distance1 : i == 2 ? distance2 : i == 3 ? distance3 : distance4;
                float candidateX = target.position.x + behindDirection * distance;
                if (TryFindGroundedPlacement(candidateX, target.position.y, out destination))
                {
                    LastBlinkDestination = destination;
                    return true;
                }
            }

            return false;
        }

        private float GetTargetFacingDirection()
        {
            if (targetController != null && targetFacingProperty != null)
            {
                object value = targetFacingProperty.GetValue(targetController);
                if (value is float facing && !Mathf.Approximately(facing, 0f)) return Mathf.Sign(facing);
            }

            float relative = Mathf.Sign(target.position.x - body.position.x);
            return Mathf.Approximately(relative, 0f) ? facingDirection : relative;
        }

        private bool TryFindGroundedPlacement(float candidateX, float referenceY, out Vector2 placement)
        {
            Vector2 origin = new Vector2(candidateX, referenceY + groundSearchUp);
            int count = SpatialQueries.Raycast(origin, Vector2.down, CreateWorldFilter(), castHits, groundSearchUp + groundSearchDown);
            RaycastHit2D ground = default;
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                RaycastHit2D hit = castHits[i];
                if (!IsSolidWorldCollider(hit.collider) || Vector2.Dot(hit.normal, Vector2.up) < 0.6f || hit.distance >= nearest) continue;
                ground = hit;
                nearest = hit.distance;
            }

            if (ground.collider == null)
            {
                placement = default;
                return false;
            }

            float centerOffsetY = bodyCollider.bounds.center.y - body.position.y;
            placement = new Vector2(
                candidateX,
                ground.point.y + bodyCollider.bounds.extents.y - centerOffsetY + placementSkin);
            return HasFullGroundSupport(placement) && IsPlacementClear(placement);
        }

        private bool HasFullGroundSupport(Vector2 placement)
        {
            Vector2 centerOffset = (Vector2)bodyCollider.bounds.center - body.position;
            Vector2 center = placement + centerOffset;
            float halfWidth = bodyCollider.bounds.extents.x * 0.8f;
            float bottomY = center.y - bodyCollider.bounds.extents.y + 0.05f;
            float supportDistance = groundCheckDistance + placementSkin + 0.05f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 origin = new Vector2(center.x + side * halfWidth, bottomY);
                int count = SpatialQueries.Raycast(origin, Vector2.down, CreateWorldFilter(), castHits, supportDistance);
                bool supported = false;
                for (int i = 0; i < count; i++)
                {
                    if (IsSolidWorldCollider(castHits[i].collider))
                    {
                        supported = true;
                        break;
                    }
                }

                if (!supported) return false;
            }

            return true;
        }

        private bool IsPlacementClear(Vector2 placement)
        {
            Vector2 size = bodyCollider.bounds.size * 0.9f;
            Vector2 centerOffset = (Vector2)bodyCollider.bounds.center - body.position;
            Vector2 center = placement + centerOffset;
            int count = SpatialQueries.OverlapBox(center, size, 0f, CreateWorldFilter(), overlapHits);
            for (int i = 0; i < count; i++)
            {
                Collider2D hit = overlapHits[i];
                if (hit == null || hit == bodyCollider || hit.transform.IsChildOf(transform)) continue;
                if ((target != null && (hit.transform == target || hit.transform.IsChildOf(target))) || IsSolidWorldCollider(hit)) return false;
            }

            if (target != null)
            {
                Collider2D playerCollider = target.GetComponentInParent<Collider2D>();
                if (playerCollider != null)
                {
                    Bounds enemyBounds = new Bounds(center, size);
                    Bounds playerBounds = playerCollider.bounds;
                    playerBounds.Expand(playerAvoidancePadding * 2f);
                    if (enemyBounds.Intersects(playerBounds)) return false;
                }
            }

            return true;
        }

        private bool IsSolidWorldCollider(Collider2D candidate)
        {
            if (candidate == null || candidate == bodyCollider || candidate.isTrigger || candidate.transform.IsChildOf(transform) || candidate.GetComponentInParent<PlayerHealth>() != null || candidate.GetComponentInParent<DamageableDummy>() != null) return false;
            Rigidbody2D candidateBody = candidate.attachedRigidbody;
            return candidateBody == null || candidateBody.bodyType != RigidbodyType2D.Dynamic;
        }

        private ContactFilter2D CreateWorldFilter()
        {
            return new ContactFilter2D { useLayerMask = true, layerMask = worldLayerMask, useTriggers = false };
        }

        private void SetFacing(int direction)
        {
            if (direction == 0) return;
            facingDirection = direction > 0 ? 1 : -1;
            if (visualRenderer != null) visualRenderer.flipX = spriteFacesRightByDefault ? facingDirection < 0 : facingDirection > 0;
            if (weaponHitboxTransform != null)
            {
                Vector3 position = weaponHitboxTransform.localPosition;
                position.x = initialHitboxOffsetX * facingDirection;
                weaponHitboxTransform.localPosition = position;
            }
        }

        private void SetBlinkVisual(bool flash)
        {
            if (visualRenderer != null) visualRenderer.color = flash ? blinkFlashColor : initialVisualColor;
        }

        private void PlayState(string stateName)
        {
            if (animator == null || string.IsNullOrWhiteSpace(stateName)) return;
            int shortHash = Animator.StringToHash(stateName);
            int fullHash = Animator.StringToHash($"Base Layer.{stateName}");
            int playableHash = animator.HasState(0, shortHash) ? shortHash : animator.HasState(0, fullHash) ? fullHash : 0;
            if (playableHash == 0 || playableHash == lastAnimationHash) return;
            lastAnimationHash = playableHash;
            animator.CrossFadeInFixedTime(playableHash, CurrentState == AssassinState.Attack ? 0f : 0.04f);
        }

        private void CancelAttack()
        {
            attackWindowOpened = false;
            weaponHitbox?.Disarm();
        }

        private void CancelOffensiveActions()
        {
            CancelAttack();
            SetBlinkVisual(false);
        }

        private void ResumeAfterInterruption()
        {
            if (CanDetectTarget()) EnterChase();
            else EnterIdle();
        }

        private void HandleDamage(DamageInfo damageInfo)
        {
            if (isDead || damageInfo.Damage <= 0) return;
            CancelOffensiveActions();
            if (damageInfo.Attacker != null) SetFacing(damageInfo.Attacker.position.x >= body.position.x ? 1 : -1);
            EnterState(AssassinState.Hurt);
            stateEndsAt = localClock.unscaledTime + Mathf.Max(hurtDuration, damageInfo.StaggerDuration);
        }

        private void HandleDeath()
        {
            if (isDead) return;
            isDead = true;
            CancelOffensiveActions();
            EnterState(AssassinState.Death);
            if (respawnRoutine == null) respawnRoutine = StartCoroutine(DeathAndRespawnRoutine());
        }

        private IEnumerator DeathAndRespawnRoutine()
        {
            yield return new WaitForSecondsRealtime(deathDelay);
            if (visualRoot != null) visualRoot.SetActive(false);
            bodyCollider.enabled = false;
            yield return new WaitForSecondsRealtime(respawnDelay);
            body.position = spawnPosition;
            body.rotation = 0f;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            damageable.RestoreFullHealth();
            bodyCollider.enabled = true;
            if (visualRoot != null) visualRoot.SetActive(true);
            patrolCenterX = spawnPosition.x;
            isDead = false;
            respawnRoutine = null;
            nextBlinkTime = localClock.unscaledTime;
            EnterIdle();
        }

        private void OnValidate()
        {
            patrolSpeed = Mathf.Max(0f, patrolSpeed);
            chaseSpeed = Mathf.Max(patrolSpeed, chaseSpeed);
            idleDurationMax = Mathf.Max(idleDurationMin, idleDurationMax);
            patrolDurationMax = Mathf.Max(patrolDurationMin, patrolDurationMax);
            loseTargetRange = Mathf.Max(detectionRange, loseTargetRange);
            blinkActivationRange = Mathf.Clamp(blinkActivationRange, attackRange, detectionRange);
            attackRange = Mathf.Max(0f, attackRange);
            attackWindup = Mathf.Max(0f, attackWindup);
            attackActiveDuration = Mathf.Max(0.01f, attackActiveDuration);
            attackDuration = Mathf.Max(attackWindup + attackActiveDuration, attackDuration);
            attackCooldown = Mathf.Max(recoveryDuration, attackCooldown);
            attackDamage = Mathf.Max(0, attackDamage);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectionRange);
            Gizmos.color = Color.gray;
            Gizmos.DrawWireSphere(transform.position, loseTargetRange);
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, blinkActivationRange);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, attackRange);
            if (hasPredictedBlinkDestination)
            {
                Gizmos.color = Color.magenta;
                Gizmos.DrawWireCube(predictedBlinkDestination, bodyCollider != null ? bodyCollider.bounds.size : new Vector3(0.4f, 0.9f));
                Gizmos.DrawLine(transform.position, predictedBlinkDestination);
            }
        }
    }
}
