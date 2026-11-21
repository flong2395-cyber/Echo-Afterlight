using System;
using EchoAfterlight.Core;
using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerHealth : MonoBehaviour
    {
        [SerializeField] private int maxHealth = 5;
        [SerializeField, Min(1)] private int maxAttempts = 3;
        [SerializeField] private float invulnerabilityTime = 0.75f;
        [SerializeField] private float horizontalKnockback = 3f;
        [SerializeField] private float verticalKnockback = 2f;
        [SerializeField] private float damageControlLockTime = 0.12f;
        [SerializeField] private Color damageFlashColor = Color.red;

        private int currentHealth;
        private int currentAttempts;
        private Rigidbody2D body;
        private SpriteRenderer spriteRenderer;
        private IDashState dashState;
        private IDamageControlLock damageControlLock;
        private IEnergyShieldState energyShieldState;
        private Color defaultColor;
        private float invulnerableUntil;
        private bool isDead;

        public int CurrentHealth => currentHealth;
        public int MaxHealth => maxHealth;
        public int CurrentAttempts => currentAttempts;
        public int MaxAttempts => maxAttempts;
        public bool IsDead => isDead;
        public event Action<int, int> HealthChanged;
        public event Action<int, int> AttemptsChanged;
        public event Action Damaged;
        public event Action Died;

        private void Awake()
        {
            currentHealth = maxHealth;
            currentAttempts = maxAttempts;
            body = GetComponent<Rigidbody2D>();
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

            foreach (MonoBehaviour component in GetComponents<MonoBehaviour>())
            {
                if (dashState == null && component is IDashState state)
                {
                    dashState = state;
                }

                if (damageControlLock == null && component is IDamageControlLock controlLock)
                {
                    damageControlLock = controlLock;
                }

                if (energyShieldState == null && component is IEnergyShieldState shieldState)
                {
                    energyShieldState = shieldState;
                }

                if (dashState != null && damageControlLock != null && energyShieldState != null)
                {
                    break;
                }
            }

            if (spriteRenderer != null)
            {
                defaultColor = spriteRenderer.color;
            }
        }

        private void Update()
        {
            if (spriteRenderer != null && Time.time >= invulnerableUntil)
            {
                spriteRenderer.color = defaultColor;
            }
        }

        public void TakeDamage(int damage, Vector2 hitDirection)
        {
            TryTakeDamage(damage, hitDirection, null);
        }

        public bool TryTakeDamage(int damage, Vector2 hitDirection, Vector2? knockbackVelocity)
        {
            if (energyShieldState?.IsEnergyShieldActive == true)
            {
                energyShieldState.NotifyEnergyShieldBlockedHit();
                return false;
            }

            if (damage <= 0
                || isDead
                || dashState?.IsDashing == true
                || Time.time < invulnerableUntil
                || IsDamageImmune())
            {
                return false;
            }

            int effectiveDamage = GetModifiedIncomingDamage(damage);
            if (effectiveDamage <= 0)
            {
                return false;
            }

            bool absorbed = TryAbsorbIncomingDamage(effectiveDamage);
            if (!absorbed)
            {
                currentHealth = Mathf.Max(0, currentHealth - effectiveDamage);
                HealthChanged?.Invoke(currentHealth, maxHealth);
            }

            invulnerableUntil = Time.time + invulnerabilityTime;
            if (!IsDamageImmune())
            {
                FlashDamage();
                ApplyKnockback(hitDirection, knockbackVelocity);
                damageControlLock?.ApplyDamageControlLock(damageControlLockTime);
                Damaged?.Invoke();
            }

            if (!absorbed && currentHealth == 0)
            {
                ResolveDepletedHealth();
            }

            return true;
        }

        public bool DrainHealthWithoutDamage(int amount, int minimumHealth)
        {
            int clampedMinimum = Mathf.Clamp(minimumHealth, 1, maxHealth);
            if (amount <= 0 || isDead || currentHealth <= clampedMinimum)
            {
                return false;
            }

            int nextHealth = Mathf.Max(clampedMinimum, currentHealth - amount);
            if (nextHealth == currentHealth)
            {
                return false;
            }

            currentHealth = nextHealth;
            HealthChanged?.Invoke(currentHealth, maxHealth);
            return true;
        }

        public bool TryDepleteCurrentHealth(Vector2 hitDirection, Vector2? knockbackVelocity = null)
        {
            return TryTakeDamage(currentHealth, hitDirection, knockbackVelocity);
        }

        public bool TryConsumeAttempt()
        {
            if (isDead || currentAttempts <= 0)
            {
                return false;
            }

            currentHealth = 0;
            HealthChanged?.Invoke(currentHealth, maxHealth);
            ResolveDepletedHealth();
            return true;
        }

        public void RestoreFullHealth()
        {
            RestoreHealthTo(maxHealth);
        }

        public bool RestoreHealth(int amount)
        {
            if (amount <= 0 || isDead || currentHealth >= maxHealth)
            {
                return false;
            }

            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            HealthChanged?.Invoke(currentHealth, maxHealth);
            return true;
        }

        public bool IncreaseMaxHealth(int amount)
        {
            if (amount <= 0 || maxHealth > int.MaxValue - amount)
            {
                return false;
            }

            maxHealth += amount;
            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            HealthChanged?.Invoke(currentHealth, maxHealth);
            return true;
        }

        public void SetMaxHealth(int value)
        {
            int normalizedValue = Mathf.Max(1, value);
            if (maxHealth == normalizedValue)
            {
                return;
            }

            maxHealth = normalizedValue;
            currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
            HealthChanged?.Invoke(currentHealth, maxHealth);
        }

        public void RestoreHealthTo(int health)
        {
            currentHealth = Mathf.Clamp(health, 0, maxHealth);
            isDead = false;
            invulnerableUntil = float.NegativeInfinity;

            if (spriteRenderer != null)
            {
                spriteRenderer.color = defaultColor;
            }

            HealthChanged?.Invoke(currentHealth, maxHealth);
        }

        public void RestoreFullAttempts()
        {
            if (currentAttempts == maxAttempts)
            {
                return;
            }

            currentAttempts = maxAttempts;
            AttemptsChanged?.Invoke(currentAttempts, maxAttempts);
        }

        public bool RestoreAttempts(int amount)
        {
            if (amount <= 0 || isDead || currentAttempts >= maxAttempts)
            {
                return false;
            }

            currentAttempts = Mathf.Min(maxAttempts, currentAttempts + amount);
            AttemptsChanged?.Invoke(currentAttempts, maxAttempts);
            return true;
        }

        private void ResolveDepletedHealth()
        {
            currentAttempts = Mathf.Max(0, currentAttempts - 1);
            AttemptsChanged?.Invoke(currentAttempts, maxAttempts);

            if (currentAttempts == 0)
            {
                Die();
                return;
            }

            currentHealth = maxHealth;
            HealthChanged?.Invoke(currentHealth, maxHealth);
        }

        private void FlashDamage()
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.color = damageFlashColor;
            }
        }

        private void ApplyKnockback(Vector2 hitDirection, Vector2? knockbackVelocity)
        {
            if (knockbackVelocity.HasValue)
            {
                body.linearVelocity = knockbackVelocity.Value;
                return;
            }

            float horizontalDirection = Mathf.Sign(hitDirection.x);
            if (Mathf.Approximately(horizontalDirection, 0f))
            {
                horizontalDirection = -Mathf.Sign(transform.localScale.x);
            }

            body.linearVelocity = new Vector2(
                horizontalDirection * horizontalKnockback,
                verticalKnockback);
        }

        private bool IsDamageImmune()
        {
            MonoBehaviour[] components = GetComponents<MonoBehaviour>();
            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] is IDamageImmunityProvider provider
                    && provider.IsDamageImmune)
                {
                    return true;
                }
            }

            return false;
        }

        private bool TryAbsorbIncomingDamage(int damage)
        {
            MonoBehaviour[] components = GetComponents<MonoBehaviour>();
            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] is IIncomingDamageAbsorber absorber
                    && absorber.TryAbsorbIncomingDamage(damage))
                {
                    return true;
                }
            }

            return false;
        }

        private int GetModifiedIncomingDamage(int baseDamage)
        {
            float multiplier = 1f;
            MonoBehaviour[] components = GetComponents<MonoBehaviour>();
            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] is IIncomingDamageMultiplierProvider provider)
                {
                    multiplier *= Mathf.Max(0f, provider.IncomingDamageMultiplier);
                }
            }

            return Mathf.Max(1, Mathf.RoundToInt(baseDamage * multiplier));
        }

        private void Die()
        {
            isDead = true;

            foreach (MonoBehaviour component in GetComponents<MonoBehaviour>())
            {
                if (component != this && component.GetType().Name == "PlayerController")
                {
                    component.enabled = false;
                }
            }

            Died?.Invoke();
        }

        private void OnValidate()
        {
            maxHealth = Mathf.Max(1, maxHealth);
            maxAttempts = Mathf.Max(1, maxAttempts);
            invulnerabilityTime = Mathf.Max(0f, invulnerabilityTime);
        }
    }
}
