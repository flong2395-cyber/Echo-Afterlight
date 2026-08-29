using System;
using EchoAfterlight.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EchoAfterlight.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(PlayerAbilitySystem))]
    public sealed class PlayerController : MonoBehaviour, IDashState, IDamageControlLock
    {
        [Header("Movement")]
        [SerializeField] private float maxMoveSpeed = 7f;
        [SerializeField] private float groundAcceleration = 45f;
        [SerializeField] private float groundDeceleration = 55f;
        [SerializeField] private float airAcceleration = 25f;
        [SerializeField] private float airDeceleration = 15f;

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

        [Header("Wall")]
        [SerializeField] private float wallSlideSpeed = 2.5f;
        [SerializeField] private float wallJumpHorizontalForce = 8f;
        [SerializeField] private float wallJumpVerticalForce = 12f;
        [SerializeField] private float wallJumpControlLockTime = 0.15f;
        [SerializeField] private float wallCheckDistance = 0.08f;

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

        public float FacingDirection => lastHorizontalDirection;
        public bool IsDashing => isDashing;
        public bool IsGroundSlamActive => isGroundSlamActive;
        public bool IsGroundSlamRecovering => Time.unscaledTime < groundSlamRecoveryUntil;
        public int GroundSlamDamage => groundSlamDamage;
        public float GroundSlamImpactWidth => groundSlamImpactWidth;
        public float GroundSlamImpactHeight => groundSlamImpactHeight;
        public float GroundSlamKnockback => groundSlamKnockback;
        public float GroundSlamStagger => groundSlamStagger;
        public event Action GroundSlamStarted;
        public event Action<Vector2> GroundSlamImpacted;

        private readonly RaycastHit2D[] groundHits = new RaycastHit2D[4];
        private readonly RaycastHit2D[] wallHits = new RaycastHit2D[4];

        private Rigidbody2D body;
        private Collider2D bodyCollider;
        private PlayerAbilitySystem playerAbilitySystem;
        private SpriteRenderer groundSlamFeedbackRenderer;
        private InputAction moveAction;
        private InputAction jumpAction;
        private InputAction dashAction;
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
        private bool isDashing;
        private bool isGroundSlamActive;
        private bool wasGrounded;
        private bool hasRecordedFallStart;
        private float fallStartY;
        private float lastAirborneVerticalVelocity;
        private float groundSlamRecoveryUntil = float.NegativeInfinity;
        private float groundSlamVisualHideAt = float.NegativeInfinity;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            playerAbilitySystem = GetComponent<PlayerAbilitySystem>();
            defaultGravityScale = body.gravityScale;
            SetDashFeedbackVisible(false);
            if (groundSlamFeedbackVisual != null)
            {
                groundSlamFeedbackRenderer = groundSlamFeedbackVisual.GetComponent<SpriteRenderer>();
            }
            SetGroundSlamFeedbackVisible(false);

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
        }

        private void OnEnable()
        {
            moveAction.Enable();
            jumpAction.Enable();
            dashAction.Enable();
            jumpAction.performed += OnJumpPerformed;
            jumpAction.canceled += OnJumpCanceled;
            dashAction.performed += OnDashPerformed;
        }

        private void OnDisable()
        {
            dashAction.performed -= OnDashPerformed;
            jumpAction.canceled -= OnJumpCanceled;
            jumpAction.performed -= OnJumpPerformed;
            dashAction.Disable();
            jumpAction.Disable();
            moveAction.Disable();
            isDashing = false;
            dashRequested = false;
            isGroundSlamActive = false;
            groundSlamRecoveryUntil = float.NegativeInfinity;
            SetDashFeedbackVisible(false);
            SetGroundSlamFeedbackVisible(false);

            if (body != null)
            {
                body.gravityScale = defaultGravityScale;
            }
        }

        private void FixedUpdate()
        {
            bool grounded = IsGrounded();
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

            wasGrounded = grounded;
            if (grounded)
            {
                lastGroundedTime = Time.time;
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

            if (IsGroundSlamRecovering)
            {
                dashRequested = false;
                body.linearVelocity = Vector2.zero;
                return;
            }

            Vector2 moveInput = moveAction.ReadValue<Vector2>();
            UpdateLastHorizontalDirection(moveInput.x);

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

            int wallDirection = GetWallDirection();
            bool wallSliding = ShouldWallSlide(grounded, moveInput.x, wallDirection);
            bool canWallJump = !grounded
                && wallDirection != 0
                && body.linearVelocity.y <= 0f;

            if (Time.time >= horizontalControlLockedUntil
                && Time.unscaledTime >= damageControlLockedUntil)
            {
                ApplyHorizontalMovement(moveInput.x, grounded);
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

            if (wallSliding)
            {
                ApplyWallSlide();
            }

            ApplyJumpCut();
            ApplyFallGravity(wallSliding);
        }

        private void OnJumpPerformed(InputAction.CallbackContext context)
        {
            if (isGroundSlamActive || IsGroundSlamRecovering)
            {
                return;
            }

            lastJumpPressedTime = Time.time;
        }

        private void OnJumpCanceled(InputAction.CallbackContext context)
        {
            if (isGroundSlamActive || IsGroundSlamRecovering)
            {
                return;
            }

            jumpCutRequested = true;
        }

        private void OnDashPerformed(InputAction.CallbackContext context)
        {
            if (isGroundSlamActive || IsGroundSlamRecovering)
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

        private bool TryStartGroundSlam()
        {
            Vector2 moveInput = moveAction.ReadValue<Vector2>();
            if (!playerAbilitySystem.IsUnlocked(PlayerAbilityId.GroundSlam)
                || isGroundSlamActive
                || isDashing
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

        private void ApplyHorizontalMovement(float inputX, bool grounded)
        {
            float targetVelocityX = inputX * maxMoveSpeed;
            bool hasHorizontalInput = Mathf.Abs(inputX) > 0.01f;
            float rate = GetHorizontalChangeRate(grounded, hasHorizontalInput);
            float velocityX = Mathf.MoveTowards(
                body.linearVelocity.x,
                targetVelocityX,
                rate * Time.fixedDeltaTime);

            body.linearVelocity = new Vector2(velocityX, body.linearVelocity.y);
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
            if (isDashing || Time.time < nextDashTime)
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
            SetDashFeedbackVisible(true);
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
            body.linearVelocity = new Vector2(dashDirection * dashSpeed, 0f);
        }

        private void EndDash()
        {
            isDashing = false;
            body.gravityScale = defaultGravityScale;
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
            if (groundSlamFeedbackVisual == null
                || !groundSlamFeedbackVisual.gameObject.activeSelf
                || Time.time < groundSlamVisualHideAt)
            {
                return;
            }

            SetGroundSlamFeedbackVisible(false);
        }

        private int GetWallDirection()
        {
            bool touchingLeft = IsTouchingWall(Vector2.left);
            bool touchingRight = IsTouchingWall(Vector2.right);

            if (touchingLeft)
            {
                return -1;
            }

            return touchingRight ? 1 : 0;
        }

        private bool IsTouchingWall(Vector2 direction)
        {
            return bodyCollider.Cast(direction, CreateWorldFilter(), wallHits, wallCheckDistance) > 0;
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

        private void ApplyWallSlide()
        {
            body.gravityScale = defaultGravityScale;
            body.linearVelocity = new Vector2(
                body.linearVelocity.x,
                Mathf.Max(body.linearVelocity.y, -wallSlideSpeed));
        }

        private void WallJump(int wallDirection)
        {
            body.gravityScale = defaultGravityScale;
            body.linearVelocity = new Vector2(
                -wallDirection * wallJumpHorizontalForce,
                wallJumpVerticalForce);
            horizontalControlLockedUntil = Time.time + wallJumpControlLockTime;
            lastJumpPressedTime = float.NegativeInfinity;
            lastGroundedTime = float.NegativeInfinity;
            jumpCutRequested = false;
        }

        private bool CanUseBufferedJump()
        {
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
            body.gravityScale = defaultGravityScale;
            body.linearVelocity = new Vector2(body.linearVelocity.x, jumpForce);
            lastJumpPressedTime = float.NegativeInfinity;
            lastGroundedTime = float.NegativeInfinity;
            jumpCutRequested = false;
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
            body.gravityScale = !wallSliding && body.linearVelocity.y < 0f
                ? defaultGravityScale * fallGravityMultiplier
                : defaultGravityScale;
        }

        private bool IsGrounded()
        {
            return bodyCollider.Cast(Vector2.down, CreateWorldFilter(), groundHits, groundCheckDistance) > 0;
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
    }
}
