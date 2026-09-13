using EchoAfterlight.Core;
using EchoAfterlight.Gameplay;
using UnityEngine;

namespace EchoAfterlight.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerAbilitySystem))]
    [RequireComponent(typeof(PlayerHealth))]
    public sealed class LastResortAbility : MonoBehaviour,
        IMovementSpeedMultiplierProvider,
        IAttackDamageMultiplierProvider
    {
        [SerializeField, Range(0.01f, 1f)] private float healthThreshold = 0.1f;
        [SerializeField, Min(1f)] private float movementSpeedMultiplier = 2f;
        [SerializeField, Min(1f)] private float attackDamageMultiplier = 2f;

        private PlayerAbilitySystem abilitySystem;
        private PlayerHealth playerHealth;

        public bool IsActive { get; private set; }
        public float MovementSpeedMultiplier => IsActive ? movementSpeedMultiplier : 1f;
        public float AttackDamageMultiplier => IsActive ? attackDamageMultiplier : 1f;

        private void Awake()
        {
            abilitySystem = GetComponent<PlayerAbilitySystem>();
            playerHealth = GetComponent<PlayerHealth>();
        }

        private void OnEnable()
        {
            playerHealth.HealthChanged += HandleHealthChanged;
            playerHealth.Died += HandleDied;
            abilitySystem.AbilityChanged += HandleAbilityChanged;
            RefreshState();
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.HealthChanged -= HandleHealthChanged;
                playerHealth.Died -= HandleDied;
            }

            if (abilitySystem != null)
            {
                abilitySystem.AbilityChanged -= HandleAbilityChanged;
            }

            IsActive = false;
        }

        private void HandleHealthChanged(int currentHealth, int maxHealth)
        {
            RefreshState();
        }

        private void HandleAbilityChanged(PlayerAbilityId id, int level)
        {
            if (id == PlayerAbilityId.LastResort)
            {
                RefreshState();
            }
        }

        private void HandleDied()
        {
            IsActive = false;
        }

        private void RefreshState()
        {
            IsActive = abilitySystem != null
                && playerHealth != null
                && abilitySystem.IsUnlocked(PlayerAbilityId.LastResort)
                && !playerHealth.IsDead
                && playerHealth.CurrentHealth > 0
                && playerHealth.MaxHealth > 0
                && (float)playerHealth.CurrentHealth / playerHealth.MaxHealth <= healthThreshold;
        }

        private void OnValidate()
        {
            healthThreshold = Mathf.Clamp(healthThreshold, 0.01f, 1f);
            movementSpeedMultiplier = Mathf.Max(1f, movementSpeedMultiplier);
            attackDamageMultiplier = Mathf.Max(1f, attackDamageMultiplier);
        }
    }
}
