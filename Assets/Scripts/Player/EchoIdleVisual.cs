using EchoAfterlight.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EchoAfterlight.Player
{
    [RequireComponent(typeof(SpriteRenderer), typeof(Animator))]
    public sealed class EchoIdleVisual : MonoBehaviour
    {
        private static readonly int IdleState = Animator.StringToHash("Echo_Idle");
        private static readonly int FallAsleepState = Animator.StringToHash("Echo_FallAsleep");
        private static readonly int SleepState = Animator.StringToHash("Echo_Sleep");
        private static readonly int SitDownState = Animator.StringToHash("SitDown");
        private static readonly int EatChocolate1State = Animator.StringToHash("EatChocolate1");
        private static readonly int EatChocolate2State = Animator.StringToHash("EatChocolate2");
        private static readonly int EatChocolate3State = Animator.StringToHash("EatChocolate3");
        private static readonly int StandUpState = Animator.StringToHash("StandUp");
        private static readonly int EatChocolateExitParameter =
            Animator.StringToHash("EatChocolateExitRequested");
        private static readonly int Run1State = Animator.StringToHash("Run1");
        private static readonly int Run2State = Animator.StringToHash("Run2");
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
        private const float Run1CyclesBeforeRun2 = 3f;
        private const float EatChocolateMaxIntroDuration = 10f;
        private const float EatChocolateMaxExitDuration = 5f;

        private enum VisualState { Hidden, Idle, Run1, Run2, JumpTakeoff, JumpImpulse, JumpRise, JumpApex, JumpFall, JumpFinalFall, Dash0, Dash1, Dash2, Dash3, Dash4, WallSlide, WallJump0, WallJump1, WallJump2, WallJump3, Attack10, Attack11, Attack12, Attack13, Attack20, Attack21, Attack22, Attack23, Attack30, Attack31, Attack32, Attack33, Attack34, FallAsleep, Sleep }

        [SerializeField] private Sprite firstFrame;
        [SerializeField] private SpriteRenderer groundShadow;
        [SerializeField, Min(0f)] private float sleepDelay = 12f;

        private PlayerController playerController;
        private PlayerCombat playerCombat;
        private PlayerHealth playerHealth;
        private Rigidbody2D playerBody;
        private SpriteRenderer spriteRenderer;
        private Animator animator;
        private InputAction eatChocolateAction;
        private InputAction eatChocolateHorizontalExitAction;
        private InputAction eatChocolateGameplayExitAction;
        private SpriteRenderer[] playerRenderers;
        private Transform dashFeedbackVisual;
        private VisualState currentState;
        private bool wasGrounded;
        private bool hasTakeoff;
        private float takeoffTime;
        private float attackFacingDirection = 1f;
        private float idleTime;
        private float eatChocolateDeadline = float.PositiveInfinity;
        private bool isInitialized;
        private bool isEatingChocolate;
        private bool eatChocolateExitRequested;
        private bool reachedEatChocolateLoop;
        private bool reachedStandUp;

        private void Awake()
        {
            playerController = GetComponentInParent<PlayerController>();
            playerCombat = GetComponentInParent<PlayerCombat>();
            playerHealth = GetComponentInParent<PlayerHealth>();
            playerBody = GetComponentInParent<Rigidbody2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();

            eatChocolateAction = new InputAction("Eat Chocolate", InputActionType.Button);
            eatChocolateAction.AddBinding("<Keyboard>/s");
            eatChocolateAction.AddBinding("<Keyboard>/downArrow");

            eatChocolateHorizontalExitAction = new InputAction(
                "Exit Eat Chocolate - Move",
                InputActionType.Value,
                expectedControlType: "Axis");
            eatChocolateHorizontalExitAction.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/a")
                .With("Negative", "<Keyboard>/leftArrow")
                .With("Positive", "<Keyboard>/d")
                .With("Positive", "<Keyboard>/rightArrow");
            eatChocolateHorizontalExitAction.AddBinding("<Gamepad>/leftStick/x");

            eatChocolateGameplayExitAction = new InputAction(
                "Exit Eat Chocolate - Gameplay",
                InputActionType.Button);
            eatChocolateGameplayExitAction.AddBinding("<Keyboard>/space");
            eatChocolateGameplayExitAction.AddBinding("<Keyboard>/leftShift");
            eatChocolateGameplayExitAction.AddBinding("<Keyboard>/rightShift");
            eatChocolateGameplayExitAction.AddBinding("<Keyboard>/j");
            eatChocolateGameplayExitAction.AddBinding("<Keyboard>/k");
            eatChocolateGameplayExitAction.AddBinding("<Keyboard>/l");
            eatChocolateGameplayExitAction.AddBinding("<Keyboard>/q");
            eatChocolateGameplayExitAction.AddBinding("<Keyboard>/e");
            eatChocolateGameplayExitAction.AddBinding("<Gamepad>/buttonSouth");
            eatChocolateGameplayExitAction.AddBinding("<Gamepad>/buttonEast");
            eatChocolateGameplayExitAction.AddBinding("<Gamepad>/buttonWest");
            eatChocolateGameplayExitAction.AddBinding("<Gamepad>/buttonNorth");
            eatChocolateGameplayExitAction.AddBinding("<Gamepad>/leftShoulder");
            eatChocolateGameplayExitAction.AddBinding("<Gamepad>/rightShoulder");
            eatChocolateGameplayExitAction.AddBinding("<Gamepad>/rightTrigger");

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
            isInitialized = true;
        }

        private void OnEnable()
        {
            idleTime = 0f;
            eatChocolateAction?.Enable();
            eatChocolateHorizontalExitAction?.Enable();
            eatChocolateGameplayExitAction?.Enable();
            if (eatChocolateAction != null)
            {
                eatChocolateAction.performed += HandleEatChocolatePerformed;
                eatChocolateHorizontalExitAction.performed += HandleEatChocolateExitPerformed;
                eatChocolateGameplayExitAction.performed += HandleEatChocolateExitPerformed;
            }
            if (playerHealth != null)
            {
                playerHealth.Damaged += HandleDamaged;
                playerHealth.Died += HandleDied;
            }
        }

        private void OnDisable()
        {
            if (eatChocolateAction != null)
            {
                eatChocolateAction.performed -= HandleEatChocolatePerformed;
                eatChocolateHorizontalExitAction.performed -= HandleEatChocolateExitPerformed;
                eatChocolateGameplayExitAction.performed -= HandleEatChocolateExitPerformed;
            }
            eatChocolateAction?.Disable();
            eatChocolateHorizontalExitAction?.Disable();
            eatChocolateGameplayExitAction?.Disable();
            if (playerHealth != null)
            {
                playerHealth.Damaged -= HandleDamaged;
                playerHealth.Died -= HandleDied;
            }

            CancelEatChocolateImmediately();
        }

        private void OnDestroy()
        {
            eatChocolateAction?.Dispose();
            eatChocolateHorizontalExitAction?.Dispose();
            eatChocolateGameplayExitAction?.Dispose();
        }

        private void LateUpdate()
        {
            if (isEatingChocolate)
            {
                UpdateEatChocolateVisual();
                return;
            }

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
                    ? GetRunState() : VisualState.Idle;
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

            if (nextState == VisualState.Idle)
            {
                if (currentState == VisualState.FallAsleep)
                {
                    nextState = HasFallAsleepFinished()
                        ? VisualState.Sleep
                        : VisualState.FallAsleep;
                }
                else if (currentState == VisualState.Sleep)
                {
                    nextState = VisualState.Sleep;
                }
                else
                {
                    idleTime += Time.deltaTime;
                    if (idleTime >= sleepDelay)
                    {
                        nextState = VisualState.FallAsleep;
                    }
                }
            }
            else
            {
                idleTime = 0f;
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
                case VisualState.FallAsleep: return FallAsleepState;
                case VisualState.Sleep: return SleepState;
                case VisualState.Run1: return Run1State;
                case VisualState.Run2: return Run2State;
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

        private bool HasFallAsleepFinished()
        {
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            return state.shortNameHash == FallAsleepState
                && !animator.IsInTransition(0)
                && state.normalizedTime >= 1f;
        }

        private VisualState GetRunState()
        {
            if (currentState == VisualState.Run2)
            {
                return VisualState.Run2;
            }

            if (currentState != VisualState.Run1)
            {
                return VisualState.Run1;
            }

            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            return state.shortNameHash == Run1State
                && !animator.IsInTransition(0)
                && state.normalizedTime >= Run1CyclesBeforeRun2
                    ? VisualState.Run2
                    : VisualState.Run1;
        }

        private void HandleDamaged()
        {
            idleTime = 0f;
            CancelEatChocolateImmediately();
        }

        private void HandleDied()
        {
            CancelEatChocolateImmediately();
        }

        private void HandleEatChocolatePerformed(InputAction.CallbackContext context)
        {
            if (!isEatingChocolate && CanStartEatChocolate())
            {
                StartEatChocolate();
            }
        }

        private void HandleEatChocolateExitPerformed(InputAction.CallbackContext context)
        {
            RequestEatChocolateExit();
        }

        private bool CanStartEatChocolate()
        {
            return isInitialized
                && currentState == VisualState.Idle
                && playerController.IsGroundedForAbilities
                && Mathf.Abs(playerBody.linearVelocity.x) < MovingSpeedThreshold
                && Mathf.Abs(playerBody.linearVelocity.y) <= ApexSpeedThreshold
                && !playerController.IsControlLocked
                && !playerController.IsDashing
                && !playerController.IsWallSliding
                && !playerController.IsWallJumping
                && !playerController.IsGroundSlamActive
                && !playerController.IsGroundSlamRecovering
                && (playerHealth == null || !playerHealth.IsDead)
                && (playerCombat == null || !playerCombat.IsBusyForCosmeticAction)
                && animator.HasState(0, SitDownState)
                && animator.HasState(0, EatChocolate1State)
                && animator.HasState(0, EatChocolate2State)
                && animator.HasState(0, EatChocolate3State)
                && animator.HasState(0, StandUpState);
        }

        private void StartEatChocolate()
        {
            isEatingChocolate = true;
            eatChocolateExitRequested = false;
            reachedEatChocolateLoop = false;
            reachedStandUp = false;
            eatChocolateDeadline = Time.unscaledTime + EatChocolateMaxIntroDuration;
            idleTime = 0f;
            spriteRenderer.flipX = playerController.FacingDirection < 0f;
            playerController.SetCosmeticActionLocked(true);
            animator.enabled = true;
            animator.SetBool(EatChocolateExitParameter, false);
            animator.Play(SitDownState, 0, 0f);
        }

        private void RequestEatChocolateExit()
        {
            if (!isEatingChocolate || eatChocolateExitRequested)
            {
                return;
            }

            eatChocolateExitRequested = true;
            if (reachedEatChocolateLoop)
            {
                animator.SetBool(EatChocolateExitParameter, true);
                eatChocolateDeadline = Time.unscaledTime + EatChocolateMaxExitDuration;
            }
        }

        private void UpdateEatChocolateVisual()
        {
            if (playerController.IsExternalControlLocked
                || (playerHealth != null && playerHealth.IsDead))
            {
                CancelEatChocolateImmediately();
                return;
            }

            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            if (state.shortNameHash == EatChocolate2State
                || state.shortNameHash == EatChocolate3State)
            {
                if (!reachedEatChocolateLoop)
                {
                    reachedEatChocolateLoop = true;
                    if (eatChocolateExitRequested)
                    {
                        animator.SetBool(EatChocolateExitParameter, true);
                        eatChocolateDeadline = Time.unscaledTime + EatChocolateMaxExitDuration;
                    }
                    else
                    {
                        eatChocolateDeadline = float.PositiveInfinity;
                    }
                }
            }
            else if (state.shortNameHash == StandUpState)
            {
                if (!reachedStandUp)
                {
                    reachedStandUp = true;
                    eatChocolateDeadline = Time.unscaledTime + EatChocolateMaxExitDuration;
                }
            }
            else if (reachedStandUp && state.shortNameHash == IdleState)
            {
                FinishEatChocolate();
                return;
            }

            if (Time.unscaledTime > eatChocolateDeadline)
            {
                CancelEatChocolateImmediately();
            }
        }

        private void FinishEatChocolate()
        {
            animator.SetBool(EatChocolateExitParameter, false);
            playerController.SetCosmeticActionLocked(false);
            isEatingChocolate = false;
            eatChocolateExitRequested = false;
            reachedEatChocolateLoop = false;
            reachedStandUp = false;
            eatChocolateDeadline = float.PositiveInfinity;
            currentState = VisualState.Idle;
            idleTime = 0f;
        }

        private void CancelEatChocolateImmediately()
        {
            if (!isEatingChocolate)
            {
                return;
            }

            animator.SetBool(EatChocolateExitParameter, false);
            playerController.SetCosmeticActionLocked(false);
            isEatingChocolate = false;
            eatChocolateExitRequested = false;
            reachedEatChocolateLoop = false;
            reachedStandUp = false;
            eatChocolateDeadline = float.PositiveInfinity;
            currentState = VisualState.Hidden;
            idleTime = 0f;
        }

        private bool HasActivePriorityVisual(bool isDashing, bool isAttackVisual)
        {
            foreach (SpriteRenderer renderer in playerRenderers)
            {
                if (renderer != null
                    && renderer != spriteRenderer
                    && renderer != groundShadow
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
