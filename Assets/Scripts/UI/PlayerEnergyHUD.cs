using EchoAfterlight.Player;
using UnityEngine;
using UnityEngine.UI;

namespace EchoAfterlight.UI
{
    [RequireComponent(typeof(Canvas))]
    public sealed class PlayerEnergyHUD : MonoBehaviour
    {
        [SerializeField] private PlayerEnergy playerEnergy;
        [SerializeField] private Vector2 position = new Vector2(24f, 58f);
        [SerializeField] private Vector2 size = new Vector2(180f, 12f);
        [SerializeField] private Color backgroundColor = new Color(0.05f, 0.08f, 0.12f, 0.9f);
        [SerializeField] private Color energyColor = new Color(0.2f, 0.85f, 1f, 1f);

        private Image energyFill;

        private void OnEnable()
        {
            if (playerEnergy != null)
            {
                playerEnergy.EnergyChanged += Refresh;
            }
        }

        private void Start()
        {
            if (playerEnergy == null)
            {
                enabled = false;
                return;
            }

            CreateBar();
            Refresh(playerEnergy.CurrentEnergy, playerEnergy.MaxEnergy);
        }

        private void OnDisable()
        {
            if (playerEnergy != null)
            {
                playerEnergy.EnergyChanged -= Refresh;
            }
        }

        private void CreateBar()
        {
            GameObject backgroundObject = new GameObject(
                "Energy Bar Background",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            backgroundObject.layer = gameObject.layer;

            RectTransform backgroundTransform = backgroundObject.GetComponent<RectTransform>();
            backgroundTransform.SetParent(transform, false);
            backgroundTransform.anchorMin = new Vector2(0f, 1f);
            backgroundTransform.anchorMax = new Vector2(0f, 1f);
            backgroundTransform.pivot = new Vector2(0f, 1f);
            backgroundTransform.anchoredPosition = new Vector2(position.x, -position.y);
            backgroundTransform.sizeDelta = size;
            backgroundObject.GetComponent<Image>().color = backgroundColor;

            GameObject fillObject = new GameObject(
                "Energy Bar Fill",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            fillObject.layer = gameObject.layer;

            RectTransform fillTransform = fillObject.GetComponent<RectTransform>();
            fillTransform.SetParent(backgroundTransform, false);
            fillTransform.anchorMin = Vector2.zero;
            fillTransform.anchorMax = Vector2.one;
            fillTransform.offsetMin = new Vector2(2f, 2f);
            fillTransform.offsetMax = new Vector2(-2f, -2f);

            energyFill = fillObject.GetComponent<Image>();
            energyFill.type = Image.Type.Filled;
            energyFill.fillMethod = Image.FillMethod.Horizontal;
            energyFill.fillOrigin = 0;
            energyFill.color = energyColor;
            energyFill.raycastTarget = false;
        }

        private void Refresh(float currentEnergy, float maxEnergy)
        {
            if (energyFill == null)
            {
                return;
            }

            energyFill.fillAmount = maxEnergy > 0f
                ? Mathf.Clamp01(currentEnergy / maxEnergy)
                : 0f;
        }
    }
}
