using EchoAfterlight.Gameplay;
using UnityEngine;

namespace EchoAfterlight.Player
{
    [RequireComponent(typeof(SpriteRenderer), typeof(Animator))]
    public sealed class EchoIdleVisual : MonoBehaviour
    {
        private const int BaseLayerIndex = 0;
        private const string BaseLayerPath = "Base Layer.";
        private static readonly int IdleState = StateHash("Echo_Idle");
        private static readonly int FallAsleepState = StateHash("Echo_FallAsleep");
        private static readonly int SleepState = StateHash("Echo_Sleep");
        private static readonly int HurtState = StateHash("Hurt");
        private static readonly int DeathState = StateHash("Death");
        private static readonly int NormalToShadowState = StateHash("Normal_To_Shadow");
        private static readonly int ShadowIdleState = StateHash("Shadow-Idle");
        private static readonly int ShadowIdle2State = StateHash("Shadow-Idle2");
        private static readonly int ShadowRunState = StateHash("Shadow-Run");
        private static readonly int ShadowJumpState = StateHash("Shadow-Jump");
        private static readonly int ShadowHurtState = StateHash("Shadow_Hurt");
        private static readonly int ShadowToNormalState = StateHash("Shadow_To_Normal");
        private static readonly int SeraphIdleState = StateHash("Seraph_Idle");
        private static readonly int SeraphIdle2State = StateHash("Seraph_Idle2");
        private static readonly int Run1State = StateHash("Run1");
        private static readonly int Run2State = StateHash("Run2");
        private static readonly int JumpState = StateHash("Jump");
        private static readonly int Attack1State = StateHash("Attack1");
        private static readonly int Attack2State = StateHash("Attack2");
        private static readonly int Attack3State = StateHash("Attack3");
        private static readonly int[] DashStates =
        {
            StateHash("Dash_0"),
            StateHash("Dash_1"),
            StateHash("Dash_2"),
            StateHash("Dash_3"),
            StateHash("Dash_4")
        };
        private const float MovingSpeedThreshold = 0.05f;
        private const float Run1CyclesBeforeRun2 = 3f;
        private const float DeathAnimationDuration = 1.2f;

        private enum VisualState { Hidden, Idle, Run1, Run2, Jump, Attack1, Attack2, Attack3, Dash0, Dash1, Dash2, Dash3, Dash4, FallAsleep, Sleep, Hurt, Death, ShadowIdle, ShadowIdle2, ShadowRun, ShadowJump, SeraphIdle, SeraphIdle2 }

        [SerializeField] private Sprite firstFrame;
        [SerializeField] private SpriteRenderer groundShadow;
        [SerializeField, Min(0f)] private float sleepDelay = 12f;

        [Header("Shadow Idle")]
        [SerializeField, Min(0f)] private float shadowIdle2MinimumDelay = 6f;
        [SerializeField, Min(0f)] private float shadowIdle2MaximumDelay = 12f;

        [Header("Seraph Idle")]
        [SerializeField, Min(0f)] private float seraphIdle2MinimumDelay = 5f;
        [SerializeField, Min(0f)] private float seraphIdle2MaximumDelay = 9f;

        private PlayerController playerController;
        private PlayerCombat playerCombat;
        private PlayerHealth playerHealth;
        private LastResortAbility lastResort;
        private EssencePowerAbility essencePower;
        private SeraphLevitationVisual seraphLevitation;
        private Rigidbody2D playerBody;
        private SpriteRenderer spriteRenderer;
        private Animator animator;
        private SpriteRenderer[] playerRenderers;
        private Transform dashFeedbackVisual;
        private VisualState currentState;
        private float attackFacingDirection = 1f;
        private float idleTime;
        private bool isHurtVisualActive;
        private bool isDeathVisualActive;
        private float deathStartedAt;
        private float visualTransitionEndsAt;
        private bool isShadowVisualTransitionActive;
        private bool ownsUnscaledAnimatorMode;
        private AnimatorUpdateMode updateModeBeforeShadowTransition;
        private float shadowIdle2Elapsed;
        private float shadowIdle2Delay = float.PositiveInfinity;
        private bool isShadowIdle2Active;
        private bool wasShadowIdle2Eligible;
        private float seraphIdle2Elapsed;
        private float seraphIdle2Delay = float.PositiveInfinity;
        private bool isSeraphIdle2Active;
        private bool wasSeraphIdle2Eligible;

