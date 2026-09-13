using System;
using System.Collections.Generic;
using EchoAfterlight.Gameplay;
using EchoAfterlight.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EchoAfterlight.Rewards
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class Chest : MonoBehaviour
    {
        private static readonly Dictionary<string, Chest> ActiveChests =
            new Dictionary<string, Chest>(StringComparer.Ordinal);

        [Header("Configuration")]
        [SerializeField] private string chestId = string.Empty;
        [SerializeField] private RewardDefinition reward;
        [SerializeField, Min(0f)] private float interactionDistance = 2f;
        [SerializeField] private ChestRewardUI rewardUiPrefab;

        [Header("Visuals")]
        [SerializeField] private GameObject closedVisual;
        [SerializeField] private GameObject openedVisual;
        [SerializeField] private GameObject interactionIndicator;

        private readonly HashSet<Collider2D> playerColliders = new HashSet<Collider2D>();
        private GameObject nearbyPlayer;
        private ChestRewardUI activeRewardUi;
        private bool isOpened;

        public string ChestId => NormalizeId(chestId);
        public RewardDefinition Reward => reward;
        public bool IsOpened => isOpened;

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
            RefreshOpenedState();
        }

        private void OnEnable()
        {
            RegisterId();
            ChestStateService.StateChanged += RefreshOpenedState;
            RefreshOpenedState();
        }

        private void OnDisable()
        {
            ChestStateService.StateChanged -= RefreshOpenedState;
            UnregisterId();
            playerColliders.Clear();
            nearbyPlayer = null;
            CloseRewardUi();
            UpdateVisualState();
        }

        private void Update()
        {
            if (isOpened
                || activeRewardUi != null
                || ChestRewardUI.IsOpen
                || nearbyPlayer == null)
            {
                return;
            }

            if (interactionDistance > 0f
                && Vector2.Distance(transform.position, nearbyPlayer.transform.position)
                    > interactionDistance)
            {
                return;
            }

            if (WasInteractPressedThisFrame())
            {
                OpenRewardUi();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
            if (playerHealth == null || !playerHealth.CompareTag("Player"))
            {
                return;
            }

            playerColliders.Add(other);
            nearbyPlayer = playerHealth.gameObject;
            UpdateVisualState();
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!playerColliders.Remove(other))
            {
                return;
            }

            if (playerColliders.Count == 0)
            {
                nearbyPlayer = null;
            }

            UpdateVisualState();
        }

        private void OpenRewardUi()
        {
            if (ChestRewardUI.IsOpen)
            {
                return;
            }

            if (string.IsNullOrEmpty(ChestId))
            {
                Debug.LogWarning("[Chest] Cannot open a chest without a chestId.", this);
                return;
            }

            if (reward == null || rewardUiPrefab == null)
            {
                Debug.LogWarning("[Chest] Reward and Reward UI Prefab must be assigned.", this);
                return;
            }

            activeRewardUi = Instantiate(rewardUiPrefab);
            activeRewardUi.Show(reward, nearbyPlayer, HandleRewardCollected, CloseRewardUi);
        }

        private void HandleRewardCollected()
        {
            if (!ChestStateService.TryMarkOpened(ChestId))
            {
                return;
            }

            isOpened = true;
            UpdateVisualState();
            CloseRewardUi();
        }

        private void CloseRewardUi()
        {
            if (activeRewardUi == null)
            {
                return;
            }

            ChestRewardUI uiToClose = activeRewardUi;
            activeRewardUi = null;
            uiToClose.Close();
        }

        private void RefreshOpenedState()
        {
            isOpened = ChestStateService.IsOpened(ChestId);
            if (isOpened)
            {
                CloseRewardUi();
            }

            UpdateVisualState();
        }

        private void UpdateVisualState()
        {
            if (closedVisual != null)
            {
                closedVisual.SetActive(!isOpened);
            }

            if (openedVisual != null)
            {
                openedVisual.SetActive(isOpened);
            }

            if (interactionIndicator != null)
            {
                interactionIndicator.SetActive(
                    !isOpened && activeRewardUi == null && nearbyPlayer != null);
            }
        }

        private void RegisterId()
        {
            string normalizedId = ChestId;
            if (string.IsNullOrEmpty(normalizedId))
            {
                return;
            }

            if (ActiveChests.TryGetValue(normalizedId, out Chest existing)
                && existing != null
                && existing != this)
            {
                Debug.LogWarning($"[Chest] Duplicate chestId detected: '{normalizedId}'.", this);
            }

            ActiveChests[normalizedId] = this;
        }

        private void UnregisterId()
        {
            string normalizedId = ChestId;
            if (ActiveChests.TryGetValue(normalizedId, out Chest chest) && chest == this)
            {
                ActiveChests.Remove(normalizedId);
            }
        }

        private static bool WasInteractPressedThisFrame()
        {
            return Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry()
        {
            ActiveChests.Clear();
        }

        private static string NormalizeId(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
        }
    }
}
