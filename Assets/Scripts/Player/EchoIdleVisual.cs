using EchoAfterlight.Gameplay;
using UnityEngine;

namespace EchoAfterlight.Player
{
    [RequireComponent(typeof(SpriteRenderer), typeof(Animator))]
    public sealed class EchoIdleVisual : MonoBehaviour
    {
        private static readonly int IdleState = Animator.StringToHash("Echo_Idle");
        private static readonly int RunState = Animator.StringToHash("Run");
        private static readonly int JumpTakeoffState = Animator.StringToHash("Jump_Takeoff");
        private static readonly int JumpImpulseState = Animator.StringToHash("Jump_Impulse");
        private static readonly int JumpRiseState = Animator.StringToHash("Jump_Rise");
        private static readonly int JumpApexState = Animator.StringToHash("Jump_Apex");
        private static readonly int JumpFallState = Animator.StringToHash("Jump_Fall");
        private static readonly int JumpFinalFallState = Animator.StringToHash("Jump_FinalFall");
        private static readonly int WallSlideState = Animator.StringToHash("Wall_Slide");
        private static readonly int[] WallJumpStates =
        {
            Animator.StringToHash("WallJump_0"),
            Animator.StringToHash("WallJump_1"),
            Animator.StringToHash("WallJump_2"),
            Animator.StringToHash("WallJump_3")
        };
        private static readonly int[] Attack1States =
        {
            Animator.StringToHash("Attack1_0"),
            Animator.StringToHash("Attack1_1"),
            Animator.StringToHash("Attack1_2"),
            Animator.StringToHash("Attack1_3")
        };
        private static readonly int[] Attack2States =
        {
            Animator.StringToHash("Attack2_0"),
            Animator.StringToHash("Attack2_1"),
            Animator.StringToHash("Attack2_2"),
            Animator.StringToHash("Attack2_3")
        };
        private static readonly int[] Attack3States =
        {
            Animator.StringToHash("Attack3_0"),
            Animator.StringToHash("Attack3_1"),
            Animator.StringToHash("Attack3_2"),
            Animator.StringToHash("Attack3_3"),
            Animator.StringToHash("Attack3_4")
        };
        private static readonly int[] DashStates =
        {
            Animator.StringToHash("Dash_0"),
            Animator.StringToHash("Dash_1"),
            Animator.StringToHash("Dash_2"),
            Animator.StringToHash("Dash_3"),
            Animator.StringToHash("Dash_4")
        };
        private const float MovingSpeedThreshold = 0.05f;
        private const float ApexSpeedThreshold = 1f;
        private const float FinalFallSpeedThreshold = 6f;
        private const float TakeoffPoseDuration = 0.06f;
        private const float ImpulsePoseDuration = 0.16f;

        private enum VisualState { Hidden, Idle, Run, JumpTakeoff, JumpImpulse, JumpRise, JumpApex, JumpFall, JumpFinalFall, Dash0, Dash1, Dash2, Dash3, Dash4, WallSlide, WallJump0, WallJump1, WallJump2, WallJump3, Attack10, Attack11, Attack12, Attack13, Attack20, Attack21, Attack22, Attack23, Attack30, Attack31, Attack32, Attack33, Attack34 }

        [SerializeField] private Sprite firstFrame;

        private PlayerController playerController;
        private PlayerCombat playerCombat;
        private PlayerHealth playerHealth;
        private Rigidbody2D playerBody;
        private SpriteRenderer spriteRenderer;
        private Animator animator;
        private SpriteRenderer[] playerRenderers;
        private Transform dashFeedbackVisual;
        private VisualState currentState;
        private bool wasGrounded;
        private bool hasTakeoff;
        private float takeoffTime;
        private float attackFacingDirection = 1f;

        private void Awake()
        {
            playerController = GetComponentInParent<PlayerController>();
            playerCombat = GetComponentInParent<PlayerCombat>();
            playerHealth = GetComponentInParent<PlayerHealth>();
            playerBody = GetComponentInParent<Rigidbody2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();

            animator.enabled = false;
            if (firstFrame != null)
            {
                spriteRenderer.sprite = firstFrame;
            }
        }

