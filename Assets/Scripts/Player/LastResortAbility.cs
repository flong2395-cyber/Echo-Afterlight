using System;
using System.Collections;
using EchoAfterlight.Core;
using EchoAfterlight.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EchoAfterlight.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerAbilitySystem))]
    [RequireComponent(typeof(PlayerHealth))]
    [RequireComponent(typeof(PlayerEnergy))]
    [RequireComponent(typeof(PlayerController))]
    public sealed class LastResortAbility : MonoBehaviour,
        IMovementSpeedMultiplierProvider,
        IAttackDamageMultiplierProvider,
        IIncomingDamageMultiplierProvider,
        ISpecialAbilityCooldownMultiplierProvider,
        IDamageImmunityProvider
    {
        [Header("Activation")]
        [SerializeField, Range(0.01f, 1f)] private float healthThreshold = 0.25f;
        [SerializeField, Min(0f)] private float transformationDuration = 8f / 12f;
        [SerializeField, Min(0f)] private float reversionDuration = 0.35f;

        [Header("Shadow Modifiers")]
        [SerializeField, Min(0f)] private float attackDamageMultiplier = 1.25f;
        [SerializeField, Min(0f)] private float movementSpeedMultiplier = 1.25f;
        [SerializeField, Min(0f)] private float incomingDamageMultiplier = 0.75f;
        [SerializeField, Min(0f)] private float specialCooldownMultiplier = 0.5f;

        [Header("Health Drain")]
        [SerializeField, Min(0.01f)] private float drainInterval = 5f;
        [SerializeField, Range(0.01f, 1f)] private float maxHealthDrainPerTick = 0.1f;

        [Header("Energy Conversion")]
        [SerializeField] private PlayerAbilityId conversionRequiredAbility = PlayerAbilityId.ChargedEnergyBeam;
        [SerializeField, Min(0f)] private float conversionUnitsPerSecond = 10f;

        private PlayerAbilitySystem abilitySystem;
        private PlayerHealth playerHealth;
        private PlayerEnergy playerEnergy;
        private PlayerController playerController;
        private Coroutine transitionRoutine;
        private float drainElapsed;
        private float pendingDrainHealth;
        private float pendingConvertedHealth;
        private float timeScaleBeforeTransformation = 1f;
        private bool consumedDuringLastAttempt;
        private bool isActivationTransforming;
        private bool wasControlLockedBeforeTransformation;
        private bool ownsWorldFreeze;
        private bool ownsControlLock;

        public bool IsActive { get; private set; }
        public bool IsTransforming { get; private set; }
        public bool WasConsumedDuringLastAttempt => consumedDuringLastAttempt;
        public float MovementSpeedMultiplier => IsActive ? movementSpeedMultiplier : 1f;
        public float AttackDamageMultiplier => IsActive ? attackDamageMultiplier : 1f;
        public float IncomingDamageMultiplier => IsActive ? incomingDamageMultiplier : 1f;
        public float SpecialAbilityCooldownMultiplier => IsActive ? specialCooldownMultiplier : 1f;
        public bool IsDamageImmune => isActivationTransforming;

        public event Action<bool> StateChanged;
        public event Action<bool, float> TransformationStarted;

        private void Awake()
        {
            abilitySystem = GetComponent<PlayerAbilitySystem>();
            playerHealth = GetComponent<PlayerHealth>();
            playerEnergy = GetComponent<PlayerEnergy>();
            playerController = GetComponent<PlayerController>();
        }

        private void OnEnable()
        {
            playerHealth.HealthChanged += HandleHealthChanged;
            playerHealth.AttemptsChanged += HandleAttemptsChanged;
            playerHealth.Died += HandleDied;
            abilitySystem.AbilityChanged += HandleAbilityChanged;

            if (playerHealth.CurrentAttempts > 1)
            {
                consumedDuringLastAttempt = false;
            }

            TryBeginActivation();
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.HealthChanged -= HandleHealthChanged;
                playerHealth.AttemptsChanged -= HandleAttemptsChanged;
                playerHealth.Died -= HandleDied;
            }

            if (abilitySystem != null)
            {
                abilitySystem.AbilityChanged -= HandleAbilityChanged;
            }

            StopTransition();
            SetActive(false);
        }

        private void Update()
        {
            if (!IsActive || playerHealth.IsDead)
            {
                return;
            }

            UpdateHealthDrain();
            UpdateEnergyConversion();
        }

        private void HandleHealthChanged(int currentHealth, int maxHealth)
        {
            if (IsActive
                && maxHealth > 0
                && (float)currentHealth / maxHealth <= healthThreshold)
            {
                EndLastResort();
            }
            else if (!IsActive && !IsTransforming)
            {
                TryBeginActivation();
            }
        }

        private void HandleAttemptsChanged(int currentAttempts, int maxAttempts)
        {
            if (currentAttempts > 1)
            {
                consumedDuringLastAttempt = false;
                if (IsActive || IsTransforming)
                {
                    EndLastResort();
                }
            }
        }

        private void HandleDied()
        {
            StopTransition();
            SetActive(false);
        }

        private void HandleAbilityChanged(PlayerAbilityId id, int level)
        {
            if (id == PlayerAbilityId.LastResort && level > 0)
            {
                TryBeginActivation();
            }
        }

        private void TryBeginActivation()
        {
            if (!CanActivate())
            {
                return;
            }

            consumedDuringLastAttempt = true;
            transitionRoutine = StartCoroutine(ActivateRoutine());
        }

        private bool CanActivate()
        {
            return abilitySystem != null
                && playerHealth != null
                && abilitySystem.IsUnlocked(PlayerAbilityId.LastResort)
                && !consumedDuringLastAttempt
                && !IsActive
                && !IsTransforming
                && !IsSeraphActive()
                && !playerHealth.IsDead
                && playerHealth.CurrentAttempts == 1
                && playerHealth.CurrentHealth > 0
                && playerHealth.MaxHealth > 0
                && (float)playerHealth.CurrentHealth / playerHealth.MaxHealth <= healthThreshold;
        }

        private IEnumerator ActivateRoutine()
        {
            IsTransforming = true;
            isActivationTransforming = true;
            wasControlLockedBeforeTransformation = playerController.IsExternalControlLocked;
            ownsControlLock = !wasControlLockedBeforeTransformation;
            playerController.SetExternalControlLocked(true);

            timeScaleBeforeTransformation = Time.timeScale;
            Time.timeScale = 0f;
            ownsWorldFreeze = true;

            playerHealth.RestoreFullHealth();
            TransformationStarted?.Invoke(true, transformationDuration);

            float endsAt = Time.unscaledTime + transformationDuration;
            while (Time.unscaledTime < endsAt && !playerHealth.IsDead && isActiveAndEnabled)
            {
                yield return null;
            }

            if (!playerHealth.IsDead && isActiveAndEnabled)
            {
                SetActive(true);
            }

            isActivationTransforming = false;
            IsTransforming = false;
            RestoreWorldAndControl();
            transitionRoutine = null;
        }

        private void UpdateHealthDrain()
        {
            drainElapsed += Time.deltaTime;
            while (drainElapsed >= drainInterval && IsActive)
            {
                drainElapsed -= drainInterval;
                pendingDrainHealth += playerHealth.MaxHealth * maxHealthDrainPerTick;
                int healthToDrain = Mathf.FloorToInt(pendingDrainHealth);
                if (healthToDrain <= 0)
                {
                    continue;
                }

                pendingDrainHealth -= healthToDrain;
                int exitHealth = GetExitHealth();
                playerHealth.DrainHealthWithoutDamage(healthToDrain, exitHealth);
                if (playerHealth.CurrentHealth <= exitHealth)
                {
                    EndLastResort();
                }
            }
        }

        private void UpdateEnergyConversion()
        {
            if (!IsActive
                || !abilitySystem.IsUnlocked(conversionRequiredAbility)
                || !IsConversionInputHeld()
                || playerHealth.CurrentHealth >= playerHealth.MaxHealth
                || playerEnergy.CurrentEnergy <= 0f)
            {
                return;
            }

            pendingConvertedHealth += conversionUnitsPerSecond * Time.deltaTime;
            int missingHealth = playerHealth.MaxHealth - playerHealth.CurrentHealth;
            int availableEnergy = Mathf.FloorToInt(playerEnergy.CurrentEnergy);
            int units = Mathf.Min(
                Mathf.FloorToInt(pendingConvertedHealth),
                missingHealth,
                availableEnergy);
            if (units <= 0 || !playerEnergy.TrySpendEnergy(units))
            {
                return;
            }

            pendingConvertedHealth -= units;
            playerHealth.RestoreHealth(units);
        }

        private bool IsConversionInputHeld()
        {
            bool keyboardHeld = Keyboard.current != null && Keyboard.current.sKey.isPressed;
            bool gamepadHeld = Gamepad.current != null
                && (Gamepad.current.dpad.down.isPressed
                    || Gamepad.current.leftStick.ReadValue().y <= -0.5f);
            return keyboardHeld || gamepadHeld;
        }

        private int GetExitHealth()
        {
            return Mathf.Clamp(
                Mathf.CeilToInt(playerHealth.MaxHealth * healthThreshold),
                1,
                playerHealth.MaxHealth);
        }

        public void CancelForSeraph()
        {
            bool wasActive = IsActive;
            StopTransition();
            if (wasActive)
            {
                TransformationStarted?.Invoke(false, 0f);
            }

            SetActive(false);
        }

        private bool IsSeraphActive()
        {
            MonoBehaviour[] components = GetComponents<MonoBehaviour>();
            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] is ISeraphFormState state && state.IsSeraphActive)
                {
                    return true;
                }
            }

            return false;
        }

        private void EndLastResort()
        {
            if (!IsActive && !IsTransforming)
            {
                return;
            }

            StopTransition();
            if (IsActive)
            {
                TransformationStarted?.Invoke(false, reversionDuration);
            }

            SetActive(false);
        }

        private void StopTransition()
        {
            if (transitionRoutine != null)
            {
                StopCoroutine(transitionRoutine);
                transitionRoutine = null;
            }

            isActivationTransforming = false;
            IsTransforming = false;
            RestoreWorldAndControl();
        }

        private void RestoreWorldAndControl()
        {
            if (ownsWorldFreeze)
            {
                Time.timeScale = timeScaleBeforeTransformation;
                ownsWorldFreeze = false;
            }

            if (ownsControlLock && playerController != null)
            {
                playerController.SetExternalControlLocked(false);
                ownsControlLock = false;
            }
        }

        private void SetActive(bool active)
        {
            if (IsActive == active)
            {
                return;
            }

            IsActive = active;
            drainElapsed = 0f;
            pendingDrainHealth = 0f;
            pendingConvertedHealth = 0f;
            StateChanged?.Invoke(active);
        }

        private void OnValidate()
        {
            healthThreshold = Mathf.Clamp(healthThreshold, 0.01f, 1f);
            transformationDuration = Mathf.Max(0f, transformationDuration);
            reversionDuration = Mathf.Max(0f, reversionDuration);
            attackDamageMultiplier = Mathf.Max(0f, attackDamageMultiplier);
            movementSpeedMultiplier = Mathf.Max(0f, movementSpeedMultiplier);
            incomingDamageMultiplier = Mathf.Max(0f, incomingDamageMultiplier);
            specialCooldownMultiplier = Mathf.Max(0f, specialCooldownMultiplier);
            drainInterval = Mathf.Max(0.01f, drainInterval);
            maxHealthDrainPerTick = Mathf.Clamp(maxHealthDrainPerTick, 0.01f, 1f);
            conversionUnitsPerSecond = Mathf.Max(0f, conversionUnitsPerSecond);
        }
    }
}
