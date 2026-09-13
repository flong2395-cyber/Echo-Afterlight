using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class BurstTurretAI : MonoBehaviour
    {
        public enum Mounting
        {
            Floor,
            Ceiling
        }

        private enum TurretState
        {
            Retracted,
            Deploying,
            Burst,
            Waiting,
            Retracting
        }

        [Header("Mounting")]
        [SerializeField] private Mounting mounting = Mounting.Floor;
        [SerializeField] private Transform deploymentRoot;
        [SerializeField] private Transform firePoint;
        [SerializeField] private float deploymentDistance = 0.55f;
        [SerializeField] private float deployDuration = 0.35f;

        [Header("Burst")]
        [SerializeField] private EnemyProjectile projectileTemplate;
        [SerializeField] private int shotsPerBurst = 3;
        [SerializeField] private float shotInterval = 0.18f;
        [SerializeField] private float burstCooldown = 2f;

        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField] private float targetRetryInterval = 0.5f;
        [SerializeField] private float detectionRange = 8f;
        [SerializeField] private float loseRange = 9f;
        [SerializeField] private float detectionCheckInterval = 0.1f;
        [SerializeField] private LayerMask worldLayerMask = ~0;

        private readonly RaycastHit2D[] lineOfSightHits = new RaycastHit2D[8];
        private Collider2D bodyCollider;
        private TurretState state;
        private float stateStartedAt;
        private float stateEndsAt;
        private float transitionDuration;
        private float transitionStartProgress;
        private float deploymentProgress;
        private float nextShotTime;
        private float nextTargetLookupTime;
        private float nextDetectionCheckTime;
        private int shotsFired;
        private bool playerDetected;

        private void Awake()
        {
            bodyCollider = GetComponent<Collider2D>();
            ApplyMounting();
            SetDeploymentProgress(0f);
        }

        private void Start()
        {
            state = TurretState.Retracted;
            nextDetectionCheckTime = Time.time;
        }

        private void Update()
        {
            UpdatePlayerDetection();

            switch (state)
            {
                case TurretState.Retracted:
                    UpdateRetracted();
                    break;
                case TurretState.Deploying:
                    UpdateDeploying();
                    break;
                case TurretState.Burst:
                    UpdateBurst();
                    break;
                case TurretState.Waiting:
                    UpdateWaiting();
                    break;
                case TurretState.Retracting:
                    UpdateRetracting();
                    break;
            }
        }

        private void UpdateRetracted()
        {
            if (!playerDetected)
            {
                return;
            }

            BeginDeploying();
        }

        private void UpdateDeploying()
        {
            if (!playerDetected)
            {
                BeginRetracting();
                return;
            }

            if (!UpdateDeploymentTransition(1f))
            {
                return;
            }

            BeginBurst();
        }

        private void UpdateBurst()
        {
            if (Time.time < nextShotTime)
            {
                return;
            }

            if (!TryResolveTarget())
            {
                playerDetected = false;
                BeginRetracting();
                return;
            }

            FireProjectile();
            shotsFired++;

            if (shotsFired >= shotsPerBurst)
            {
                if (playerDetected)
                {
                    BeginWaiting(Mathf.Max(0f, burstCooldown));
                }
                else
                {
                    BeginRetracting();
                }

                return;
            }

            nextShotTime = Time.time + Mathf.Max(0f, shotInterval);
        }

        private void UpdateWaiting()
        {
            if (!playerDetected)
            {
                BeginRetracting();
                return;
            }

            if (Time.time < stateEndsAt)
            {
                return;
            }

            BeginBurst();
        }

        private void UpdateRetracting()
        {
            if (UpdateDeploymentTransition(0f))
            {
                state = TurretState.Retracted;
            }
        }

        private void BeginDeploying()
        {
            state = TurretState.Deploying;
            BeginDeploymentTransition(1f);
        }

        private void BeginBurst()
        {
            state = TurretState.Burst;
            shotsFired = 0;
            nextShotTime = Time.time;
        }

        private void BeginWaiting(float duration)
        {
            state = TurretState.Waiting;
            stateEndsAt = Time.time + duration;
        }

        private void BeginRetracting()
        {
            if (state == TurretState.Retracting || state == TurretState.Retracted)
            {
                return;
            }

            state = TurretState.Retracting;
            BeginDeploymentTransition(0f);
        }

        private void BeginDeploymentTransition(float targetProgress)
        {
            stateStartedAt = Time.time;
            transitionStartProgress = deploymentProgress;
            transitionDuration = Mathf.Max(0f, deployDuration)
                * Mathf.Abs(targetProgress - transitionStartProgress);
        }

        private bool UpdateDeploymentTransition(float targetProgress)
        {
            float progress = transitionDuration <= Mathf.Epsilon
                ? 1f
                : Mathf.Clamp01((Time.time - stateStartedAt) / transitionDuration);
            SetDeploymentProgress(Mathf.Lerp(
                transitionStartProgress,
                targetProgress,
                progress));
            return progress >= 1f;
        }

        private void UpdatePlayerDetection()
        {
            if (Time.time < nextDetectionCheckTime)
            {
                return;
            }

            nextDetectionCheckTime = Time.time + Mathf.Max(0.02f, detectionCheckInterval);
            bool wasPlayerDetected = playerDetected;
            if (!TryResolveTarget())
            {
                ExitCombat();
                return;
            }

            float activeRange = playerDetected ? loseRange : detectionRange;
            playerDetected = CanSeePlayer(activeRange);
            if (wasPlayerDetected && !playerDetected)
            {
                ExitCombat();
            }
        }

        private void ExitCombat()
        {
            playerDetected = false;
            shotsFired = 0;
            nextShotTime = float.PositiveInfinity;
            stateEndsAt = float.NegativeInfinity;
            BeginRetracting();
        }

        private void FireProjectile()
        {
            if (projectileTemplate == null
                || firePoint == null
                || !CanSeePlayer(loseRange))
            {
                return;
            }

            Vector2 aimDirection = (Vector2)(target.position - firePoint.position);
            if (aimDirection.sqrMagnitude <= Mathf.Epsilon)
            {
                aimDirection = mounting == Mounting.Floor ? Vector2.up : Vector2.down;
            }

            EnemyProjectile projectile = Instantiate(
                projectileTemplate,
                firePoint.position,
                Quaternion.identity);
            projectile.Initialize(aimDirection);
            projectile.gameObject.SetActive(true);
        }

        private bool CanSeePlayer(float range)
        {
            if (target == null)
            {
                return false;
            }

            Vector2 origin = bodyCollider.bounds.center;
            Vector2 offset = (Vector2)target.position - origin;
            float distance = offset.magnitude;
            if (distance > range)
            {
                return false;
            }

            if (distance <= Mathf.Epsilon)
            {
                return true;
            }

            ContactFilter2D filter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = worldLayerMask,
                useTriggers = false
            };
            int hitCount = Physics2D.Raycast(
                origin,
                offset / distance,
                filter,
                lineOfSightHits,
                distance);
            for (int i = 0; i < hitCount; i++)
            {
                Collider2D hitCollider = lineOfSightHits[i].collider;
                if (hitCollider == null
                    || hitCollider == bodyCollider
                    || hitCollider.transform == transform
                    || hitCollider.transform.IsChildOf(transform)
                    || hitCollider.transform == target
                    || hitCollider.transform.IsChildOf(target)
                    || hitCollider.GetComponentInParent<DamageableDummy>() != null)
                {
                    continue;
                }

                return false;
            }

            return true;
        }

        private bool TryResolveTarget()
        {
            if (target != null)
            {
                return true;
            }

            if (Time.unscaledTime < nextTargetLookupTime)
            {
                return false;
            }

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                target = player.transform;
                return true;
            }

            nextTargetLookupTime = Time.unscaledTime + Mathf.Max(0.05f, targetRetryInterval);
            return false;
        }

        private void ApplyMounting()
        {
            if (deploymentRoot == null)
            {
                return;
            }

            deploymentRoot.localRotation = mounting == Mounting.Floor
                ? Quaternion.identity
                : Quaternion.Euler(0f, 0f, 180f);
        }

        private void SetDeploymentProgress(float progress)
        {
            deploymentProgress = Mathf.Clamp01(progress);
            if (deploymentRoot == null)
            {
                return;
            }

            Vector3 mountingDirection = mounting == Mounting.Floor
                ? Vector3.up
                : Vector3.down;
            deploymentRoot.localPosition = mountingDirection
                * (Mathf.Max(0f, deploymentDistance) * deploymentProgress);
        }

        private void OnValidate()
        {
            deploymentDistance = Mathf.Max(0f, deploymentDistance);
            deployDuration = Mathf.Max(0f, deployDuration);
            shotsPerBurst = 3;
            shotInterval = Mathf.Max(0f, shotInterval);
            burstCooldown = Mathf.Max(0f, burstCooldown);
            targetRetryInterval = Mathf.Max(0.05f, targetRetryInterval);
            detectionRange = Mathf.Max(0f, detectionRange);
            loseRange = Mathf.Max(detectionRange + 0.01f, loseRange);
            detectionCheckInterval = Mathf.Max(0.02f, detectionCheckInterval);
            ApplyMounting();
        }
    }
}
