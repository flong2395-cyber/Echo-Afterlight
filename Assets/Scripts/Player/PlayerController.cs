using System;
using System.Collections.Generic;
using EchoAfterlight.Core;
using EchoAfterlight.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EchoAfterlight.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(PlayerAbilitySystem))]
    [RequireComponent(typeof(PlayerEnergy))]
    public sealed class PlayerController : MonoBehaviour, IDashState, IDamageControlLock, IWaterMovementTarget
    {
        private const float TeleportCollisionSkin = 0.02f;
        private const float TeleportFlashDuration = 0.1f;

        [Header("Movement")]
        [SerializeField] private float maxMoveSpeed = 7f;
        [SerializeField] private float groundAcceleration = 45f;
        [SerializeField] private float groundDeceleration = 55f;
        [SerializeField] private float airAcceleration = 25f;
        [SerializeField] private float airDeceleration = 15f;

        [Header("Surface Movement")]
        [Range(0f, 1f)]
        [SerializeField] private float slipperyGroundDecelerationMultiplier = 0.25f;
        [Min(1f)]
        [SerializeField] private float slipperyWallSlideSpeedMultiplier = 2.5f;

        [Header("Jump")]
        [SerializeField] private float jumpForce = 12f;
        [SerializeField] private float coyoteTime = 0.12f;
        [SerializeField] private float jumpBufferTime = 0.12f;
        [SerializeField] private float jumpCutMultiplier = 0.5f;
        [SerializeField] private float fallGravityMultiplier = 1.75f;

        [Header("Dash")]
        [SerializeField] private float dashSpeed = 16f;
        [SerializeField] private float dashDuration = 0.15f;
        [SerializeField] private float dashCooldown = 0.35f;
        [SerializeField] private float dashNoiseRadius = 5f;
        [SerializeField] private Transform dashFeedbackVisual;

        [Header("Water Movement")]
        [SerializeField, Range(0f, 1f)] private float waterGravityMultiplier = 0.25f;
        [SerializeField, Min(0f)] private float maxWaterSinkSpeed = 2f;
        [SerializeField, Range(0f, 1f)] private float waterMaxSpeedMultiplier = 0.55f;
        [SerializeField, Range(0f, 1f)] private float waterAccelerationMultiplier = 0.5f;
        [SerializeField, Range(0f, 1f)] private float waterJumpMultiplier = 0.45f;
        [SerializeField, Range(0f, 1f)] private float waterDashSpeedMultiplier = 0.65f;

        [Header("Wall")]
        [SerializeField] private float wallSlideSpeed = 2.5f;
        [SerializeField] private float wallJumpHorizontalForce = 8f;
        [SerializeField] private float wallJumpVerticalForce = 12f;
        [SerializeField] private float wallJumpControlLockTime = 0.15f;
        [SerializeField] private float wallCheckDistance = 0.08f;
        [SerializeField] private LayerMask wallLayerMask = ~0;

        [Header("Ground Check")]
        [SerializeField] private float groundCheckDistance = 0.08f;
        [SerializeField] private LayerMask groundLayerMask = ~0;

        [Header("Hard Landing")]
        [SerializeField] private float hardLandingMinFallSpeed = 8f;
        [SerializeField] private float hardLandingMinFallDistance = 3f;
        [SerializeField] private float hardLandingNoiseRadius = 6f;

        [Header("Ground Slam")]
        [SerializeField] private Transform groundSlamFeedbackVisual;
        [SerializeField] private float groundSlamFallSpeed = 22f;
        [SerializeField] private int groundSlamDamage = 2;
        [SerializeField] private float groundSlamImpactWidth = 3.5f;
        [SerializeField] private float groundSlamImpactHeight = 1f;
        [SerializeField] private float groundSlamKnockback = 1.8f;
        [SerializeField] private float groundSlamStagger = 0.2f;
        [SerializeField] private float groundSlamRecovery = 0.25f;
        [SerializeField] private Color groundSlamFallColor = new Color(0.15f, 0.8f, 1f, 0.65f);
        [SerializeField] private Color groundSlamImpactColor = new Color(0.8f, 1f, 1f, 1f);

        [Header("Teleport")]
        [SerializeField] private float doubleTapWindow = 0.25f;
        [SerializeField] private float teleportDistance = 4f;
        [SerializeField] private float teleportSearchStep = 0.25f;
        [SerializeField] private float minimumTeleportDistance = 2f;
        [SerializeField] private float teleportCooldown = 20f;
        [SerializeField] private float teleportEnergyCost = 40f;
        [SerializeField] private Color teleportFlashColor = new Color(0.55f, 1f, 1f, 0.9f);

        public float FacingDirection => lastHorizontalDirection;
        public bool IsDashing => isDashing;
        public bool IsWallSliding => wallSlideDirection != 0;
        public int WallSlideDirection => wallSlideDirection;
        public bool IsWallJumping => wallJumpDirection != 0 && Time.time < horizontalControlLockedUntil;
        public int WallJumpDirection => wallJumpDirection;
        public event Action Jumped;
        public event Action<int> WallJumped;
        public event Action Landed;
        public float DashDirection => dashDirection;
        public float DashProgress => isDashing && dashDuration > 0f
            ? Mathf.Clamp01(1f - (dashEndTime - Time.time) / dashDuration)
            : 0f;
        public Transform DashFeedbackVisual => dashFeedbackVisual;
        public bool IsGroundedForAbilities => IsGrounded();
        public bool IsControlLocked => isExternalControlLocked
            || Time.unscaledTime < damageControlLockedUntil
            || Time.time < horizontalControlLockedUntil;
        public bool IsVisualControlLocked => isExternalControlLocked
            || Time.unscaledTime < damageControlLockedUntil;
        public bool IsExternalControlLocked => isExternalControlLocked;
        public bool IsGroundSlamActive => isGroundSlamActive;
        public bool IsGroundSlamRecovering => Time.unscaledTime < groundSlamRecoveryUntil;
        public bool IsInToxicWater => waterVolumes.Count > 0;
        public int GroundSlamDamage => groundSlamDamage;
        public float GroundSlamImpactWidth => groundSlamImpactWidth;
        public float GroundSlamImpactHeight => groundSlamImpactHeight;
        public float GroundSlamKnockback => groundSlamKnockback;
        public float GroundSlamStagger => groundSlamStagger;
        public event Action GroundSlamStarted;
        public event Action<Vector2> GroundSlamImpacted;

        private readonly RaycastHit2D[] groundHits = new RaycastHit2D[4];
        private readonly RaycastHit2D[] wallHits = new RaycastHit2D[4];
        private readonly System.Collections.Generic.List<Collider2D> teleportOverlapResults =
            new System.Collections.Generic.List<Collider2D>(8);
        private readonly HashSet<object> waterVolumes = new HashSet<object>();

        private Rigidbody2D body;
        private Collider2D bodyCollider;
        private PlayerAbilitySystem playerAbilitySystem;
        private PlayerEnergy playerEnergy;
        private PlayerCombat playerCombat;
        private SpriteRenderer groundSlamFeedbackRenderer;
        private InputAction moveAction;
        private InputAction jumpAction;
        private InputAction dashAction;
        private InputAction teleportLeftAction;
        private InputAction teleportRightAction;
        private Transform teleportOriginFeedbackVisual;
        private Transform teleportDestinationFeedbackVisual;
        private float defaultGravityScale;
        private float lastGroundedTime = float.NegativeInfinity;
        private float lastJumpPressedTime = float.NegativeInfinity;
        private float lastHorizontalDirection = 1f;
        private float dashDirection;
        private float dashEndTime;
        private float nextDashTime;
        private float horizontalControlLockedUntil = float.NegativeInfinity;
        private float damageControlLockedUntil = float.NegativeInfinity;
        private bool jumpCutRequested;
        private bool dashRequested;
        private bool isExternalControlLocked;
        private bool isDashing;
        private int wallSlideDirection;
        private int wallJumpDirection;
        private bool isGroundSlamActive;
        private bool wasGrounded;
        private bool suppressLandingForNextGroundCheck;
        private bool hasRecordedFallStart;
        private float fallStartY;
        private float lastAirborneVerticalVelocity;
        private float groundSlamRecoveryUntil = float.NegativeInfinity;
        private float groundSlamVisualHideAt = float.NegativeInfinity;
        private float lastTeleportLeftTapTime = float.NegativeInfinity;
        private float lastTeleportRightTapTime = float.NegativeInfinity;
        private float nextTeleportTime = float.NegativeInfinity;
        private float teleportFeedbackHideAt = float.NegativeInfinity;
        private Vector2 pendingExternalMovement;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            playerAbilitySystem = GetComponent<PlayerAbilitySystem>();
            playerEnergy = GetComponent<PlayerEnergy>();
            playerCombat = GetComponent<PlayerCombat>();
            defaultGravityScale = body.gravityScale;
            SetDashFeedbackVisible(false);
            if (groundSlamFeedbackVisual != null)
            {
                groundSlamFeedbackRenderer = groundSlamFeedbackVisual.GetComponent<SpriteRenderer>();
            }
            SetGroundSlamFeedbackVisible(false);
            CreateTeleportFeedbackVisuals();

            moveAction = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            moveAction.AddCompositeBinding("2DVector")
                .With("Left", "<Keyboard>/a")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/d")
                .With("Right", "<Keyboard>/rightArrow");
            moveAction.AddBinding("<Gamepad>/leftStick");

            jumpAction = new InputAction("Jump", InputActionType.Button);
            jumpAction.AddBinding("<Keyboard>/space");
            jumpAction.AddBinding("<Gamepad>/buttonSouth");

            dashAction = new InputAction("Dash", InputActionType.Button);
            dashAction.AddBinding("<Keyboard>/leftShift");
            dashAction.AddBinding("<Keyboard>/rightShift");
            dashAction.AddBinding("<Gamepad>/buttonEast");

            teleportLeftAction = new InputAction("Teleport Left", InputActionType.Button, "<Keyboard>/a");
            teleportRightAction = new InputAction("Teleport Right", InputActionType.Button, "<Keyboard>/d");
        }

        private void OnEnable()
        {
            wasGrounded = IsGrounded();
            hasRecordedFallStart = false;
            lastAirborneVerticalVelocity = body != null ? body.linearVelocity.y : 0f;
            suppressLandingForNextGroundCheck = false;
            moveAction.Enable();
            jumpAction.Enable();
            dashAction.Enable();
            teleportLeftAction.Enable();
            teleportRightAction.Enable();
            jumpAction.performed += OnJumpPerformed;
            jumpAction.canceled += OnJumpCanceled;
            dashAction.performed += OnDashPerformed;
            teleportLeftAction.performed += OnTeleportLeftPerformed;
            teleportRightAction.performed += OnTeleportRightPerformed;
        }

        private void OnDisable()
        {
            teleportRightAction.performed -= OnTeleportRightPerformed;
            teleportLeftAction.performed -= OnTeleportLeftPerformed;
            dashAction.performed -= OnDashPerformed;
            jumpAction.canceled -= OnJumpCanceled;
            jumpAction.performed -= OnJumpPerformed;
            dashAction.Disable();
            jumpAction.Disable();
            moveAction.Disable();
            teleportRightAction.Disable();
            teleportLeftAction.Disable();
            isDashing = false;
            wallSlideDirection = 0;
            wallJumpDirection = 0;
            dashRequested = false;
            isGroundSlamActive = false;
            groundSlamRecoveryUntil = float.NegativeInfinity;
            SetDashFeedbackVisible(false);
            SetGroundSlamFeedbackVisible(false);
            SetTeleportFeedbackVisible(false);
            ResetTeleportInput();
            nextTeleportTime = float.NegativeInfinity;
            pendingExternalMovement = Vector2.zero;

            if (body != null)
            {
                body.gravityScale = defaultGravityScale;
            }

            waterVolumes.Clear();
        }

        private void OnDestroy()
        {
            DestroyTeleportFeedbackVisual(teleportOriginFeedbackVisual);
            DestroyTeleportFeedbackVisual(teleportDestinationFeedbackVisual);
        }

        private void FixedUpdate()
        {
            wallSlideDirection = 0;
            ApplyExternalMovement();
            bool grounded = IsGrounded(out SurfaceType groundSurface);
            bool landedThisStep = !wasGrounded && grounded;
            if (!grounded)
            {
                if (body.linearVelocity.y < 0f)
                {
                    if (!hasRecordedFallStart)
                    {
                        fallStartY = transform.position.y;
                        hasRecordedFallStart = true;
                    }

                    lastAirborneVerticalVelocity = body.linearVelocity.y;
                }
            }
            else
            {
                float landingY = transform.position.y;
                float fallDistance = hasRecordedFallStart ? fallStartY - landingY : 0f;
                if (!wasGrounded
                    && hasRecordedFallStart
                    && lastAirborneVerticalVelocity <= -hardLandingMinFallSpeed
                    && fallDistance >= hardLandingMinFallDistance)
                {
                    NoiseEmitter.Emit(transform.position, hardLandingNoiseRadius, NoisePriority.HardLanding);
                }

                hasRecordedFallStart = false;
            }

            if (landedThisStep
                && !suppressLandingForNextGroundCheck
                && !isExternalControlLocked
                && lastAirborneVerticalVelocity < 0f)
            {
                Landed?.Invoke();
            }

            if (grounded)
            {
                // Do not let an old descent velocity turn a one-frame ground-check
                // irregularity into a second landing event.
                lastAirborneVerticalVelocity = 0f;
            }

            suppressLandingForNextGroundCheck = false;

            wasGrounded = grounded;
            if (grounded)
            {
                lastGroundedTime = Time.time;
            }

            if (isExternalControlLocked)
            {
                dashRequested = false;
                body.linearVelocity = Vector2.zero;
                return;
            }

            if (isGroundSlamActive)
            {
                dashRequested = false;
                if (grounded)
                {
                    CompleteGroundSlam();
                }
                else
                {
                    ApplyGroundSlamFall();
                }

                return;
            }

            Vector2 moveInput = moveAction.ReadValue<Vector2>();
            UpdateLastHorizontalDirection(moveInput.x);

            if (playerCombat != null && playerCombat.IsEnergyShieldActive)
            {
                if (!grounded)
                {
                    playerCombat.CancelEnergyShield();
                }
                else
                {
                    dashRequested = false;
                    body.linearVelocity = Vector2.zero;
                    return;
                }
            }

            if (IsGroundSlamRecovering)
            {
                dashRequested = false;
                body.linearVelocity = Vector2.zero;
                return;
            }

            if (dashRequested)
            {
                if (TryStartGroundSlam())
                {
                    dashRequested = false;
                    return;
                }

                TryStartDash(moveInput.x);
            }

            dashRequested = false;

            if (isDashing)
            {
                ApplyDash();
                return;
            }

            int wallDirection = GetWallDirection(out SurfaceType wallSurface);
            bool wallSliding = ShouldWallSlide(grounded, moveInput.x, wallDirection);
            bool canWallJump = !grounded
                && wallDirection != 0
                && body.linearVelocity.y <= 0f;

            if (Time.time >= horizontalControlLockedUntil
                && Time.unscaledTime >= damageControlLockedUntil)
            {
                ApplyHorizontalMovement(moveInput.x, grounded, groundSurface);
            }

            if (canWallJump && HasBufferedJumpInput())
            {
                WallJump(wallDirection);
                wallSliding = false;
            }
            else if (CanUseBufferedJump())
            {
                Jump();
            }

            // Expose the existing slide decision after jump input is resolved.
            wallSlideDirection = wallSliding && body.linearVelocity.y <= 0f ? wallDirection : 0;
            if (wallSliding)
            {
                ApplyWallSlide(wallSurface);
            }

            ApplyJumpCut();
            ApplyFallGravity(wallSliding);
        }

        private void OnJumpPerformed(InputAction.CallbackContext context)
        {
            if (IsControlLocked
                || isGroundSlamActive
                || IsGroundSlamRecovering
                || IsEnergyShieldActive)
            {
                return;
            }

            lastJumpPressedTime = Time.time;
        }

        private void OnJumpCanceled(InputAction.CallbackContext context)
        {
            if (IsControlLocked
                || isGroundSlamActive
                || IsGroundSlamRecovering
                || IsEnergyShieldActive)
            {
                return;
            }

            jumpCutRequested = true;
        }

        private void OnDashPerformed(InputAction.CallbackContext context)
        {
            if (IsControlLocked
                || isGroundSlamActive
                || IsGroundSlamRecovering
                || IsEnergyShieldActive)
            {
                dashRequested = false;
                return;
            }

            if (TryStartGroundSlam())
            {
                return;
            }

            dashRequested = true;
        }

        private void OnTeleportLeftPerformed(InputAction.CallbackContext context)
        {
            RegisterTeleportTap(-1f, ref lastTeleportLeftTapTime);
        }

        private void OnTeleportRightPerformed(InputAction.CallbackContext context)
        {
            RegisterTeleportTap(1f, ref lastTeleportRightTapTime);
        }

        private void RegisterTeleportTap(float direction, ref float lastTapTime)
        {
            if (!CanAttemptTeleport())
            {
                lastTapTime = float.NegativeInfinity;
                return;
            }

            float now = Time.unscaledTime;
            if (now - lastTapTime > Mathf.Max(0f, doubleTapWindow))
            {
                lastTapTime = now;
                return;
            }

            lastTapTime = float.NegativeInfinity;
            TryTeleport(direction, now);
        }

        private bool CanAttemptTeleport()
        {
            return playerAbilitySystem.IsUnlocked(PlayerAbilityId.Teleport)
                && playerEnergy.HasEnergy(teleportEnergyCost)
                && Time.unscaledTime >= nextTeleportTime
                && !IsControlLocked
                && !dashRequested
                && !isDashing
                && !isGroundSlamActive
                && !IsGroundSlamRecovering
                && !IsEnergyShieldActive;
        }

        private bool IsEnergyShieldActive => playerCombat != null && playerCombat.IsEnergyShieldActive;

        private void TryTeleport(float direction, float now)
        {
            Vector2 origin = body.position;
            if (!TryFindTeleportDestination(origin, direction, out Vector2 destination))
            {
                return;
            }

            if (!playerEnergy.TrySpendEnergy(teleportEnergyCost))
            {
                return;
            }

            ShowTeleportFeedback(origin, destination, now);
            body.position = destination;
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
            suppressLandingForNextGroundCheck = true;
            nextTeleportTime = now + Mathf.Max(0f, teleportCooldown);
            ResetTeleportInput();
        }

        private bool TryFindTeleportDestination(
            Vector2 origin,
            float direction,
            out Vector2 destination)
        {
            float maximumDistance = Mathf.Max(0f, teleportDistance);
            float minimumDistance = Mathf.Clamp(minimumTeleportDistance, 0f, maximumDistance);
            float searchStep = Mathf.Max(0.01f, teleportSearchStep);
            if (maximumDistance <= 0f)
            {
                destination = origin;
                return false;
            }

            float distance = maximumDistance;
            while (true)
            {
                Vector2 candidate = origin + Vector2.right * (Mathf.Sign(direction) * distance);
                if (IsTeleportDestinationValid(candidate))
                {
                    destination = candidate;
                    return true;
                }

                if (distance <= minimumDistance)
                {
                    break;
                }

                distance = Mathf.Max(minimumDistance, distance - searchStep);
            }

            destination = origin;
            return false;
        }

        private bool IsTeleportDestinationValid(Vector2 candidatePosition)
        {
            Bounds bounds = bodyCollider.bounds;
            Vector2 displacement = candidatePosition - body.position;
            Vector2 candidateCenter = (Vector2)bounds.center + displacement;
            Vector2 candidateSize = new Vector2(
                Mathf.Max(0.01f, bounds.size.x - TeleportCollisionSkin),
                Mathf.Max(0.01f, bounds.size.y - TeleportCollisionSkin));

            return IsTeleportVolumeClear(candidateCenter, candidateSize);
        }

        private bool IsTeleportVolumeClear(Vector2 candidateCenter, Vector2 candidateSize)
        {
            teleportOverlapResults.Clear();
            Physics2D.OverlapBox(
                candidateCenter,
                candidateSize,
                0f,
                CreateWorldFilter(),
                teleportOverlapResults);

            for (int i = 0; i < teleportOverlapResults.Count; i++)
            {
                Collider2D overlap = teleportOverlapResults[i];
                if (overlap == null
                    || overlap.transform == transform
                    || overlap.transform.IsChildOf(transform))
                {
                    continue;
                }

                return false;
            }

            return true;
        }

        private void ResetTeleportInput()
        {
            lastTeleportLeftTapTime = float.NegativeInfinity;
            lastTeleportRightTapTime = float.NegativeInfinity;
        }

        private bool TryStartGroundSlam()
        {
            Vector2 moveInput = moveAction.ReadValue<Vector2>();
            if (!playerAbilitySystem.IsUnlocked(PlayerAbilityId.GroundSlam)
                || isGroundSlamActive
                || isDashing
                || IsEnergyShieldActive
                || IsGroundSlamRecovering
                || IsGrounded()
                || !IsGroundSlamDownInputHeld(moveInput))
            {
                return false;
            }

            dashRequested = false;
            isGroundSlamActive = true;
            lastJumpPressedTime = float.NegativeInfinity;
            jumpCutRequested = false;
            body.gravityScale = 0f;
            body.linearVelocity = new Vector2(0f, -Mathf.Abs(groundSlamFallSpeed));
            ShowGroundSlamFallVisual();
            GroundSlamStarted?.Invoke();
            return true;
        }

        private static bool IsGroundSlamDownInputHeld(Vector2 moveInput)
        {
            bool keyboardDown = Keyboard.current != null && Keyboard.current.sKey.isPressed;
            return keyboardDown || moveInput.y <= -0.5f;
        }

        private void ApplyGroundSlamFall()
        {
            body.gravityScale = 0f;
            body.linearVelocity = new Vector2(0f, -Mathf.Abs(groundSlamFallSpeed));
        }

        private void CompleteGroundSlam()
        {
            isGroundSlamActive = false;
            body.gravityScale = defaultGravityScale;
            body.linearVelocity = Vector2.zero;
            groundSlamRecoveryUntil = Time.unscaledTime + Mathf.Max(0f, groundSlamRecovery);
            ShowGroundSlamImpactVisual();
            GroundSlamImpacted?.Invoke(transform.position);
        }

        public void ApplyPogoBounce(float verticalVelocity)
        {
            if (verticalVelocity <= 0f)
            {
                return;
            }

            body.linearVelocity = new Vector2(body.linearVelocity.x, verticalVelocity);
            jumpCutRequested = false;
        }

        public void AddExternalMovement(Vector2 displacement)
        {
            if (displacement.sqrMagnitude <= Mathf.Epsilon)
            {
                return;
            }

            pendingExternalMovement += displacement;
        }

        private void ApplyExternalMovement()
        {
            Vector2 movement = pendingExternalMovement;
            pendingExternalMovement = Vector2.zero;
            if (body == null || movement.sqrMagnitude <= Mathf.Epsilon)
            {
                return;
            }

            body.position += movement;
        }

        public void CancelGroundSlam()
        {
            if (!isGroundSlamActive && !IsGroundSlamRecovering)
            {
                return;
            }

            isGroundSlamActive = false;
            groundSlamRecoveryUntil = float.NegativeInfinity;
            groundSlamVisualHideAt = float.NegativeInfinity;
            body.gravityScale = defaultGravityScale;
            body.linearVelocity = Vector2.zero;
            SetGroundSlamFeedbackVisible(false);
        }

        public void ApplyDamageControlLock(float duration)
        {
            damageControlLockedUntil = duration > 0f
                ? Time.unscaledTime + duration
                : float.NegativeInfinity;
        }

        public void SetExternalControlLocked(bool locked)
        {
            isExternalControlLocked = locked;
            if (!locked)
            {
                // External transitions can reposition the body. Rebase contact state
                // so unlocking after a respawn or fast travel cannot emit Landed.
                wasGrounded = IsGrounded();
                hasRecordedFallStart = false;
                lastAirborneVerticalVelocity = body != null ? body.linearVelocity.y : 0f;
                suppressLandingForNextGroundCheck = false;
                return;
            }

            dashRequested = false;
            isDashing = false;
            lastJumpPressedTime = float.NegativeInfinity;
            jumpCutRequested = false;
            ResetTeleportInput();
            SetDashFeedbackVisible(false);
            body.gravityScale = defaultGravityScale;
            body.linearVelocity = Vector2.zero;
            playerCombat?.CancelPendingActionsForControlLock();
        }

        private void ApplyHorizontalMovement(
            float inputX,
            bool grounded,
            SurfaceType groundSurface)
        {
            bool inWater = IsInToxicWater;
            float targetVelocityX = inputX * maxMoveSpeed * GetMovementSpeedMultiplier()
                * (inWater ? waterMaxSpeedMultiplier : 1f);
            bool hasHorizontalInput = Mathf.Abs(inputX) > 0.01f;
            float rate = GetHorizontalChangeRate(grounded, hasHorizontalInput);
            if (inWater)
            {
                rate *= waterAccelerationMultiplier;
            }
            if (grounded
                && groundSurface == SurfaceType.Slippery
                && IsReducingHorizontalSpeed(body.linearVelocity.x, targetVelocityX))
            {
                rate *= slipperyGroundDecelerationMultiplier;
            }

            float velocityX = Mathf.MoveTowards(
                body.linearVelocity.x,
                targetVelocityX,
                rate * Time.fixedDeltaTime);

            body.linearVelocity = new Vector2(velocityX, body.linearVelocity.y);
        }

        private float GetMovementSpeedMultiplier()
        {
            float multiplier = 1f;
            MonoBehaviour[] components = GetComponents<MonoBehaviour>();
            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] is IMovementSpeedMultiplierProvider provider)
                {
                    multiplier *= Mathf.Max(0f, provider.MovementSpeedMultiplier);
                }
            }

            return multiplier;
        }

        private static bool IsReducingHorizontalSpeed(float currentVelocityX, float targetVelocityX)
        {
            return Mathf.Abs(targetVelocityX) < Mathf.Abs(currentVelocityX)
                || (!Mathf.Approximately(currentVelocityX, 0f)
                    && !Mathf.Approximately(targetVelocityX, 0f)
                    && Mathf.Sign(targetVelocityX) != Mathf.Sign(currentVelocityX));
        }

        private float GetHorizontalChangeRate(bool grounded, bool hasHorizontalInput)
        {
            if (grounded)
            {
                return hasHorizontalInput ? groundAcceleration : groundDeceleration;
            }

            return hasHorizontalInput ? airAcceleration : airDeceleration;
        }

        private void UpdateLastHorizontalDirection(float inputX)
        {
            if (Mathf.Abs(inputX) > 0.01f)
            {
                lastHorizontalDirection = Mathf.Sign(inputX);
            }
        }

        private void TryStartDash(float inputX)
        {
            if (isDashing || IsEnergyShieldActive || Time.time < nextDashTime)
            {
                return;
            }

            dashDirection = Mathf.Abs(inputX) > 0.01f
                ? Mathf.Sign(inputX)
                : lastHorizontalDirection;
            dashEndTime = Time.time + dashDuration;
            nextDashTime = Time.time + dashCooldown;
            isDashing = true;
            NoiseEmitter.Emit(transform.position, dashNoiseRadius, NoisePriority.Dash);
            jumpCutRequested = false;
            ApplyDashVelocity();
        }

        private void ApplyDash()
        {
            if (Time.time >= dashEndTime)
            {
                EndDash();
                return;
            }

            ApplyDashVelocity();
        }

        private void ApplyDashVelocity()
        {
            body.gravityScale = 0f;
            body.linearVelocity = new Vector2(
                dashDirection * dashSpeed * (IsInToxicWater ? waterDashSpeedMultiplier : 1f),
                0f);
        }

        private void EndDash()
        {
            isDashing = false;
            body.gravityScale = GetNormalGravityScale();
            SetDashFeedbackVisible(false);
        }

        private void SetDashFeedbackVisible(bool visible)
        {
            if (dashFeedbackVisual != null)
            {
                dashFeedbackVisual.gameObject.SetActive(visible);
            }
        }

        private void SetGroundSlamFeedbackVisible(bool visible)
        {
            if (groundSlamFeedbackVisual != null)
            {
                groundSlamFeedbackVisual.gameObject.SetActive(visible);
            }
        }

        private void CreateTeleportFeedbackVisuals()
        {
            teleportOriginFeedbackVisual = CreateTeleportFeedbackVisual("Teleport Origin Flash");
            teleportDestinationFeedbackVisual = CreateTeleportFeedbackVisual("Teleport Destination Flash");
        }

        private Transform CreateTeleportFeedbackVisual(string visualName)
        {
            if (dashFeedbackVisual == null)
            {
                return null;
            }

            Transform visual = Instantiate(dashFeedbackVisual, transform.parent);
            visual.name = visualName;
            visual.localRotation = Quaternion.identity;
            visual.localScale = new Vector3(0.8f, 0.8f, 1f);

            SpriteRenderer visualRenderer = visual.GetComponent<SpriteRenderer>();
            if (visualRenderer != null)
            {
                visualRenderer.color = teleportFlashColor;
            }

            visual.gameObject.SetActive(false);
            return visual;
        }

        private static void DestroyTeleportFeedbackVisual(Transform visual)
        {
            if (visual != null)
            {
                Destroy(visual.gameObject);
            }
        }

        private void ShowTeleportFeedback(Vector2 origin, Vector2 destination, float now)
        {
            ShowTeleportFlash(teleportOriginFeedbackVisual, origin);
            ShowTeleportFlash(teleportDestinationFeedbackVisual, destination);
            teleportFeedbackHideAt = now + TeleportFlashDuration;
        }

        private void ShowTeleportFlash(Transform visual, Vector2 position)
        {
            if (visual == null)
            {
                return;
            }

            visual.position = new Vector3(position.x, position.y, transform.position.z);
            visual.gameObject.SetActive(true);
        }

        private void SetTeleportFeedbackVisible(bool visible)
        {
            if (teleportOriginFeedbackVisual != null)
            {
                teleportOriginFeedbackVisual.gameObject.SetActive(visible);
            }

            if (teleportDestinationFeedbackVisual != null)
            {
                teleportDestinationFeedbackVisual.gameObject.SetActive(visible);
            }

            if (!visible)
            {
                teleportFeedbackHideAt = float.NegativeInfinity;
            }
        }

        private void ShowGroundSlamFallVisual()
        {
            if (groundSlamFeedbackVisual == null)
            {
                return;
            }

            groundSlamFeedbackVisual.localPosition = new Vector3(0f, -0.45f, 0f);
            groundSlamFeedbackVisual.localRotation = Quaternion.identity;
            groundSlamFeedbackVisual.localScale = new Vector3(0.45f, 0.45f, 1f);
            if (groundSlamFeedbackRenderer != null)
            {
                groundSlamFeedbackRenderer.color = groundSlamFallColor;
            }

            groundSlamVisualHideAt = float.PositiveInfinity;
            groundSlamFeedbackVisual.gameObject.SetActive(true);
        }

        private void ShowGroundSlamImpactVisual()
        {
            if (groundSlamFeedbackVisual == null)
            {
                return;
            }

            groundSlamFeedbackVisual.localPosition = new Vector3(0f, -0.35f, 0f);
            groundSlamFeedbackVisual.localRotation = Quaternion.identity;
            groundSlamFeedbackVisual.localScale = new Vector3(
                groundSlamImpactWidth,
                Mathf.Max(0.1f, groundSlamImpactHeight * 0.35f),
                1f);
            if (groundSlamFeedbackRenderer != null)
            {
                groundSlamFeedbackRenderer.color = groundSlamImpactColor;
            }

            groundSlamVisualHideAt = Time.time + Mathf.Max(0f, groundSlamRecovery);
            groundSlamFeedbackVisual.gameObject.SetActive(true);
        }

        private void Update()
        {
            if (groundSlamFeedbackVisual != null
                && groundSlamFeedbackVisual.gameObject.activeSelf
                && Time.time >= groundSlamVisualHideAt)
            {
                SetGroundSlamFeedbackVisible(false);
            }

            if (Time.unscaledTime >= teleportFeedbackHideAt)
            {
                SetTeleportFeedbackVisible(false);
            }
        }

        private int GetWallDirection(out SurfaceType surfaceType)
        {
            bool touchingLeft = IsTouchingWall(Vector2.left, out SurfaceType leftSurface);
            bool touchingRight = IsTouchingWall(Vector2.right, out SurfaceType rightSurface);

            if (touchingLeft)
            {
                surfaceType = leftSurface;
                return -1;
            }

            surfaceType = touchingRight ? rightSurface : SurfaceType.Normal;
            return touchingRight ? 1 : 0;
        }

        private bool IsTouchingWall(Vector2 direction, out SurfaceType surfaceType)
        {
            int hitCount = bodyCollider.Cast(
                direction,
                CreateWallFilter(),
                wallHits,
                wallCheckDistance);
            surfaceType = GetNearestSurfaceType(wallHits, hitCount);
            return hitCount > 0;
        }

        private bool ShouldWallSlide(bool grounded, float inputX, int wallDirection)
        {
            bool pushingIntoWall = wallDirection != 0
                && Mathf.Abs(inputX) > 0.01f
                && Mathf.Sign(inputX) == wallDirection;
            return !grounded
                && pushingIntoWall
                && body.linearVelocity.y <= 0f;
        }

        private void ApplyWallSlide(SurfaceType surfaceType)
        {
            float speedMultiplier = surfaceType == SurfaceType.Slippery
                ? slipperyWallSlideSpeedMultiplier
                : 1f;
            body.gravityScale = GetNormalGravityScale();
            body.linearVelocity = new Vector2(
                body.linearVelocity.x,
                Mathf.Max(body.linearVelocity.y, -wallSlideSpeed * speedMultiplier));
        }

        private void WallJump(int wallDirection)
        {
            body.gravityScale = GetNormalGravityScale();
            body.linearVelocity = new Vector2(
                -wallDirection * wallJumpHorizontalForce,
                wallJumpVerticalForce * (IsInToxicWater ? waterJumpMultiplier : 1f));
            horizontalControlLockedUntil = Time.time + wallJumpControlLockTime;
            wallJumpDirection = -wallDirection;
            WallJumped?.Invoke(wallJumpDirection);
            lastJumpPressedTime = float.NegativeInfinity;
            lastGroundedTime = float.NegativeInfinity;
            jumpCutRequested = false;
        }

        private bool CanUseBufferedJump()
        {
            if (IsEnergyShieldActive)
            {
                return false;
            }

            bool hasBufferedJump = HasBufferedJumpInput();
            bool hasCoyoteTime = Time.time - lastGroundedTime <= coyoteTime;
            return hasBufferedJump && hasCoyoteTime;
        }

        private bool HasBufferedJumpInput()
        {
            return Time.time - lastJumpPressedTime <= jumpBufferTime;
        }

        private void Jump()
        {
            body.gravityScale = GetNormalGravityScale();
            body.linearVelocity = new Vector2(
                body.linearVelocity.x,
                jumpForce * (IsInToxicWater ? waterJumpMultiplier : 1f));
            lastJumpPressedTime = float.NegativeInfinity;
            lastGroundedTime = float.NegativeInfinity;
            jumpCutRequested = false;
            Jumped?.Invoke();
        }

        private void ApplyJumpCut()
        {
            if (jumpCutRequested && body.linearVelocity.y > 0f)
            {
                body.linearVelocity = new Vector2(
                    body.linearVelocity.x,
                    body.linearVelocity.y * jumpCutMultiplier);
            }

            jumpCutRequested = false;
        }

        private void ApplyFallGravity(bool wallSliding)
        {
            float gravityScale = GetNormalGravityScale();
            if (!wallSliding && body.linearVelocity.y < 0f)
            {
                gravityScale *= fallGravityMultiplier;
            }

            body.gravityScale = gravityScale;

            if (IsInToxicWater && body.linearVelocity.y < -maxWaterSinkSpeed)
            {
                float dryGravityAcceleration = Mathf.Abs(Physics2D.gravity.y * defaultGravityScale);
                float brakingRate = Mathf.Max(
                    1f,
                    dryGravityAcceleration * (1f - waterGravityMultiplier));
                float nextVerticalVelocity = Mathf.MoveTowards(
                    body.linearVelocity.y,
                    -maxWaterSinkSpeed,
                    brakingRate * Time.fixedDeltaTime);
                body.linearVelocity = new Vector2(body.linearVelocity.x, nextVerticalVelocity);
            }
        }

        public void EnterWater(object source)
        {
            if (source != null)
            {
                waterVolumes.Add(source);
            }
        }

        public void ExitWater(object source)
        {
            if (source == null)
            {
                return;
            }

            waterVolumes.Remove(source);
            if (!IsInToxicWater && body != null && !isDashing && !isGroundSlamActive)
            {
                body.gravityScale = defaultGravityScale;
            }
        }

        private float GetNormalGravityScale()
        {
            return defaultGravityScale * (IsInToxicWater ? waterGravityMultiplier : 1f);
        }

        private bool IsGrounded()
        {
            return IsGrounded(out _);
        }

        private bool IsGrounded(out SurfaceType surfaceType)
        {
            Collider2D groundCollider = bodyCollider != null ? bodyCollider : GetComponent<Collider2D>();
            if (groundCollider == null)
            {
                surfaceType = SurfaceType.Normal;
                return false;
            }

            int hitCount = groundCollider.Cast(
                Vector2.down,
                CreateWorldFilter(),
                groundHits,
                groundCheckDistance);
            surfaceType = GetNearestSurfaceType(groundHits, hitCount);
            return hitCount > 0;
        }

        private static SurfaceType GetNearestSurfaceType(RaycastHit2D[] hits, int hitCount)
        {
            float nearestDistance = float.PositiveInfinity;
            SurfaceType surfaceType = SurfaceType.Normal;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit2D hit = hits[i];
                if (hit.collider == null || hit.distance >= nearestDistance)
                {
                    continue;
                }

                nearestDistance = hit.distance;
                surfaceType = SurfaceModifier.GetSurfaceType(hit.collider);
            }

            return surfaceType;
        }

        private ContactFilter2D CreateWorldFilter()
        {
            return new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = groundLayerMask,
                useTriggers = false
            };
        }

        private ContactFilter2D CreateWallFilter()
        {
            return new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = wallLayerMask,
                useTriggers = false
            };
        }

        private void OnDrawGizmosSelected()
        {
            Collider2D selectedCollider = bodyCollider != null ? bodyCollider : GetComponent<Collider2D>();
            if (selectedCollider == null)
            {
                return;
            }

            float direction = Mathf.Approximately(lastHorizontalDirection, 0f)
                ? 1f
                : Mathf.Sign(lastHorizontalDirection);
            Vector2 displacement = Vector2.right * (direction * Mathf.Max(0f, teleportDistance));
            Vector2 targetPosition = (Vector2)transform.position + displacement;
            Vector2 targetCenter = (Vector2)selectedCollider.bounds.center + displacement;
            Vector2 targetSize = new Vector2(
                Mathf.Max(0.01f, selectedCollider.bounds.size.x - TeleportCollisionSkin),
                Mathf.Max(0.01f, selectedCollider.bounds.size.y - TeleportCollisionSkin));
            bool destinationValid = IsTeleportVolumeClear(targetCenter, targetSize);

            Gizmos.color = destinationValid ? Color.green : Color.red;
            Gizmos.DrawLine(transform.position, targetPosition);
            Gizmos.DrawWireCube(targetCenter, targetSize);
        }
    }
}