        public bool IsDeathAnimationComplete => !isDeathVisualActive
            || Time.unscaledTime >= deathStartedAt + DeathAnimationDuration;

        private void Awake()
        {
            playerController = GetComponentInParent<PlayerController>();
            playerCombat = GetComponentInParent<PlayerCombat>();
            playerHealth = GetComponentInParent<PlayerHealth>();
            playerBody = GetComponentInParent<Rigidbody2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();
            seraphLevitation = GetComponent<SeraphLevitationVisual>();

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
            BindLastResort();
            BindEssencePower();
        }

        private void OnEnable()
        {
            idleTime = 0f;
            if (playerHealth != null)
            {
                playerHealth.Damaged += HandleDamaged;
                playerHealth.Died += HandleDied;
                playerHealth.HealthChanged += HandleHealthChanged;
            }
            if (playerController != null)
            {
                playerController.Jumped += HandleJumped;
                playerController.WallJumped += HandleWallJumped;
                playerController.Landed += HandleLanded;
            }

            BindLastResort();
            BindEssencePower();
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.Damaged -= HandleDamaged;
                playerHealth.Died -= HandleDied;
                playerHealth.HealthChanged -= HandleHealthChanged;
            }
            if (playerController != null)
            {
                playerController.Jumped -= HandleJumped;
                playerController.WallJumped -= HandleWallJumped;
                playerController.Landed -= HandleLanded;
            }

            if (lastResort != null)
            {
                lastResort.TransformationStarted -= HandleShadowTransformationStarted;
                lastResort.StateChanged -= HandleShadowStateChanged;
            }

            if (essencePower != null)
            {
                essencePower.SeraphStateChanged -= HandleSeraphStateChanged;
            }

            RestoreAnimatorUpdateMode();
            ClearShadowIdle2Timer();
            ClearSeraphIdle2Timer();
            seraphLevitation?.SetSecondaryIdleActive(false);
        }

        private void LateUpdate()
        {
            if (lastResort == null)
            {
                BindLastResort();
            }

            if (essencePower == null)
            {
                BindEssencePower();
            }

            if (isShadowVisualTransitionActive)
            {
                if (Time.unscaledTime < visualTransitionEndsAt)
                {
                    return;
                }

                isShadowVisualTransitionActive = false;
                RestoreAnimatorUpdateMode();
                currentState = VisualState.Hidden;
            }

            bool grounded = playerController.IsGroundedForAbilities;
            if (groundShadow != null)
            {
                groundShadow.enabled = grounded;
            }

            if (isDeathVisualActive)
            {
                return;
            }

            if (isHurtVisualActive)
            {
                if (!HasHurtFinished())
                {
                    return;
                }

                isHurtVisualActive = false;
            }

            bool isDashing = playerController.IsDashing;
            bool isWallSliding = playerController.IsWallSliding;
            bool isAttack1Active = playerCombat != null && playerCombat.IsAttack1Active;
            bool isAttack1Visual = playerCombat != null && playerCombat.IsAttack1VisualActive;
            bool isAttack2Active = playerCombat != null && playerCombat.IsAttack2Active;
            bool isAttack2Visual = playerCombat != null && playerCombat.IsAttack2VisualActive;
            bool isAttack3Active = playerCombat != null && playerCombat.IsAttack3Active;
            bool isAttack3Visual = playerCombat != null && playerCombat.IsAttack3VisualActive;
            bool isAttackActive = isAttack1Active || isAttack2Active || isAttack3Active;
            bool isAttackVisual = isAttack1Visual || isAttack2Visual || isAttack3Visual;
            bool wasAttackVisual = currentState == VisualState.Attack1
                || currentState == VisualState.Attack2
                || currentState == VisualState.Attack3;
            if (isAttackVisual && !wasAttackVisual)
            {
                // Capture facing on the first visual frame and keep the full combo stable.
                attackFacingDirection = playerController.FacingDirection;
            }
            spriteRenderer.flipX = isAttackVisual && (!isDashing || isAttackActive)
                ? attackFacingDirection < 0f
                : isDashing ? playerController.DashDirection < 0f
                : playerController.IsWallJumping ? playerController.WallJumpDirection < 0
                : isWallSliding ? playerController.WallSlideDirection > 0
                : playerController.FacingDirection < 0f;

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
                nextState = VisualState.Attack1;
            }
            else if (isAttack2Visual && (!isDashing || isAttack2Active))
            {
                nextState = VisualState.Attack2;
            }
            else if (isAttack3Visual && (!isDashing || isAttack3Active))
            {
                nextState = VisualState.Attack3;
            }
            else if (isDashing)
            {
                // The five poses occupy the actual dash interval; none changes dash physics.
                nextState = (VisualState)((int)VisualState.Dash0
                    + Mathf.Min(4, Mathf.FloorToInt(playerController.DashProgress * 5f)));
            }
            else
            {
                nextState = grounded
                    ? (Mathf.Abs(playerBody.linearVelocity.x) >= MovingSpeedThreshold
                        ? GetRunState()
                        : VisualState.Idle)
                    : VisualState.Jump;
            }

