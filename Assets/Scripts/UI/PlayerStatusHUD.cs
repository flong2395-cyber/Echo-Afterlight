using System.Collections;
using System.Collections.Generic;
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
        [SerializeField] private Image energyFillImage;
        [SerializeField] private Image healthGlowImage;
        [SerializeField] private Image circleImage;
        [SerializeField] private RectTransform attemptsContainer;
        [SerializeField] private Image lifeLostImage;
        [SerializeField] private Sprite lifeFull;

        private readonly List<Image> attemptIcons = new List<Image>();
        private LastResortAbility lastResort;
        private PlayerAbilitySystem abilitySystem;
        private Color circleBaseColor;
        private int displayedAttempts = -1;
        private Coroutine lostRoutine;

        private void Awake()
        {
            if (circleImage != null)
            {
                circleBaseColor = circleImage.color;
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
        }

        private void Start()
        {
            if (playerHealth != null)
            {
                lastResort = playerHealth.GetComponent<LastResortAbility>();
                abilitySystem = playerHealth.GetComponent<PlayerAbilitySystem>();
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
        }

        private void RefreshHealth(int current, int maximum)
        {
            healthFillImage.fillAmount = maximum > 0 ? Mathf.Clamp01((float)current / maximum) : 0f;
            RefreshLastResort();
        }

        private void RefreshEnergy(float current, float maximum)
        {
            energyFillImage.fillAmount = maximum > 0f ? Mathf.Clamp01(current / maximum) : 0f;
        }

        private void RefreshAttempts(int current, int maximum)
        {
            current = Mathf.Max(0, current);
            if (displayedAttempts == current)
            {
                return;
            }

            int previous = displayedAttempts;
            while (attemptIcons.Count > current)
            {
                int lastIndex = attemptIcons.Count - 1;
                Image icon = attemptIcons[lastIndex];
                attemptIcons.RemoveAt(lastIndex);
                icon.transform.SetParent(null, false);
                Destroy(icon.gameObject);
            }

            while (attemptIcons.Count < current)
            {
                GameObject iconObject = new GameObject(
                    "LifeIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
                RectTransform rect = iconObject.GetComponent<RectTransform>();
                rect.SetParent(attemptsContainer, false);
                rect.sizeDelta = new Vector2(53f, 68f);

                Image icon = iconObject.GetComponent<Image>();
                icon.sprite = lifeFull;
                icon.raycastTarget = false;

                LayoutElement element = iconObject.GetComponent<LayoutElement>();
                element.preferredWidth = 53f;
                element.preferredHeight = 68f;
                attemptIcons.Add(icon);
            }

            displayedAttempts = current;
            if (previous > current && lifeLostImage != null)
            {
                if (lostRoutine != null)
                {
                    StopCoroutine(lostRoutine);
                }

                lostRoutine = StartCoroutine(ShowLostAttempt(previous - 1));
            }
        }

        private IEnumerator ShowLostAttempt(int index)
        {
            lifeLostImage.rectTransform.anchoredPosition = new Vector2(index * 60f, 0f);
            lifeLostImage.transform.SetAsLastSibling();
            lifeLostImage.gameObject.SetActive(true);
            yield return new WaitForSecondsRealtime(0.45f);
            lifeLostImage.gameObject.SetActive(false);
            lostRoutine = null;
        }

        private void HandleAbilityChanged(PlayerAbilityId id, int level)
        {
            if (id == PlayerAbilityId.LastResort)
            {
                RefreshLastResort();
            }
        }

        private void RefreshLastResort()
        {
            bool active = lastResort != null && lastResort.IsActive;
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
    }
}
