using System.Collections;
using System.Reflection;
using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(DamageableDummy))]
    public sealed class BlinkMeleeAI : MonoBehaviour, IMagneticPullTarget, ITimePulseTarget
    {
        private const float ReverseDirectionAfterPauseChance = 0.5f;

        private enum EnemyState
        {
            Patrol,
            Combat
        }

        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField] private float targetRetryInterval = 0.5f;

        [Header("Patrol")]
        [SerializeField] private float patrolSpeed = 1.2f;
        [SerializeField] private float patrolDistance = 8f;
        [Range(0f, 1f)]
        [SerializeField] private float patrolTeleportChance = 0.25f;
        [SerializeField] private float patrolTeleportCheckMin = 2.5f;
        [SerializeField] private float patrolTeleportCheckMax = 5f;
        [Range(0f, 1f)]
        [SerializeField] private float patrolPauseChance = 0.35f;
        [SerializeField] private float patrolPauseMin = 0.6f;
        [SerializeField] private float patrolPauseMax = 1.8f;

        [Header("Combat")]
        [SerializeField] private float detectionRange = 6f;
        [SerializeField] private float loseRange = 8f;
        [SerializeField] private float combatSpeed = 3.5f;
        [SerializeField] private float combatStopDistance = 0.85f;
        [SerializeField] private float teleportFrontDistance = 1.5f;
        [SerializeField] private float combatTeleportCooldown = 3f;

        [Header("Teleport")]
        [SerializeField] private float teleportTelegraph = 0.15f;
        [SerializeField] private float teleportAlternativeSpacing = 0.45f;
        [SerializeField] private float playerAvoidancePadding = 0.15f;
        [SerializeField] private float groundSearchUp = 1.25f;
        [SerializeField] private float groundSearchDown = 3f;
        [SerializeField] private float placementSkin = 0.02f;
        [SerializeField] private Color teleportTelegraphColor = new Color(0.2f, 1f, 0.95f, 0.35f);

        [Header("Movement Checks")]
        [SerializeField] private float wallCheckDistance = 0.08f;
        [SerializeField] private float edgeLookAhead = 0.12f;
        [SerializeField] private float groundCheckDistance = 0.3f;
        [SerializeField] private LayerMask worldLayerMask = ~0;

        [Header("Attack")]
        [SerializeField] private Transform attackVisual;
        [SerializeField] private SpriteRenderer attackVisualRenderer;
        [SerializeField] private int attackDamage = 1;
        [SerializeField] private float attackRange = 1.1f;
        [SerializeField] private float attackHeight = 0.8f;
        [SerializeField] private float attackCooldown = 0.8f;
        [SerializeField] private float attackTelegraph = 0.18f;
        [SerializeField] private float attackActiveTime = 0.1f;
        [SerializeField] private Color attackTelegraphColor = new Color(1f, 0.8f, 0.2f, 0.65f);
        [SerializeField] private Color attackActiveColor = new Color(1f, 0.25f, 0.45f, 0.9f);
        [SerializeField] private LayerMask playerLayerMask = ~0;

        [Header("Death")]
        [SerializeField] private Transform enemyVisual;
        [SerializeField] private SpriteRenderer enemyVisualRenderer;
        [SerializeField] private float deathDelay = 0.35f;
        [SerializeField] private float respawnDelay = 2f;

        private readonly RaycastHit2D[] castHits = new RaycastHit2D[16];
        private readonly Collider2D[] overlapHits = new Collider2D[16];
        private readonly EnemyLocalClock enemyLocalClock = new EnemyLocalClock();
        private Rigidbody2D body;
        private Collider2D bodyCollider;
        private DamageableDummy damageable;
        private PlayerHealth targetHealth;
        private Component targetController;
        private PropertyInfo targetFacingProperty;
        private EnemyState state;
        private Vector2 initialPosition;
        private Vector3 initialVisualScale;
        private Color initialVisualColor = Color.white;
        private float patrolCenterX;
        private float patrolDirection = 1f;
        private float facingDirection = 1f;
        private float nextTargetSearchTime;
        private float nextPatrolTeleportCheck;
        private float nextPatrolPauseCheck;
        private float patrolPauseEndsAt;
        private float nextCombatTeleportTime;
        private bool isPatrolPaused;
        private bool isTeleporting;
        private Vector2 pendingTeleportPosition;
        private float teleportEndsAt;
        private bool isAttackTelegraphing;
        private bool isAttacking;
        private bool hitPlayerThisAttack;
        private float attackPhaseEndsAt;
        private float nextAttackTime;
        private bool isDead;
        private Coroutine respawnRoutine;

        private EnemyLocalClock Time => enemyLocalClock;

        private void Awake()
        {
            Time.Initialize();
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            damageable = GetComponent<DamageableDummy>();
            initialPosition = body.position;
            patrolCenterX = initialPosition.x;

            if (enemyVisual != null)
            {
                initialVisualScale = enemyVisual.localScale;
            }

            if (enemyVisualRenderer != null)
            {
                initialVisualColor = enemyVisualRenderer.color;
            }

            HideAttackVisual();
            AcquireTarget();
            ResetBehaviour();
        }

        private void OnEnable()
        {
            Time.Refresh();
            if (damageable != null)
            {
                damageable.Died += HandleDeath;
            }
        }

        private void OnDisable()
        {
            if (damageable != null)
            {
                damageable.Died -= HandleDeath;
            }

            CancelTeleport();
            CancelAttack();
            CancelPatrolPause();
            SetTimePulseScale(1f);
        }

        private void Update()
        {
            Time.Refresh();
        }

        private void FixedUpdate()
        {
            Time.Refresh();
            if (isDead)
            {
                return;
            }

            RefreshTarget();
            UpdateCombatState();

            if (damageable.IsBeingMagneticallyPulled
                || damageable.IsInKnockback
                || damageable.IsStaggered)
            {
                CancelTeleport();
                CancelAttack();
                return;
            }

            if (UpdateTeleport())
            {
                return;
            }

            if (UpdateAttack())
            {
                return;
            }

            if (state == EnemyState.Combat)
            {
                UpdateCombat();
            }
            else if (!UpdatePatrolPause())
            {
                UpdatePatrol();
            }
        }

        public bool CanBeMagneticallyPulled => isActiveAndEnabled
            && !isDead
            && damageable != null
            && damageable.CanStartMagneticPull;

        public bool TryBeginMagneticPull(
            Transform source,
            Collider2D sourceCollider,
            float distance,
            float duration,
            float minimumSeparation)
        {
            if (!CanBeMagneticallyPulled)
            {
                return false;
            }

            CancelTeleport();
            CancelAttack();
            return damageable.TryBeginMagneticPull(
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
            if (damageable != null)
            {
                damageable.SetTimePulseScale(timeScale);
            }
        }

        private void RefreshTarget()
        {
            if (target != null)
            {
                return;
            }

            ClearTargetCache();
            if (Time.unscaledTime < nextTargetSearchTime)
            {
                return;
            }

            nextTargetSearchTime = Time.unscaledTime + targetRetryInterval;
            AcquireTarget();
        }

        private void AcquireTarget()
        {
            if (target == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                {
                    target = player.transform;
                }
            }

            if (target == null)
            {
                return;
            }

            targetHealth = target.GetComponent<PlayerHealth>();
            MonoBehaviour[] behaviours = target.GetComponents<MonoBehaviour>();
            for (int i = 0; i < behaviours.Length; i++)
            {
                PropertyInfo facingProperty = behaviours[i].GetType().GetProperty(
                    "FacingDirection",
                    BindingFlags.Instance | BindingFlags.Public);
                if (facingProperty != null && facingProperty.PropertyType == typeof(float))
                {
                    targetController = behaviours[i];
                    targetFacingProperty = facingProperty;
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

        private void UpdateCombatState()
        {
            if (target == null)
            {
                if (state == EnemyState.Combat)
                {
                    EnterPatrol();
                }

                return;
            }

            float distance = Vector2.Distance(body.position, target.position);
            if (state == EnemyState.Patrol && distance <= detectionRange)
            {
                CancelPatrolPause();
                state = EnemyState.Combat;
                nextCombatTeleportTime = Time.unscaledTime;
                return;
            }

            if (state == EnemyState.Combat && distance > loseRange)
            {
                EnterPatrol();
            }
        }

        private void EnterPatrol()
        {
            state = EnemyState.Patrol;
            CancelTeleport();
            CancelAttack();
            CancelPatrolPause();
            SchedulePatrolTeleportCheck();
        }

        private void UpdatePatrol()
        {
            bool teleportAttemptFailed = false;
            if (Time.unscaledTime >= nextPatrolTeleportCheck)
            {
                SchedulePatrolTeleportCheck();
                if (Random.value < patrolTeleportChance)
                {
                    if (TryFindPatrolTeleport(out Vector2 destination))
                    {
                        BeginTeleport(destination);
                        return;
                    }

                    teleportAttemptFailed = true;
                }
            }

            // Pauses have their own random interval; a failed teleport falls through to walking.
            if (!teleportAttemptFailed && Time.unscaledTime >= nextPatrolPauseCheck)
            {
                SchedulePatrolPauseCheck();
                if (Random.value < patrolPauseChance)
                {
                    StartPatrolPause();
                    return;
                }
            }

            float distanceFromCenter = body.position.x - patrolCenterX;
            bool outsidePatrol = Mathf.Abs(distanceFromCenter) >= patrolDistance
                && Mathf.Sign(distanceFromCenter) == Mathf.Sign(patrolDirection);
            if (outsidePatrol || !CanMoveHorizontally(patrolDirection))
            {
                patrolDirection *= -1f;
            }

            facingDirection = patrolDirection;
            if (CanMoveHorizontally(patrolDirection))
            {
                float distanceToBoundary = Mathf.Max(0f,
                    patrolDistance - patrolDirection * distanceFromCenter);
                MoveHorizontally(patrolDirection,
                    Mathf.Min(patrolSpeed * Time.fixedDeltaTime, distanceToBoundary));
            }
        }

        private void SchedulePatrolTeleportCheck()
        {
            nextPatrolTeleportCheck = Time.unscaledTime
                + Random.Range(patrolTeleportCheckMin, patrolTeleportCheckMax);
        }

        private void StartPatrolPause()
        {
            isPatrolPaused = true;
            patrolPauseEndsAt = Time.unscaledTime + Random.Range(patrolPauseMin, patrolPauseMax);
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        }

        private void SchedulePatrolPauseCheck()
        {
            nextPatrolPauseCheck = Time.unscaledTime
                + Random.Range(patrolTeleportCheckMin, patrolTeleportCheckMax);
        }

        private bool UpdatePatrolPause()
        {
            if (!isPatrolPaused)
            {
                return false;
            }

            if (Time.unscaledTime < patrolPauseEndsAt)
            {
                body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                return true;
            }

            isPatrolPaused = false;
            patrolPauseEndsAt = float.NegativeInfinity;
            if (Random.value < ReverseDirectionAfterPauseChance)
            {
                patrolDirection *= -1f;
            }

            return false;
        }

        private void CancelPatrolPause()
        {
            isPatrolPaused = false;
            patrolPauseEndsAt = float.NegativeInfinity;
            SchedulePatrolPauseCheck();
        }

        private void UpdateCombat()
        {
            if (target == null)
            {
                EnterPatrol();
                return;
            }

            if (Time.unscaledTime >= nextCombatTeleportTime)
            {
                nextCombatTeleportTime = Time.unscaledTime + combatTeleportCooldown;
                if (TryFindCombatTeleport(out Vector2 destination))
                {
                    BeginTeleport(destination);
                    return;
                }
            }

            float horizontalDelta = target.position.x - body.position.x;
            if (Mathf.Abs(horizontalDelta) <= combatStopDistance)
            {
                return;
            }

            float direction = Mathf.Sign(horizontalDelta);
            facingDirection = direction;
            if (CanMoveHorizontally(direction))
            {
                MoveHorizontally(direction, combatSpeed * Time.fixedDeltaTime);
            }
        }

        private bool TryFindPatrolTeleport(out Vector2 destination)
        {
            for (int i = 0; i < 6; i++)
            {
                float candidateX = Random.Range(
                    patrolCenterX - patrolDistance,
                    patrolCenterX + patrolDistance);
                if (TryFindPatrolPlacement(candidateX, out destination))
                {
                    return true;
                }
            }

            // Random samples can all miss a narrow platform. Cover the patrol span
            // before giving up, retaining the same ground and clearance validation.
            const int fallbackSamples = 32;
            int firstSample = Random.Range(0, fallbackSamples);
            for (int i = 0; i < fallbackSamples; i++)
            {
                float fraction = ((firstSample + i) % fallbackSamples + 0.5f) / fallbackSamples;
                float candidateX = Mathf.Lerp(
                    patrolCenterX - patrolDistance,
                    patrolCenterX + patrolDistance,
                    fraction);
                if (TryFindPatrolPlacement(candidateX, out destination))
                {
                    return true;
                }
            }

            destination = default;
            return false;
        }

        private bool TryFindPatrolPlacement(float candidateX, out Vector2 destination)
        {
            destination = default;
            return Mathf.Abs(candidateX - body.position.x) >= teleportAlternativeSpacing
                && TryFindGroundedPlacement(candidateX, body.position.y, out destination);
        }

        private bool TryFindCombatTeleport(out Vector2 destination)
        {
            float facing = GetTargetFacingDirection();
            float offset0 = teleportFrontDistance;
            float offset1 = teleportFrontDistance + teleportAlternativeSpacing;
            float offset2 = Mathf.Max(0.25f, teleportFrontDistance - teleportAlternativeSpacing);
            float offset3 = teleportFrontDistance + teleportAlternativeSpacing * 2f;
            float offset4 = Mathf.Max(0.25f, teleportFrontDistance - teleportAlternativeSpacing * 2f);

            for (int i = 0; i < 5; i++)
            {
                float offset = i == 0 ? offset0 : i == 1 ? offset1 : i == 2 ? offset2 : i == 3 ? offset3 : offset4;
                float candidateX = target.position.x + facing * offset;
                if (TryFindGroundedPlacement(candidateX, target.position.y, out destination))
                {
                    return true;
                }
            }

            destination = default;
            return false;
        }

        private float GetTargetFacingDirection()
        {
            if (targetController != null && targetFacingProperty != null)
            {
                object value = targetFacingProperty.GetValue(targetController);
                if (value is float facing && !Mathf.Approximately(facing, 0f))
                {
                    return Mathf.Sign(facing);
                }
            }

            float relativeDirection = Mathf.Sign(target.position.x - body.position.x);
            return Mathf.Approximately(relativeDirection, 0f) ? facingDirection : relativeDirection;
        }

        private bool TryFindGroundedPlacement(float candidateX, float referenceY, out Vector2 placement)
        {
            Vector2 origin = new Vector2(candidateX, referenceY + groundSearchUp);
            int hitCount = SpatialQueries.Raycast(
                origin,
                Vector2.down,
                CreateWorldFilter(),
                castHits,
                groundSearchUp + groundSearchDown);
            float nearestDistance = float.PositiveInfinity;
            RaycastHit2D groundHit = default;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit2D hit = castHits[i];
                if (!IsSolidWorldCollider(hit.collider)
                    || Vector2.Dot(hit.normal, Vector2.up) < 0.6f
                    || hit.distance >= nearestDistance)
                {
                    continue;
                }

                nearestDistance = hit.distance;
                groundHit = hit;
            }

            if (groundHit.collider == null)
            {
                placement = default;
                return false;
            }

            float halfHeight = bodyCollider.bounds.extents.y;
            placement = new Vector2(candidateX, groundHit.point.y + halfHeight + placementSkin);
            return IsPlacementClear(placement);
        }

        private bool IsPlacementClear(Vector2 placement)
        {
            Vector2 testSize = bodyCollider.bounds.size * 0.9f;
            int hitCount = SpatialQueries.OverlapBox(
                placement,
                testSize,
                0f,
                CreateWorldFilter(),
                overlapHits);

            for (int i = 0; i < hitCount; i++)
            {
                Collider2D hit = overlapHits[i];
                if (hit == null || hit == bodyCollider || hit.transform.IsChildOf(transform))
                {
                    continue;
                }

                if (target != null && (hit.transform == target || hit.transform.IsChildOf(target)))
                {
                    return false;
                }

                if (IsSolidWorldCollider(hit))
                {
                    return false;
                }
            }

            if (target != null)
            {
                Collider2D playerCollider = target.GetComponent<Collider2D>();
                if (playerCollider != null)
                {
                    Bounds enemyBounds = new Bounds(placement, testSize);
                    Bounds playerBounds = playerCollider.bounds;
                    playerBounds.Expand(playerAvoidancePadding * 2f);
                    if (enemyBounds.Intersects(playerBounds))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private bool IsSolidWorldCollider(Collider2D candidate)
        {
            if (candidate == null
                || candidate == bodyCollider
                || candidate.isTrigger
                || candidate.transform == transform
                || candidate.transform.IsChildOf(transform)
                || candidate.GetComponentInParent<PlayerHealth>() != null
                || candidate.GetComponentInParent<DamageableDummy>() != null)
            {
                return false;
            }

            Rigidbody2D candidateBody = candidate.attachedRigidbody;
            return candidateBody == null || candidateBody.bodyType != RigidbodyType2D.Dynamic;
        }

        private void BeginTeleport(Vector2 destination)
        {
            CancelAttack();
            pendingTeleportPosition = destination;
            teleportEndsAt = Time.unscaledTime + teleportTelegraph;
            isTeleporting = true;
            SetTeleportVisual(true);
        }

        private bool UpdateTeleport()
        {
            if (!isTeleporting)
            {
                return false;
            }

            SetTeleportVisual(Mathf.FloorToInt(Time.unscaledTime * 30f) % 2 == 0);
            if (Time.unscaledTime < teleportEndsAt)
            {
                return true;
            }

            Vector2 destination = pendingTeleportPosition;
            CancelTeleport();
            if (IsPlacementClear(destination))
            {
                body.position = destination;
                body.linearVelocity = Vector2.zero;
                body.angularVelocity = 0f;
            }

            return true;
        }

        private void CancelTeleport()
        {
            isTeleporting = false;
            teleportEndsAt = float.NegativeInfinity;
            SetTeleportVisual(false);
        }

        private void SetTeleportVisual(bool telegraphFrame)
        {
            if (enemyVisualRenderer != null)
            {
                enemyVisualRenderer.color = telegraphFrame
                    ? teleportTelegraphColor
                    : initialVisualColor;
            }
        }

        private bool UpdateAttack()
        {
            if (isAttackTelegraphing)
            {
                if (target == null || state != EnemyState.Combat)
                {
                    CancelAttack();
                    return false;
                }

                if (Time.time >= attackPhaseEndsAt)
                {
                    isAttackTelegraphing = false;
                    isAttacking = true;
                    attackPhaseEndsAt = Time.time + attackActiveTime;
                    ShowAttackVisual(attackActiveColor);
                    HitPlayerInRange();
                }

                return true;
            }

            if (isAttacking)
            {
                HitPlayerInRange();
                if (Time.time >= attackPhaseEndsAt)
                {
                    CancelAttack();
                    nextAttackTime = Time.time + attackCooldown;
                }

                return true;
            }

            if (state == EnemyState.Combat
                && target != null
                && Time.time >= nextAttackTime
                && Mathf.Abs(target.position.x - body.position.x) <= attackRange)
            {
                float direction = Mathf.Sign(target.position.x - body.position.x);
                facingDirection = Mathf.Approximately(direction, 0f) ? facingDirection : direction;
                isAttackTelegraphing = true;
                hitPlayerThisAttack = false;
                attackPhaseEndsAt = Time.time + attackTelegraph;
                ShowAttackVisual(attackTelegraphColor);
                return true;
            }

            return false;
        }

        private void HitPlayerInRange()
        {
            if (hitPlayerThisAttack || targetHealth == null)
            {
                return;
            }

            Bounds bounds = bodyCollider.bounds;
            Vector2 center = new Vector2(
                bounds.center.x + facingDirection * (bounds.extents.x + attackRange * 0.5f),
                bounds.center.y);
            int hitCount = SpatialQueries.OverlapBox(
                center,
                new Vector2(attackRange, attackHeight),
                0f,
                new ContactFilter2D { useLayerMask = true, layerMask = playerLayerMask, useTriggers = true },
                overlapHits);

            for (int i = 0; i < hitCount; i++)
            {
                Collider2D hit = overlapHits[i];
                if (hit != null && (hit.transform == target || hit.transform.IsChildOf(target)))
                {
                    targetHealth.TakeDamage(attackDamage, Vector2.right * facingDirection);
                    hitPlayerThisAttack = true;
                    return;
                }
            }
        }

        private void ShowAttackVisual(Color color)
        {
            if (attackVisual == null)
            {
                return;
            }

            Vector3 localPosition = attackVisual.localPosition;
            localPosition.x = Mathf.Abs(localPosition.x) * facingDirection;
            attackVisual.localPosition = localPosition;
            if (attackVisualRenderer != null)
            {
                attackVisualRenderer.color = color;
            }

            attackVisual.gameObject.SetActive(true);
        }

        private void CancelAttack()
        {
            isAttackTelegraphing = false;
            isAttacking = false;
            hitPlayerThisAttack = false;
            attackPhaseEndsAt = float.NegativeInfinity;
            HideAttackVisual();
        }

        private void HideAttackVisual()
        {
            if (attackVisual != null)
            {
                attackVisual.gameObject.SetActive(false);
            }
        }

        private bool CanMoveHorizontally(float direction)
        {
            return !IsWallAhead(direction) && HasGroundAhead(direction);
        }

        private void MoveHorizontally(float direction, float distance)
        {
            float allowedDistance = GetAllowedHorizontalDistance(direction, distance);
            if (allowedDistance > Mathf.Epsilon)
            {
                body.MovePosition(body.position + Vector2.right * (direction * allowedDistance));
            }

            if (enemyVisual != null)
            {
                enemyVisual.localScale = new Vector3(
                    Mathf.Abs(initialVisualScale.x) * direction,
                    initialVisualScale.y,
                    initialVisualScale.z);
            }
        }

        private float GetAllowedHorizontalDistance(float direction, float distance)
        {
            int hitCount = bodyCollider.Cast(
                Vector2.right * direction,
                CreateWorldFilter(),
                castHits,
                distance);
            float allowedDistance = distance;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit2D hit = castHits[i];
                if (hit.collider != bodyCollider
                    && Vector2.Dot(hit.normal, Vector2.right * direction) < -0.5f)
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
            int hitCount = SpatialQueries.Raycast(
                origin,
                Vector2.down,
                CreateWorldFilter(),
                castHits,
                groundCheckDistance);

            for (int i = 0; i < hitCount; i++)
            {
                if (IsSolidWorldCollider(castHits[i].collider))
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

        private void HandleDeath()
        {
            if (respawnRoutine != null)
            {
                return;
            }

            isDead = true;
            CancelTeleport();
            CancelAttack();
            respawnRoutine = StartCoroutine(RespawnAfterDeath());
        }

        private IEnumerator RespawnAfterDeath()
        {
            yield return new WaitForSecondsRealtime(deathDelay);
            SetEnemyVisible(false);
            bodyCollider.enabled = false;

            yield return new WaitForSecondsRealtime(respawnDelay);
            body.position = initialPosition;
            body.rotation = 0f;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            damageable.RestoreFullHealth();
            bodyCollider.enabled = true;
            SetEnemyVisible(true);
            patrolCenterX = initialPosition.x;
            isDead = false;
            ResetBehaviour();
            respawnRoutine = null;
        }

        private void SetEnemyVisible(bool visible)
        {
            if (enemyVisual != null)
            {
                enemyVisual.gameObject.SetActive(visible);
            }
        }

        private void ResetBehaviour()
        {
            state = EnemyState.Patrol;
            patrolDirection = 1f;
            facingDirection = 1f;
            nextAttackTime = Time.time;
            nextCombatTeleportTime = Time.unscaledTime;
            CancelTeleport();
            CancelAttack();
            CancelPatrolPause();
            SchedulePatrolTeleportCheck();
        }

        private void OnValidate()
        {
            targetRetryInterval = Mathf.Max(0.05f, targetRetryInterval);
            patrolSpeed = Mathf.Max(0f, patrolSpeed);
            patrolDistance = Mathf.Max(0f, patrolDistance);
            patrolTeleportChance = Mathf.Clamp01(patrolTeleportChance);
            patrolTeleportCheckMin = Mathf.Max(0.1f, patrolTeleportCheckMin);
            patrolTeleportCheckMax = Mathf.Max(patrolTeleportCheckMin, patrolTeleportCheckMax);
            patrolPauseChance = Mathf.Clamp01(patrolPauseChance);
            patrolPauseMin = Mathf.Max(0f, patrolPauseMin);
            patrolPauseMax = Mathf.Max(patrolPauseMin, patrolPauseMax);
            detectionRange = Mathf.Max(0f, detectionRange);
            loseRange = Mathf.Max(detectionRange, loseRange);
            combatSpeed = Mathf.Max(0f, combatSpeed);
            combatStopDistance = Mathf.Max(0f, combatStopDistance);
            teleportFrontDistance = Mathf.Max(0f, teleportFrontDistance);
            combatTeleportCooldown = Mathf.Max(0f, combatTeleportCooldown);
            teleportTelegraph = Mathf.Max(0f, teleportTelegraph);
            teleportAlternativeSpacing = Mathf.Max(0f, teleportAlternativeSpacing);
            playerAvoidancePadding = Mathf.Max(0f, playerAvoidancePadding);
            groundSearchUp = Mathf.Max(0f, groundSearchUp);
            groundSearchDown = Mathf.Max(0f, groundSearchDown);
            placementSkin = Mathf.Max(0f, placementSkin);
            wallCheckDistance = Mathf.Max(0f, wallCheckDistance);
            edgeLookAhead = Mathf.Max(0f, edgeLookAhead);
            groundCheckDistance = Mathf.Max(0f, groundCheckDistance);
            attackDamage = Mathf.Max(0, attackDamage);
            attackRange = Mathf.Max(0f, attackRange);
            attackHeight = Mathf.Max(0f, attackHeight);
            attackCooldown = Mathf.Max(0f, attackCooldown);
            attackTelegraph = Mathf.Max(0f, attackTelegraph);
            attackActiveTime = Mathf.Max(0f, attackActiveTime);
            deathDelay = Mathf.Max(0f, deathDelay);
            respawnDelay = Mathf.Max(0f, respawnDelay);
        }
    }
}
