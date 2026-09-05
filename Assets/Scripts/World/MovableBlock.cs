using UnityEngine;

namespace EchoAfterlight.World
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class MovableBlock : MonoBehaviour, EchoAfterlight.Gameplay.IBugCrawlerObstacle
    {
        private const float ActorContactTolerance = 0.05f;

        [SerializeField] private float maxHorizontalSpeed = 3.5f;
        [SerializeField] private float normalDeceleration = 8f;
        [Range(0f, 1f)]
        [SerializeField] private float slipperyDecelerationMultiplier = 0.2f;
        [SerializeField] private float groundProbeDistance = 0.08f;

        [Header("Toxic Water")]
        [SerializeField, Min(0f)] private float floatDuration = 4f;
        [SerializeField, Min(0.01f)] private float sinkSpeed = 0.8f;

        public enum WaterState { None, Entering, Floating, Sinking, Submerged }
        public WaterState CurrentWaterState { get; private set; }

        private readonly RaycastHit2D[] groundHits = new RaycastHit2D[8];
        private readonly Collider2D[] nearbyActors = new Collider2D[8];
        private Rigidbody2D body;
        private BoxCollider2D blockCollider;
        private bool horizontalLockedByNonPlayer;
        private ToxicWater water;
        private float gravityBeforeWater;
        private RigidbodyConstraints2D constraintsBeforeWater;
        private float floatEndsAt;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            blockCollider = GetComponent<BoxCollider2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.useFullKinematicContacts = false;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            blockCollider.isTrigger = false;
        }

        private void FixedUpdate()
        {
            UpdateHorizontalPushLock();

            UpdateWaterState();

            Vector2 velocity = body.linearVelocity;
            velocity.x = Mathf.Clamp(
                velocity.x,
                -maxHorizontalSpeed,
                maxHorizontalSpeed);

            // Reuse dry-ground drag in water so a small push does not leave the platform drifting.
            if (TryGetGroundSurface(out SurfaceType surfaceType)
                || CurrentWaterState == WaterState.Floating
                || CurrentWaterState == WaterState.Sinking
                || CurrentWaterState == WaterState.Submerged)
            {
                float decelerationMultiplier = surfaceType == SurfaceType.Slippery
                    ? slipperyDecelerationMultiplier
                    : 1f;
                velocity.x = Mathf.MoveTowards(
                    velocity.x,
                    0f,
                    normalDeceleration * decelerationMultiplier * Time.fixedDeltaTime);
            }

            // The block may fall or be carried by a platform, but it never keeps
            // an upward launch imparted by a collision from below.
            velocity.y = Mathf.Min(velocity.y, 0f);
            if (CurrentWaterState == WaterState.Floating)
            {
                velocity.y = 0f;
            }
            else if (CurrentWaterState == WaterState.Sinking
                || CurrentWaterState == WaterState.Submerged)
            {
                velocity.y = -sinkSpeed;
            }
            if (horizontalLockedByNonPlayer)
            {
                velocity.x = 0f;
            }

            body.linearVelocity = velocity;
        }

        public void EnterWater(ToxicWater source)
        {
            if (water != null || !isActiveAndEnabled || source == null
                || body.bodyType != RigidbodyType2D.Dynamic)
            {
                return;
            }

            water = source;
            gravityBeforeWater = body.gravityScale;
            constraintsBeforeWater = body.constraints;
            CurrentWaterState = WaterState.Entering;
            // A block placed fully underwater must not teleport up to the surface.
            if (blockCollider.bounds.max.y <= water.SurfaceY)
            {
                BeginSinking();
            }
        }

        public void ExitWater(ToxicWater source)
        {
            if (water == source && CurrentWaterState != WaterState.None)
            {
                RestoreDryPhysics();
            }
        }

        private void UpdateWaterState()
        {
            if (CurrentWaterState == WaterState.None)
            {
                return;
            }
            if (water == null || !water.Contains(blockCollider))
            {
                RestoreDryPhysics();
                return;
            }

            if (CurrentWaterState == WaterState.Entering)
            {
                // 60% of the block remains above water. Account for collider offset and scale.
                Bounds bounds = blockCollider.bounds;
                float targetY = water.SurfaceY + bounds.size.y * 0.1f
                    - (bounds.center.y - body.position.y);
                float nextY = body.position.y + Mathf.Min(0f,
                    body.linearVelocity.y + Physics2D.gravity.y * body.gravityScale * Time.fixedDeltaTime)
                    * Time.fixedDeltaTime;
                if (nextY <= targetY)
                {
                    body.gravityScale = 0f;
                    // Let the solver stop the final descent; never teleport through a solid ledge.
                    float remainingDescent = Mathf.Max(0f, body.position.y - targetY);
                    body.linearVelocity = new Vector2(body.linearVelocity.x,
                        -remainingDescent / Time.fixedDeltaTime);
                    if (remainingDescent <= 0.001f)
                    {
                        body.constraints |= RigidbodyConstraints2D.FreezePositionY;
                        floatEndsAt = Time.fixedTime + floatDuration;
                        CurrentWaterState = WaterState.Floating;
                    }
                }
            }

            if (CurrentWaterState == WaterState.Floating && Time.fixedTime >= floatEndsAt)
            {
                BeginSinking();
            }
            if (CurrentWaterState == WaterState.Sinking && blockCollider.bounds.max.y < water.SurfaceY)
            {
                CurrentWaterState = WaterState.Submerged;
            }
        }

        private void BeginSinking()
        {
            body.gravityScale = 0f;
            body.constraints &= ~RigidbodyConstraints2D.FreezePositionY;
            CurrentWaterState = WaterState.Sinking;
        }

        private void RestoreDryPhysics()
        {
            body.gravityScale = gravityBeforeWater;
            body.constraints = constraintsBeforeWater;
            horizontalLockedByNonPlayer = (body.constraints & RigidbodyConstraints2D.FreezePositionX) != 0;
            water = null;
            floatEndsAt = 0f;
            CurrentWaterState = WaterState.None;
        }

        private void OnDisable()
        {
            if (body != null && CurrentWaterState != WaterState.None)
            {
                RestoreDryPhysics();
            }
        }

        private void UpdateHorizontalPushLock()
        {
            Bounds blockBounds = blockCollider.bounds;
            Vector2 overlapSize = new Vector2(blockBounds.size.x, blockBounds.size.y)
                + Vector2.one * (ActorContactTolerance * 2f);
            int overlapCount = Physics2D.OverlapBox(
                blockBounds.center,
                overlapSize,
                0f,
                CreateSolidFilter(),
                nearbyActors);
            bool playerAtSide = false;
            bool nonPlayerBodyAtSide = false;

            for (int i = 0; i < overlapCount; i++)
            {
                Collider2D candidate = nearbyActors[i];
                Rigidbody2D candidateBody = candidate != null
                    ? candidate.attachedRigidbody
                    : null;
                if (candidateBody == null
                    || candidateBody == body
                    || !IsLateralContact(blockBounds, candidate.bounds))
                {
                    continue;
                }

                if (candidateBody.CompareTag("Player"))
                {
                    playerAtSide = true;
                }
                else
                {
                    nonPlayerBodyAtSide = true;
                }
            }

            SetHorizontalPushLock(nonPlayerBodyAtSide && !playerAtSide);
        }

        private static bool IsLateralContact(Bounds blockBounds, Bounds actorBounds)
        {
            float verticalOverlap = Mathf.Min(blockBounds.max.y, actorBounds.max.y)
                - Mathf.Max(blockBounds.min.y, actorBounds.min.y);
            if (verticalOverlap <= ActorContactTolerance)
            {
                return false;
            }

            float directionTowardBlock = Mathf.Sign(
                blockBounds.center.x - actorBounds.center.x);
            if (Mathf.Approximately(directionTowardBlock, 0f))
            {
                return false;
            }

            float horizontalGap = directionTowardBlock > 0f
                ? blockBounds.min.x - actorBounds.max.x
                : actorBounds.min.x - blockBounds.max.x;
            return horizontalGap <= ActorContactTolerance;
        }

        private void SetHorizontalPushLock(bool shouldLock)
        {
            if (horizontalLockedByNonPlayer == shouldLock)
            {
                return;
            }

            horizontalLockedByNonPlayer = shouldLock;
            body.constraints = shouldLock
                ? body.constraints | RigidbodyConstraints2D.FreezePositionX
                : body.constraints & ~RigidbodyConstraints2D.FreezePositionX;
            if (shouldLock)
            {
                body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
            }
        }

        private bool TryGetGroundSurface(out SurfaceType surfaceType)
        {
            int hitCount = blockCollider.Cast(
                Vector2.down,
                CreateSolidFilter(),
                groundHits,
                groundProbeDistance);
            float nearestDistance = float.PositiveInfinity;
            surfaceType = SurfaceType.Normal;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit2D hit = groundHits[i];
                if (hit.collider == null
                    || hit.collider == blockCollider
                    || hit.normal.y < 0.5f
                    || hit.distance >= nearestDistance)
                {
                    continue;
                }

                nearestDistance = hit.distance;
                surfaceType = SurfaceModifier.GetSurfaceType(hit.collider);
            }

            return nearestDistance < float.PositiveInfinity;
        }

        private static ContactFilter2D CreateSolidFilter()
        {
            return new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = Physics2D.AllLayers,
                useTriggers = false
            };
        }

        private void OnValidate()
        {
            maxHorizontalSpeed = Mathf.Max(0f, maxHorizontalSpeed);
            normalDeceleration = Mathf.Max(0f, normalDeceleration);
            slipperyDecelerationMultiplier = Mathf.Clamp01(slipperyDecelerationMultiplier);
            groundProbeDistance = Mathf.Max(0.01f, groundProbeDistance);
            floatDuration = Mathf.Max(0f, floatDuration);
            sinkSpeed = Mathf.Max(0.01f, sinkSpeed);
        }
    }
}