            if (essencePower != null && essencePower.IsSeraphActive)
            {
                idleTime = 0f;
                ClearShadowIdle2Timer();
                nextState = ResolveSeraphVisualState(nextState);
            }
            else if (lastResort != null && lastResort.IsActive)
            {
                idleTime = 0f;
                nextState = ResolveShadowVisualState(nextState);
            }
            else if (nextState == VisualState.Idle)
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

            seraphLevitation?.SetSecondaryIdleActive(nextState == VisualState.SeraphIdle2);
            if (nextState == currentState)
            {
                return;
            }

            currentState = nextState;
            animator.enabled = nextState != VisualState.Hidden;
            if (nextState != VisualState.Hidden)
            {
                PlayVisualState(nextState);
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
                case VisualState.Jump: return JumpState;
                case VisualState.Attack1: return Attack1State;
                case VisualState.Attack2: return Attack2State;
                case VisualState.Attack3: return Attack3State;
                case VisualState.Dash0:
                case VisualState.Dash1:
                case VisualState.Dash2:
                case VisualState.Dash3:
                case VisualState.Dash4: return DashStates[(int)state - (int)VisualState.Dash0];
                case VisualState.Hurt: return HurtState;
                case VisualState.Death: return DeathState;
                case VisualState.ShadowIdle: return ShadowIdleState;
                case VisualState.ShadowIdle2: return ShadowIdle2State;
                case VisualState.ShadowRun: return ShadowRunState;
                case VisualState.ShadowJump: return ShadowJumpState;
                case VisualState.SeraphIdle: return SeraphIdleState;
                case VisualState.SeraphIdle2: return SeraphIdle2State;
                default: return IdleState;
            }
        }

        private static int StateHash(string stateName)
        {
            return Animator.StringToHash(BaseLayerPath + stateName);
        }

        private static string GetStateName(VisualState state)
        {
            switch (state)
            {
                case VisualState.FallAsleep: return "Echo_FallAsleep";
                case VisualState.Sleep: return "Echo_Sleep";
                case VisualState.Run1: return "Run1";
                case VisualState.Run2: return "Run2";
                case VisualState.Jump: return "Jump";
                case VisualState.Attack1: return "Attack1";
                case VisualState.Attack2: return "Attack2";
                case VisualState.Attack3: return "Attack3";
                case VisualState.Dash0: return "Dash_0";
                case VisualState.Dash1: return "Dash_1";
                case VisualState.Dash2: return "Dash_2";
                case VisualState.Dash3: return "Dash_3";
                case VisualState.Dash4: return "Dash_4";
                case VisualState.Hurt: return "Hurt";
                case VisualState.Death: return "Death";
                case VisualState.ShadowIdle: return "Shadow-Idle";
                case VisualState.ShadowIdle2: return "Shadow-Idle2";
                case VisualState.ShadowRun: return "Shadow-Run";
                case VisualState.ShadowJump: return "Shadow-Jump";
                case VisualState.SeraphIdle: return "Seraph_Idle";
                case VisualState.SeraphIdle2: return "Seraph_Idle2";
                default: return "Echo_Idle";
            }
        }

        private bool PlayState(int stateHash, string stateName)
        {
            if (!animator.HasState(BaseLayerIndex, stateHash))
            {
                Debug.LogError(
                    $"Echo Animator state '{BaseLayerPath}{stateName}' does not exist on layer {BaseLayerIndex}.",
                    this);
                return false;
            }

            animator.Play(stateHash, BaseLayerIndex, 0f);
            return true;
        }

        private void PlayVisualState(VisualState state)
        {
            string normalStateName = GetStateName(state);
            if (essencePower != null && essencePower.IsSeraphActive)
            {
                if (state == VisualState.SeraphIdle || state == VisualState.SeraphIdle2)
                {
                    PlayState(GetStateHash(state), normalStateName);
                    return;
                }

                // Seraph-specific movement/combat clips take precedence as they are added.
                // Existing states remain available so gameplay visuals are never hidden.
                string seraphStateName = "Seraph_" + normalStateName;
                int seraphStateHash = StateHash(seraphStateName);
                if (animator.HasState(BaseLayerIndex, seraphStateHash))
                {
                    PlayState(seraphStateHash, seraphStateName);
                }
                else
                {
                    PlayState(GetStateHash(state), normalStateName);
                }

                return;
            }

            if (lastResort != null && lastResort.IsActive)
            {
                if (state == VisualState.ShadowIdle
                    || state == VisualState.ShadowIdle2
                    || state == VisualState.ShadowRun
                    || state == VisualState.ShadowJump)
                {
                    PlayState(GetStateHash(state), normalStateName);
                    return;
                }

                string shadowStateName = "Shadow_" + normalStateName;
                int shadowStateHash = StateHash(shadowStateName);
                if (animator.HasState(BaseLayerIndex, shadowStateHash))
                {
                    PlayState(shadowStateHash, shadowStateName);
                }

                // Future Shadow states take precedence as they are added. Until then,
                // remain in Shadow-Idle instead of exposing a normal sprite.
                else
                {
                    const string shadowIdleStateName = "Shadow-Idle";
                    if (animator.HasState(BaseLayerIndex, ShadowIdleState))
                    {
                        PlayState(ShadowIdleState, shadowIdleStateName);
                    }
                    else
                    {
                        animator.enabled = false;
                    }
                }

                return;
            }

            PlayState(GetStateHash(state), normalStateName);
        }

        private bool HasFallAsleepFinished()
        {
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(BaseLayerIndex);
            return state.fullPathHash == FallAsleepState
                && !animator.IsInTransition(BaseLayerIndex)
                && state.normalizedTime >= 1f;
        }

        private bool HasHurtFinished()
        {
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(BaseLayerIndex);
            int expectedState = lastResort != null
                && lastResort.IsActive
                && animator.HasState(BaseLayerIndex, ShadowHurtState)
                    ? ShadowHurtState
                    : HurtState;

            if (lastResort != null
                && lastResort.IsActive
                && expectedState == HurtState
                && state.fullPathHash != HurtState)
            {
                return true;
            }

            return state.fullPathHash == expectedState
                && !animator.IsInTransition(BaseLayerIndex)
                && state.normalizedTime >= 1f;
        }

        private VisualState ResolveShadowVisualState(VisualState requestedState)
        {
            bool isRunning = requestedState == VisualState.Run1
                || requestedState == VisualState.Run2;
            bool isJumping = requestedState == VisualState.Jump;
            bool eligible = requestedState == VisualState.Idle;
            if (!eligible)
            {
                if (wasShadowIdle2Eligible || isShadowIdle2Active)
                {
                    ResetShadowIdle2Timer();
                }

                wasShadowIdle2Eligible = false;
                isShadowIdle2Active = false;
                if (requestedState == VisualState.Hidden)
                {
                    return VisualState.ShadowIdle;
                }

                if (isRunning)
                {
                    return VisualState.ShadowRun;
                }

                return isJumping ? VisualState.ShadowJump : requestedState;
            }

            wasShadowIdle2Eligible = true;
            if (isShadowIdle2Active)
            {
                if (!HasShadowIdle2Finished())
                {
                    return VisualState.ShadowIdle2;
                }

                isShadowIdle2Active = false;
                ResetShadowIdle2Timer();
                wasShadowIdle2Eligible = true;
                return VisualState.ShadowIdle;
            }

            shadowIdle2Elapsed += Time.deltaTime;
            if (shadowIdle2Elapsed >= shadowIdle2Delay)
            {
                isShadowIdle2Active = true;
                return VisualState.ShadowIdle2;
            }

            return VisualState.ShadowIdle;
        }

        private bool HasShadowIdle2Finished()
        {
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(BaseLayerIndex);
            return state.fullPathHash == ShadowIdle2State
                && !animator.IsInTransition(BaseLayerIndex)
                && state.normalizedTime >= 1f;
        }

        private VisualState ResolveSeraphVisualState(VisualState requestedState)
        {
            bool eligible = requestedState == VisualState.Idle;
            if (!eligible)
            {
                if (wasSeraphIdle2Eligible || isSeraphIdle2Active)
                {
                    ResetSeraphIdle2Timer();
                }

                wasSeraphIdle2Eligible = false;
                isSeraphIdle2Active = false;
                return requestedState == VisualState.Hidden
                    ? VisualState.SeraphIdle
                    : requestedState;
            }

            wasSeraphIdle2Eligible = true;
            if (isSeraphIdle2Active)
            {
                AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(BaseLayerIndex);
                bool finished = state.fullPathHash == SeraphIdle2State
                    && !animator.IsInTransition(BaseLayerIndex)
                    && state.normalizedTime >= 1f;
                if (!finished)
                {
                    return VisualState.SeraphIdle2;
                }

                isSeraphIdle2Active = false;
                ResetSeraphIdle2Timer();
                wasSeraphIdle2Eligible = true;
                return VisualState.SeraphIdle;
            }

            seraphIdle2Elapsed += Time.deltaTime;
            if (seraphIdle2Elapsed >= seraphIdle2Delay)
            {
                isSeraphIdle2Active = true;
                return VisualState.SeraphIdle2;
            }

            return VisualState.SeraphIdle;
        }

        private void ResetSeraphIdle2Timer()
        {
            seraphIdle2Elapsed = 0f;
            seraphIdle2Delay = Random.Range(
                seraphIdle2MinimumDelay,
                Mathf.Max(seraphIdle2MinimumDelay, seraphIdle2MaximumDelay));
        }

        private void ClearSeraphIdle2Timer()
        {
            seraphIdle2Elapsed = 0f;
            seraphIdle2Delay = float.PositiveInfinity;
            isSeraphIdle2Active = false;
            wasSeraphIdle2Eligible = false;
        }

        private void ResetShadowIdle2Timer()
        {
            shadowIdle2Elapsed = 0f;
            shadowIdle2Delay = Random.Range(
                shadowIdle2MinimumDelay,
                Mathf.Max(shadowIdle2MinimumDelay, shadowIdle2MaximumDelay));
        }

        private void ClearShadowIdle2Timer()
        {
            shadowIdle2Elapsed = 0f;
            shadowIdle2Delay = float.PositiveInfinity;
            isShadowIdle2Active = false;
            wasShadowIdle2Eligible = false;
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

            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(BaseLayerIndex);
            return state.fullPathHash == Run1State
                && !animator.IsInTransition(BaseLayerIndex)
                && state.normalizedTime >= Run1CyclesBeforeRun2
                    ? VisualState.Run2
                    : VisualState.Run1;
        }

        private void HandleDamaged()
        {
            idleTime = 0f;
            ResetShadowIdle2Timer();
            ResetSeraphIdle2Timer();
            wasShadowIdle2Eligible = false;
            isShadowIdle2Active = false;
            isHurtVisualActive = true;
            currentState = VisualState.Hurt;
            animator.enabled = true;
            PlayVisualState(VisualState.Hurt);
        }

        private void HandleDied()
        {
            ClearShadowIdle2Timer();
            ClearSeraphIdle2Timer();
            isHurtVisualActive = false;
            isDeathVisualActive = true;
            deathStartedAt = Time.unscaledTime;
            currentState = VisualState.Death;
            idleTime = 0f;
            animator.enabled = true;
            PlayVisualState(VisualState.Death);
        }

        private void HandleHealthChanged(int currentHealth, int maxHealth)
        {
            if (!isDeathVisualActive || currentHealth <= 0 || playerHealth.IsDead)
            {
                return;
            }

            isDeathVisualActive = false;
            isHurtVisualActive = false;
            currentState = VisualState.Idle;
            idleTime = 0f;
            animator.enabled = true;
            PlayVisualState(VisualState.Idle);
        }

        private void HandleJumped()
        {
            if (isDeathVisualActive || isHurtVisualActive)
            {
                return;
            }

            idleTime = 0f;
            currentState = lastResort != null && lastResort.IsActive
                ? VisualState.ShadowJump
                : VisualState.Jump;
            animator.enabled = true;
            PlayVisualState(currentState);
        }

        private void HandleWallJumped(int jumpDirection)
        {
            if (isDeathVisualActive || isHurtVisualActive)
            {
                return;
            }

            spriteRenderer.flipX = jumpDirection < 0;
            currentState = lastResort != null && lastResort.IsActive
                ? VisualState.ShadowJump
                : VisualState.Jump;
            idleTime = 0f;
            animator.enabled = true;
            PlayVisualState(currentState);
        }

        private void HandleLanded()
        {
            idleTime = 0f;
        }

        private void BindLastResort()
        {
            LastResortAbility candidate = GetComponentInParent<LastResortAbility>();
            if (candidate == null || candidate == lastResort)
            {
                return;
            }

            if (lastResort != null)
            {
                lastResort.TransformationStarted -= HandleShadowTransformationStarted;
                lastResort.StateChanged -= HandleShadowStateChanged;
            }

            lastResort = candidate;
            lastResort.TransformationStarted += HandleShadowTransformationStarted;
            lastResort.StateChanged += HandleShadowStateChanged;
        }

        private void BindEssencePower()
        {
            EssencePowerAbility candidate = GetComponentInParent<EssencePowerAbility>();
            if (candidate == null || candidate == essencePower)
            {
                return;
            }

            if (essencePower != null)
            {
                essencePower.SeraphStateChanged -= HandleSeraphStateChanged;
            }

            essencePower = candidate;
            essencePower.SeraphStateChanged += HandleSeraphStateChanged;
            if (essencePower.IsSeraphActive)
            {
                ResetSeraphIdle2Timer();
            }
        }

        private void HandleSeraphStateChanged(bool active)
        {
            idleTime = 0f;
            isHurtVisualActive = false;
            if (active)
            {
                ResetSeraphIdle2Timer();
            }
            else
            {
                ClearSeraphIdle2Timer();
                seraphLevitation?.SetSecondaryIdleActive(false);
            }

            currentState = VisualState.Hidden;
        }

        private void HandleShadowTransformationStarted(bool toShadow, float duration)
        {
            idleTime = 0f;
            ClearShadowIdle2Timer();
            isHurtVisualActive = false;
            isShadowVisualTransitionActive = duration > 0f;
            visualTransitionEndsAt = Time.unscaledTime + Mathf.Max(0f, duration);
            updateModeBeforeShadowTransition = animator.updateMode;
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            ownsUnscaledAnimatorMode = true;
            animator.enabled = true;

            int stateHash = toShadow ? NormalToShadowState : ShadowToNormalState;
            string stateName = toShadow ? "Normal_To_Shadow" : "Shadow_To_Normal";
            if (!animator.HasState(BaseLayerIndex, stateHash))
            {
                isShadowVisualTransitionActive = false;
                RestoreAnimatorUpdateMode();
                currentState = VisualState.Hidden;
                return;
            }

            currentState = VisualState.Hidden;
            PlayState(stateHash, stateName);
        }

        private void HandleShadowStateChanged(bool active)
        {
            if (active)
            {
                ResetShadowIdle2Timer();
            }
            else
            {
                ClearShadowIdle2Timer();
            }

            if (!isShadowVisualTransitionActive)
            {
                currentState = VisualState.Hidden;
            }
        }

        private void OnValidate()
        {
            sleepDelay = Mathf.Max(0f, sleepDelay);
            shadowIdle2MinimumDelay = Mathf.Max(0f, shadowIdle2MinimumDelay);
            shadowIdle2MaximumDelay = Mathf.Max(
                shadowIdle2MinimumDelay,
                shadowIdle2MaximumDelay);
            seraphIdle2MinimumDelay = Mathf.Max(0f, seraphIdle2MinimumDelay);
            seraphIdle2MaximumDelay = Mathf.Max(
                seraphIdle2MinimumDelay,
                seraphIdle2MaximumDelay);
        }

        private void RestoreAnimatorUpdateMode()
        {
            if (ownsUnscaledAnimatorMode && animator != null)
            {
                animator.updateMode = updateModeBeforeShadowTransition;
                ownsUnscaledAnimatorMode = false;
            }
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
