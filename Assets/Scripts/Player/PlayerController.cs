using UnityEngine;
using UnityEngine.InputSystem;

namespace EchoAfterlight.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    public sealed class PlayerController : MonoBehaviour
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

        [Header("Ground Check")]
        [SerializeField] private float groundCheckDistance = 0.08f;
        [SerializeField] private LayerMask groundLayerMask = ~0;

        private readonly RaycastHit2D[] groundHits = new RaycastHit2D[4];

        private Rigidbody2D body;
        private Collider2D bodyCollider;
        private InputAction moveAction;
        private InputAction jumpAction;
        private float defaultGravityScale;
        private float lastGroundedTime = float.NegativeInfinity;
        private float lastJumpPressedTime = float.NegativeInfinity;
        private bool jumpCutRequested;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            defaultGravityScale = body.gravityScale;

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
        }

        private void OnEnable()
        {
            moveAction.Enable();
            jumpAction.Enable();
            jumpAction.performed += OnJumpPerformed;
            jumpAction.canceled += OnJumpCanceled;
        }

        private void OnDisable()
        {
            jumpAction.canceled -= OnJumpCanceled;
            jumpAction.performed -= OnJumpPerformed;
            jumpAction.Disable();
            moveAction.Disable();
        }

        private void FixedUpdate()
        {
            bool grounded = IsGrounded();
            if (grounded)
            {
                lastGroundedTime = Time.time;
            }

            Vector2 moveInput = moveAction.ReadValue<Vector2>();
            ApplyHorizontalMovement(moveInput.x, grounded);

            if (CanUseBufferedJump())
            {
                Jump();
            }

            ApplyJumpCut();
            ApplyFallGravity();
        }

        private void OnJumpPerformed(InputAction.CallbackContext context)
        {
            lastJumpPressedTime = Time.time;
        }

        private void OnJumpCanceled(InputAction.CallbackContext context)
        {
            jumpCutRequested = true;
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

        private bool CanUseBufferedJump()
        {
            bool hasBufferedJump = Time.time - lastJumpPressedTime <= jumpBufferTime;
            bool hasCoyoteTime = Time.time - lastGroundedTime <= coyoteTime;
            return hasBufferedJump && hasCoyoteTime;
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

        private void ApplyFallGravity()
        {
            body.gravityScale = body.linearVelocity.y < 0f
                ? defaultGravityScale * fallGravityMultiplier
                : defaultGravityScale;
        }

        private bool IsGrounded()
        {
            var filter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = groundLayerMask,
                useTriggers = false
            };

            return bodyCollider.Cast(Vector2.down, filter, groundHits, groundCheckDistance) > 0;
        }
    }
}
