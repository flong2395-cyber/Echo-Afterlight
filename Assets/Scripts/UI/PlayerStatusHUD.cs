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
        private const int HealthSlotCount = 10;
        private const int HalfStepsPerSlot = 2;

        [Header("Player state")]
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private PlayerEnergy playerEnergy;
        [SerializeField] private EssencePowerAbility essencePower;

        [Header("Sintonía visuals")]
        [SerializeField] private Image[] healthImages;
        [SerializeField] private Sprite healthFullSprite;
        [SerializeField] private Sprite healthHalfSprite;
        [SerializeField] private Sprite healthEmptySprite;
        [SerializeField] private Image[] lifeImages;
        [SerializeField] private RectTransform energyFillMask;
        [SerializeField] private Image essenceEmptyImage;
        [SerializeField] private Image essenceFillImage;
        [SerializeField] private Image essenceGlowImage;
        [SerializeField, Min(0.01f)] private float essenceGlowCycleDuration = 2f;

        private float energyFillWidth;
        private float essenceGlowElapsed;
        private bool isEssenceGlowActive;

        private void Awake()
        {
            if (playerHealth == null)
            {
                playerHealth = FindAnyObjectByType<PlayerHealth>();
            }

            if (playerEnergy == null)
            {
                playerEnergy = FindAnyObjectByType<PlayerEnergy>();
            }

            if (essencePower == null)
            {
                essencePower = FindAnyObjectByType<EssencePowerAbility>();
            }

            if (energyFillMask != null)
            {
                energyFillWidth = energyFillMask.sizeDelta.x;
            }

            ConfigureEssenceImages();
        }

        private void OnEnable()
        {
            if (playerHealth != null)
            {
                playerHealth.HealthChanged += RefreshHealth;
                playerHealth.AttemptsChanged += RefreshLives;
            }

            if (playerEnergy != null)
            {
                playerEnergy.EnergyChanged += RefreshEnergy;
            }

            if (essencePower != null)
            {
                essencePower.StateChanged += RefreshEssence;
            }

            RefreshEssence();
        }

        private void Start()
        {
            if (playerHealth != null)
            {
                RefreshHealth(playerHealth.CurrentHealth, playerHealth.MaxHealth);
                RefreshLives(playerHealth.CurrentAttempts, playerHealth.MaxAttempts);
            }

            if (playerEnergy != null)
            {
                RefreshEnergy(playerEnergy.CurrentEnergy, playerEnergy.MaxEnergy);
            }

            RefreshEssence();
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.HealthChanged -= RefreshHealth;
                playerHealth.AttemptsChanged -= RefreshLives;
            }

            if (playerEnergy != null)
            {
                playerEnergy.EnergyChanged -= RefreshEnergy;
            }

            if (essencePower != null)
            {
                essencePower.StateChanged -= RefreshEssence;
            }

            StopEssenceGlow();
        }

        private void Update()
        {
            if (!isEssenceGlowActive || essenceFillImage == null || essenceGlowImage == null)
            {
                return;
            }

            essenceGlowElapsed = Mathf.Repeat(
                essenceGlowElapsed + Time.deltaTime,
                essenceGlowCycleDuration);
            float normalizedCycle = essenceGlowElapsed / essenceGlowCycleDuration;
            float glowOpacity = normalizedCycle < 0.5f
                ? normalizedCycle * 2f
                : (1f - normalizedCycle) * 2f;
            SetImageAlpha(essenceGlowImage, glowOpacity);
        }

        private void RefreshHealth(int current, int maximum)
        {
            int visibleHalfSteps = CalculateVisibleHealthHalfSteps(current, maximum);

            for (int index = 0; index < HealthSlotCount; index++)
            {
                if (healthImages == null || index >= healthImages.Length)
                {
                    break;
                }

                Image healthImage = healthImages[index];
                if (healthImage == null)
                {
                    continue;
                }

                int halfStepsForSlot = visibleHalfSteps - index * HalfStepsPerSlot;
                healthImage.sprite = halfStepsForSlot >= HalfStepsPerSlot
                    ? healthFullSprite
                    : halfStepsForSlot == 1
                        ? healthHalfSprite
                        : healthEmptySprite;
            }
        }

        private void RefreshLives(int current, int maximum)
        {
            if (lifeImages == null)
            {
                return;
            }

            int visibleLives = CalculateVisibleLives(current, maximum);
            for (int index = 0; index < lifeImages.Length; index++)
            {
                Image lifeImage = lifeImages[index];
                if (lifeImage != null)
                {
                    lifeImage.gameObject.SetActive(index < visibleLives);
                }
            }
        }

        private void RefreshEnergy(float current, float maximum)
        {
            if (energyFillMask == null)
            {
                return;
            }

            float normalizedEnergy = maximum > 0f
                ? Mathf.Clamp01(current / maximum)
                : 0f;
            Vector2 size = energyFillMask.sizeDelta;
            size.x = energyFillWidth * normalizedEnergy;
            energyFillMask.sizeDelta = size;
        }

        private void RefreshEssence()
        {
            float normalizedEssence = essencePower != null
                ? Mathf.Clamp01(essencePower.CurrentEssence / essencePower.MaxEssence)
                : 0f;

            if (essenceEmptyImage != null)
            {
                essenceEmptyImage.enabled = true;
                SetImageAlpha(essenceEmptyImage, 1f);
            }

            if (essenceFillImage != null)
            {
                essenceFillImage.enabled = normalizedEssence > 0f;
                essenceFillImage.fillAmount = normalizedEssence;
            }

            if (normalizedEssence >= 1f)
            {
                StartEssenceGlow();
            }
            else
            {
                StopEssenceGlow();
            }
        }

        private void ConfigureEssenceImages()
        {
            if (essenceEmptyImage != null)
            {
                essenceEmptyImage.type = Image.Type.Simple;
                essenceEmptyImage.color = Color.white;
            }

            if (essenceFillImage != null)
            {
                essenceFillImage.type = Image.Type.Filled;
                essenceFillImage.fillMethod = Image.FillMethod.Vertical;
                essenceFillImage.fillOrigin = (int)Image.OriginVertical.Bottom;
                essenceFillImage.color = Color.white;
            }

            if (essenceGlowImage != null)
            {
                essenceGlowImage.type = Image.Type.Simple;
                essenceGlowImage.color = new Color(1f, 1f, 1f, 0f);
                essenceGlowImage.enabled = false;
            }
        }

        private void StartEssenceGlow()
        {
            if (isEssenceGlowActive)
            {
                return;
            }

            isEssenceGlowActive = essenceFillImage != null && essenceGlowImage != null;
            essenceGlowElapsed = 0f;
            if (essenceFillImage != null)
            {
                essenceFillImage.enabled = true;
                essenceFillImage.fillAmount = 1f;
                SetImageAlpha(essenceFillImage, 1f);
            }

            if (essenceGlowImage != null)
            {
                essenceGlowImage.enabled = isEssenceGlowActive;
                SetImageAlpha(essenceGlowImage, 0f);
            }
        }

        private void StopEssenceGlow()
        {
            isEssenceGlowActive = false;
            essenceGlowElapsed = 0f;
            if (essenceFillImage != null)
            {
                SetImageAlpha(essenceFillImage, 1f);
            }

            if (essenceGlowImage != null)
            {
                SetImageAlpha(essenceGlowImage, 0f);
                essenceGlowImage.enabled = false;
            }
        }

        private static void SetImageAlpha(Image image, float alpha)
        {
            Color color = image.color;
            color.a = alpha;
            image.color = color;
        }

        private static int CalculateVisibleHealthHalfSteps(int current, int maximum)
        {
            if (maximum <= 0)
            {
                return 0;
            }

            float normalizedHealth = Mathf.Clamp01((float)current / maximum);
            return Mathf.RoundToInt(normalizedHealth * HealthSlotCount * HalfStepsPerSlot);
        }

        private static int CalculateVisibleLives(int current, int maximum)
        {
            return Mathf.Clamp(current, 0, Mathf.Max(0, maximum));
        }
    }
}
