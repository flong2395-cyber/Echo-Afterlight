using System;
using EchoAfterlight.Core;
using EchoAfterlight.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EchoAfterlight.Player
{
    /// <summary>
    /// Logical form contract used by Last Resort, damage routing and Seraph visuals.
    /// </summary>
    public interface ISeraphFormState
    {
        bool IsSeraphActive { get; }
    }

    public enum EssencePowerActivationResult
    {
        Activated,
        Locked,
        EssenceIncomplete,
        Dead,
        AlreadyActive,
        Transforming,
        ControlLocked,
        GameplayPaused
    }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerAbilitySystem))]
    [RequireComponent(typeof(PlayerHealth))]
    [RequireComponent(typeof(PlayerEnergy))]
    [RequireComponent(typeof(PlayerController))]
    public sealed class EssencePowerAbility : MonoBehaviour,
        ISeraphFormState,
        IIncomingDamageAbsorber
    {
        [Header("Essence")]
        [SerializeField, Min(0.01f)] private float maxEssence = 100f;

        [Header("Seraph")]
        [SerializeField, Min(0.01f)] private float seraphDuration = 150f;
        [SerializeField, Min(0.01f)] private float energyDrainInterval = 5f;
        [SerializeField, Range(0.01f, 1f)] private float maxEnergyDrainPerTick = 0.1f;
        [SerializeField, Min(0f)] private float healthToEnergyUnitsPerSecond = 10f;

        [Header("Diagnostics")]
        [SerializeField] private bool logActivationDiagnostics;

        private PlayerAbilitySystem abilitySystem;
        private PlayerHealth playerHealth;
        private PlayerEnergy playerEnergy;
        private PlayerController playerController;
        private PlayerCombat playerCombat;
        private LastResortAbility lastResort;
        private InputAction activationAction;
        private float currentEssence;
        private float seraphTimeRemaining;
        private float drainElapsed;
        private float pendingConversionUnits;
        private int observedAttempts;

        public bool IsUnlocked => abilitySystem != null
            && abilitySystem.IsUnlocked(PlayerAbilityId.EssencePower);
        public bool IsSeraphActive { get; private set; }
        public bool IsEssenceFull => currentEssence >= MaxEssence;
        public float CurrentEssence => currentEssence;
        public float MaxEssence => Mathf.Max(0.01f, maxEssence);
        public float NormalizedEssence => Mathf.Clamp01(currentEssence / MaxEssence);
        public float SeraphTimeRemaining => Mathf.Max(0f, seraphTimeRemaining);
        public float SeraphDuration => Mathf.Max(0.01f, seraphDuration);
        public float NormalizedSeraphTime => IsSeraphActive
            ? Mathf.Clamp01(seraphTimeRemaining / SeraphDuration)
            : 0f;

        public event Action StateChanged;
        public event Action<bool> SeraphStateChanged;
        public event Action<bool, float> TransformationStarted;
        public event Action<EssencePowerActivationResult> ActivationAttempted;

        private void Awake()
        {
            abilitySystem = GetComponent<PlayerAbilitySystem>();
            playerHealth = GetComponent<PlayerHealth>();
            playerEnergy = GetComponent<PlayerEnergy>();
            playerController = GetComponent<PlayerController>();
            playerCombat = GetComponent<PlayerCombat>();
            lastResort = GetComponent<LastResortAbility>();
            observedAttempts = playerHealth.CurrentAttempts;

            activationAction = new InputAction("Essence Power", InputActionType.Button);
            activationAction.AddBinding("<Keyboard>/r");
            activationAction.AddBinding("<Gamepad>/leftTrigger");
        }

        private void OnEnable()
        {
            observedAttempts = playerHealth.CurrentAttempts;
            activationAction.performed += HandleActivationPerformed;
            activationAction.Enable();
            abilitySystem.AbilityChanged += HandleAbilityChanged;
            playerHealth.Died += HandleDied;
            playerHealth.AttemptsChanged += HandleAttemptsChanged;
            DamageableDummy.Defeated += HandleEnemyDefeated;
        }

        private void OnDisable()
        {
            if (activationAction != null)
            {
                activationAction.performed -= HandleActivationPerformed;
                activationAction.Disable();
            }

            if (abilitySystem != null)
            {
                abilitySystem.AbilityChanged -= HandleAbilityChanged;
            }

            if (playerHealth != null)
            {
                playerHealth.Died -= HandleDied;
                playerHealth.AttemptsChanged -= HandleAttemptsChanged;
            }

            DamageableDummy.Defeated -= HandleEnemyDefeated;
            EndSeraph();
        }

        private void OnDestroy()
        {
            activationAction?.Dispose();
        }

        private void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            HandleDevelopmentInput();
#endif

            if (!IsSeraphActive || playerHealth.IsDead)
            {
                return;
            }

            float elapsed = Time.deltaTime;
            if (elapsed <= 0f)
            {
                return;
            }

            seraphTimeRemaining = Mathf.Max(0f, seraphTimeRemaining - elapsed);
            drainElapsed += elapsed;
            while (IsSeraphActive && drainElapsed >= energyDrainInterval)
            {
                drainElapsed -= energyDrainInterval;
                playerEnergy.DrainEnergy(playerEnergy.MaxEnergy * maxEnergyDrainPerTick);
                if (playerEnergy.CurrentEnergy <= 0f)
                {
                    EndSeraph();
                }
            }

            if (!IsSeraphActive)
            {
                return;
            }

            UpdateHealthToEnergyConversion(elapsed);
            if (seraphTimeRemaining <= 0f)
            {
                EndSeraph();
                return;
            }

            StateChanged?.Invoke();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void HandleDevelopmentInput()
        {
            if (Keyboard.current == null || !Keyboard.current.f8Key.wasPressedThisFrame)
            {
                return;
            }

            FillEssenceForDevelopment();
        }

        [ContextMenu("Development/Fill Essence To Maximum")]
        private void FillEssenceForDevelopment()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning(
                    "[EssencePower] Development fill is available only during Play Mode.",
                    this);
                return;
            }

            currentEssence = MaxEssence;
            StateChanged?.Invoke();
            Debug.Log(
                $"[EssencePower] Development fill: Essence={CurrentEssence:0.##}/{MaxEssence:0.##}, "
                + $"Unlocked={IsUnlocked}. Press R to test activation.",
                this);
        }
