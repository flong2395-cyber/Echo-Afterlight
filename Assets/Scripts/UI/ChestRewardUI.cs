using System;
using EchoAfterlight.Player;
using EchoAfterlight.Rewards;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EchoAfterlight.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Canvas))]
    [RequireComponent(typeof(CanvasScaler))]
    [RequireComponent(typeof(GraphicRaycaster))]
    public sealed class ChestRewardUI : MonoBehaviour
    {
        private static ChestRewardUI activeInstance;

        [Header("Optional Prefab References")]
        [SerializeField] private Text rewardNameText;
        [SerializeField] private Text rewardDescriptionText;
        [SerializeField] private Image rewardIcon;
        [SerializeField] private Button collectButton;
        [SerializeField] private Button closeButton;

        private RewardDefinition reward;
        private GameObject recipient;
        private PlayerController playerController;
        private Action collected;
        private Action canceled;
        private Func<bool> collectReward;
        private int shownFrame;
        private bool isClosing;

        public static bool IsOpen => activeInstance != null;

        private void Awake()
        {
            activeInstance = this;
            ConfigureCanvas();
            if (rewardNameText == null
                || rewardDescriptionText == null
                || rewardIcon == null
                || collectButton == null
                || closeButton == null)
            {
                BuildDefaultLayout();
            }
        }

        public void Show(
            RewardDefinition rewardDefinition,
            GameObject rewardRecipient,
            Action onCollected,
            Action onCanceled,
            Func<bool> rewardCollector = null)
        {
            reward = rewardDefinition;
            recipient = rewardRecipient;
            collected = onCollected;
            canceled = onCanceled;
            collectReward = rewardCollector;
            shownFrame = Time.frameCount;
            isClosing = false;

            playerController = recipient != null
                ? recipient.GetComponent<PlayerController>()
                : null;
            playerController?.SetExternalControlLocked(true);

            rewardNameText.text = reward != null ? reward.DisplayName : string.Empty;
            rewardDescriptionText.text = reward != null ? reward.Description : string.Empty;
            rewardIcon.sprite = reward != null ? reward.Icon : null;
            rewardIcon.enabled = rewardIcon.sprite != null;
            gameObject.SetActive(true);
        }

        public void Close()
        {
            CloseInternal(false);
        }

        private void Update()
        {
            if (Time.frameCount <= shownFrame)
            {
                return;
            }

            if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
            {
                TryCollect();
            }
            else if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Cancel();
            }
        }

        private void OnDestroy()
        {
            if (activeInstance == this)
            {
                activeInstance = null;
            }

            if (playerController != null)
            {
                playerController.SetExternalControlLocked(false);
            }
        }

        private void TryCollect()
        {
            if (isClosing)
            {
                return;
            }

            bool granted = collectReward != null
                ? collectReward.Invoke()
                : RewardDeliverySystem.TryGrant(recipient, reward);
            if (!granted)
            {
                return;
            }

            Action callback = collected;
            collected = null;
            canceled = null;
            collectReward = null;
            callback?.Invoke();
        }

        private void Cancel()
        {
            CloseInternal(true);
        }

        private void CloseInternal(bool invokeCanceled)
        {
            if (isClosing)
            {
                return;
            }

            isClosing = true;
            playerController?.SetExternalControlLocked(false);
            playerController = null;
            Action callback = invokeCanceled ? canceled : null;
            canceled = null;
            collected = null;
            collectReward = null;
            callback?.Invoke();
            Destroy(gameObject);
        }

        private void ConfigureCanvas()
        {
            Canvas canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        private void BuildDefaultLayout()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Image backdrop = CreateImage("Backdrop", transform, new Color(0f, 0f, 0f, 0.68f));
            Stretch(backdrop.rectTransform);

            Image panel = CreateImage("Reward Panel", backdrop.transform, new Color(0.05f, 0.08f, 0.12f, 0.98f));
            RectTransform panelRect = panel.rectTransform;
            panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(760f, 420f);

            rewardIcon = CreateImage("Reward Icon", panel.transform, Color.white);
            SetRect(rewardIcon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -95f), new Vector2(112f, 112f));
            rewardIcon.preserveAspect = true;

            rewardNameText = CreateText("Reward Name", panel.transform, font, 36, FontStyle.Bold);
            SetRect(rewardNameText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -175f), new Vector2(680f, 55f));

            rewardDescriptionText = CreateText("Reward Description", panel.transform, font, 24, FontStyle.Normal);
            SetRect(rewardDescriptionText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -255f), new Vector2(650f, 105f));

            collectButton = CreateButton("Collect Button", panel.transform, font, "RECOGER  [F]");
            SetRect(collectButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(-105f, 48f), new Vector2(190f, 58f));
            collectButton.onClick.AddListener(TryCollect);

            closeButton = CreateButton("Close Button", panel.transform, font, "CERRAR  [ESC]");
            SetRect(closeButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(105f, 48f), new Vector2(190f, 58f));
            closeButton.onClick.AddListener(Cancel);
        }

        private static Image CreateImage(string objectName, Transform parent, Color color)
        {
            GameObject imageObject = new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            imageObject.layer = parent.gameObject.layer;
            imageObject.transform.SetParent(parent, false);
            Image image = imageObject.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static Text CreateText(
            string objectName,
            Transform parent,
            Font font,
            int fontSize,
            FontStyle style)
        {
            GameObject textObject = new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Text));
            textObject.layer = parent.gameObject.layer;
            textObject.transform.SetParent(parent, false);
            Text text = textObject.GetComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
        }

        private static Button CreateButton(
            string objectName,
            Transform parent,
            Font font,
            string label)
        {
            Image background = CreateImage(objectName, parent, new Color(0.12f, 0.48f, 0.58f, 1f));
            Button button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            Text text = CreateText("Label", button.transform, font, 21, FontStyle.Bold);
            text.text = label;
            Stretch(text.rectTransform);
            return button;
        }

        private static void Stretch(RectTransform rectTransform)
        {
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
        }

        private static void SetRect(
            RectTransform rectTransform,
            Vector2 anchor,
            Vector2 position,
            Vector2 size)
        {
            rectTransform.anchorMin = anchor;
            rectTransform.anchorMax = anchor;
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.anchoredPosition = position;
            rectTransform.sizeDelta = size;
        }
    }
}
