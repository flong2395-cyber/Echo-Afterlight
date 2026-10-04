using EchoAfterlight.Gameplay;
using EchoAfterlight.Player;
using UnityEngine;
using UnityEngine.UI;

namespace EchoAfterlight.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Canvas))]
    public sealed class PlayerStatusHUD : MonoBehaviour
    {
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private PlayerEnergy playerEnergy;

        [Header("Prefab visuals")]
        [SerializeField] private Image healthFillImage;
        [SerializeField] private Image energyEmptyImage;
        [SerializeField] private Image energyFillImage;
        [SerializeField] private Image healthGlowImage;
        [SerializeField] private Image circleImage;
        [SerializeField] private Image[] lifeImages;
        [SerializeField] private Sprite lifeFull;
        [SerializeField] private Sprite lifeEmpty;
        [SerializeField] private Sprite lifeLastResort;
        [SerializeField] private Sprite energyFill;
        [SerializeField] private Sprite energyEmpty;
        [SerializeField] private Sprite energyLastResortFill;
        [SerializeField] private Sprite energyLastResortEmpty;

        private LastResortAbility lastResort;
        private PlayerAbilitySystem abilitySystem;
        private Color circleBaseColor;

        private void Awake()
        {
            if (circleImage != null)
            {
                circleBaseColor = circleImage.color;
            }

            if (energyFill == null && energyFillImage != null)
            {
                energyFill = energyFillImage.sprite;
            }

            if (energyEmpty == null && energyEmptyImage != null)
            {
                energyEmpty = energyEmptyImage.sprite;
            }

            // Scene instances provide explicit references; the prefab also works on its own.
            if (playerHealth == null)
            {
                playerHealth = FindAnyObjectByType<PlayerHealth>();
            }

            if (playerEnergy == null)
            {
                playerEnergy = FindAnyObjectByType<PlayerEnergy>();
            }
        }

        private void OnEnable()
        {
            if (playerHealth != null)
            {
                playerHealth.HealthChanged += RefreshHealth;
                playerHealth.AttemptsChanged += RefreshAttempts;
                playerHealth.Died += RefreshLastResort;
            }

            if (playerEnergy != null)
            {
                playerEnergy.EnergyChanged += RefreshEnergy;
            }

            if (abilitySystem != null)
            {
                abilitySystem.AbilityChanged += HandleAbilityChanged;
            }

            if (lastResort != null)
            {
                lastResort.StateChanged += HandleLastResortChanged;
            }
        }

        private void Start()
        {
            if (playerHealth != null)
            {
                lastResort = playerHealth.GetComponent<LastResortAbility>();
                abilitySystem = playerHealth.GetComponent<PlayerAbilitySystem>();
                if (lastResort != null)
                {
                    lastResort.StateChanged += HandleLastResortChanged;
                }

                if (abilitySystem != null)
                {
                    abilitySystem.AbilityChanged += HandleAbilityChanged;
                }

                RefreshHealth(playerHealth.CurrentHealth, playerHealth.MaxHealth);
                RefreshAttempts(playerHealth.CurrentAttempts, playerHealth.MaxAttempts);
            }

            if (playerEnergy != null)
            {
                RefreshEnergy(playerEnergy.CurrentEnergy, playerEnergy.MaxEnergy);
            }
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.HealthChanged -= RefreshHealth;
                playerHealth.AttemptsChanged -= RefreshAttempts;
                playerHealth.Died -= RefreshLastResort;
            }

            if (playerEnergy != null)
            {
                playerEnergy.EnergyChanged -= RefreshEnergy;
            }

            if (abilitySystem != null)
            {
                abilitySystem.AbilityChanged -= HandleAbilityChanged;
            }

            if (lastResort != null)
            {
                lastResort.StateChanged -= HandleLastResortChanged;
            }
        }

        private void RefreshHealth(int current, int maximum)
        {
            if (healthFillImage != null)
            {
                healthFillImage.fillAmount = maximum > 0
                    ? Mathf.Clamp01((float)current / maximum)
                    : 0f;
            }

            RefreshLastResort();
        }

        private void RefreshEnergy(float current, float maximum)
        {
            if (energyFillImage != null)
            {
                energyFillImage.fillAmount = maximum > 0f
                    ? Mathf.Clamp01(current / maximum)
                    : 0f;
            }

            ApplyEnergySprites();
        }

        private void RefreshAttempts(int current, int maximum)
        {
            current = Mathf.Max(0, current);
            ApplyAttemptSprites(current, maximum);
        }

        private void ApplyAttemptSprites(int current, int maximum)
        {
            if (lifeImages == null)
            {
                return;
            }

            for (int index = 0; index < lifeImages.Length; index++)
            {
                Image icon = lifeImages[index];
                if (icon == null)
                {
                    continue;
                }

                icon.gameObject.SetActive(index < maximum);
                bool available = index < current;
                icon.sprite = available
                    ? IsLastResortActive && lifeLastResort != null
                        ? lifeLastResort
                        : lifeFull
                    : lifeEmpty;
            }
        }

        private void ApplyEnergySprites()
        {
            bool active = IsLastResortActive;
            if (energyFillImage != null)
            {
                energyFillImage.sprite = active && energyLastResortFill != null
                    ? energyLastResortFill
                    : energyFill;
            }

            if (energyEmptyImage != null)
            {
                energyEmptyImage.sprite = active && energyLastResortEmpty != null
                    ? energyLastResortEmpty
                    : energyEmpty;
            }
        }

        private void HandleAbilityChanged(PlayerAbilityId id, int level)
        {
            if (id == PlayerAbilityId.LastResort)
            {
                RefreshLastResort();
            }
        }

        private void HandleLastResortChanged(bool active)
        {
            RefreshLastResort();
        }

        private void RefreshLastResort()
        {
            bool active = IsLastResortActive;
            if (playerHealth != null)
            {
                ApplyAttemptSprites(playerHealth.CurrentAttempts, playerHealth.MaxAttempts);
            }

            ApplyEnergySprites();
            if (healthGlowImage != null)
            {
                healthGlowImage.color = new Color(1f, 1f, 1f, active ? 0.8f : 0.35f);
            }

            if (circleImage != null)
            {
                circleImage.color = active
                    ? new Color(1f, 0.72f, 0.83f, 1f)
                    : circleBaseColor;
            }
        }

        private bool IsLastResortActive => lastResort != null && lastResort.IsActive;
    }
}
