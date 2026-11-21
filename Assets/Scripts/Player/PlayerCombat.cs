using System.Collections.Generic;
using EchoAfterlight.Camera;
using EchoAfterlight.Core;
using EchoAfterlight.Gameplay;
using EchoAfterlight.Visuals;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EchoAfterlight.Player
{
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(PlayerController))]
    [RequireComponent(typeof(PlayerEnergy))]
    [RequireComponent(typeof(PlayerAbilitySystem))]
    public sealed class PlayerCombat : MonoBehaviour, IEnergyShieldState
    {
        private const float GroundSlamImpactGroundOffset = 0.02f;
        private const float MagneticPullPulseDuration = 0.18f;
        private const float TimePulseInitialPulseDuration = 0.25f;
        private const float ChargedEnergyBeamCastWidth = 0.05f;
        private const float ChargedEnergyBeamGroundClearance = 0.02f;
        private const float ComboAttackFrameRate = 24f;
        private const int ComboAttackFrameCount = 6;
        private const int MaxBufferedComboAttacks = 2;
        private const int Attack1ImpactFrame = 2;
        private const int Attack2ImpactFrame = 2;
        private const int Attack3ImpactFrame = 1;
        private const float ComboAttackAnimationDuration = ComboAttackFrameCount / ComboAttackFrameRate;
        private const float ComboAttackActiveTime = 1f / ComboAttackFrameRate;

        private static readonly EnergyAbilityStats[] DefaultChargedEnergyBeamStats =
        {
            new EnergyAbilityStats { damage = 3, range = 5f, height = 1.3f },
            new EnergyAbilityStats { damage = 4, range = 6.5f, height = 1.5f },
            new EnergyAbilityStats { damage = 5, range = 8f, height = 1.8f },
            new EnergyAbilityStats { damage = 7, range = 10f, height = 2.2f }
        };

        private enum AttackDirection
        {
            Horizontal,
            Up,
            Down
        }

        private enum ChargedEnergyBeamState
        {
            None,
            Charging,
            FullyCharged
        }

        private enum ChargedEnergySlashState
        {
            None,
            Charging,
            FullyCharged
        }

        [System.Serializable]
        private struct SwordAttackStep
        {
            public int damage;
            public float activeTime;
            public float recoveryTime;
            public float knockbackMultiplier;
            public float hitStopDuration;
            public float staggerDuration;
            public float cameraShakeIntensity;
            public float cameraShakeDuration;
            public Vector2 visualLocalPosition;
            public Vector2 visualLocalScale;
            public float visualRotationDegrees;
        }

        [System.Serializable]
        private struct EnergyAbilityStats
        {
            public int damage;
            public float range;
            public float height;
        }

        [Header("Attack")]
        [SerializeField] private CameraFollow cameraFollow;
        [SerializeField] private Transform swordSwingVisual;
        [SerializeField] private float attackRange = 1.25f;
        [SerializeField] private float attackHeight = 1f;
        [SerializeField] private float verticalInputThreshold = 0.5f;
        [SerializeField] private float groundCheckDistance = 0.08f;
        [SerializeField] private float attackBufferTime = 0.12f;
        [SerializeField] private float hitConfirmFlashDuration = 0.05f;
        [SerializeField] private float attackNoiseRadius = 4f;
        [SerializeField] private LayerMask damageLayerMask = ~0;

        [Header("Combo")]
        [SerializeField, Min(0f)] private float comboContinuationGraceTime = 0.12f;
        [SerializeField] private float comboEndLockout = 0.2f;
        [SerializeField] private SwordAttackStep attack1 = new SwordAttackStep
        {
            damage = 1,
            activeTime = 0.08f,
            recoveryTime = 0.2f,
            knockbackMultiplier = 0.8f,
            hitStopDuration = 0.025f,
            staggerDuration = 0f,
            cameraShakeIntensity = 0.012f,
            cameraShakeDuration = 0.035f,
            visualLocalPosition = new Vector2(0.95f, 0.05f),
            visualLocalScale = new Vector2(1.55f, 0.18f),
            visualRotationDegrees = -25f
        };
        [SerializeField] private SwordAttackStep attack2 = new SwordAttackStep
        {
            damage = 1,
            activeTime = ComboAttackActiveTime,
            recoveryTime = 0.22f,
            knockbackMultiplier = 1f,
            hitStopDuration = 0.03f,
            staggerDuration = 0.08f,
            cameraShakeIntensity = 0.018f,
            cameraShakeDuration = 0.04f,
            visualLocalPosition = new Vector2(1f, 0.05f),
            visualLocalScale = new Vector2(1.55f, 0.2f),
            visualRotationDegrees = 0f
        };
        [SerializeField] private SwordAttackStep attack3 = new SwordAttackStep
        {
            damage = 1,
            activeTime = ComboAttackActiveTime,
            recoveryTime = 0.3f,
            knockbackMultiplier = 1.4f,
            hitStopDuration = 0.05f,
            staggerDuration = 0.22f,
            cameraShakeIntensity = 0.03f,
            cameraShakeDuration = 0.05f,
            visualLocalPosition = new Vector2(1.05f, 0.15f),
            visualLocalScale = new Vector2(1.7f, 0.22f),
            visualRotationDegrees = 25f
        };

        [Header("Blade Spin")]
        [SerializeField] private int bladeSpinDamage = 2;
        [SerializeField] private float bladeSpinRadius = 1.75f;
        [SerializeField] private float bladeSpinActiveTime = 0.18f;
        [SerializeField] private float bladeSpinRecoveryTime = 0.4f;
        [SerializeField] private float bladeSpinKnockbackMultiplier = 1.8f;
        [SerializeField] private float bladeSpinStaggerDuration = 0.25f;
        [SerializeField] private float bladeSpinHitStopDuration = 0.05f;
        [SerializeField] private float bladeSpinCameraShakeIntensity = 0.035f;
        [SerializeField] private float bladeSpinCameraShakeDuration = 0.055f;
        [SerializeField] private Color bladeSpinColor = new Color(1f, 0.95f, 0.65f, 1f);

        [Header("Magnetic Pull")]
        [SerializeField] private Transform magneticPullVisual;
        [SerializeField] private float magneticPullEnergyCost = 30f;
        [SerializeField] private float magneticPullCooldown = 8f;
        [SerializeField] private float magneticPullRange = 5f;
        [SerializeField] private float magneticPullHeight = 2f;
        [SerializeField] private float magneticPullDuration = 0.35f;
        [SerializeField] private float magneticPullDistance = 3f;
        [SerializeField] private float magneticPullMinimumSeparation = 0.15f;
        [SerializeField] private Color magneticPullColor = new Color(0.15f, 0.85f, 1f, 0.75f);

        [Header("Time Pulse")]
        [SerializeField] private Transform timePulseVisual;
        [SerializeField] private float timePulseEnergyCost = 50f;
        [SerializeField] private float timePulseCooldown = 25f;
        [SerializeField] private float timePulseDuration = 4f;
        [SerializeField] private float timePulseRadius = 20f;
        [SerializeField] private float enemyTimeScale = 0.1f;
        [SerializeField] private float projectileTimeScale = 0.05f;
        [SerializeField] private LayerMask timePulseLayerMask = ~0;
        [SerializeField] private Color timePulseColor = new Color(0.3f, 0.95f, 1f, 0.25f);

        [Header("Energy Shield")]
        [SerializeField] private Transform energyShieldVisual;
        [SerializeField] private float energyShieldDuration = 5f;
        [SerializeField] private float energyShieldCooldown = 10f;
        [SerializeField] private float energyShieldRechargeInterval = 1f;
        [SerializeField] private float energyShieldRechargePerTick = 5f;
        [SerializeField] private Color energyShieldColor = new Color(0.2f, 0.9f, 1f, 0.35f);

        [Header("Directional Attacks")]
        [SerializeField] private SwordAttackStep upAttack = new SwordAttackStep
        {
            damage = 1,
            activeTime = 0.1f,
            recoveryTime = 0.24f,
            knockbackMultiplier = 1f,
            hitStopDuration = 0.03f,
            staggerDuration = 0.1f,
            cameraShakeIntensity = 0.015f,
            cameraShakeDuration = 0.04f,
            visualLocalPosition = new Vector2(0.1f, 0.9f),
            visualLocalScale = new Vector2(0.22f, 1.05f),
            visualRotationDegrees = -10f
        };
        [SerializeField] private SwordAttackStep downAttack = new SwordAttackStep
        {
            damage = 1,
            activeTime = 0.12f,
            recoveryTime = 0.26f,
            knockbackMultiplier = 1f,
            hitStopDuration = 0.03f,
            staggerDuration = 0.1f,
            cameraShakeIntensity = 0.02f,
            cameraShakeDuration = 0.04f,
            visualLocalPosition = new Vector2(0.1f, -0.9f),
            visualLocalScale = new Vector2(0.22f, 1.05f),
            visualRotationDegrees = 10f
        };

        [Header("Pogo")]
        [SerializeField] private float pogoVelocity = 10f;

        [Header("Energy Gain")]
        [SerializeField] private float energyGainA1 = 6f;
        [SerializeField] private float energyGainA2 = 8f;
        [SerializeField] private float energyGainA3 = 12f;
        [SerializeField] private float energyGainUp = 8f;
        [SerializeField] private float energyGainDown = 8f;

        [Header("Energy Slash")]
        [SerializeField] private float energySlashCost = 25f;
        [SerializeField] private int energySlashDamage = 2;
        [SerializeField] private float energySlashRange = 2f;
        [SerializeField] private float energySlashHeight = 1.2f;
        [SerializeField] private EnergyAbilityStats[] energySlashEvolution =
        {
            new EnergyAbilityStats { damage = 2, range = 2f, height = 1.2f },
            new EnergyAbilityStats { damage = 3, range = 2.5f, height = 1.2f },
            new EnergyAbilityStats { damage = 4, range = 3f, height = 1.2f },
            new EnergyAbilityStats { damage = 5, range = 4f, height = 1.2f }
        };
        [SerializeField] private float energySlashActiveTime = 0.15f;
        [SerializeField] private float energySlashRecoveryTime = 0.35f;
        [SerializeField] private float energySlashCooldown = 0.5f;
        [SerializeField] private float energySlashKnockbackMultiplier = 1.5f;
        [SerializeField] private float energySlashStaggerDuration = 0.2f;
        [SerializeField] private Vector2 energySlashVisualLocalPosition = new Vector2(1.35f, 0.05f);
        [SerializeField] private Vector2 energySlashVisualLocalScale = new Vector2(2.6f, 0.35f);
        [SerializeField] private Color energySlashColor = new Color(0.15f, 0.9f, 1f, 1f);

        [Header("Charged Energy Beam")]
        [SerializeField] private Transform chargedEnergyBeamVisual;
        [SerializeField] private float chargedEnergyBeamChargeTime = 0.65f;
        [SerializeField] private float chargedEnergyBeamCost = 30f;
        [SerializeField] private float chargedEnergyBeamHeight = 1.3f;
        [SerializeField] private EnergyAbilityStats[] chargedEnergyBeamEvolution =
        {
            new EnergyAbilityStats { damage = 3, range = 5f, height = 1.3f },
            new EnergyAbilityStats { damage = 4, range = 6.5f, height = 1.5f },
            new EnergyAbilityStats { damage = 5, range = 8f, height = 1.8f },
            new EnergyAbilityStats { damage = 7, range = 10f, height = 2.2f }
        };
        [SerializeField] private float chargedEnergyBeamActiveTime = 0.12f;
        [SerializeField] private float chargedEnergyBeamRecoveryTime = 0.45f;
        [SerializeField] private float chargedEnergyBeamCooldown = 0.65f;
        [SerializeField] private float chargedEnergyBeamKnockbackMultiplier = 2f;
        [SerializeField] private float chargedEnergyBeamStaggerDuration = 0.3f;
        [SerializeField] private float chargedEnergyBeamMuzzleOffset = 0.15f;
        [SerializeField] private float chargedEnergyBeamMuzzleHeight = 0.15f;
        [SerializeField] private float chargedEnergyBeamVisualThickness = 0.35f;
        [SerializeField] private Vector2 chargedEnergyBeamChargeMinSize = new Vector2(0.2f, 0.2f);
        [SerializeField] private Vector2 chargedEnergyBeamChargeMaxSize = new Vector2(0.55f, 0.55f);
        [SerializeField] private LayerMask chargedEnergyBeamLayerMask = ~0;
        [SerializeField] private Color chargedEnergyBeamChargeColor = new Color(0.15f, 0.75f, 0.9f, 0.45f);
        [SerializeField] private Color chargedEnergyBeamFullChargeColor = new Color(0.65f, 1f, 1f, 1f);

        [Header("Charged Energy Slash")]
        [SerializeField] private Transform chargedEnergySlashVisual;
        [SerializeField] private float chargedEnergySlashInputWindow = 0.08f;
        [SerializeField] private float chargedEnergySlashCost = 100f;
        [SerializeField] private float chargedEnergySlashChargeTime = 1.2f;
        [SerializeField] private int chargedEnergySlashDamage = 5;
        [SerializeField] private float chargedEnergySlashRange = 3.5f;
        [SerializeField] private float chargedEnergySlashHeight = 1.8f;
        [SerializeField] private EnergyAbilityStats[] chargedEnergySlashEvolution =
        {
            new EnergyAbilityStats { damage = 5, range = 3.5f, height = 1.8f },
            new EnergyAbilityStats { damage = 7, range = 4.25f, height = 2.1f },
            new EnergyAbilityStats { damage = 9, range = 5f, height = 2.5f },
            new EnergyAbilityStats { damage = 12, range = 6f, height = 3f }
        };
        [SerializeField] private float chargedEnergySlashActiveTime = 0.22f;
        [SerializeField] private float chargedEnergySlashRecoveryTime = 0.65f;
        [SerializeField] private float chargedEnergySlashCooldown = 1f;
        [SerializeField] private float chargedEnergySlashKnockbackMultiplier = 3f;
        [SerializeField] private float chargedEnergySlashStaggerDuration = 0.5f;
        [SerializeField] private Vector2 chargedEnergySlashChargeLocalPosition = new Vector2(0.9f, 0.05f);
        [SerializeField] private Vector2 chargedEnergySlashChargeMinScale = new Vector2(0.7f, 0.16f);
        [SerializeField] private Vector2 chargedEnergySlashChargeMaxScale = new Vector2(1.9f, 0.34f);
        [SerializeField] private Vector2 chargedEnergySlashAttackLocalPosition = new Vector2(1.8f, 0.05f);
        [SerializeField] private Vector2 chargedEnergySlashAttackLocalScale = new Vector2(4.4f, 0.65f);
        [SerializeField] private Color chargedEnergySlashChargeColor = new Color(0.15f, 0.8f, 1f, 0.45f);
        [SerializeField] private Color chargedEnergySlashFullChargeColor = new Color(0.8f, 1f, 1f, 1f);

        private readonly HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();
        private readonly RaycastHit2D[] groundHits = new RaycastHit2D[4];
        private readonly RaycastHit2D[] chargedEnergyBeamHits = new RaycastHit2D[16];
        private readonly List<Collider2D> bladeSpinHits = new List<Collider2D>(16);
        private readonly List<Collider2D> magneticPullHits = new List<Collider2D>(16);
        private readonly List<IMagneticPullTarget> magneticPullTargets =
            new List<IMagneticPullTarget>(8);
        private readonly HashSet<IMagneticPullTarget> uniqueMagneticPullTargets =
            new HashSet<IMagneticPullTarget>();
        private readonly List<Collider2D> timePulseHits = new List<Collider2D>(24);
        private readonly HashSet<ITimePulseTarget> activeTimePulseTargets =
            new HashSet<ITimePulseTarget>();
        private readonly HashSet<ITimePulseTarget> currentTimePulseTargets =
            new HashSet<ITimePulseTarget>();
        private Collider2D bodyCollider;
        private PlayerController playerController;
        private PlayerHealth playerHealth;
        private PlayerEnergy playerEnergy;
        private PlayerAbilitySystem playerAbilitySystem;
        private SpriteRenderer swordSwingRenderer;
        private SpriteRenderer chargedEnergyBeamRenderer;
        private SpriteRenderer chargedEnergySlashRenderer;
        private SpriteRenderer magneticPullRenderer;
        private SpriteRenderer timePulseRenderer;
        private SpriteRenderer energyShieldRenderer;
        private InputAction attackAction;
        private InputAction attackDirectionAction;
        private InputAction energySlashAction;
        private InputAction chargedEnergyBeamAction;
        private InputAction magneticPullAction;
        private InputAction timePulseAction;
        private SwordAttackStep currentAttack;
        private AttackDirection currentAttackDirection;
        private readonly Queue<AttackDirection> bufferedAttacks =
            new Queue<AttackDirection>(MaxBufferedComboAttacks);
        private float nextAttackTime;
        private float attackActiveStartsAt;
        private float nextEnergySlashTime;
        private float nextChargedEnergyBeamTime;
        private float nextChargedEnergySlashTime;
        private float nextMagneticPullTime = float.NegativeInfinity;
        private float nextTimePulseTime = float.NegativeInfinity;
        private float attackEndTime;
        private float horizontalComboVisualEndsAt;
        private float swordSwingVisualEndTime;
        private float comboResetAt;
        private float comboEndLockoutUntil = float.NegativeInfinity;
        private float attackBufferExpiresAt;
        private float hitConfirmFlashEndsAt;
        private float currentEnergyGain;
        private float currentAttackRange;
        private float currentAttackHeight;
        private float chargedEnergyBeamChargeElapsed;
        private float chargedEnergyBeamVisualEndTime;
        private int activeChargedEnergyBeamDamage;
        private float effectiveBeamRange;
        private float activeChargedEnergyBeamHeight;
        private float chargedEnergySlashChargeElapsed;
        private float chargedEnergySlashVisualEndTime;
        private float magneticPullVisualStartedAt = float.NegativeInfinity;
        private float magneticPullVisualEndTime = float.NegativeInfinity;
        private float timePulseStartedAt = float.NegativeInfinity;
        private float timePulseEndsAt = float.NegativeInfinity;
        private float energyShieldHitFlashEndsAt = float.NegativeInfinity;
        private float energyShieldPulseEndsAt = float.NegativeInfinity;
        private float energyShieldEndsAt = float.NegativeInfinity;
        private float nextEnergyShieldRechargeAt = float.PositiveInfinity;
        private float nextEnergyShieldTime = float.NegativeInfinity;
        private float pendingEnergySlashExpiresAt;
        private float pendingChargedEnergyBeamExpiresAt;
        private float timeScaleBeforeHitStop = 1f;
        private Color swordSwingNormalColor;
        private Color currentAttackVisualColor;
        private float currentAttackVisualScaleMultiplier = 1f;
        private Coroutine hitStopRoutine;
        private int nextComboIndex;
        private int currentHorizontalComboVisualStep;
        private bool isAttacking;
        private bool hasAttackActiveWindowStarted;
        private bool hitConfirmAppliedThisAttack;
        private bool hitStopAppliedThisAttack;
        private bool pogoAppliedThisAttack;
        private bool currentAttackGeneratesEnergy;
        private bool isChargedEnergyBeamActive;
        private bool isBladeSpinActive;
        private bool isTimePulseActive;
        private bool isEnergyShieldActive;
        private bool energyShieldRequiresRelease;
        private int energyShieldRechargeTicks;
        private bool hasPendingEnergySlash;
        private bool hasPendingChargedEnergyBeam;
        private bool resetComboWhenAttackEnds;
        private ChargedEnergyBeamState chargedEnergyBeamState;
        private ChargedEnergySlashState chargedEnergySlashState;

        public bool IsEnergyShieldActive => isEnergyShieldActive;
        public bool IsAttack1Active => isAttacking && currentHorizontalComboVisualStep == 1;
        public bool IsAttack1VisualActive => currentHorizontalComboVisualStep == 1
            && Time.time < horizontalComboVisualEndsAt;
        public float Attack1Elapsed => IsAttack1VisualActive
            ? GetHorizontalComboElapsed()
            : 0f;
        public float Attack1ActiveTime => ComboAttackActiveTime;
        public bool IsAttack2Active => isAttacking && currentHorizontalComboVisualStep == 2;
        public bool IsAttack2VisualActive => currentHorizontalComboVisualStep == 2
            && Time.time < horizontalComboVisualEndsAt;
        public float Attack2Elapsed => IsAttack2VisualActive
            ? GetHorizontalComboElapsed()
            : 0f;
        public float Attack2ActiveTime => ComboAttackActiveTime;
        public bool IsAttack3Active => isAttacking && currentHorizontalComboVisualStep == 3;
        public bool IsAttack3VisualActive => currentHorizontalComboVisualStep == 3
            && Time.time < horizontalComboVisualEndsAt;
        public float Attack3Elapsed => IsAttack3VisualActive
            ? GetHorizontalComboElapsed()
            : 0f;
        public float Attack3ActiveTime => ComboAttackActiveTime;
        public Transform SwordSwingVisual => swordSwingVisual;

        private float GetHorizontalComboElapsed()
        {
            return Mathf.Clamp(
                ComboAttackAnimationDuration - (horizontalComboVisualEndsAt - Time.time),
                0f,
                ComboAttackAnimationDuration);
        }

        private void Awake()
        {
            bodyCollider = GetComponent<Collider2D>();
            playerController = GetComponent<PlayerController>();
            playerHealth = GetComponent<PlayerHealth>();
            playerEnergy = GetComponent<PlayerEnergy>();
            playerAbilitySystem = GetComponent<PlayerAbilitySystem>();

            if (swordSwingVisual != null)
            {
                swordSwingRenderer = swordSwingVisual.GetComponent<SpriteRenderer>();
                if (swordSwingRenderer != null)
                {
                    swordSwingNormalColor = swordSwingRenderer.color;
                }
            }

            if (chargedEnergyBeamVisual != null)
            {
                chargedEnergyBeamRenderer = chargedEnergyBeamVisual.GetComponent<SpriteRenderer>();
            }

            if (chargedEnergySlashVisual != null)
            {
                chargedEnergySlashRenderer = chargedEnergySlashVisual.GetComponent<SpriteRenderer>();
            }

            CreateMagneticPullVisual();
            CreateTimePulseVisual();
            CreateEnergyShieldVisual();

            attackAction = new InputAction("Attack", InputActionType.Button);
            attackAction.AddBinding("<Keyboard>/j");
            attackAction.AddBinding("<Gamepad>/buttonWest");

            energySlashAction = new InputAction("Energy Slash", InputActionType.Button);
            energySlashAction.AddBinding("<Keyboard>/k");
            energySlashAction.AddBinding("<Gamepad>/buttonNorth");

            chargedEnergyBeamAction = new InputAction("Charged Energy Beam", InputActionType.Button);
            chargedEnergyBeamAction.AddBinding("<Keyboard>/l");
            chargedEnergyBeamAction.AddBinding("<Gamepad>/rightShoulder");

            magneticPullAction = new InputAction("Magnetic Pull", InputActionType.Button);
            magneticPullAction.AddBinding("<Keyboard>/q");
            magneticPullAction.AddBinding("<Gamepad>/leftShoulder");

            timePulseAction = new InputAction("Time Pulse", InputActionType.Button);
            timePulseAction.AddBinding("<Keyboard>/e");
            timePulseAction.AddBinding("<Gamepad>/rightTrigger");

            attackDirectionAction = new InputAction(
                "Attack Direction",
                InputActionType.Value,
                expectedControlType: "Axis");
            attackDirectionAction.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/s")
                .With("Negative", "<Keyboard>/downArrow")
                .With("Positive", "<Keyboard>/w")
                .With("Positive", "<Keyboard>/upArrow");
            attackDirectionAction.AddCompositeBinding("1DAxis")
                .With("Negative", "<Gamepad>/dpad/down")
                .With("Positive", "<Gamepad>/dpad/up");
            attackDirectionAction.AddBinding("<Gamepad>/leftStick/y");
        }

        private void OnEnable()
        {
            attackDirectionAction.Enable();
            attackAction.Enable();
            energySlashAction.Enable();
            chargedEnergyBeamAction.Enable();
            magneticPullAction.Enable();
            timePulseAction.Enable();
            attackAction.performed += OnAttackPerformed;
            energySlashAction.performed += OnEnergySlashPerformed;
            energySlashAction.canceled += OnEnergySlashCanceled;
            chargedEnergyBeamAction.started += OnChargedEnergyBeamStarted;
            chargedEnergyBeamAction.canceled += OnChargedEnergyBeamCanceled;
            magneticPullAction.performed += OnMagneticPullPerformed;
            timePulseAction.performed += OnTimePulsePerformed;
            if (playerHealth != null)
            {
                playerHealth.Damaged += HandlePlayerDamaged;
                playerHealth.Died += HandlePlayerDied;
            }
            playerController.GroundSlamStarted += HandleGroundSlamStarted;
            playerController.GroundSlamImpacted += HandleGroundSlamImpacted;
        }

        private void OnDisable()
        {
            attackAction.performed -= OnAttackPerformed;
            energySlashAction.performed -= OnEnergySlashPerformed;
            energySlashAction.canceled -= OnEnergySlashCanceled;
            chargedEnergyBeamAction.started -= OnChargedEnergyBeamStarted;
            chargedEnergyBeamAction.canceled -= OnChargedEnergyBeamCanceled;
            magneticPullAction.performed -= OnMagneticPullPerformed;
            timePulseAction.performed -= OnTimePulsePerformed;
            attackAction.Disable();
            attackDirectionAction.Disable();
            energySlashAction.Disable();
            chargedEnergyBeamAction.Disable();
            magneticPullAction.Disable();
            timePulseAction.Disable();
            if (playerHealth != null)
            {
                playerHealth.Damaged -= HandlePlayerDamaged;
                playerHealth.Died -= HandlePlayerDied;
            }
            playerController.GroundSlamStarted -= HandleGroundSlamStarted;
            playerController.GroundSlamImpacted -= HandleGroundSlamImpacted;
            playerController.CancelGroundSlam();

            if (hitStopRoutine != null)
            {
                StopCoroutine(hitStopRoutine);
                Time.timeScale = timeScaleBeforeHitStop;
                hitStopRoutine = null;
            }

            ResetCombo();
            currentHorizontalComboVisualStep = 0;
            isAttacking = false;
            isChargedEnergyBeamActive = false;
            horizontalComboVisualEndsAt = float.NegativeInfinity;
            hasAttackActiveWindowStarted = false;
            ClearAttackBuffer();
            comboEndLockoutUntil = float.NegativeInfinity;
            isBladeSpinActive = false;
            ClearPendingSpecialInputs();
            CancelChargedEnergyBeamCharge();
            CancelChargedEnergySlashCharge();
            HideSwordSwingVisual();
            HideChargedEnergyBeamVisual();
            HideChargedEnergySlashVisual();
            HideMagneticPullVisual();
            DeactivateTimePulse();
            DeactivateEnergyShield();
        }

        public void CancelPendingActionsForControlLock()
        {
            CancelHorizontalCombo();
            ClearPendingSpecialInputs();
            ClearAttackBuffer();
            CancelChargedEnergyBeamCharge();
            CancelChargedEnergySlashCharge();
        }

        private void Update()
        {
            UpdateEnergyShield();
            ResetComboIfExpired();
            UpdatePendingSpecialInputs();
            UpdateAttackBuffer();
            FinalizePendingComboEnd();
            UpdateHitConfirmFlash();
            UpdateSwordSwingVisual();
            UpdateChargedEnergyBeamVisual();
            UpdateChargedEnergySlashVisual();
            UpdateMagneticPullVisual();
            UpdateTimePulse();
            UpdateChargedEnergyBeamCharge();
            UpdateChargedEnergySlashCharge();

            if (!isAttacking)
            {
                return;
            }

            if (Time.time < attackActiveStartsAt)
            {
                return;
            }

            if (!hasAttackActiveWindowStarted)
            {
                hasAttackActiveWindowStarted = true;
                if (isBladeSpinActive)
                {
                    HitBladeSpinDamageablesInRange();
                }
                else if (!isChargedEnergyBeamActive)
                {
                    HitDamageablesInRange();
                }
            }

            if (Time.time >= attackEndTime)
            {
                bool wasBladeSpinActive = isBladeSpinActive;
                isAttacking = false;
                isChargedEnergyBeamActive = false;
                isBladeSpinActive = false;
                HideSwordSwingVisual();
                HideChargedEnergyBeamVisual();
                HideChargedEnergySlashVisual();
                if (wasBladeSpinActive)
                {
                    EndComboWithLockout();
                }
                return;
            }

            if (isBladeSpinActive)
            {
                HitBladeSpinDamageablesInRange();
            }
            else if (!isChargedEnergyBeamActive)
            {
                HitDamageablesInRange();
            }
        }

        private void OnAttackPerformed(InputAction.CallbackContext context)
        {
            if ((playerHealth != null && playerHealth.IsDead)
                || playerController.IsControlLocked
                || isEnergyShieldActive)
            {
                ClearAttackBuffer();
                return;
            }

            if (IsComboEndLocked())
            {
                ClearAttackBuffer();
                return;
            }

            if (IsGroundSlamBlockingCombat()
                || chargedEnergyBeamState != ChargedEnergyBeamState.None
                || chargedEnergySlashState != ChargedEnergySlashState.None)
            {
                ClearAttackBuffer();
                return;
            }

            AttackDirection requestedDirection = ReadRequestedAttackDirection();

            if (Time.time < nextAttackTime)
            {
                if (currentHorizontalComboVisualStep > 0)
                {
                    if (currentHorizontalComboVisualStep >= 3
                        && !playerAbilitySystem.IsUnlocked(PlayerAbilityId.BladeSpin))
                    {
                        return;
                    }
                }

                BufferAttack(requestedDirection);
                return;
            }

            ClearAttackBuffer();
            ExecuteRequestedAttack(requestedDirection);
        }

        private void OnEnergySlashPerformed(InputAction.CallbackContext context)
        {
            if (playerController.IsControlLocked || isEnergyShieldActive)
            {
                return;
            }

            if (TryStartChargedEnergySlashFromChord())
            {
                return;
            }

            if (IsGroundSlamBlockingCombat()
                || chargedEnergyBeamState != ChargedEnergyBeamState.None
                || chargedEnergySlashState != ChargedEnergySlashState.None)
            {
                return;
            }

            if (!playerAbilitySystem.IsUnlocked(PlayerAbilityId.EnergySlash))
            {
                return;
            }

            hasPendingEnergySlash = true;
            pendingEnergySlashExpiresAt = Time.unscaledTime + chargedEnergySlashInputWindow;
        }

        private void OnMagneticPullPerformed(InputAction.CallbackContext context)
        {
            if (playerHealth == null
                || playerHealth.IsDead
                || isEnergyShieldActive
                || playerController.IsControlLocked
                || IsGroundSlamBlockingCombat()
                || isAttacking
                || chargedEnergyBeamState != ChargedEnergyBeamState.None
                || chargedEnergySlashState != ChargedEnergySlashState.None
                || !playerAbilitySystem.IsUnlocked(PlayerAbilityId.MagneticPull)
                || Time.unscaledTime < nextMagneticPullTime
                || !playerEnergy.HasEnergy(magneticPullEnergyCost))
            {
                return;
            }

            CollectMagneticPullTargets();
            if (magneticPullTargets.Count == 0
                || !playerEnergy.TrySpendEnergy(magneticPullEnergyCost))
            {
                return;
            }

            for (int i = 0; i < magneticPullTargets.Count; i++)
            {
                magneticPullTargets[i].TryBeginMagneticPull(
                    transform,
                    bodyCollider,
                    magneticPullDistance,
                    magneticPullDuration,
                    magneticPullMinimumSeparation);
            }

            nextMagneticPullTime = Time.unscaledTime
                + GetSpecialCooldownDuration(magneticPullCooldown, PlayerAbilityId.MagneticPull);
            ShowMagneticPullVisual();
        }

        private void CollectMagneticPullTargets()
        {
            magneticPullHits.Clear();
            magneticPullTargets.Clear();
            uniqueMagneticPullTargets.Clear();
            Bounds bounds = bodyCollider.bounds;
            float facingDirection = GetMagneticPullFacingDirection();
            Vector2 areaCenter = GetMagneticPullAreaCenter(bounds, facingDirection);
            Physics2D.OverlapBox(
                areaCenter,
                new Vector2(magneticPullRange, magneticPullHeight),
                0f,
                CreateDamageFilter(),
                magneticPullHits);

            for (int i = 0; i < magneticPullHits.Count; i++)
            {
                Collider2D hit = magneticPullHits[i];
                if (hit == null
                    || hit.transform == transform
                    || hit.transform.IsChildOf(transform)
                    || hit.GetComponentInParent<IDamageable>() == null)
                {
                    continue;
                }

                float signedHorizontalDistance =
                    (hit.bounds.center.x - bounds.center.x) * facingDirection;
                if (signedHorizontalDistance <= 0f)
                {
                    continue;
                }

                IMagneticPullTarget pullTarget = hit.GetComponentInParent<IMagneticPullTarget>();
                if (pullTarget != null
                    && pullTarget.CanBeMagneticallyPulled
                    && uniqueMagneticPullTargets.Add(pullTarget))
                {
                    magneticPullTargets.Add(pullTarget);
                }
            }
        }

        private float GetMagneticPullFacingDirection()
        {
            float facingDirection = Mathf.Sign(playerController.FacingDirection);
            return Mathf.Approximately(facingDirection, 0f) ? 1f : facingDirection;
        }

        private Vector2 GetMagneticPullAreaCenter(Bounds bounds, float facingDirection)
        {
            return new Vector2(
                bounds.center.x + facingDirection * magneticPullRange * 0.5f,
                bounds.center.y);
        }

        private void OnTimePulsePerformed(InputAction.CallbackContext context)
        {
            if (playerHealth == null
                || playerHealth.IsDead
                || isEnergyShieldActive
                || playerController.IsControlLocked
                || IsGroundSlamBlockingCombat()
                || isAttacking
                || chargedEnergyBeamState != ChargedEnergyBeamState.None
                || chargedEnergySlashState != ChargedEnergySlashState.None
                || isTimePulseActive
                || !playerAbilitySystem.IsUnlocked(PlayerAbilityId.TimePulse)
                || Time.unscaledTime < nextTimePulseTime
                || !playerEnergy.HasEnergy(timePulseEnergyCost)
                || !playerEnergy.TrySpendEnergy(timePulseEnergyCost))
            {
                return;
            }

            timePulseStartedAt = Time.unscaledTime;
            timePulseEndsAt = timePulseStartedAt + Mathf.Max(0f, timePulseDuration);
            nextTimePulseTime = timePulseStartedAt
                + GetSpecialCooldownDuration(timePulseCooldown, PlayerAbilityId.TimePulse);
            isTimePulseActive = true;
            ShowTimePulseVisual();
            RefreshTimePulseTargets();
        }

        private void UpdateTimePulse()
        {
            if (!isTimePulseActive)
            {
                return;
            }

            if (playerHealth == null
                || playerHealth.IsDead
                || Time.unscaledTime >= timePulseEndsAt)
            {
                DeactivateTimePulse();
                return;
            }

            RefreshTimePulseTargets();
            UpdateTimePulseVisual();
        }

        private void RefreshTimePulseTargets()
        {
            timePulseHits.Clear();
            currentTimePulseTargets.Clear();
            Physics2D.OverlapCircle(
                bodyCollider.bounds.center,
                timePulseRadius,
                CreateTimePulseFilter(),
                timePulseHits);

            for (int i = 0; i < timePulseHits.Count; i++)
            {
                Collider2D hit = timePulseHits[i];
                if (hit == null
                    || hit.transform == transform
                    || hit.transform.IsChildOf(transform))
                {
                    continue;
                }

                ITimePulseTarget target = hit.GetComponentInParent<ITimePulseTarget>();
                if (target == null
                    || !target.CanBeAffectedByTimePulse
                    || !currentTimePulseTargets.Add(target))
                {
                    continue;
                }

                target.SetTimePulseScale(GetTimePulseScale(target.TargetType));
            }

            foreach (ITimePulseTarget target in activeTimePulseTargets)
            {
                if (!currentTimePulseTargets.Contains(target) && IsTimePulseTargetAlive(target))
                {
                    target.SetTimePulseScale(1f);
                }
            }

            activeTimePulseTargets.Clear();
            foreach (ITimePulseTarget target in currentTimePulseTargets)
            {
                activeTimePulseTargets.Add(target);
            }
        }

        private float GetTimePulseScale(TimePulseTargetType targetType)
        {
            return targetType == TimePulseTargetType.Projectile
                ? projectileTimeScale
                : enemyTimeScale;
        }

        private ContactFilter2D CreateTimePulseFilter()
        {
            return new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = timePulseLayerMask,
                useTriggers = true
            };
        }

        private static bool IsTimePulseTargetAlive(ITimePulseTarget target)
        {
            return !(target is Object unityObject) || unityObject != null;
        }

        private void DeactivateTimePulse()
        {
            foreach (ITimePulseTarget target in activeTimePulseTargets)
            {
                if (IsTimePulseTargetAlive(target))
                {
                    target.SetTimePulseScale(1f);
                }
            }

            activeTimePulseTargets.Clear();
            currentTimePulseTargets.Clear();
            timePulseHits.Clear();
            isTimePulseActive = false;
            timePulseStartedAt = float.NegativeInfinity;
            timePulseEndsAt = float.NegativeInfinity;
            HideTimePulseVisual();
        }

        private void TryStartEnergySlash()
        {
            if (playerController.IsControlLocked
                || IsGroundSlamBlockingCombat()
                || !playerAbilitySystem.IsUnlocked(PlayerAbilityId.EnergySlash)
                || Time.time < nextAttackTime
                || Time.time < nextEnergySlashTime)
            {
                return;
            }

            if (!playerEnergy.TrySpendEnergy(energySlashCost))
            {
                return;
            }

            ClearAttackBuffer();
            nextEnergySlashTime = Time.time
                + GetSpecialCooldownDuration(energySlashCooldown, PlayerAbilityId.EnergySlash);
            EnergyAbilityStats stats = GetEnergySlashStats();
            SwordAttackStep energySlash = new SwordAttackStep
            {
                damage = stats.damage,
                activeTime = energySlashActiveTime,
                recoveryTime = energySlashRecoveryTime,
                knockbackMultiplier = energySlashKnockbackMultiplier,
                hitStopDuration = 0f,
                staggerDuration = energySlashStaggerDuration,
                cameraShakeIntensity = 0f,
                cameraShakeDuration = 0f,
                visualLocalPosition = energySlashVisualLocalPosition,
                visualLocalScale = energySlashVisualLocalScale,
                visualRotationDegrees = 0f
            };
            BeginAttack(
                energySlash,
                AttackDirection.Horizontal,
                0f,
                stats.range,
                stats.height,
                false,
                false,
                energySlashColor,
                visualScaleMultiplier: GetEvolutionVisualScale(
                    playerAbilitySystem.GetLevel(PlayerAbilityId.EnergySlash)));
        }

        private EnergyAbilityStats GetEnergySlashStats()
        {
            return GetEffectiveEnergyStats(
                energySlashEvolution,
                playerAbilitySystem.GetLevel(PlayerAbilityId.EnergySlash),
                new EnergyAbilityStats
                {
                    damage = energySlashDamage,
                    range = energySlashRange,
                    height = energySlashHeight
                });
        }

        private EnergyAbilityStats GetChargedEnergyBeamStats()
        {
            return GetChargedEnergyBeamStats(
                playerAbilitySystem.GetLevel(PlayerAbilityId.ChargedEnergyBeam));
        }

        private EnergyAbilityStats GetChargedEnergyBeamStats(PlayerAbilitySystem abilitySystem)
        {
            return GetChargedEnergyBeamStats(
                abilitySystem.GetLevel(PlayerAbilityId.ChargedEnergyBeam));
        }

        private EnergyAbilityStats GetChargedEnergyBeamStats(int level)
        {
            level = Mathf.Clamp(
                level,
                1,
                DefaultChargedEnergyBeamStats.Length);
            int index = level - 1;
            if (chargedEnergyBeamEvolution != null
                && index < chargedEnergyBeamEvolution.Length)
            {
                return chargedEnergyBeamEvolution[index];
            }

            return DefaultChargedEnergyBeamStats[index];
        }

        private EnergyAbilityStats GetChargedEnergySlashStats()
        {
            return GetEffectiveEnergyStats(
                chargedEnergySlashEvolution,
                playerAbilitySystem.GetLevel(PlayerAbilityId.ChargedEnergySlash),
                new EnergyAbilityStats
                {
                    damage = chargedEnergySlashDamage,
                    range = chargedEnergySlashRange,
                    height = chargedEnergySlashHeight
                });
        }

        private static EnergyAbilityStats GetEffectiveEnergyStats(
            EnergyAbilityStats[] evolution,
            int level,
            EnergyAbilityStats fallback)
        {
            if (evolution == null || evolution.Length == 0)
            {
                return fallback;
            }

            int index = Mathf.Clamp(level - 1, 0, evolution.Length - 1);
            return evolution[index];
        }

        private static float GetEvolutionVisualScale(int level)
        {
            return Mathf.Lerp(1f, 1.75f, Mathf.Clamp01((level - 1) / 3f));
        }

        private void OnEnergySlashCanceled(InputAction.CallbackContext context)
        {
            ReleaseChargedEnergySlash();
        }

        private void OnChargedEnergyBeamStarted(InputAction.CallbackContext context)
        {
            if (playerController.IsControlLocked || isEnergyShieldActive)
            {
                return;
            }

            if (TryStartChargedEnergySlashFromChord())
            {
                return;
            }

            if (IsGroundSlamBlockingCombat()
                || chargedEnergyBeamState != ChargedEnergyBeamState.None
                || chargedEnergySlashState != ChargedEnergySlashState.None
                || isAttacking
                || playerController.IsDashing
                || !playerAbilitySystem.IsUnlocked(PlayerAbilityId.ChargedEnergyBeam)
                || Time.time < nextAttackTime
                || Time.time < nextChargedEnergyBeamTime)
            {
                return;
            }

            hasPendingChargedEnergyBeam = true;
            pendingChargedEnergyBeamExpiresAt = Time.unscaledTime + chargedEnergySlashInputWindow;
        }

        private void TryStartChargedEnergyBeamCharge()
        {
            if (playerController.IsControlLocked
                || IsGroundSlamBlockingCombat()
                || isEnergyShieldActive
                || chargedEnergyBeamState != ChargedEnergyBeamState.None
                || chargedEnergySlashState != ChargedEnergySlashState.None
                || isAttacking
                || playerController.IsDashing
                || !playerAbilitySystem.IsUnlocked(PlayerAbilityId.ChargedEnergyBeam)
                || Time.time < nextAttackTime
                || Time.time < nextChargedEnergyBeamTime
                || !playerEnergy.HasEnergy(chargedEnergyBeamCost))
            {
                return;
            }

            chargedEnergyBeamState = ChargedEnergyBeamState.Charging;
            chargedEnergyBeamChargeElapsed = 0f;
            ShowChargedEnergyBeamChargeVisual(0f);
        }

        private void OnChargedEnergyBeamCanceled(InputAction.CallbackContext context)
        {
            if (hasPendingChargedEnergyBeam)
            {
                hasPendingChargedEnergyBeam = false;
            }

            if (chargedEnergySlashState != ChargedEnergySlashState.None)
            {
                ReleaseChargedEnergySlash();
                return;
            }

            if (chargedEnergyBeamState == ChargedEnergyBeamState.Charging)
            {
                CancelChargedEnergyBeamCharge();
                return;
            }

            if (chargedEnergyBeamState != ChargedEnergyBeamState.FullyCharged)
            {
                return;
            }

            if (!playerEnergy.TrySpendEnergy(chargedEnergyBeamCost))
            {
                CancelChargedEnergyBeamCharge();
                return;
            }

            int beamLevel = Mathf.Clamp(
                playerAbilitySystem.GetLevel(PlayerAbilityId.ChargedEnergyBeam),
                1,
                DefaultChargedEnergyBeamStats.Length);
            EnergyAbilityStats stats = GetChargedEnergyBeamStats(beamLevel);
            activeChargedEnergyBeamDamage = stats.damage;
            effectiveBeamRange = stats.range;
            activeChargedEnergyBeamHeight = stats.height;
            ClearAttackBuffer();
            nextChargedEnergyBeamTime = Time.time
                + GetSpecialCooldownDuration(
                    chargedEnergyBeamCooldown,
                    PlayerAbilityId.ChargedEnergyBeam);
            chargedEnergyBeamState = ChargedEnergyBeamState.None;
            FireChargedEnergyBeam();
        }

        private bool TryStartChargedEnergySlashFromChord()
        {
            if (!energySlashAction.IsPressed() || !chargedEnergyBeamAction.IsPressed())
            {
                return false;
            }

            float now = Time.unscaledTime;
            bool inputsOverlapWithinWindow = (hasPendingEnergySlash && now <= pendingEnergySlashExpiresAt)
                || (hasPendingChargedEnergyBeam && now <= pendingChargedEnergyBeamExpiresAt);
            if (!inputsOverlapWithinWindow)
            {
                return false;
            }

            ClearPendingSpecialInputs();
            if (playerController.IsControlLocked
                || IsGroundSlamBlockingCombat()
                || isEnergyShieldActive
                || chargedEnergySlashState != ChargedEnergySlashState.None
                || chargedEnergyBeamState != ChargedEnergyBeamState.None
                || isAttacking
                || playerController.IsDashing
                || !playerAbilitySystem.IsUnlocked(PlayerAbilityId.ChargedEnergySlash)
                || Time.time < nextAttackTime
                || Time.time < nextChargedEnergySlashTime
                || !playerEnergy.HasEnergy(chargedEnergySlashCost))
            {
                return true;
            }

            ClearAttackBuffer();
            chargedEnergySlashState = ChargedEnergySlashState.Charging;
            chargedEnergySlashChargeElapsed = 0f;
            ShowChargedEnergySlashChargeVisual(0f);
            return true;
        }

        private void UpdatePendingSpecialInputs()
        {
            if (playerController.IsControlLocked)
            {
                ClearPendingSpecialInputs();
                return;
            }

            if (TryStartChargedEnergySlashFromChord())
            {
                return;
            }

            float now = Time.unscaledTime;
            if (hasPendingEnergySlash && now >= pendingEnergySlashExpiresAt)
            {
                hasPendingEnergySlash = false;
                TryStartEnergySlash();
            }

            if (hasPendingChargedEnergyBeam && now >= pendingChargedEnergyBeamExpiresAt)
            {
                hasPendingChargedEnergyBeam = false;
                if (chargedEnergyBeamAction.IsPressed())
                {
                    TryStartChargedEnergyBeamCharge();
                }
            }
        }

        private void ClearPendingSpecialInputs()
        {
            hasPendingEnergySlash = false;
            hasPendingChargedEnergyBeam = false;
            pendingEnergySlashExpiresAt = 0f;
            pendingChargedEnergyBeamExpiresAt = 0f;
        }

        private void ReleaseChargedEnergySlash()
        {
            if (chargedEnergySlashState == ChargedEnergySlashState.Charging)
            {
                CancelChargedEnergySlashCharge();
                return;
            }

            if (chargedEnergySlashState != ChargedEnergySlashState.FullyCharged)
            {
                return;
            }

            if (!playerEnergy.TrySpendEnergy(chargedEnergySlashCost))
            {
                CancelChargedEnergySlashCharge();
                return;
            }

            ClearAttackBuffer();
            EnergyAbilityStats stats = GetChargedEnergySlashStats();
            nextChargedEnergySlashTime = Time.time
                + GetSpecialCooldownDuration(
                    chargedEnergySlashCooldown,
                    PlayerAbilityId.ChargedEnergySlash);
            chargedEnergySlashState = ChargedEnergySlashState.None;
            chargedEnergySlashChargeElapsed = 0f;
            SwordAttackStep chargedEnergySlash = new SwordAttackStep
            {
                damage = stats.damage,
                activeTime = chargedEnergySlashActiveTime,
                recoveryTime = chargedEnergySlashRecoveryTime,
                knockbackMultiplier = chargedEnergySlashKnockbackMultiplier,
                hitStopDuration = 0f,
                staggerDuration = chargedEnergySlashStaggerDuration,
                cameraShakeIntensity = 0f,
                cameraShakeDuration = 0f,
                visualLocalPosition = chargedEnergySlashAttackLocalPosition,
                visualLocalScale = chargedEnergySlashAttackLocalScale,
                visualRotationDegrees = 0f
            };
            BeginAttack(
                chargedEnergySlash,
                AttackDirection.Horizontal,
                0f,
                stats.range,
                stats.height,
                false,
                false,
                chargedEnergySlashFullChargeColor,
                false,
                visualScaleMultiplier: GetEvolutionVisualScale(
                    playerAbilitySystem.GetLevel(PlayerAbilityId.ChargedEnergySlash)));
            ShowChargedEnergySlashAttackVisual();
        }

        private AttackDirection ReadRequestedAttackDirection()
        {
            float verticalInput = attackDirectionAction.ReadValue<float>();
            if (verticalInput >= verticalInputThreshold)
            {
                return AttackDirection.Up;
            }

            return verticalInput <= -verticalInputThreshold
                ? AttackDirection.Down
                : AttackDirection.Horizontal;
        }

        private void ExecuteRequestedAttack(AttackDirection requestedDirection)
        {
            if (requestedDirection == AttackDirection.Up)
            {
                StartDirectionalAttack(upAttack, AttackDirection.Up);
                return;
            }

            if (requestedDirection == AttackDirection.Down && !IsGrounded())
            {
                StartDirectionalAttack(downAttack, AttackDirection.Down);
                return;
            }

            StartHorizontalAttack();
        }

        private void BufferAttack(AttackDirection requestedDirection)
        {
            if (currentHorizontalComboVisualStep > 0)
            {
                int availableComboSlots = Mathf.Max(0, 3 - nextComboIndex);
                if (availableComboSlots == 0
                    && playerAbilitySystem.IsUnlocked(PlayerAbilityId.BladeSpin))
                {
                    availableComboSlots = 1;
                }

                int queueCapacity = Mathf.Min(MaxBufferedComboAttacks, availableComboSlots);
                if (bufferedAttacks.Count >= queueCapacity)
                {
                    return;
                }

                bufferedAttacks.Enqueue(requestedDirection);
                attackBufferExpiresAt = float.PositiveInfinity;
                return;
            }

            if (attackBufferTime <= 0f)
            {
                return;
            }

            bufferedAttacks.Clear();
            bufferedAttacks.Enqueue(requestedDirection);
            attackBufferExpiresAt = Time.time + attackBufferTime;
        }

        private void UpdateAttackBuffer()
        {
            if (playerController.IsControlLocked || IsComboEndLocked())
            {
                ClearAttackBuffer();
                return;
            }

            if (IsGroundSlamBlockingCombat()
                || chargedEnergyBeamState != ChargedEnergyBeamState.None
                || chargedEnergySlashState != ChargedEnergySlashState.None)
            {
                return;
            }

            if (bufferedAttacks.Count == 0)
            {
                return;
            }

            bool canContinueToBladeSpin = resetComboWhenAttackEnds
                && nextComboIndex >= 3
                && playerAbilitySystem.IsUnlocked(PlayerAbilityId.BladeSpin);
            if (!canContinueToBladeSpin && Time.time > attackBufferExpiresAt)
            {
                bool wasFinalComboStep = resetComboWhenAttackEnds && nextComboIndex >= 3;
                ClearAttackBuffer();
                if (wasFinalComboStep)
                {
                    EndComboWithLockout();
                }
                return;
            }

            if (Time.time < nextAttackTime)
            {
                return;
            }

            AttackDirection requestedDirection = bufferedAttacks.Dequeue();
            if (bufferedAttacks.Count == 0)
            {
                attackBufferExpiresAt = 0f;
            }
            if (nextComboIndex > 0)
            {
                comboResetAt = Time.time + comboContinuationGraceTime;
            }
            ExecuteRequestedAttack(requestedDirection);
        }

        private void FinalizePendingComboEnd()
        {
            if (isAttacking
                || bufferedAttacks.Count > 0
                || !resetComboWhenAttackEnds
                || nextComboIndex < 3
                || Time.time < nextAttackTime)
            {
                return;
            }

            EndComboWithLockout();
        }

        private void ClearAttackBuffer()
        {
            bufferedAttacks.Clear();
            attackBufferExpiresAt = 0f;
        }

        private void StartHorizontalAttack()
        {
            if (IsComboEndLocked())
            {
                ClearAttackBuffer();
                return;
            }

            ResetComboIfExpired();
            if (nextComboIndex >= 3)
            {
                if (!playerAbilitySystem.IsUnlocked(PlayerAbilityId.BladeSpin))
                {
                    EndComboWithLockout();
                    return;
                }

                StartBladeSpinAttack();
                return;
            }

            SwordAttackStep attack = GetNextAttack();
            int comboStep = nextComboIndex + 1;
            attack.activeTime = ComboAttackActiveTime;
            attack.recoveryTime = ComboAttackAnimationDuration;

            BeginAttack(
                attack,
                AttackDirection.Horizontal,
                GetHorizontalAttackEnergyGain(),
                attackRange,
                attackHeight,
                true,
                true,
                swordSwingNormalColor,
                showSwordVisual: false,
                startupTime: GetHorizontalComboStartupTime(comboStep),
                minimumRecoveryTime: ComboAttackAnimationDuration);
            currentHorizontalComboVisualStep = comboStep;
            comboResetAt = Time.time
                + ComboAttackAnimationDuration
                + comboContinuationGraceTime;
            resetComboWhenAttackEnds = nextComboIndex == 2;
            nextComboIndex++;
        }

        private static float GetHorizontalComboStartupTime(int comboStep)
        {
            int impactFrame = comboStep == 3
                ? Attack3ImpactFrame
                : comboStep == 2 ? Attack2ImpactFrame : Attack1ImpactFrame;
            return impactFrame / ComboAttackFrameRate;
        }

        private void StartBladeSpinAttack()
        {
            SwordAttackStep attack = new SwordAttackStep
            {
                damage = bladeSpinDamage,
                activeTime = bladeSpinActiveTime,
                recoveryTime = bladeSpinRecoveryTime,
                knockbackMultiplier = bladeSpinKnockbackMultiplier,
                hitStopDuration = bladeSpinHitStopDuration,
                staggerDuration = bladeSpinStaggerDuration,
                cameraShakeIntensity = bladeSpinCameraShakeIntensity,
                cameraShakeDuration = bladeSpinCameraShakeDuration
            };

            BeginAttack(
                attack,
                AttackDirection.Horizontal,
                0f,
                bladeSpinRadius * 2f,
                bladeSpinRadius * 2f,
                false,
                true,
                bladeSpinColor,
                showSwordVisual: false,
                bladeSpin: true);
            resetComboWhenAttackEnds = true;
        }

        private void StartDirectionalAttack(SwordAttackStep attack, AttackDirection direction)
        {
            ResetCombo();
            float energyGain = direction == AttackDirection.Up
                ? energyGainUp
                : energyGainDown;
            BeginAttack(
                attack,
                direction,
                energyGain,
                attackRange,
                attackHeight,
                true,
                true,
                swordSwingNormalColor);
        }

        private void BeginAttack(
            SwordAttackStep attack,
            AttackDirection direction,
            float energyGain,
            float range,
            float height,
            bool generatesEnergy,
            bool emitsNoise,
            Color visualColor,
            bool showSwordVisual = true,
            bool bladeSpin = false,
            float visualScaleMultiplier = 1f,
            float startupTime = 0f,
            float minimumRecoveryTime = 0f)
        {
            currentHorizontalComboVisualStep = 0;
            isAttacking = true;
            isChargedEnergyBeamActive = false;
            isBladeSpinActive = bladeSpin;
            currentAttack = attack;
            currentAttackDirection = direction;
            currentEnergyGain = energyGain;
            currentAttackRange = range;
            currentAttackHeight = height;
            currentAttackGeneratesEnergy = generatesEnergy;
            currentAttackVisualColor = visualColor;
            currentAttackVisualScaleMultiplier = visualScaleMultiplier;
            float clampedStartupTime = Mathf.Max(0f, startupTime);
            attackActiveStartsAt = Time.time + clampedStartupTime;
            attackEndTime = attackActiveStartsAt + attack.activeTime;
            nextAttackTime = Time.time + Mathf.Max(attack.recoveryTime, minimumRecoveryTime);
            horizontalComboVisualEndsAt = minimumRecoveryTime > 0f
                ? Time.time + minimumRecoveryTime
                : float.NegativeInfinity;
            hitTargets.Clear();
            hasAttackActiveWindowStarted = clampedStartupTime <= 0f;
            hitConfirmAppliedThisAttack = false;
            hitStopAppliedThisAttack = false;
            pogoAppliedThisAttack = false;
            if (emitsNoise)
            {
                NoiseEmitter.Emit(transform.position, attackNoiseRadius, NoisePriority.Attack);
            }
            if (bladeSpin)
            {
                ShowBladeSpinVisual(attack.activeTime);
            }
            else if (showSwordVisual)
            {
                ShowSwordSwingVisual(attack);
            }

            if (hasAttackActiveWindowStarted && bladeSpin)
            {
                HitBladeSpinDamageablesInRange();
            }
            else if (hasAttackActiveWindowStarted)
            {
                HitDamageablesInRange();
            }
        }

        private void UpdateChargedEnergyBeamCharge()
        {
            if (chargedEnergyBeamState == ChargedEnergyBeamState.None)
            {
                return;
            }

            if (playerController.IsDashing)
            {
                CancelChargedEnergyBeamCharge();
                return;
            }

            if (chargedEnergyBeamState == ChargedEnergyBeamState.Charging)
            {
                chargedEnergyBeamChargeElapsed += Time.unscaledDeltaTime;
                float normalizedCharge = chargedEnergyBeamChargeTime > 0f
                    ? Mathf.Clamp01(chargedEnergyBeamChargeElapsed / chargedEnergyBeamChargeTime)
                    : 1f;
                ShowChargedEnergyBeamChargeVisual(normalizedCharge);
                if (normalizedCharge >= 1f)
                {
                    chargedEnergyBeamState = ChargedEnergyBeamState.FullyCharged;
                    ShowChargedEnergyBeamChargeVisual(1f);
                }
            }
        }

        private void CancelChargedEnergyBeamCharge()
        {
            chargedEnergyBeamState = ChargedEnergyBeamState.None;
            chargedEnergyBeamChargeElapsed = 0f;
            HideChargedEnergyBeamVisual();
        }

        private void HandlePlayerDamaged()
        {
            CancelHorizontalCombo();

            if (chargedEnergyBeamState != ChargedEnergyBeamState.None)
            {
                CancelChargedEnergyBeamCharge();
            }

            if (chargedEnergySlashState != ChargedEnergySlashState.None)
            {
                CancelChargedEnergySlashCharge();
            }
        }

        private void HandlePlayerDied()
        {
            CancelHorizontalCombo();
            DeactivateTimePulse();
        }

        private void CancelHorizontalCombo()
        {
            isAttacking = false;
            isChargedEnergyBeamActive = false;
            isBladeSpinActive = false;
            hasAttackActiveWindowStarted = false;
            currentHorizontalComboVisualStep = 0;
            horizontalComboVisualEndsAt = float.NegativeInfinity;
            hitTargets.Clear();
            ClearAttackBuffer();
            ResetCombo();
            HideSwordSwingVisual();
            HideChargedEnergyBeamVisual();
            HideChargedEnergySlashVisual();
        }

        private bool IsGroundSlamBlockingCombat()
        {
            return playerController.IsGroundSlamActive || playerController.IsGroundSlamRecovering;
        }

        private void HandleGroundSlamStarted()
        {
            currentHorizontalComboVisualStep = 0;
            horizontalComboVisualEndsAt = float.NegativeInfinity;
            ResetCombo();
            ClearPendingSpecialInputs();
            ClearAttackBuffer();
            CancelChargedEnergyBeamCharge();
            CancelChargedEnergySlashCharge();

            if (isAttacking)
            {
                isAttacking = false;
                isChargedEnergyBeamActive = false;
                isBladeSpinActive = false;
                HideSwordSwingVisual();
                HideChargedEnergyBeamVisual();
                HideChargedEnergySlashVisual();
            }
        }

        private void HandleGroundSlamImpacted(Vector2 _)
        {
            Vector2 impactCenter = GetGroundSlamImpactCenter(
                bodyCollider,
                playerController.GroundSlamImpactHeight);
            Collider2D[] hits = Physics2D.OverlapBoxAll(
                impactCenter,
                new Vector2(
                    playerController.GroundSlamImpactWidth,
                    playerController.GroundSlamImpactHeight),
                0f,
                damageLayerMask);
            hitTargets.Clear();

            foreach (Collider2D hit in hits)
            {
                if (hit.transform == transform || hit.transform.IsChildOf(transform))
                {
                    continue;
                }

                IDamageable damageable = hit.GetComponent<IDamageable>();
                if (damageable == null)
                {
                    damageable = hit.GetComponentInParent<IDamageable>();
                }

                if (damageable == null || !hitTargets.Add(damageable))
                {
                    continue;
                }

                float horizontalDirection = Mathf.Sign(hit.bounds.center.x - impactCenter.x);
                if (Mathf.Approximately(horizontalDirection, 0f))
                {
                    horizontalDirection = Mathf.Sign(playerController.FacingDirection);
                }

                if (!damageable.TakeDamage(new DamageInfo(
                    GetFinalAttackDamage(playerController.GroundSlamDamage),
                    new Vector2(horizontalDirection, 0f),
                    playerController.GroundSlamKnockback,
                    playerController.GroundSlamStagger,
                    transform)))
                {
                    continue;
                }
            }
        }

        private static Vector2 GetGroundSlamImpactCenter(Collider2D playerCollider, float impactHeight)
        {
            Bounds bounds = playerCollider.bounds;
            return new Vector2(
                bounds.center.x,
                bounds.min.y + impactHeight * 0.5f + GroundSlamImpactGroundOffset);
        }

        private void UpdateChargedEnergySlashCharge()
        {
            if (chargedEnergySlashState == ChargedEnergySlashState.None)
            {
                return;
            }

            if (playerController.IsDashing)
            {
                CancelChargedEnergySlashCharge();
                return;
            }

            if (chargedEnergySlashState != ChargedEnergySlashState.Charging)
            {
                return;
            }

            chargedEnergySlashChargeElapsed += Time.unscaledDeltaTime;
            float normalizedCharge = chargedEnergySlashChargeTime > 0f
                ? Mathf.Clamp01(chargedEnergySlashChargeElapsed / chargedEnergySlashChargeTime)
                : 1f;
            ShowChargedEnergySlashChargeVisual(normalizedCharge);
            if (normalizedCharge >= 1f)
            {
                chargedEnergySlashState = ChargedEnergySlashState.FullyCharged;
                ShowChargedEnergySlashChargeVisual(1f);
            }
        }

        private void CancelChargedEnergySlashCharge()
        {
            chargedEnergySlashState = ChargedEnergySlashState.None;
            chargedEnergySlashChargeElapsed = 0f;
            HideChargedEnergySlashVisual();
        }

        private void ShowChargedEnergySlashChargeVisual(float normalizedCharge)
        {
            if (chargedEnergySlashVisual == null)
            {
                return;
            }

            float facingDirection = Mathf.Sign(playerController.FacingDirection);
            chargedEnergySlashVisual.localPosition = new Vector3(
                Mathf.Abs(chargedEnergySlashChargeLocalPosition.x) * facingDirection,
                chargedEnergySlashChargeLocalPosition.y,
                0f);
            float evolutionScale = GetEvolutionVisualScale(
                playerAbilitySystem.GetLevel(PlayerAbilityId.ChargedEnergySlash));
            Vector2 visualScale = Vector2.Lerp(
                chargedEnergySlashChargeMinScale,
                chargedEnergySlashChargeMaxScale,
                normalizedCharge) * evolutionScale;
            chargedEnergySlashVisual.localScale = new Vector3(
                Mathf.Abs(visualScale.x),
                visualScale.y,
                1f);
            chargedEnergySlashVisual.localRotation = Quaternion.Euler(0f, 0f, -15f * facingDirection);
            chargedEnergySlashVisualEndTime = float.PositiveInfinity;
            if (chargedEnergySlashRenderer != null)
            {
                chargedEnergySlashRenderer.color = Color.Lerp(
                    chargedEnergySlashChargeColor,
                    chargedEnergySlashFullChargeColor,
                    normalizedCharge);
            }

            chargedEnergySlashVisual.gameObject.SetActive(true);
        }

        private void ShowChargedEnergySlashAttackVisual()
        {
            if (chargedEnergySlashVisual == null)
            {
                return;
            }

            float facingDirection = Mathf.Sign(playerController.FacingDirection);
            chargedEnergySlashVisual.localPosition = new Vector3(
                Mathf.Abs(chargedEnergySlashAttackLocalPosition.x) * facingDirection,
                chargedEnergySlashAttackLocalPosition.y,
                0f);
            float evolutionScale = GetEvolutionVisualScale(
                playerAbilitySystem.GetLevel(PlayerAbilityId.ChargedEnergySlash));
            chargedEnergySlashVisual.localScale = new Vector3(
                Mathf.Abs(chargedEnergySlashAttackLocalScale.x) * evolutionScale,
                chargedEnergySlashAttackLocalScale.y * evolutionScale,
                1f);
            chargedEnergySlashVisual.localRotation = Quaternion.Euler(0f, 0f, -10f * facingDirection);
            chargedEnergySlashVisualEndTime = Time.time + chargedEnergySlashActiveTime;
            if (chargedEnergySlashRenderer != null)
            {
                chargedEnergySlashRenderer.color = chargedEnergySlashFullChargeColor;
            }

            chargedEnergySlashVisual.gameObject.SetActive(true);
        }

        private void UpdateChargedEnergySlashVisual()
        {
            if (chargedEnergySlashVisual != null
                && chargedEnergySlashVisual.gameObject.activeSelf
                && Time.time >= chargedEnergySlashVisualEndTime)
            {
                HideChargedEnergySlashVisual();
            }
        }

        private void HideChargedEnergySlashVisual()
        {
            chargedEnergySlashVisualEndTime = 0f;
            if (chargedEnergySlashVisual != null)
            {
                chargedEnergySlashVisual.gameObject.SetActive(false);
            }
        }

        private void ShowChargedEnergyBeamChargeVisual(float normalizedCharge)
        {
            if (chargedEnergyBeamVisual == null)
            {
                return;
            }

            float facingDirection = Mathf.Sign(playerController.FacingDirection);
            Bounds bounds = bodyCollider.bounds;
            float evolutionScale = GetEvolutionVisualScale(
                playerAbilitySystem.GetLevel(PlayerAbilityId.ChargedEnergyBeam));
            chargedEnergyBeamVisual.position = new Vector3(
                bounds.center.x + facingDirection * (bounds.extents.x + chargedEnergyBeamMuzzleOffset),
                bounds.center.y + chargedEnergyBeamMuzzleHeight,
                transform.position.z);
            SetChargedEnergyBeamWorldSize(Vector2.Lerp(
                chargedEnergyBeamChargeMinSize * evolutionScale,
                chargedEnergyBeamChargeMaxSize * evolutionScale,
                normalizedCharge));
            chargedEnergyBeamVisual.rotation = Quaternion.identity;
            chargedEnergyBeamVisualEndTime = float.PositiveInfinity;
            if (chargedEnergyBeamRenderer != null)
            {
                chargedEnergyBeamRenderer.color = Color.Lerp(
                    chargedEnergyBeamChargeColor,
                    chargedEnergyBeamFullChargeColor,
                    normalizedCharge);
            }

            chargedEnergyBeamVisual.gameObject.SetActive(true);
        }

        private void FireChargedEnergyBeam()
        {
            float facingDirection = Mathf.Sign(playerController.FacingDirection);
            Vector2 direction = Vector2.right * facingDirection;
            Bounds bounds = bodyCollider.bounds;
            Vector2 origin = GetChargedEnergyBeamOrigin(
                bounds,
                facingDirection,
                activeChargedEnergyBeamHeight,
                playerController.IsGroundedForAbilities);
            ContactFilter2D contactFilter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = chargedEnergyBeamLayerMask,
                useTriggers = false
            };
            float boxCastDistance = effectiveBeamRange;
            int hitCount = Physics2D.BoxCast(
                origin,
                new Vector2(ChargedEnergyBeamCastWidth, activeChargedEnergyBeamHeight),
                0f,
                direction,
                contactFilter,
                chargedEnergyBeamHits,
                boxCastDistance);

            RaycastHit2D nearestHit = default;
            float beamLength = effectiveBeamRange;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit2D hit = chargedEnergyBeamHits[i];
                if (hit.collider == null
                    || hit.collider == bodyCollider
                    || hit.transform == transform
                    || hit.transform.IsChildOf(transform)
                    || hit.distance >= beamLength)
                {
                    continue;
                }

                nearestHit = hit;
                beamLength = hit.distance;
            }

            isAttacking = true;
            isChargedEnergyBeamActive = true;
            attackEndTime = Time.time + chargedEnergyBeamActiveTime;
            nextAttackTime = Time.time + chargedEnergyBeamRecoveryTime;
            hitTargets.Clear();

            if (nearestHit.collider != null)
            {
                IDamageable damageable = nearestHit.collider.GetComponentInParent<IDamageable>();
                if (damageable != null && hitTargets.Add(damageable))
                {
                    damageable.TakeDamage(new DamageInfo(
                        GetFinalAttackDamage(activeChargedEnergyBeamDamage),
                        direction,
                        chargedEnergyBeamKnockbackMultiplier,
                        chargedEnergyBeamStaggerDuration,
                        transform));
                }
            }

            ShowChargedEnergyBeamFireVisual(origin, direction, beamLength);
        }

        private Vector2 GetChargedEnergyBeamOrigin(
            Bounds bounds,
            float facingDirection,
            float beamHeight,
            bool preventGroundOverlap)
        {
            float requestedY = bounds.center.y + chargedEnergyBeamMuzzleHeight;
            float minimumY = bounds.min.y
                + Mathf.Max(0f, beamHeight) * 0.5f
                + ChargedEnergyBeamGroundClearance;
            return new Vector2(
                bounds.center.x + facingDirection * (bounds.extents.x + chargedEnergyBeamMuzzleOffset),
                preventGroundOverlap ? Mathf.Max(requestedY, minimumY) : requestedY);
        }

        private void ShowChargedEnergyBeamFireVisual(
            Vector2 origin,
            Vector2 direction,
            float beamLength)
        {
            if (chargedEnergyBeamVisual == null)
            {
                return;
            }

            chargedEnergyBeamVisual.position = origin + direction * (beamLength * 0.5f);
            chargedEnergyBeamVisual.rotation = Quaternion.identity;
            SetChargedEnergyBeamWorldSize(new Vector2(
                Mathf.Max(0.01f, beamLength),
                chargedEnergyBeamVisualThickness * Mathf.Max(
                    1f,
                    activeChargedEnergyBeamHeight / Mathf.Max(0.01f, chargedEnergyBeamHeight))));
            chargedEnergyBeamVisualEndTime = Time.time + chargedEnergyBeamActiveTime;
            if (chargedEnergyBeamRenderer != null)
            {
                chargedEnergyBeamRenderer.color = chargedEnergyBeamFullChargeColor;
            }

            chargedEnergyBeamVisual.gameObject.SetActive(true);
        }

        private void SetChargedEnergyBeamWorldSize(Vector2 worldSize)
        {
            Transform parent = chargedEnergyBeamVisual.parent;
            Vector3 parentScale = parent != null ? parent.lossyScale : Vector3.one;
            float parentScaleX = Mathf.Max(0.0001f, Mathf.Abs(parentScale.x));
            float parentScaleY = Mathf.Max(0.0001f, Mathf.Abs(parentScale.y));
            chargedEnergyBeamVisual.localScale = new Vector3(
                Mathf.Abs(worldSize.x) / parentScaleX,
                Mathf.Abs(worldSize.y) / parentScaleY,
                1f);
        }

        private void UpdateChargedEnergyBeamVisual()
        {
            if (chargedEnergyBeamVisual != null
                && chargedEnergyBeamVisual.gameObject.activeSelf
                && Time.time >= chargedEnergyBeamVisualEndTime)
            {
                HideChargedEnergyBeamVisual();
            }
        }

        private void HideChargedEnergyBeamVisual()
        {
            chargedEnergyBeamVisualEndTime = 0f;
            if (chargedEnergyBeamVisual != null)
            {
                chargedEnergyBeamVisual.gameObject.SetActive(false);
            }
        }

        private void HitDamageablesInRange()
        {
            Collider2D[] hits = Physics2D.OverlapBoxAll(
                GetAttackCenter(currentAttackDirection, currentAttackRange),
                GetAttackSize(currentAttackDirection, currentAttackRange, currentAttackHeight),
                0f,
                damageLayerMask);
            bool hitAnyNewTarget = false;

            foreach (Collider2D hit in hits)
            {
                if (hit == bodyCollider)
                {
                    continue;
                }

                IDamageable damageable = hit.GetComponentInParent<IDamageable>();
                if (damageable != null && hitTargets.Add(damageable))
                {
                    bool damageApplied = damageable.TakeDamage(new DamageInfo(
                        GetFinalAttackDamage(currentAttack.damage),
                        GetAttackDirection(),
                        currentAttack.knockbackMultiplier,
                        currentAttack.staggerDuration,
                        transform));
                    hitAnyNewTarget = true;
                    if (damageApplied)
                    {
                        PlayHorizontalHitImpact(hit);
                        if (currentAttackGeneratesEnergy)
                        {
                            playerEnergy.RestoreEnergy(currentEnergyGain);
                        }
                    }
                }
            }

            if (hitAnyNewTarget)
            {
                ShowHitConfirmFlash();

                if (!hitStopAppliedThisAttack)
                {
                    hitStopAppliedThisAttack = true;
                    StartHitStop();
                }

                TryApplyPogoBounce();
            }
        }

        private void PlayHorizontalHitImpact(Collider2D hitCollider)
        {
            if (currentAttackDirection != AttackDirection.Horizontal
                || currentHorizontalComboVisualStep < 1
                || currentHorizontalComboVisualStep > 3)
            {
                return;
            }

            HitImpactVFX.Play(
                (HitImpactVFX.ImpactType)currentHorizontalComboVisualStep,
                HitImpactTarget.ResolvePosition(hitCollider),
                playerController.FacingDirection);
        }

        private void HitBladeSpinDamageablesInRange()
        {
            Vector2 center = bodyCollider.bounds.center;
            bladeSpinHits.Clear();
            Physics2D.OverlapCircle(
                center,
                bladeSpinRadius,
                CreateDamageFilter(),
                bladeSpinHits);
            bool hitAnyNewTarget = false;

            foreach (Collider2D hit in bladeSpinHits)
            {
                if (hit == null
                    || hit.transform == transform
                    || hit.transform.IsChildOf(transform))
                {
                    continue;
                }

                IDamageable damageable = hit.GetComponent<IDamageable>();
                if (damageable == null)
                {
                    damageable = hit.GetComponentInParent<IDamageable>();
                }

                if (damageable == null || !hitTargets.Add(damageable))
                {
                    continue;
                }

                float horizontalDirection = Mathf.Sign(hit.bounds.center.x - center.x);
                bool damageApplied = damageable.TakeDamage(new DamageInfo(
                    GetFinalAttackDamage(bladeSpinDamage),
                    new Vector2(horizontalDirection, 0f),
                    bladeSpinKnockbackMultiplier,
                    bladeSpinStaggerDuration,
                    transform));
                hitAnyNewTarget |= damageApplied;
            }

            if (hitAnyNewTarget)
            {
                ShowHitConfirmFlash();

                if (!hitStopAppliedThisAttack)
                {
                    hitStopAppliedThisAttack = true;
                    StartHitStop();
                }
            }
        }

        private ContactFilter2D CreateDamageFilter()
        {
            return new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = damageLayerMask,
                useTriggers = false
            };
        }

        private int GetFinalAttackDamage(int baseDamage)
        {
            float multiplier = 1f;
            MonoBehaviour[] components = GetComponents<MonoBehaviour>();
            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] is IAttackDamageMultiplierProvider provider)
                {
                    multiplier *= Mathf.Max(0f, provider.AttackDamageMultiplier);
                }
            }

            return Mathf.Max(0, Mathf.RoundToInt(baseDamage * multiplier));
        }

        private float GetSpecialCooldownDuration(float baseCooldown, PlayerAbilityId abilityId)
        {
            float multiplier = 1f;
            if (playerAbilitySystem != null && playerAbilitySystem.IsUnlocked(abilityId))
            {
                MonoBehaviour[] components = GetComponents<MonoBehaviour>();
                for (int i = 0; i < components.Length; i++)
                {
                    if (components[i] is ISpecialAbilityCooldownMultiplierProvider provider)
                    {
                        multiplier *= Mathf.Max(0f, provider.SpecialAbilityCooldownMultiplier);
                    }
                }
            }

            return Mathf.Max(0f, baseCooldown) * multiplier;
        }

        private float GetHorizontalAttackEnergyGain()
        {
            return nextComboIndex switch
            {
                0 => energyGainA1,
                1 => energyGainA2,
                _ => energyGainA3
            };
        }

        private void ShowHitConfirmFlash()
        {
            if (hitConfirmAppliedThisAttack)
            {
                return;
            }

            hitConfirmAppliedThisAttack = true;
            if (cameraFollow != null)
            {
                cameraFollow.Shake(
                    currentAttack.cameraShakeIntensity,
                    currentAttack.cameraShakeDuration);
            }

            if (swordSwingRenderer == null || hitConfirmFlashDuration <= 0f)
            {
                return;
            }

            swordSwingRenderer.color = Color.white;
            hitConfirmFlashEndsAt = Time.unscaledTime + hitConfirmFlashDuration;
        }

        private void UpdateHitConfirmFlash()
        {
            if (hitConfirmFlashEndsAt <= 0f || Time.unscaledTime < hitConfirmFlashEndsAt)
            {
                return;
            }

            hitConfirmFlashEndsAt = 0f;
            if (swordSwingRenderer != null
                && swordSwingVisual != null
                && swordSwingVisual.gameObject.activeSelf)
            {
                swordSwingRenderer.color = currentAttackVisualColor;
            }
        }

        private void TryApplyPogoBounce()
        {
            if (pogoAppliedThisAttack
                || currentAttackDirection != AttackDirection.Down
                || IsGrounded())
            {
                return;
            }

            pogoAppliedThisAttack = true;
            playerController.ApplyPogoBounce(pogoVelocity);
        }

        private Vector2 GetAttackCenter(AttackDirection direction, float range)
        {
            Bounds bounds = bodyCollider.bounds;

            if (direction == AttackDirection.Up || direction == AttackDirection.Down)
            {
                float verticalDirection = direction == AttackDirection.Up ? 1f : -1f;
                float yOffset = verticalDirection * (bounds.extents.y + range * 0.5f);
                return new Vector2(bounds.center.x, bounds.center.y + yOffset);
            }

            float facingDirection = Mathf.Sign(playerController.FacingDirection);
            float xOffset = facingDirection * (bounds.extents.x + range * 0.5f);
            return new Vector2(bounds.center.x + xOffset, bounds.center.y);
        }

        private static Vector2 GetAttackSize(
            AttackDirection direction,
            float range,
            float height)
        {
            return direction == AttackDirection.Horizontal
                ? new Vector2(range, height)
                : new Vector2(height, range);
        }

        private Vector2 GetAttackDirection()
        {
            float facingDirection = Mathf.Sign(playerController.FacingDirection);

            if (currentAttackDirection == AttackDirection.Up)
            {
                return new Vector2(facingDirection, 1f).normalized;
            }

            if (currentAttackDirection == AttackDirection.Down)
            {
                return new Vector2(facingDirection, -1f).normalized;
            }

            return new Vector2(facingDirection, 0f);
        }

        private bool IsGrounded()
        {
            ContactFilter2D filter = new ContactFilter2D
            {
                useTriggers = false
            };

            int hitCount = bodyCollider.Cast(Vector2.down, filter, groundHits, groundCheckDistance);
            for (int i = 0; i < hitCount; i++)
            {
                if (groundHits[i].collider != bodyCollider)
                {
                    return true;
                }
            }

            return false;
        }

        private void StartHitStop()
        {
            if (currentAttack.hitStopDuration <= 0f || hitStopRoutine != null)
            {
                return;
            }

            hitStopRoutine = StartCoroutine(HitStop());
        }

        private System.Collections.IEnumerator HitStop()
        {
            timeScaleBeforeHitStop = Time.timeScale;
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(currentAttack.hitStopDuration);
            Time.timeScale = timeScaleBeforeHitStop;
            hitStopRoutine = null;
        }

        private SwordAttackStep GetNextAttack()
        {
            if (nextComboIndex == 1)
            {
                return attack2;
            }

            return nextComboIndex == 2 ? attack3 : attack1;
        }

        private void ResetComboIfExpired()
        {
            if (nextComboIndex > 0
                && bufferedAttacks.Count == 0
                && Time.time >= comboResetAt)
            {
                ResetCombo();
            }
        }

        private void ResetCombo()
        {
            nextComboIndex = 0;
            comboResetAt = 0f;
            resetComboWhenAttackEnds = false;
        }

        private bool IsComboEndLocked()
        {
            return Time.time < comboEndLockoutUntil;
        }

        private void EndComboWithLockout()
        {
            ResetCombo();
            ClearAttackBuffer();
            comboEndLockoutUntil = Time.time + Mathf.Max(0f, comboEndLockout);
        }

        private void ShowSwordSwingVisual(SwordAttackStep attack)
        {
            if (swordSwingVisual == null)
            {
                return;
            }

            float facingDirection = Mathf.Sign(playerController.FacingDirection);
            Vector2 visualPosition = attack.visualLocalPosition;
            Vector2 visualScale = attack.visualLocalScale * currentAttackVisualScaleMultiplier;

            swordSwingVisual.localPosition = new Vector3(
                Mathf.Abs(visualPosition.x) * facingDirection,
                visualPosition.y,
                0f);
            swordSwingVisual.localScale = new Vector3(
                Mathf.Abs(visualScale.x),
                visualScale.y,
                1f);
            swordSwingVisual.localRotation = Quaternion.Euler(
                0f,
                0f,
                attack.visualRotationDegrees * facingDirection);
            RestoreSwordSwingColor();
            if (swordSwingRenderer != null)
            {
                swordSwingRenderer.color = currentAttackVisualColor;
            }

            swordSwingVisualEndTime = Time.time + attack.activeTime;
            swordSwingVisual.gameObject.SetActive(true);
        }

        private void ShowBladeSpinVisual(float activeTime)
        {
            if (swordSwingVisual == null)
            {
                return;
            }

            swordSwingVisual.localPosition = Vector3.zero;
            swordSwingVisual.localRotation = Quaternion.identity;
            swordSwingVisual.localScale = new Vector3(
                Mathf.Max(0.01f, bladeSpinRadius * 2f),
                Mathf.Max(0.01f, bladeSpinRadius * 2f),
                1f);
            RestoreSwordSwingColor();
            if (swordSwingRenderer != null)
            {
                swordSwingRenderer.color = bladeSpinColor;
            }

            swordSwingVisualEndTime = Time.time + activeTime;
            swordSwingVisual.gameObject.SetActive(true);
        }

        private void UpdateSwordSwingVisual()
        {
            if (swordSwingVisual != null
                && swordSwingVisual.gameObject.activeSelf
                && Time.time >= swordSwingVisualEndTime)
            {
                HideSwordSwingVisual();
            }
        }

        private void HideSwordSwingVisual()
        {
            RestoreSwordSwingColor();

            if (swordSwingVisual != null)
            {
                swordSwingVisual.gameObject.SetActive(false);
            }
        }

        private void RestoreSwordSwingColor()
        {
            hitConfirmFlashEndsAt = 0f;
            if (swordSwingRenderer != null)
            {
                swordSwingRenderer.color = swordSwingNormalColor;
            }
        }

        private void CreateMagneticPullVisual()
        {
            if (magneticPullVisual == null && swordSwingVisual != null)
            {
                magneticPullVisual = Instantiate(swordSwingVisual, transform);
                magneticPullVisual.name = "Magnetic Pull Visual";
            }

            if (magneticPullVisual == null)
            {
                return;
            }

            magneticPullRenderer = magneticPullVisual.GetComponent<SpriteRenderer>();
            magneticPullVisual.localPosition = Vector3.zero;
            magneticPullVisual.localRotation = Quaternion.identity;
            magneticPullVisual.gameObject.SetActive(false);
        }

        private void ShowMagneticPullVisual()
        {
            if (magneticPullVisual == null)
            {
                return;
            }

            magneticPullVisualStartedAt = Time.unscaledTime;
            magneticPullVisualEndTime = magneticPullVisualStartedAt + MagneticPullPulseDuration;
            float facingDirection = GetMagneticPullFacingDirection();
            Vector2 areaCenter = GetMagneticPullAreaCenter(bodyCollider.bounds, facingDirection);
            magneticPullVisual.localPosition = transform.InverseTransformPoint(areaCenter);
            magneticPullVisual.localRotation = Quaternion.identity;
            magneticPullVisual.localScale = new Vector3(
                Mathf.Max(0.01f, magneticPullRange),
                Mathf.Max(0.01f, magneticPullHeight),
                1f);
            if (magneticPullRenderer != null)
            {
                magneticPullRenderer.color = magneticPullColor;
            }

            magneticPullVisual.gameObject.SetActive(true);
        }

        private void UpdateMagneticPullVisual()
        {
            if (magneticPullVisual == null || !magneticPullVisual.gameObject.activeSelf)
            {
                return;
            }

            if (Time.unscaledTime >= magneticPullVisualEndTime)
            {
                HideMagneticPullVisual();
                return;
            }

            float progress = Mathf.InverseLerp(
                magneticPullVisualStartedAt,
                magneticPullVisualEndTime,
                Time.unscaledTime);
            magneticPullVisual.localScale = new Vector3(
                Mathf.Lerp(magneticPullRange * 0.7f, magneticPullRange, progress),
                magneticPullHeight,
                1f);
            if (magneticPullRenderer != null)
            {
                Color color = magneticPullColor;
                color.a *= 1f - progress;
                magneticPullRenderer.color = color;
            }
        }

        private void HideMagneticPullVisual()
        {
            magneticPullVisualStartedAt = float.NegativeInfinity;
            magneticPullVisualEndTime = float.NegativeInfinity;
            if (magneticPullVisual != null)
            {
                magneticPullVisual.gameObject.SetActive(false);
            }
        }

        private void CreateTimePulseVisual()
        {
            if (timePulseVisual == null && swordSwingVisual != null)
            {
                timePulseVisual = Instantiate(swordSwingVisual, transform);
                timePulseVisual.name = "Time Pulse Visual";
            }

            if (timePulseVisual == null)
            {
                return;
            }

            timePulseRenderer = timePulseVisual.GetComponent<SpriteRenderer>();
            timePulseVisual.localPosition = Vector3.zero;
            timePulseVisual.localRotation = Quaternion.identity;
            timePulseVisual.gameObject.SetActive(false);
        }

        private void ShowTimePulseVisual()
        {
            if (timePulseVisual == null)
            {
                return;
            }

            timePulseVisual.localPosition = transform.InverseTransformPoint(bodyCollider.bounds.center);
            timePulseVisual.localRotation = Quaternion.identity;
            timePulseVisual.localScale = Vector3.one * Mathf.Max(0.01f, timePulseRadius * 0.3f);
            if (timePulseRenderer != null)
            {
                Color initialColor = timePulseColor;
                initialColor.a = Mathf.Max(initialColor.a, 0.75f);
                timePulseRenderer.color = initialColor;
            }

            timePulseVisual.gameObject.SetActive(true);
        }

        private void UpdateTimePulseVisual()
        {
            if (timePulseVisual == null || !timePulseVisual.gameObject.activeSelf)
            {
                return;
            }

            timePulseVisual.localPosition = transform.InverseTransformPoint(bodyCollider.bounds.center);
            float elapsed = Time.unscaledTime - timePulseStartedAt;
            float diameter = timePulseRadius * 2f;
            float initialProgress = Mathf.Clamp01(elapsed / TimePulseInitialPulseDuration);
            float haloPulse = 1f + Mathf.Sin(elapsed * 3f) * 0.02f;
            float visualSize = Mathf.Lerp(diameter * 0.15f, diameter, initialProgress) * haloPulse;
            timePulseVisual.localScale = Vector3.one * Mathf.Max(0.01f, visualSize);

            if (timePulseRenderer != null)
            {
                Color color = timePulseColor;
                color.a = Mathf.Lerp(Mathf.Max(timePulseColor.a, 0.75f), timePulseColor.a, initialProgress);
                timePulseRenderer.color = color;
            }
        }

        private void UpdateEnergyShield()
        {
            if (isEnergyShieldActive)
            {
                if (!CanMaintainEnergyShield())
                {
                    DeactivateEnergyShield();
                    return;
                }

                float now = Time.unscaledTime;
                float interval = Mathf.Max(0.01f, energyShieldRechargeInterval);
                while (energyShieldRechargeTicks < 5
                    && now >= nextEnergyShieldRechargeAt)
                {
                    playerEnergy.RestoreEnergy(Mathf.Max(0f, energyShieldRechargePerTick));
                    energyShieldRechargeTicks++;
                    energyShieldPulseEndsAt = now + 0.14f;
                    energyShieldHitFlashEndsAt = energyShieldPulseEndsAt;
                    nextEnergyShieldRechargeAt += interval;
                }

                if (now >= energyShieldEndsAt)
                {
                    DeactivateEnergyShield();
                    return;
                }

                UpdateEnergyShieldVisual();
                return;
            }

            if (!IsEnergyShieldDownInputHeld())
            {
                energyShieldRequiresRelease = false;
            }

            if (CanStartEnergyShield())
            {
                float now = Time.unscaledTime;
                isEnergyShieldActive = true;
                energyShieldRequiresRelease = true;
                energyShieldEndsAt = now + Mathf.Max(0f, energyShieldDuration);
                nextEnergyShieldRechargeAt = now + Mathf.Max(0.01f, energyShieldRechargeInterval);
                nextEnergyShieldTime = now
                    + GetSpecialCooldownDuration(
                        energyShieldCooldown,
                        PlayerAbilityId.EnergyShield);
                energyShieldRechargeTicks = 0;
                ClearPendingSpecialInputs();
                ClearAttackBuffer();
                UpdateEnergyShieldVisual(true);
            }
        }

        private bool CanStartEnergyShield()
        {
            return playerAbilitySystem.IsUnlocked(PlayerAbilityId.EnergyShield)
                && !playerHealth.IsDead
                && playerController.IsGroundedForAbilities
                && IsEnergyShieldDownInputHeld()
                && !energyShieldRequiresRelease
                && Time.unscaledTime >= nextEnergyShieldTime
                && !playerController.IsGroundSlamActive
                && !playerController.IsGroundSlamRecovering
                && !playerController.IsDashing
                && !playerController.IsControlLocked
                && !isAttacking
                && Time.time >= nextAttackTime
                && chargedEnergyBeamState == ChargedEnergyBeamState.None
                && chargedEnergySlashState == ChargedEnergySlashState.None;
        }

        private bool CanMaintainEnergyShield()
        {
            return !playerHealth.IsDead
                && playerController.IsGroundedForAbilities
                && IsEnergyShieldDownInputHeld()
                && !playerController.IsGroundSlamActive
                && !playerController.IsGroundSlamRecovering
                && !playerController.IsDashing
                && !playerController.IsControlLocked;
        }

        private bool IsEnergyShieldDownInputHeld()
        {
            bool keyboardDown = Keyboard.current != null && Keyboard.current.sKey.isPressed;
            return keyboardDown || attackDirectionAction.ReadValue<float>() <= -0.5f;
        }

        private void CreateEnergyShieldVisual()
        {
            if (energyShieldVisual == null && swordSwingVisual != null)
            {
                energyShieldVisual = Instantiate(swordSwingVisual, transform);
                energyShieldVisual.name = "Energy Shield Visual";
            }

            if (energyShieldVisual == null)
            {
                return;
            }

            energyShieldRenderer = energyShieldVisual.GetComponent<SpriteRenderer>();
            energyShieldVisual.localPosition = Vector3.zero;
            energyShieldVisual.localRotation = Quaternion.identity;
            energyShieldVisual.gameObject.SetActive(false);
        }

        private void UpdateEnergyShieldVisual(bool show = false)
        {
            if (energyShieldVisual == null)
            {
                return;
            }

            if (show)
            {
                energyShieldVisual.gameObject.SetActive(true);
            }

            if (!energyShieldVisual.gameObject.activeSelf)
            {
                return;
            }

            energyShieldVisual.localPosition = bodyCollider != null
                ? transform.InverseTransformPoint(bodyCollider.bounds.center)
                : Vector3.zero;
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 5f) * 0.035f;
            if (Time.unscaledTime < energyShieldPulseEndsAt)
            {
                pulse += 0.12f;
            }
            energyShieldVisual.localScale = new Vector3(1.8f * pulse, 2.2f * pulse, 1f);

            if (energyShieldRenderer != null)
            {
                Color color = Time.unscaledTime < energyShieldHitFlashEndsAt
                    ? Color.white
                    : energyShieldColor;
                energyShieldRenderer.color = color;
            }
        }

        private void DeactivateEnergyShield()
        {
            isEnergyShieldActive = false;
            energyShieldHitFlashEndsAt = float.NegativeInfinity;
            energyShieldPulseEndsAt = float.NegativeInfinity;
            energyShieldEndsAt = float.NegativeInfinity;
            nextEnergyShieldRechargeAt = float.PositiveInfinity;
            energyShieldRechargeTicks = 0;
            energyShieldRequiresRelease = true;
            if (energyShieldVisual != null)
            {
                energyShieldVisual.gameObject.SetActive(false);
            }
        }

        public void CancelEnergyShield()
        {
            if (isEnergyShieldActive)
            {
                DeactivateEnergyShield();
            }
        }

        public void NotifyEnergyShieldBlockedHit()
        {
            if (!isEnergyShieldActive)
            {
                return;
            }

            energyShieldHitFlashEndsAt = Time.unscaledTime + 0.08f;
            UpdateEnergyShieldVisual(true);
        }

        private void HideTimePulseVisual()
        {
            if (timePulseVisual != null)
            {
                timePulseVisual.gameObject.SetActive(false);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Collider2D selectedCollider = bodyCollider != null ? bodyCollider : GetComponent<Collider2D>();
            PlayerController selectedController = playerController != null ? playerController : GetComponent<PlayerController>();
            PlayerAbilitySystem selectedAbilitySystem = playerAbilitySystem != null
                ? playerAbilitySystem
                : GetComponent<PlayerAbilitySystem>();

            if (selectedCollider == null || selectedController == null)
            {
                return;
            }

            Bounds bounds = selectedCollider.bounds;
            float facingDirection = Mathf.Sign(selectedController.FacingDirection);
            float xOffset = facingDirection * (bounds.extents.x + attackRange * 0.5f);
            float yOffset = bounds.extents.y + attackRange * 0.5f;

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(
                new Vector3(bounds.center.x + xOffset, bounds.center.y, transform.position.z),
                GetAttackSize(AttackDirection.Horizontal, attackRange, attackHeight));
            Gizmos.DrawWireCube(
                new Vector3(bounds.center.x, bounds.center.y + yOffset, transform.position.z),
                GetAttackSize(AttackDirection.Up, attackRange, attackHeight));
            Gizmos.DrawWireCube(
                new Vector3(bounds.center.x, bounds.center.y - yOffset, transform.position.z),
                GetAttackSize(AttackDirection.Down, attackRange, attackHeight));

            if (selectedAbilitySystem != null)
            {
                EnergyAbilityStats energySlashStats = GetEffectiveEnergyStats(
                    energySlashEvolution,
                    selectedAbilitySystem.GetLevel(PlayerAbilityId.EnergySlash),
                    new EnergyAbilityStats
                    {
                        damage = energySlashDamage,
                        range = energySlashRange,
                        height = energySlashHeight
                    });
                Gizmos.color = energySlashColor;
                Gizmos.DrawWireCube(
                    new Vector3(
                        bounds.center.x + facingDirection * (bounds.extents.x + energySlashStats.range * 0.5f),
                        bounds.center.y,
                        transform.position.z),
                    new Vector3(energySlashStats.range, energySlashStats.height, 0f));

                EnergyAbilityStats beamStats = GetChargedEnergyBeamStats(selectedAbilitySystem);
                Vector2 beamOrigin = GetChargedEnergyBeamOrigin(
                    bounds,
                    facingDirection,
                    beamStats.height,
                    selectedController.IsGroundedForAbilities);
                Gizmos.color = chargedEnergyBeamFullChargeColor;
                Gizmos.DrawWireCube(
                    new Vector3(
                        beamOrigin.x + facingDirection * beamStats.range * 0.5f,
                        beamOrigin.y,
                        transform.position.z),
                    new Vector3(beamStats.range, beamStats.height, 0f));

                EnergyAbilityStats chargedSlashStats = GetEffectiveEnergyStats(
                    chargedEnergySlashEvolution,
                    selectedAbilitySystem.GetLevel(PlayerAbilityId.ChargedEnergySlash),
                    new EnergyAbilityStats
                    {
                        damage = chargedEnergySlashDamage,
                        range = chargedEnergySlashRange,
                        height = chargedEnergySlashHeight
                    });
                Gizmos.color = chargedEnergySlashFullChargeColor;
                Gizmos.DrawWireCube(
                    new Vector3(
                        bounds.center.x + facingDirection * (bounds.extents.x + chargedSlashStats.range * 0.5f),
                        bounds.center.y,
                        transform.position.z),
                    new Vector3(chargedSlashStats.range, chargedSlashStats.height, 0f));
            }

            Gizmos.color = Color.cyan;
            Vector2 groundSlamImpactCenter = GetGroundSlamImpactCenter(
                selectedCollider,
                selectedController.GroundSlamImpactHeight);
            Gizmos.DrawWireCube(
                new Vector3(groundSlamImpactCenter.x, groundSlamImpactCenter.y, transform.position.z),
                new Vector3(
                    selectedController.GroundSlamImpactWidth,
                    selectedController.GroundSlamImpactHeight,
                    0f));

            Gizmos.color = bladeSpinColor;
            Gizmos.DrawWireSphere(bounds.center, bladeSpinRadius);

            Gizmos.color = magneticPullColor;
            Gizmos.DrawWireCube(
                GetMagneticPullAreaCenter(bounds, facingDirection),
                new Vector3(magneticPullRange, magneticPullHeight, 0f));

            Gizmos.color = timePulseColor;
            Gizmos.DrawWireSphere(bounds.center, timePulseRadius);
        }
    }
}