#endif

        public EssencePowerActivationResult TryActivate()
        {
            EssencePowerActivationResult result = GetActivationResult();
            if (result != EssencePowerActivationResult.Activated)
            {
                ActivationAttempted?.Invoke(result);
                return result;
            }

            lastResort ??= GetComponent<LastResortAbility>();
            lastResort?.CancelForSeraph();
            currentEssence = 0f;
            seraphTimeRemaining = SeraphDuration;
            drainElapsed = 0f;
            pendingConversionUnits = 0f;
            IsSeraphActive = true;
            TransformationStarted?.Invoke(true, 0f);
            SeraphStateChanged?.Invoke(true);
            StateChanged?.Invoke();
            ActivationAttempted?.Invoke(EssencePowerActivationResult.Activated);

            if (playerEnergy.CurrentEnergy <= 0f)
            {
                EndSeraph();
            }

            return EssencePowerActivationResult.Activated;
        }

        public bool AddEssence(float amount)
        {
            if (amount <= 0f || IsSeraphActive || !IsUnlocked || currentEssence >= MaxEssence)
            {
                return false;
            }

            float previous = currentEssence;
            currentEssence = Mathf.Clamp(currentEssence + amount, 0f, MaxEssence);
            if (Mathf.Approximately(previous, currentEssence))
            {
                return false;
            }

            StateChanged?.Invoke();
            return true;
        }

        public void RestoreEssenceTo(float amount)
        {
            currentEssence = Mathf.Clamp(amount, 0f, MaxEssence);
            EndSeraph();
            StateChanged?.Invoke();
        }

        public bool TryAbsorbIncomingDamage(int damage)
        {
            if (!IsSeraphActive || damage <= 0)
            {
                return false;
            }

            playerEnergy.DrainEnergy(damage);
            if (playerEnergy.CurrentEnergy <= 0f)
            {
                EndSeraph();
            }

            return true;
        }

        public void EndSeraph()
        {
            if (!IsSeraphActive)
            {
                seraphTimeRemaining = 0f;
                drainElapsed = 0f;
                pendingConversionUnits = 0f;
                return;
            }

            IsSeraphActive = false;
            seraphTimeRemaining = 0f;
            drainElapsed = 0f;
            pendingConversionUnits = 0f;
            TransformationStarted?.Invoke(false, 0f);
            SeraphStateChanged?.Invoke(false);
            StateChanged?.Invoke();
        }

        private EssencePowerActivationResult GetActivationResult()
        {
            if (!IsUnlocked)
            {
                return EssencePowerActivationResult.Locked;
            }

            if (playerHealth == null || playerHealth.IsDead)
            {
                return EssencePowerActivationResult.Dead;
            }

            if (IsSeraphActive)
            {
                return EssencePowerActivationResult.AlreadyActive;
            }

            if (!IsEssenceFull)
            {
                return EssencePowerActivationResult.EssenceIncomplete;
            }

            lastResort ??= GetComponent<LastResortAbility>();
            if (lastResort != null && lastResort.IsTransforming)
            {
                return EssencePowerActivationResult.Transforming;
            }

            if (playerController != null
                && (playerController.IsControlLocked
                    || playerController.IsDashing
                    || playerController.IsGroundSlamActive
                    || playerController.IsGroundSlamRecovering))
            {
                return EssencePowerActivationResult.ControlLocked;
            }

            if (playerCombat != null
                && (playerCombat.IsEnergyShieldActive
                    || playerCombat.IsAttack1Active
                    || playerCombat.IsAttack2Active
                    || playerCombat.IsAttack3Active))
            {
                return EssencePowerActivationResult.ControlLocked;
            }

            if (Time.timeScale <= 0f)
            {
                return EssencePowerActivationResult.GameplayPaused;
            }

            return EssencePowerActivationResult.Activated;
        }

        private void UpdateHealthToEnergyConversion(float elapsed)
        {
            if (!IsConversionInputHeld()
                || playerHealth.CurrentHealth <= 1
                || playerEnergy.CurrentEnergy >= playerEnergy.MaxEnergy
                || playerController.IsControlLocked)
            {
                return;
            }

            pendingConversionUnits += healthToEnergyUnitsPerSecond * elapsed;
            int availableHealth = playerHealth.CurrentHealth - 1;
            int availableEnergyCapacity = Mathf.FloorToInt(
                playerEnergy.MaxEnergy - playerEnergy.CurrentEnergy);
            int units = Mathf.Min(
                Mathf.FloorToInt(pendingConversionUnits),
                availableHealth,
                availableEnergyCapacity);
            if (units <= 0 || !playerHealth.DrainHealthWithoutDamage(units, 1))
            {
                return;
            }

            pendingConversionUnits -= units;
            playerEnergy.RestoreEnergy(units);
        }

        private static bool IsConversionInputHeld()
        {
            bool keyboardHeld = Keyboard.current != null && Keyboard.current.sKey.isPressed;
            bool gamepadHeld = Gamepad.current != null
                && (Gamepad.current.dpad.down.isPressed
                    || Gamepad.current.leftStick.ReadValue().y <= -0.5f);
            return keyboardHeld || gamepadHeld;
        }

        private void HandleActivationPerformed(InputAction.CallbackContext context)
        {
            if (logActivationDiagnostics)
            {
                Debug.Log(
                    $"[EssencePower] Activation input received. "
                    + $"Essence={CurrentEssence:0.##}/{MaxEssence:0.##}, "
                    + $"Unlocked={IsUnlocked}, SeraphActive={IsSeraphActive}.",
                    this);
            }

            EssencePowerActivationResult result = TryActivate();
            if (logActivationDiagnostics)
            {
                Debug.Log(
                    $"[EssencePower] Activation result: {result}. "
                    + $"Essence={CurrentEssence:0.##}/{MaxEssence:0.##}, "
                    + $"Unlocked={IsUnlocked}, SeraphActive={IsSeraphActive}.",
                    this);
            }
        }

        private void HandleEnemyDefeated(DamageableDummy enemy, DamageInfo killingBlow)
        {
            if (enemy == null
                || killingBlow.Attacker == null
                || (killingBlow.Attacker != transform
                    && !killingBlow.Attacker.IsChildOf(transform)))
            {
                return;
            }

            AddEssence(enemy.EssenceReward);
        }

        private void HandleAbilityChanged(PlayerAbilityId id, int level)
        {
            if (id == PlayerAbilityId.EssencePower)
            {
                StateChanged?.Invoke();
            }
        }

        private void HandleAttemptsChanged(int current, int maximum)
        {
            if (current < observedAttempts)
            {
                currentEssence = 0f;
                EndSeraph();
            }

            observedAttempts = current;
        }

        private void HandleDied()
        {
            currentEssence = 0f;
            EndSeraph();
            StateChanged?.Invoke();
        }

        private void OnValidate()
        {
            maxEssence = Mathf.Max(0.01f, maxEssence);
            seraphDuration = Mathf.Max(0.01f, seraphDuration);
            energyDrainInterval = Mathf.Max(0.01f, energyDrainInterval);
            maxEnergyDrainPerTick = Mathf.Clamp(maxEnergyDrainPerTick, 0.01f, 1f);
            healthToEnergyUnitsPerSecond = Mathf.Max(0f, healthToEnergyUnitsPerSecond);
            currentEssence = Mathf.Clamp(currentEssence, 0f, MaxEssence);
        }
    }
}
