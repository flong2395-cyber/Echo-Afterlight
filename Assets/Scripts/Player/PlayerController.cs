using EchoAfterlight.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EchoAfterlight.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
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

        public float FacingDirection => lastHorizontalDirection;
        public bool IsDashing => isDashing;

        private readonly RaycastHit2D[] groundHits = new RaycastHit2D[4];
        private readonly RaycastHit2D[] wallHits = new RaycastHit2D[4];

        private Rigidbody2D body;
        private Collider2D bodyCollider;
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
        private bool wasGrounded;
        private bool hasRecordedFallStart;
        private float fallStartY;
        private float lastAirborneVerticalVelocity;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            defaultGravityScale = body.gravityScale;
            SetDashFeedbackVisible(false);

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
            SetDashFeedbackVisible(false);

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

            Vector2 moveInput = moveAction.ReadValue<Vector2>();
            UpdateLastHorizontalDirection(moveInput.x);

            if (dashRequested)
            {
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
            lastJumpPressedTime = Time.time;
        }

        private void OnJumpCanceled(InputAction.CallbackContext context)
        {
            jumpCutRequested = true;
        }

        private void OnDashPerformed(InputAction.CallbackContext context)
        {
            dashRequested = true;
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