        private void Start()
        {
            if (playerController == null || playerBody == null || firstFrame == null)
            {
                enabled = false;
                return;
            }

            // Combat effects are already created by Awake before Start runs.
            playerRenderers = playerController.GetComponentsInChildren<SpriteRenderer>(true);
            dashFeedbackVisual = playerController.DashFeedbackVisual;
            wasGrounded = playerController.IsGroundedForAbilities;
        }

        private void LateUpdate()
        {
            bool isDashing = playerController.IsDashing;
            bool isWallJumping = playerController.IsWallJumping;
            bool isWallSliding = playerController.IsWallSliding;
            bool isAttack1Active = playerCombat != null && playerCombat.IsAttack1Active;
            bool isAttack1Visual = playerCombat != null && playerCombat.IsAttack1VisualActive;
            bool isAttack2Active = playerCombat != null && playerCombat.IsAttack2Active;
            bool isAttack2Visual = playerCombat != null && playerCombat.IsAttack2VisualActive;
            bool isAttack3Active = playerCombat != null && playerCombat.IsAttack3Active;
            bool isAttack3Visual = playerCombat != null && playerCombat.IsAttack3VisualActive;
            bool isAttackActive = isAttack1Active || isAttack2Active || isAttack3Active;
            bool isAttackVisual = isAttack1Visual || isAttack2Visual || isAttack3Visual;
            if (isAttackActive)
            {
                // The hitbox uses live FacingDirection; keep the sprite on that same side.
                attackFacingDirection = playerController.FacingDirection;
            }
            spriteRenderer.flipX = isAttackVisual && (!isDashing || isAttackActive)
                ? attackFacingDirection < 0f
                : isDashing ? playerController.DashDirection < 0f
                : isWallJumping ? playerController.WallJumpDirection < 0
                : isWallSliding ? playerController.WallSlideDirection > 0
                : playerController.FacingDirection < 0f;

            bool grounded = playerController.IsGroundedForAbilities;
            float verticalSpeed = playerBody.linearVelocity.y;
            // The ground cast can still touch the floor on the first frame of the upward impulse.
            bool onGround = grounded && verticalSpeed <= ApexSpeedThreshold;
            if (wasGrounded && !onGround && verticalSpeed > ApexSpeedThreshold)
            {
                takeoffTime = Time.time;
                hasTakeoff = true;
            }
            if (onGround)
            {
                hasTakeoff = false;
            }
            wasGrounded = onGround;

            bool canPlayVisual = !playerController.IsGroundSlamActive
                && !playerController.IsGroundSlamRecovering
                && !playerController.IsVisualControlLocked
                && (playerHealth == null || !playerHealth.IsDead)
                && (playerCombat == null || !playerCombat.IsEnergyShieldActive)
                && !HasActivePriorityVisual(isDashing, isAttackVisual);

            VisualState nextState;
            if (!canPlayVisual)
            {
                nextState = VisualState.Hidden;
            }
            else if (isAttack1Visual && (!isDashing || isAttack1Active))
            {
                float elapsed = playerCombat.Attack1Elapsed;
                float activeTime = playerCombat.Attack1ActiveTime;
                nextState = elapsed < activeTime * 0.25f ? VisualState.Attack10
                    : elapsed < activeTime * 0.5f ? VisualState.Attack11
                    : elapsed < activeTime ? VisualState.Attack12
                    : VisualState.Attack13;
            }
            else if (isAttack2Visual && (!isDashing || isAttack2Active))
            {
                float elapsed = playerCombat.Attack2Elapsed;
                float activeTime = playerCombat.Attack2ActiveTime;
                nextState = elapsed < activeTime * 0.25f ? VisualState.Attack20
                    : elapsed < activeTime * 0.5f ? VisualState.Attack21
                    : elapsed < activeTime ? VisualState.Attack22
                    : VisualState.Attack23;
            }
            else if (isAttack3Visual && (!isDashing || isAttack3Active))
            {
                float elapsed = playerCombat.Attack3Elapsed;
                float activeTime = playerCombat.Attack3ActiveTime;
                nextState = elapsed < activeTime * 0.25f ? VisualState.Attack30
                    : elapsed < activeTime * 0.5f ? VisualState.Attack31
                    : elapsed < activeTime * 0.75f ? VisualState.Attack32
                    : elapsed < activeTime ? VisualState.Attack33
                    : VisualState.Attack34;
            }
            else if (isDashing)
            {
                // The five poses occupy the actual dash interval; none changes dash physics.
                nextState = (VisualState)((int)VisualState.Dash0
                    + Mathf.Min(4, Mathf.FloorToInt(playerController.DashProgress * 5f)));
            }
            else if (isWallJumping)
            {
                nextState = (VisualState)((int)VisualState.WallJump0
                    + Mathf.Min(3, Mathf.FloorToInt(playerController.WallJumpProgress * 4f)));
            }
            else if (isWallSliding)
            {
                nextState = VisualState.WallSlide;
            }
            else if (onGround)
            {
                nextState = Mathf.Abs(playerBody.linearVelocity.x) >= MovingSpeedThreshold
                    ? VisualState.Run : VisualState.Idle;
            }
            else if (verticalSpeed > 0f && hasTakeoff && Time.time - takeoffTime < TakeoffPoseDuration)
            {
                nextState = VisualState.JumpTakeoff;
            }
            else if (verticalSpeed > 0f && hasTakeoff && Time.time - takeoffTime < ImpulsePoseDuration)
            {
                nextState = VisualState.JumpImpulse;
            }
            else if (verticalSpeed > ApexSpeedThreshold)
            {
                nextState = VisualState.JumpRise;
            }
            else if (verticalSpeed < -FinalFallSpeedThreshold)
            {
                nextState = VisualState.JumpFinalFall;
            }
            else if (verticalSpeed < -ApexSpeedThreshold)
            {
                nextState = VisualState.JumpFall;
            }
            else
            {
                nextState = VisualState.JumpApex;
            }

            if (nextState == currentState)
            {
                return;
            }

            currentState = nextState;
            animator.enabled = nextState != VisualState.Hidden;
            if (nextState != VisualState.Hidden)
            {
                animator.Play(GetStateHash(nextState), 0, 0f);
            }
            else
            {
                spriteRenderer.sprite = firstFrame;
            }
        }

