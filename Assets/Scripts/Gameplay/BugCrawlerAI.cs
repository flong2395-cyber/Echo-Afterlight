using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    [RequireComponent(typeof(CircleCollider2D))]
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(DamageableDummy))]
    public sealed class BugCrawlerAI : MonoBehaviour, IMagneticPullTarget, ITimePulseTarget
    {
        private enum LocomotionState
        {
            Moving,
            Stopped
        }

        private const int SurfaceSearchDirectionCount = 16;
        private const float MinimumSurfaceNormalSqrMagnitude = 0.25f;

        [Header("Surface Movement")]
        [SerializeField] private float moveSpeed = 1.5f;
        [SerializeField] private int travelDirection = 1;
        [SerializeField] private float adhesionDistance = 0.06f;
        [SerializeField] private float surfaceProbeDistance = 0.2f;
        [SerializeField] private float cornerProbeDistance = 0.25f;
        [SerializeField] private float reattachSearchDistance = 1.25f;
        [SerializeField] private LayerMask worldLayerMask = ~0;

        [Header("Locomotion Decisions")]
        [SerializeField] private float decisionIntervalMin = 1.5f;
        [SerializeField] private float decisionIntervalMax = 4f;
        [SerializeField, Range(0f, 1f)] private float continueChance = 0.6f;
        [SerializeField, Range(0f, 1f)] private float stopChance = 0.25f;
        [SerializeField, Range(0f, 1f)] private float turnChance = 0.15f;
        [SerializeField] private float stopDurationMin = 0.4f;
        [SerializeField] private float stopDurationMax = 1.5f;
        [SerializeField, Range(0f, 1f)] private float reverseAfterStopChance = 0.35f;
        [SerializeField, Range(0f, 0.5f)] private float speedVariation = 0.12f;

        [Header("Death")]
        [SerializeField] private Transform enemyVisual;
        [SerializeField] private float deathDelay = 0.35f;
        [SerializeField] private float respawnDelay = 2f;

        private readonly RaycastHit2D[] surfaceHits = new RaycastHit2D[16];
        private readonly RaycastHit2D[] movementHits = new RaycastHit2D[16];
        private readonly List<RaycastHit2D> obstacleHits = new List<RaycastHit2D>(16);
        private readonly EnemyLocalClock Time = new EnemyLocalClock();

        private Rigidbody2D body;
        private CircleCollider2D bodyCollider;
        private DamageableDummy damageable;
        private Vector2 initialPosition;
        private float initialRotation;
        private Vector2 surfaceNormal = Vector2.up;
        private Vector2 cornerStartNormal;
        private Vector2 cornerTargetNormal;
        private Vector2 externalCornerPoint;
        private float externalCornerAngle;
        private float externalCornerProgress;
        private float nextDecisionTime;
        private float stopEndsAt;
        private float movementSpeedMultiplier = 1f;
        private Coroutine respawnRoutine;
        private LocomotionState locomotionState;
        private bool isAttached;
        private bool isExternalCornering;
        private bool resetDecisionsAfterReattach;
        private bool isDead;

        public bool CanBeMagneticallyPulled => isActiveAndEnabled
            && !isDead
            && damageable.CanStartMagneticPull;
        public bool CanBeAffectedByTimePulse => isActiveAndEnabled && !isDead;
        public TimePulseTargetType TargetType => TimePulseTargetType.Enemy;

        private void Awake()
        {
            Time.Initialize();
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<CircleCollider2D>();
            damageable = GetComponent<DamageableDummy>();
            initialPosition = body.position;
            initialRotation = body.rotation;
        }

        private void OnEnable()
        {
            Time.Refresh();
            damageable.Died += HandleDeath;
        }

        private void Start()
        {
            isAttached = TryAttachToNearbySurface();
            ResetLocomotionDecisions();
        }

        private void OnDisable()
        {
            if (damageable != null)
            {
                damageable.Died -= HandleDeath;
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
            if (isDead)
            {
                return;
            }

            if (damageable.IsBeingMagneticallyPulled || damageable.IsInKnockback)
            {
                resetDecisionsAfterReattach = true;
                LoseAttachment();
                return;
            }

            if (damageable.IsStaggered)
            {
                return;
            }

            if (!isAttached)
            {
                isAttached = TryAttachToNearbySurface();
                if (isAttached && resetDecisionsAfterReattach)
                {
                    ResetLocomotionDecisions();
                    resetDecisionsAfterReattach = false;
                }

                return;
            }

            if (isExternalCornering)
            {
                float cornerMovementDistance = GetCurrentMovementDistance();
                if (cornerMovementDistance > Mathf.Epsilon)
                {
                    AdvanceExternalCorner(cornerMovementDistance);
                }

                return;
            }

            if (!UpdateLocomotionDecisions())
            {
                return;
            }

            float movementDistance = GetCurrentMovementDistance();
            if (movementDistance <= Mathf.Epsilon)
            {
                return;
            }

            FollowSurface(movementDistance);
        }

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

        public void SetTimePulseScale(float timeScale)
        {
            Time.SetTimeScale(timeScale);
            damageable.SetTimePulseScale(timeScale);
        }

        private bool UpdateLocomotionDecisions()
        {
            if (locomotionState == LocomotionState.Stopped)
            {
                if (Time.time < stopEndsAt)
                {
                    return false;
                }

                if (Random.value < reverseAfterStopChance)
                {
                    ReverseTravelDirection();
                }

                BeginMovementPeriod();
                return true;
            }

            if (Time.time < nextDecisionTime)
            {
                return true;
            }

            float totalChance = continueChance + stopChance + turnChance;
            if (totalChance <= Mathf.Epsilon)
            {
                BeginMovementPeriod();
                return true;
            }

            float decision = Random.value * totalChance;
            if (decision < continueChance)
            {
                BeginMovementPeriod();
                return true;
            }

            if (decision < continueChance + stopChance)
            {
                locomotionState = LocomotionState.Stopped;
                stopEndsAt = Time.time + Random.Range(stopDurationMin, stopDurationMax);
                return false;
            }

            ReverseTravelDirection();
            BeginMovementPeriod();
            return true;
        }

        private void ResetLocomotionDecisions()
        {
            resetDecisionsAfterReattach = false;
            BeginMovementPeriod();
        }

        private void BeginMovementPeriod()
        {
            locomotionState = LocomotionState.Moving;
            stopEndsAt = float.NegativeInfinity;
            movementSpeedMultiplier = Random.Range(1f - speedVariation, 1f + speedVariation);
            nextDecisionTime = Time.time + Random.Range(decisionIntervalMin, decisionIntervalMax);
        }

        private void ReverseTravelDirection()
        {
            travelDirection = travelDirection < 0 ? 1 : -1;
        }

        private float GetCurrentMovementDistance()
        {
            return Mathf.Max(0f, moveSpeed)
                * Mathf.Max(0f, movementSpeedMultiplier)
                * Time.fixedDeltaTime;
        }

        private void FollowSurface(float movementDistance)
        {
            Vector2 tangent = GetTravelTangent(surfaceNormal);
            if (IsBlockedByMovableObstacle(body.position + tangent * movementDistance))
            {
                TurnAwayFromObstacle();
                return;
            }

            if (TryFindInternalCorner(tangent, movementDistance, out RaycastHit2D cornerHit))
            {
                float allowedDistance = Mathf.Min(
                    movementDistance,
                    Mathf.Max(0f, cornerHit.distance - Mathf.Max(0f, adhesionDistance)));
                Vector2 cornerPosition = body.position + tangent * allowedDistance;
                Vector2 cornerNormal = cornerHit.normal.normalized;
                if (MoveToSurfacePose(cornerPosition, cornerNormal))
                {
                    surfaceNormal = cornerNormal;
                }
                return;
            }

            Vector2 predictedPosition = body.position + tangent * movementDistance;
            float attachmentOffset = GetAttachmentOffset();
            if (TryRaycastSurface(
                predictedPosition,
                -surfaceNormal,
                attachmentOffset + Mathf.Max(0f, surfaceProbeDistance),
                out RaycastHit2D surfaceHit)
                && Vector2.Dot(surfaceHit.normal, surfaceNormal) > 0.5f)
            {
                Vector2 attachedNormal = surfaceHit.normal.normalized;
                Vector2 attachedPosition = surfaceHit.point + attachedNormal * attachmentOffset;
                if (MoveToSurfacePose(attachedPosition, attachedNormal))
                {
                    surfaceNormal = attachedNormal;
                }
                return;
            }

            if (TryBeginExternalCorner(predictedPosition, tangent, movementDistance))
            {
                AdvanceExternalCorner(movementDistance);
                return;
            }

            LoseAttachment();
            isAttached = TryAttachToNearbySurface();
        }

        private bool TryFindInternalCorner(
            Vector2 tangent,
            float movementDistance,
            out RaycastHit2D nearestHit)
        {
            nearestHit = default;
            float castDistance = movementDistance + Mathf.Max(0f, adhesionDistance);
            int hitCount = bodyCollider.Cast(
                tangent,
                CreateWorldFilter(),
                movementHits,
                castDistance,
                true);
            float nearestDistance = float.PositiveInfinity;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit2D hit = movementHits[i];
                if (!IsValidSurface(hit.collider)
                    || Vector2.Dot(hit.normal, tangent) > -0.5f
                    || hit.distance >= nearestDistance)
                {
                    continue;
                }

                nearestDistance = hit.distance;
                nearestHit = hit;
            }

            return nearestDistance < float.PositiveInfinity;
        }

        private bool TryBeginExternalCorner(
            Vector2 predictedPosition,
            Vector2 tangent,
            float movementDistance)
        {
            float attachmentOffset = GetAttachmentOffset();
            float inset = Mathf.Max(0.02f, adhesionDistance + 0.02f);
            Vector2 probeOrigin = predictedPosition
                - surfaceNormal * (attachmentOffset + inset);
            float probeDistance = movementDistance + Mathf.Max(0f, cornerProbeDistance);

            if (!TryRaycastSurface(probeOrigin, -tangent, probeDistance, out RaycastHit2D hit)
                || Vector2.Dot(hit.normal, tangent) < 0.5f)
            {
                return false;
            }

            Vector2 targetNormal = hit.normal.normalized;
            float signedCornerAngle = Vector2.SignedAngle(surfaceNormal, targetNormal);
            if (Mathf.Abs(signedCornerAngle) < 5f
                || Mathf.Abs(signedCornerAngle) > 135f)
            {
                return false;
            }

            externalCornerPoint = hit.point + surfaceNormal * inset;
            cornerStartNormal = surfaceNormal;
            cornerTargetNormal = targetNormal;
            externalCornerAngle = signedCornerAngle;
            externalCornerProgress = 0f;
            isExternalCornering = true;
            return true;
        }

        private void AdvanceExternalCorner(float movementDistance)
        {
            float attachmentOffset = GetAttachmentOffset();
            float angleStep = movementDistance / Mathf.Max(0.01f, attachmentOffset) * Mathf.Rad2Deg;
            externalCornerProgress = Mathf.MoveTowards(
                externalCornerProgress,
                externalCornerAngle,
                angleStep);
            surfaceNormal = RotateVector(cornerStartNormal, externalCornerProgress).normalized;
            Vector2 cornerPosition = externalCornerPoint + surfaceNormal * attachmentOffset;
            if (!MoveToSurfacePose(cornerPosition, surfaceNormal))
            {
                surfaceNormal = cornerStartNormal;
                isAttached = false;
                return;
            }

            if (!Mathf.Approximately(externalCornerProgress, externalCornerAngle))
            {
                return;
            }

            surfaceNormal = cornerTargetNormal;
            isExternalCornering = false;
        }

        private bool TryAttachToNearbySurface()
        {
            RaycastHit2D nearestHit = default;
            float nearestDistance = float.PositiveInfinity;
            float searchDistance = GetAttachmentOffset() + Mathf.Max(0f, reattachSearchDistance);

            for (int i = 0; i < SurfaceSearchDirectionCount; i++)
            {
                float angle = i * (360f / SurfaceSearchDirectionCount);
                Vector2 direction = RotateVector(Vector2.up, angle);
                if (!TryRaycastSurface(body.position, direction, searchDistance, out RaycastHit2D hit)
                    || hit.distance >= nearestDistance)
                {
                    continue;
                }

                nearestDistance = hit.distance;
                nearestHit = hit;
            }

            if (nearestDistance >= float.PositiveInfinity
                || nearestHit.normal.sqrMagnitude < MinimumSurfaceNormalSqrMagnitude)
            {
                body.linearVelocity = Vector2.zero;
                body.angularVelocity = 0f;
                return false;
            }

            Vector2 attachmentNormal = nearestHit.normal.normalized;
            Vector2 attachmentPosition = nearestHit.point + attachmentNormal * GetAttachmentOffset();
            if (IsBlockedByMovableObstacle(attachmentPosition))
            {
                body.linearVelocity = Vector2.zero;
                body.angularVelocity = 0f;
                return false;
            }

            surfaceNormal = attachmentNormal;
            body.position = attachmentPosition;
            body.rotation = GetSurfaceRotation(surfaceNormal);
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            isExternalCornering = false;
            return true;
        }

        private bool TryRaycastSurface(
            Vector2 origin,
            Vector2 direction,
            float distance,
            out RaycastHit2D nearestHit)
        {
            nearestHit = default;
            if (direction.sqrMagnitude <= Mathf.Epsilon || distance <= 0f)
            {
                return false;
            }

            direction.Normalize();
            int hitCount = Physics2D.Raycast(
                origin,
                direction,
                CreateWorldFilter(),
                surfaceHits,
                distance);
            float nearestDistance = float.PositiveInfinity;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit2D hit = surfaceHits[i];
                if (!IsValidSurface(hit.collider) || hit.distance >= nearestDistance)
                {
                    continue;
                }

                nearestDistance = hit.distance;
                nearestHit = hit;
            }

            return nearestDistance < float.PositiveInfinity;
        }

        private bool IsValidSurface(Collider2D candidate)
        {
            if (candidate == null
                || candidate == bodyCollider
                || candidate.isTrigger
                || candidate.transform == transform
                || candidate.transform.IsChildOf(transform)
                || IsMovableObstacle(candidate)
                || candidate.GetComponentInParent<PlayerHealth>() != null
                || candidate.GetComponentInParent<DamageableDummy>() != null)
            {
                return false;
            }

            Rigidbody2D candidateBody = candidate.attachedRigidbody;
            return candidateBody == null || candidateBody.bodyType != RigidbodyType2D.Dynamic;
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

        private static bool IsMovableObstacle(Collider2D candidate)
        {
            return candidate != null && !candidate.isTrigger
                && candidate.GetComponentInParent<IBugCrawlerObstacle>() != null;
        }

        private bool IsBlockedByMovableObstacle(Vector2 position)
        {
            Vector2 displacement = position - body.position;
            float distance = displacement.magnitude;
            if (distance <= Mathf.Epsilon)
            {
                return false;
            }

            // Obstacles remain solid even when excluded from the terrain layer mask.
            ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
            int hitCount = bodyCollider.Cast(displacement / distance, filter, obstacleHits,
                distance + Mathf.Max(0.02f, adhesionDistance), true);
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit2D hit = obstacleHits[i];
                if (IsMovableObstacle(hit.collider)
                    && Vector2.Dot(displacement, hit.normal) < 0f)
                {
                    return true;
                }
            }

            return false;
        }

        private void TurnAwayFromObstacle()
        {
            isExternalCornering = false;
            ReverseTravelDirection();
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
        }

        private bool MoveToSurfacePose(Vector2 position, Vector2 normal)
        {
            if (IsBlockedByMovableObstacle(position))
            {
                TurnAwayFromObstacle();
                return false;
            }

            body.MovePosition(position);
            body.MoveRotation(GetSurfaceRotation(normal));
            return true;
        }

        private float GetAttachmentOffset()
        {
            float scale = Mathf.Max(
                Mathf.Abs(transform.lossyScale.x),
                Mathf.Abs(transform.lossyScale.y));
            return bodyCollider.radius * scale + Mathf.Max(0f, adhesionDistance);
        }

        private Vector2 GetTravelTangent(Vector2 normal)
        {
            int direction = travelDirection < 0 ? -1 : 1;
            return new Vector2(normal.y, -normal.x) * direction;
        }

        private static float GetSurfaceRotation(Vector2 normal)
        {
            return Mathf.Atan2(normal.y, normal.x) * Mathf.Rad2Deg - 90f;
        }

        private static Vector2 RotateVector(Vector2 value, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            float cosine = Mathf.Cos(radians);
            float sine = Mathf.Sin(radians);
            return new Vector2(
                value.x * cosine - value.y * sine,
                value.x * sine + value.y * cosine);
        }

        private void LoseAttachment()
        {
            isAttached = false;
            isExternalCornering = false;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
        }

        private void HandleDeath()
        {
            if (respawnRoutine != null)
            {
                return;
            }

            isDead = true;
            LoseAttachment();
            respawnRoutine = StartCoroutine(RespawnAfterDeath());
        }

        private IEnumerator RespawnAfterDeath()
        {
            yield return new WaitForSecondsRealtime(deathDelay);

            SetEnemyVisible(false);
            bodyCollider.enabled = false;

            yield return new WaitForSecondsRealtime(respawnDelay);

            body.position = initialPosition;
            body.rotation = initialRotation;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            damageable.RestoreFullHealth();
            bodyCollider.enabled = true;
            SetEnemyVisible(true);
            isDead = false;
            isAttached = TryAttachToNearbySurface();
            ResetLocomotionDecisions();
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
            travelDirection = travelDirection < 0 ? -1 : 1;
            moveSpeed = Mathf.Max(0f, moveSpeed);
            adhesionDistance = Mathf.Max(0f, adhesionDistance);
            surfaceProbeDistance = Mathf.Max(0f, surfaceProbeDistance);
            cornerProbeDistance = Mathf.Max(0f, cornerProbeDistance);
            reattachSearchDistance = Mathf.Max(0f, reattachSearchDistance);
            decisionIntervalMin = Mathf.Max(0.01f, decisionIntervalMin);
            decisionIntervalMax = Mathf.Max(decisionIntervalMin, decisionIntervalMax);
            continueChance = Mathf.Clamp01(continueChance);
            stopChance = Mathf.Clamp01(stopChance);
            turnChance = Mathf.Clamp01(turnChance);
            stopDurationMin = Mathf.Max(0f, stopDurationMin);
            stopDurationMax = Mathf.Max(stopDurationMin, stopDurationMax);
            reverseAfterStopChance = Mathf.Clamp01(reverseAfterStopChance);
            speedVariation = Mathf.Clamp(speedVariation, 0f, 0.5f);
        }
    }
}
