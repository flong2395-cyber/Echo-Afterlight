using System.Collections.Generic;
using EchoAfterlight.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace EchoAfterlight.UI
{
    [RequireComponent(typeof(Canvas))]
    public sealed class PlayerHealthHUD : MonoBehaviour
    {
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private Vector2 padding = new Vector2(24f, 24f);
        [SerializeField] private Vector2 indicatorSize = new Vector2(28f, 28f);
        [SerializeField] private float spacing = 6f;
        [SerializeField] private Color availableColor = new Color(1f, 0.3f, 0.4f, 1f);
        [SerializeField] private Color lostColor = new Color(0.12f, 0.14f, 0.18f, 0.55f);

        private readonly List<Image> indicators = new List<Image>();

        private void OnEnable()
        {
            if (playerHealth != null)
            {
                playerHealth.HealthChanged += Refresh;
            }
        }

        private void Start()
        {
            if (playerHealth == null)
            {
                enabled = false;
                return;
            }

            CreateIndicators(playerHealth.MaxHealth);
            Refresh(playerHealth.CurrentHealth, playerHealth.MaxHealth);
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.HealthChanged -= Refresh;
            }
        }

        private void CreateIndicators(int count)
        {
            for (int index = indicators.Count; index < count; index++)
            {
                GameObject indicatorObject = new GameObject(
                    $"Health Indicator {index + 1}",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image));

                indicatorObject.layer = gameObject.layer;
                RectTransform rectTransform = indicatorObject.GetComponent<RectTransform>();
                rectTransform.SetParent(transform, false);
                rectTransform.anchorMin = new Vector2(0f, 1f);
                rectTransform.anchorMax = new Vector2(0f, 1f);
                rectTransform.pivot = new Vector2(0f, 1f);
                rectTransform.sizeDelta = indicatorSize;
                rectTransform.anchoredPosition = new Vector2(
                    padding.x + index * (indicatorSize.x + spacing),
                    -padding.y);

                Image indicator = indicatorObject.GetComponent<Image>();
                indicator.raycastTarget = false;
                indicators.Add(indicator);
            }
        }

        private void Refresh(int currentHealth, int maxHealth)
        {
            if (indicators.Count < maxHealth)
            {
                CreateIndicators(maxHealth);
            }

            int visibleCount = Mathf.Min(maxHealth, indicators.Count);
            for (int index = 0; index < visibleCount; index++)
            {
                indicators[index].color = index < currentHealth ? availableColor : lostColor;
            }
        }
    }
}
