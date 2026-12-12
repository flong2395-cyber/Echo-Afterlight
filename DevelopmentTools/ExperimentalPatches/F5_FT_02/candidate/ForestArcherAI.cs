using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(DamageableDummy))]
    public sealed class ForestArcherAI : MonoBehaviour
    {
        public enum ArcherState { Idle, Attack, BackJump, Recovery, Hurt, Death }

        [Header("Target and combat")]
        [SerializeField] private Transform target;
        [SerializeField] private float targetRetryInterval = .5f;
        [SerializeField] private float detectionRange = 25f;
        [SerializeField] private float minAttackRange = 4f;
        [SerializeField] private float maxAttackRange = 20f;
        [SerializeField] private float attackCooldown = .15f;
        [SerializeField] private float attackDuration = 10f / 24f;
        [SerializeField] private EnemyProjectile projectileTemplate;
        [SerializeField] private Transform projectileSpawnPoint;
        [SerializeField] private LayerMask obstructionMask = ~0;

        [Header("Back jump")]
        [SerializeField] private float backJumpDistance = 3.5f;
        [SerializeField] private float backJumpHeight = .8f;
        [SerializeField] private float backJumpDuration = .6f;
        [SerializeField] private float backJumpCooldown = .8f;
        [SerializeField] private float recoveryDuration = .15f;
        [SerializeField] private float minimumJumpDistance = .7f;
        [SerializeField] private float groundProbeDistance = 2f;
        [SerializeField] private float jumpClearance = .04f;

        [Header("Visuals")]
        [SerializeField] private Animator animator;
        [SerializeField] private SpriteRenderer visualRenderer;
        [SerializeField] private bool spriteFacesRightByDefault = true;
        [SerializeField] private string idleState = "Idle";
        [SerializeField] private string attackState = "Attack";
        [SerializeField] private string backJumpState = "BackJump";
        [SerializeField] private string recoveryState = "Recovery";
        [SerializeField] private string hurtState = "Hurt";
        [SerializeField] private string deathState = "Death";
        [SerializeField] private float hurtDuration = .2f;
        [SerializeField] private float deathDelay = .35f;

        private Rigidbody2D body;
        private Collider2D bodyCollider;
        private DamageableDummy damageable;
        private ArcherState state;
        private float nextTargetSearch;
        private float nextAttack;
        private float nextJump;
        private float stateEndsAt;
        private float facing = 1f;
        private float lockedJumpFacing;
        private bool shotFired;
        private bool dead;
        private string playedState;
        private Vector2 plannedJumpDestination;
        private bool airborneHurt;
        private float jumpStartedAt;
        private readonly RaycastHit2D[] queryHits = new RaycastHit2D[16];
        private readonly Collider2D[] overlapHits = new Collider2D[16];

        public ArcherState State => state;
        public float FacingDirection => facing;
        public bool IsJumping => state == ArcherState.BackJump;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            damageable = GetComponent<DamageableDummy>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            Play(idleState);
        }

        private void OnEnable()
        {
            damageable.Damaged += OnDamaged;
            damageable.Died += OnDied;
        }

        private void OnDisable()
        {
            damageable.Damaged -= OnDamaged;
            damageable.Died -= OnDied;
        }

        private void FixedUpdate()
        {
            if (dead) return;
            if (airborneHurt)
            {
                if (!damageable.IsInKnockback && IsGrounded())
                {
                    airborneHurt = false;
                    body.linearVelocity = Vector2.zero; body.gravityScale = 0f; body.bodyType = RigidbodyType2D.Kinematic;
                    stateEndsAt = Time.time + hurtDuration;
                }
                return;
            }
            if (damageable.IsInKnockback || damageable.IsStaggered) return;
            FindTarget();
            if (state == ArcherState.BackJump)
            {
                Vector2 step = body.linearVelocity * Time.fixedDeltaTime + Physics2D.gravity * body.gravityScale * (Time.fixedDeltaTime * Time.fixedDeltaTime);
                if (!IsClearSegment(body.position, body.position + step)) { body.linearVelocity = new Vector2(0f, Mathf.Min(0f, body.linearVelocity.y)); }
                if (Time.time >= stateEndsAt) body.linearVelocity = new Vector2(0f, Mathf.Min(0f, body.linearVelocity.y));
                if (IsGrounded()) EndJump();
                return;
            }
            if (state == ArcherState.Attack)
            {
                float distance = TargetDistance();
                // A target entering the minimum range takes priority over a release which has
                // not happened yet.  Do not otherwise restart an already playing clip.
                if (distance < minAttackRange || distance > maxAttackRange || !HasShotLine())
                {
                    state = ArcherState.Idle; shotFired = false; Play(idleState); return;
                }
                if (Time.time >= stateEndsAt) FinishAttack();
                return;
            }
            if (state == ArcherState.Recovery || state == ArcherState.Hurt)
            {
                if (Time.time >= stateEndsAt)
                {
                    bool completedRecovery = state == ArcherState.Recovery;
                    state = ArcherState.Idle;
                    Play(idleState);
                    if (completedRecovery) EvaluateIdle();
                }
                return;
            }
            EvaluateIdle();
        }

        private void EvaluateIdle()
        {
            if (target == null || TargetDistance() > detectionRange) return;
            UpdateFacing(Mathf.Sign(target.position.x - body.position.x));
            float distance = TargetDistance();
            if (distance < minAttackRange)
            {
                if (Time.time >= nextJump) TryStartBackJump();
                return;
            }
            if (distance <= maxAttackRange && Time.time >= nextAttack && HasShotLine()) StartAttack();
        }

        private void StartAttack()
        {
            state = ArcherState.Attack; shotFired = false; stateEndsAt = Time.time + attackDuration;
            Play(attackState);
        }

        private void FinishAttack()
        {
            // The interval is deliberately measured after the last frame, rather than from
            // the animation start, so every complete 10-frame clip is visible at 24 FPS.
            nextAttack = Time.time + attackCooldown;
            state = ArcherState.Idle;
            Play(idleState);
        }

        // Invoked by the release-frame AnimationEvent. It deliberately repeats all combat checks.
        public void AnimationEvent_FireProjectile()
        {
            if (dead || state != ArcherState.Attack || shotFired || target == null) return;
            float distance = TargetDistance();
            if (distance < minAttackRange || distance > maxAttackRange || !HasShotLine()) return;
            Vector2 origin = GetProjectileOrigin();
            Vector2 direction = ((Vector2)target.position - origin).normalized;
            if (projectileTemplate == null) return;
            EnemyProjectile projectile = Instantiate(projectileTemplate, origin, Quaternion.identity);
            projectile.gameObject.SetActive(true);
            projectile.Initialize(direction);
            shotFired = true;
        }

        private void TryStartBackJump()
        {
            float away = -facing;
            if (!TryFindJumpDestination(away, out Vector2 destination)) return;
            plannedJumpDestination = destination;
            lockedJumpFacing = facing;
            state = ArcherState.BackJump;
            jumpStartedAt = Time.time;
            nextJump = Time.time + backJumpCooldown;
            stateEndsAt = Time.time + backJumpDuration + .08f;
            float gravity = (8f * backJumpHeight) / (backJumpDuration * backJumpDuration);
            float verticalSpeed = gravity * backJumpDuration * .5f;
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = gravity / Mathf.Abs(Physics2D.gravity.y);
            body.linearVelocity = new Vector2((destination.x - body.position.x) / backJumpDuration, verticalSpeed);
            Play(backJumpState);
        }

        private bool TryFindJumpDestination(float direction, out Vector2 destination)
        {
            destination = body.position;
            for (float distance = backJumpDistance; distance >= minimumJumpDistance; distance -= .5f)
            {
                Vector2 candidate = body.position + Vector2.right * direction * distance;
                if (IsSafeArc(candidate) && HasGroundAt(candidate) && IsDestinationFree(candidate)) { destination = candidate; return true; }
            }
            return false;
        }

        private bool IsSafeArc(Vector2 destination)
        {
            Vector2 start = body.position;
            Vector2 previous = start;
            for (int i = 1; i <= 24; i++)
            {
                float t = i / 24f;
                Vector2 next = Vector2.Lerp(start, destination, t) + Vector2.up * (4f * backJumpHeight * t * (1f - t));
                if (!IsClearSegment(previous, next)) return false;
                previous = next;
            }
            return true;
        }

        private bool IsClearSegment(Vector2 from, Vector2 to)
        {
            Bounds bounds = bodyCollider.bounds;
            Vector2 center = from + ((Vector2)bounds.center - body.position);
            Vector2 delta = to - from;
            if (delta.sqrMagnitude < .000001f) return true;
            Vector2 size = (Vector2)bounds.size - Vector2.one * jumpClearance;
            Vector2 direction = delta.normalized;
            float distance = delta.magnitude;
            int count = Physics2D.BoxCast(center, size, 0f, direction, CreateQueryFilter(), queryHits, distance);
            RaycastHit2D[] hits = queryHits;
            if (count == queryHits.Length)
            {
                hits = Physics2D.BoxCastAll(center, size, 0f, direction, distance, obstructionMask);
                count = hits.Length;
            }
            for (int i = 0; i < count; i++)
            {
                RaycastHit2D hit = hits[i];
                if (hit.collider != null && !hit.collider.isTrigger && !hit.collider.transform.IsChildOf(transform) && Vector2.Dot(hit.normal, delta) < -.001f) return false;
            }
            return true;
        }

        private ContactFilter2D CreateQueryFilter()
        {
            return new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = obstructionMask,
                useTriggers = Physics2D.queriesHitTriggers
            };
        }

        private int QueryRay(Vector2 origin, float distance, out RaycastHit2D[] hits)
        {
            int count = Physics2D.Raycast(origin, Vector2.down, CreateQueryFilter(), queryHits, distance);
            hits = queryHits;
            if (count == queryHits.Length)
            {
                hits = Physics2D.RaycastAll(origin, Vector2.down, distance, obstructionMask);
                count = hits.Length;
            }
            return count;
        }

        private bool HasGroundAt(Vector2 point)
        {
            Bounds b = bodyCollider.bounds;
            float foot = point.y + b.min.y - body.position.y;
            for (int footIndex = 0; footIndex < 2; footIndex++)
            {
                float side = footIndex == 0 ? -1f : 1f;
                Vector2 origin = new Vector2(point.x + b.center.x - body.position.x + side * (b.extents.x - jumpClearance), foot + .08f);
                bool supported = false;
                int count = QueryRay(origin, Mathf.Min(groundProbeDistance, .18f), out RaycastHit2D[] hits);
                for (int i = 0; i < count; i++)
                {
                    RaycastHit2D hit = hits[i];
                    if (hit.collider != null && !hit.collider.isTrigger && !hit.collider.transform.IsChildOf(transform) && hit.normal.y > .5f) { supported = true; break; }
                }
                if (!supported) return false;
            }
            return true;
        }

        private bool IsDestinationFree(Vector2 point)
        {
            Bounds b = bodyCollider.bounds;
            Vector2 size = (Vector2)b.size - Vector2.one * jumpClearance;
            Vector2 center = point + ((Vector2)b.center - body.position);
            float bottom = center.y - size.y * .5f;
            int count = Physics2D.OverlapBox(center, size, 0f, CreateQueryFilter(), overlapHits);
            Collider2D[] hits = overlapHits;
            if (count == overlapHits.Length)
            {
                hits = Physics2D.OverlapBoxAll(center, size, 0f, obstructionMask);
                count = hits.Length;
            }
            for (int i = 0; i < count; i++)
            {
                Collider2D hit = hits[i];
                if (hit.isTrigger || hit.transform.IsChildOf(transform)) continue;
                // Physics queries can return touching support even with a small bounds gap.
                // Only disregard it when its entire AABB is below the destination box.
                if (hit.bounds.max.y <= bottom) continue;
                return false;
            }
            return true;
        }

        private bool IsGrounded()
        {
            if (body.linearVelocity.y > .05f || Time.time < jumpStartedAt + .12f) return false;
            Bounds b = bodyCollider.bounds;
            int count = QueryRay(b.center, b.extents.y + .08f, out RaycastHit2D[] hits);
            for (int i = 0; i < count; i++)
            {
                RaycastHit2D hit = hits[i];
                if (hit.collider != null && !hit.collider.isTrigger && !hit.collider.transform.IsChildOf(transform) && hit.normal.y > .5f) return true;
            }
            return false;
        }

        private void EndJump()
        {
            body.linearVelocity = Vector2.zero; body.gravityScale = 0f; body.bodyType = RigidbodyType2D.Kinematic;
            facing = lockedJumpFacing; ApplyFacing(); state = ArcherState.Recovery;
            stateEndsAt = Time.time + recoveryDuration; Play(recoveryState);
        }

        private bool HasShotLine()
        {
            if (target == null) return false;
            Vector2 origin = GetProjectileOrigin();
            Vector2 delta = (Vector2)target.position - origin;
            // The mask intentionally includes terrain, but a ray starting at the bow must not
            // be blocked by the archer hierarchy itself.  Raycast (first-hit only) previously
            // treated a self collider as an obstruction in layouts where the muzzle overlapped
            // the body bounds.
            foreach (RaycastHit2D hit in Physics2D.RaycastAll(origin, delta.normalized, delta.magnitude, obstructionMask))
            {
                if (hit.collider == null || hit.collider.isTrigger || hit.collider.transform.IsChildOf(transform)) continue;
                return hit.collider.transform == target || hit.collider.GetComponentInParent<PlayerHealth>() != null;
            }
            return true;
        }

        private float TargetDistance() => target == null ? float.PositiveInfinity : Mathf.Abs(target.position.x - body.position.x);
        private Vector2 GetProjectileOrigin()
        {
            if (projectileSpawnPoint == null) return body.position;
            Vector3 local = transform.InverseTransformPoint(projectileSpawnPoint.position);
            local.x = Mathf.Abs(local.x) * facing;
            return transform.TransformPoint(local);
        }
        private void FindTarget()
        {
            if (target != null || Time.time < nextTargetSearch) return;
            nextTargetSearch = Time.time + targetRetryInterval;
            GameObject player = GameObject.FindGameObjectWithTag("Player"); if (player != null) target = player.transform;
        }
        private void UpdateFacing(float direction) { if (state == ArcherState.BackJump || Mathf.Approximately(direction, 0f)) return; facing = direction; ApplyFacing(); }
        private void ApplyFacing() { if (visualRenderer != null) visualRenderer.flipX = spriteFacesRightByDefault ? facing < 0f : facing > 0f; }
        private void Play(string stateName) { if (animator == null || playedState == stateName) return; playedState = stateName; animator.Play(stateName, 0, 0f); }
        private void OnDamaged(DamageInfo _) { if (dead) return; if (state == ArcherState.BackJump) { airborneHurt = true; body.linearVelocity = Vector2.zero; } state = ArcherState.Hurt; stateEndsAt = Time.time + hurtDuration; Play(hurtState); }
        private void OnDied() { dead = true; body.linearVelocity = Vector2.zero; body.gravityScale = 0f; body.bodyType = RigidbodyType2D.Kinematic; state = ArcherState.Death; Play(deathState); Destroy(gameObject, deathDelay); }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(transform.position, detectionRange);
            Gizmos.color = Color.red; Gizmos.DrawWireSphere(transform.position, minAttackRange);
            Gizmos.color = Color.green; Gizmos.DrawWireSphere(transform.position, maxAttackRange);
            if (projectileSpawnPoint != null) { Gizmos.color = Color.cyan; Gizmos.DrawSphere(projectileSpawnPoint.position, .06f); }
            Gizmos.color = Color.magenta; Gizmos.DrawLine(transform.position, plannedJumpDestination);
        }
    }
}