        private static int GetStateHash(VisualState state)
        {
            switch (state)
            {
                case VisualState.Run: return RunState;
                case VisualState.JumpTakeoff: return JumpTakeoffState;
                case VisualState.JumpImpulse: return JumpImpulseState;
                case VisualState.JumpRise: return JumpRiseState;
                case VisualState.JumpApex: return JumpApexState;
                case VisualState.JumpFall: return JumpFallState;
                case VisualState.JumpFinalFall: return JumpFinalFallState;
                case VisualState.WallSlide: return WallSlideState;
                case VisualState.WallJump0:
                case VisualState.WallJump1:
                case VisualState.WallJump2:
                case VisualState.WallJump3: return WallJumpStates[(int)state - (int)VisualState.WallJump0];
                case VisualState.Attack10:
                case VisualState.Attack11:
                case VisualState.Attack12:
                case VisualState.Attack13: return Attack1States[(int)state - (int)VisualState.Attack10];
                case VisualState.Attack20:
                case VisualState.Attack21:
                case VisualState.Attack22:
                case VisualState.Attack23: return Attack2States[(int)state - (int)VisualState.Attack20];
                case VisualState.Attack30:
                case VisualState.Attack31:
                case VisualState.Attack32:
                case VisualState.Attack33:
                case VisualState.Attack34: return Attack3States[(int)state - (int)VisualState.Attack30];
                case VisualState.Dash0:
                case VisualState.Dash1:
                case VisualState.Dash2:
                case VisualState.Dash3:
                case VisualState.Dash4: return DashStates[(int)state - (int)VisualState.Dash0];
                default: return IdleState;
            }
        }

        private bool HasActivePriorityVisual(bool isDashing, bool isAttackVisual)
        {
            foreach (SpriteRenderer renderer in playerRenderers)
            {
                if (renderer != null
                    && renderer != spriteRenderer
                    && renderer.enabled
                    && renderer.gameObject.activeInHierarchy
                    && !(isDashing && dashFeedbackVisual != null
                         && renderer.transform.IsChildOf(dashFeedbackVisual))
                    && !(isAttackVisual && playerCombat.SwordSwingVisual != null
                         && renderer.transform.IsChildOf(playerCombat.SwordSwingVisual)))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
