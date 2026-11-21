using System;
using System.Collections;
using System.Collections.Generic;
using EchoAfterlight.Gameplay;
using EchoAfterlight.Player;
using EchoAfterlight.UI;
using UnityEngine;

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
        [SerializeField] private Animator openingAnimator;
        [SerializeField] private Sprite closedSprite = null;
        [SerializeField, Min(0f)] private float interactionIndicatorMargin = 0.15f;

        private readonly HashSet<Collider2D> playerColliders = new HashSet<Collider2D>();
        private GameObject nearbyPlayer;
        private SpriteRenderer openingSpriteRenderer;
        private ChestRewardUI activeRewardUi;
        private Coroutine animationRoutine;
        private bool isOpened;
        private bool isRewardCollected;
        private bool hasDuplicateId;
        private VisualState visualState = VisualState.Closed;

        private static readonly int ClosedState = Animator.StringToHash("Closed");
        private static readonly int OpeningState = Animator.StringToHash("Opening");
        private static readonly int OpenedState = Animator.StringToHash("Opened");
        private static readonly int ClosingState = Animator.StringToHash("Closing");

        private enum VisualState
        {
            Closed,
            Opening,
            Opened,
            Closing
        }

        public string ChestId => NormalizeId(chestId);
        public RewardDefinition Reward => reward;
        public bool IsOpened => isOpened;
        public bool IsOpening => visualState == VisualState.Opening;
        public bool IsClosing => visualState == VisualState.Closing;
        public bool IsRewardCollected => isRewardCollected;

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
            CacheVisualReferences();
            RefreshPersistentState();
            RestoreClosedVisual(false);
        }

        private void OnEnable()
        {
            RegisterId();
            ChestStateService.StateChanged += RefreshPersistentState;
            RefreshPersistentState();
            RestoreClosedVisual(true);
        }

        private void OnDisable()
        {
            ChestStateService.StateChanged -= RefreshPersistentState;
            UnregisterId();
            StopVisualAnimation();
            playerColliders.Clear();
            nearbyPlayer = null;
            CloseRewardUi();
            RestoreClosedVisual(false);
        }

        private void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (CanNearbyPlayerInteract()
                && PlayerInteractionInput.TryConsumeDevelopmentResetPressedThisFrame())
            {
                ResetThisChestForDevelopment();
            }
#endif

            UpdateInteractionIndicator();
            if (!HasAvailableInteraction()
                || !CanNearbyPlayerInteract()
                || ChestRewardUI.IsOpen
                || !PlayerInteractionInput.TryConsumePressedThisFrame())
            {
                return;
            }

            BeginOpening();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [ContextMenu("Development/Reset Only This Chest State")]
        private void ResetThisChestForDevelopment()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning(
                    "[Chest] Development reset is available only during Play Mode.",
                    this);
                return;
            }

            if (!ChestStateService.TryResetDevelopmentChest(ChestId))
            {
                Debug.Log(
                    $"[Chest] Development reset skipped for '{ChestId}': it has no persisted state.",
                    this);
                return;
            }

            CloseRewardUi();
            isOpened = false;
            isRewardCollected = false;
            RestoreClosedVisual(true);
            Debug.Log(
                $"[Chest] Development reset completed only for '{ChestId}'. Press F to test it.",
                this);
        }
#endif

        private void OnTriggerEnter2D(Collider2D other)
        {
            TrackPlayer(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TrackPlayer(other);
        }

        private void TrackPlayer(Collider2D other)
        {
            PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
            if (playerHealth == null || !playerHealth.CompareTag("Player"))
            {
                return;
            }

            playerColliders.Add(other);
            nearbyPlayer = playerHealth.gameObject;
            UpdateInteractionIndicator();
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

            UpdateInteractionIndicator();
        }

        private void BeginOpening()
        {
            if (visualState != VisualState.Closed || isRewardCollected || hasDuplicateId)
            {
                return;
            }

            if (!HasValidConfiguration())
            {
                return;
            }

            // The persistent flag records that this chest has been visited, not its
            // current pose. A pending chest may open and close any number of times.
            if (!isOpened && !ChestStateService.TryMarkOpened(ChestId))
            {
                RefreshPersistentState();
                if (!isOpened)
                {
                    return;
                }
            }

            isOpened = true;
            visualState = VisualState.Opening;
            UpdateVisualState();
            if (!TryPlayAnimatorState(OpeningState, "Opening"))
            {
                FinishOpening();
                return;
            }

            animationRoutine = StartCoroutine(
                WaitForVisualAnimation("Opening", FinishOpening));
        }

        private IEnumerator WaitForVisualAnimation(string stateName, Action completed)
        {
            // Animator.Play takes effect during its next update. Completion is read
            // from the actual state rather than duplicated in a separate timer.
            yield return null;
            while (visualState == VisualState.Opening || visualState == VisualState.Closing)
            {
                if (!CanUseOpeningAnimator())
                {
                    animationRoutine = null;
                    completed?.Invoke();
                    yield break;
                }

                AnimatorStateInfo state = openingAnimator.GetCurrentAnimatorStateInfo(0);
                if (state.IsName(stateName) && state.normalizedTime >= 1f)
                {
                    animationRoutine = null;
                    completed?.Invoke();
                    yield break;
                }

                yield return null;
            }

            animationRoutine = null;
        }

        private void FinishOpening()
        {
            visualState = VisualState.Opened;
            TryPlayAnimatorState(OpenedState, "Opened");
            UpdateVisualState();
            if (!isRewardCollected && CanNearbyPlayerInteract() && !ChestRewardUI.IsOpen)
            {
                OpenRewardUi();
                return;
            }

            // If Echo left the trigger or another modal became active during Opening,
            // return to the closed pose instead of leaving the chest visually open.
            BeginClosing();
        }

        private void BeginClosing()
        {
            if (visualState == VisualState.Closing || visualState == VisualState.Closed)
            {
                return;
            }

            visualState = VisualState.Closing;
            UpdateVisualState();
            if (!TryPlayAnimatorState(ClosingState, "Closing"))
            {
                FinishClosing();
                return;
            }

            animationRoutine = StartCoroutine(
                WaitForVisualAnimation("Closing", FinishClosing));
        }

        private void FinishClosing()
        {
            RestoreClosedVisual(true);
        }

        private void OpenRewardUi()
        {
            if (visualState != VisualState.Opened
                || isRewardCollected
                || hasDuplicateId
                || activeRewardUi != null
                || ChestRewardUI.IsOpen
                || !CanNearbyPlayerInteract()
                || !HasValidConfiguration())
            {
                return;
            }

            activeRewardUi = Instantiate(rewardUiPrefab);
            activeRewardUi.Show(
                reward,
                nearbyPlayer,
                HandleRewardCollected,
                HandleRewardCanceled,
                TryCollectReward);
            UpdateInteractionIndicator();
        }

        private bool TryCollectReward()
        {
            if (isRewardCollected || nearbyPlayer == null)
            {
                return false;
            }

            if (RewardDeliverySystem.TryGrant(nearbyPlayer, reward))
            {
                return true;
            }

            // Recover safely if a save happened between the permanent ability unlock
            // and recording that this particular chest reward was collected.
            if (reward != null && reward.Type == RewardType.Ability)
            {
                PlayerAbilitySystem abilitySystem =
                    nearbyPlayer.GetComponent<PlayerAbilitySystem>();
                return abilitySystem != null && abilitySystem.IsUnlocked(reward.AbilityId);
            }

            return false;
        }

        private void HandleRewardCollected()
        {
            if (!isOpened || isRewardCollected)
            {
                CloseRewardUi();
                return;
            }

            if (!ChestStateService.TryMarkRewardCollected(ChestId))
            {
                RefreshPersistentState();
                CloseRewardUi();
                BeginClosing();
                return;
            }

            isRewardCollected = true;
            CloseRewardUi();
            BeginClosing();
        }

        private void HandleRewardCanceled()
        {
            // ChestRewardUI is already closing when its cancel callback runs.
            activeRewardUi = null;
            BeginClosing();
        }

        private void CloseRewardUi()
        {
            if (activeRewardUi == null)
            {
                UpdateInteractionIndicator();
                return;
            }

            ChestRewardUI uiToClose = activeRewardUi;
            activeRewardUi = null;
            uiToClose.Close();
            UpdateInteractionIndicator();
        }

        private void RefreshPersistentState()
        {
            isOpened = ChestStateService.IsOpened(ChestId);
            isRewardCollected = ChestStateService.IsRewardCollected(ChestId);
            if (isRewardCollected)
            {
                CloseRewardUi();
                MigrateCollectedAbilityReward();
            }

            UpdateVisualState();
        }

        private void MigrateCollectedAbilityReward()
        {
            if (reward == null || reward.Type != RewardType.Ability)
            {
                return;
            }

            PlayerAbilitySystem abilitySystem = FindAnyObjectByType<PlayerAbilitySystem>();
            if (abilitySystem != null)
            {
                abilitySystem.Unlock(reward.AbilityId);
            }
        }

        private void UpdateVisualState()
        {
            CacheVisualReferences();

            // The Animator lives on Closed Visual. Keep that GameObject active and
            // hide only its renderer after opening so Animator.Play remains valid.
            if (closedVisual != null && !closedVisual.activeSelf)
            {
                closedVisual.SetActive(true);
            }

            if (openingSpriteRenderer != null)
            {
                openingSpriteRenderer.enabled = visualState != VisualState.Opened;
            }

            if (openedVisual != null)
            {
                openedVisual.SetActive(visualState == VisualState.Opened);
            }

            UpdateInteractionIndicator();
        }

        private void UpdateInteractionIndicator()
        {
            if (interactionIndicator == null)
            {
                return;
            }

            bool shouldShow = HasAvailableInteraction()
                && CanNearbyPlayerInteract()
                && activeRewardUi == null
                && !ChestRewardUI.IsOpen;
            if (shouldShow)
            {
                PositionInteractionIndicator();
            }

            if (interactionIndicator.activeSelf != shouldShow)
            {
                interactionIndicator.SetActive(shouldShow);
            }
        }

        private void PositionInteractionIndicator()
        {
            SpriteRenderer source = openingSpriteRenderer;
            if (source == null || source.sprite == null)
            {
                return;
            }

            Bounds bounds = source.bounds;
            Vector3 position = interactionIndicator.transform.position;
            position.x = bounds.center.x;
            position.y = bounds.max.y + interactionIndicatorMargin;
            interactionIndicator.transform.position = position;
        }

        private bool HasAvailableInteraction()
        {
            return isActiveAndEnabled
                && visualState == VisualState.Closed
                && !isRewardCollected
                && !hasDuplicateId;
        }

        private bool CanNearbyPlayerInteract()
        {
            if (nearbyPlayer == null || playerColliders.Count == 0)
            {
                return false;
            }

            PlayerHealth health = nearbyPlayer.GetComponent<PlayerHealth>();
            if (health == null || health.IsDead)
            {
                return false;
            }

            PlayerController controller = nearbyPlayer.GetComponent<PlayerController>();
            if (controller != null && controller.IsExternalControlLocked)
            {
                return false;
            }

            return interactionDistance <= 0f
                || Vector2.Distance(transform.position, nearbyPlayer.transform.position)
                    <= interactionDistance;
        }

        private bool HasValidConfiguration()
        {
            if (string.IsNullOrEmpty(ChestId))
            {
                Debug.LogWarning("[Chest] Cannot use a chest without a chestId.", this);
                return false;
            }

            if (reward == null || rewardUiPrefab == null)
            {
                Debug.LogWarning("[Chest] Reward and Reward UI Prefab must be assigned.", this);
                return false;
            }

            return true;
        }

        private void CacheVisualReferences()
        {
            if (openingSpriteRenderer == null)
            {
                openingSpriteRenderer = openingAnimator != null
                    ? openingAnimator.GetComponent<SpriteRenderer>()
                    : closedVisual != null
                        ? closedVisual.GetComponent<SpriteRenderer>()
                        : null;
            }
        }

        private bool TryPlayAnimatorState(int stateHash, string stateName)
        {
            if (!CanUseOpeningAnimator())
            {
                return false;
            }

            openingAnimator.speed = 1f;
            openingAnimator.Play(stateHash, 0, 0f);
            openingAnimator.Update(0f);
            return openingAnimator.GetCurrentAnimatorStateInfo(0).IsName(stateName);
        }

        private bool CanUseOpeningAnimator()
        {
            return isActiveAndEnabled
                && openingAnimator != null
                && openingAnimator.enabled
                && openingAnimator.runtimeAnimatorController != null
                && openingAnimator.gameObject.activeInHierarchy;
        }

        private void RestoreClosedVisual(bool playAnimatorState)
        {
            visualState = VisualState.Closed;
            CacheVisualReferences();
            if (openingSpriteRenderer != null && closedSprite != null)
            {
                openingSpriteRenderer.sprite = closedSprite;
            }

            UpdateVisualState();
            if (playAnimatorState)
            {
                TryPlayAnimatorState(ClosedState, "Closed");
            }
        }

        private void StopVisualAnimation()
        {
            if (animationRoutine != null)
            {
                StopCoroutine(animationRoutine);
                animationRoutine = null;
            }
        }

        private void RegisterId()
        {
            hasDuplicateId = false;
            string normalizedId = ChestId;
            if (string.IsNullOrEmpty(normalizedId))
            {
                return;
            }

            if (ActiveChests.TryGetValue(normalizedId, out Chest existing)
                && existing != null
                && existing != this)
            {
                hasDuplicateId = true;
                Debug.LogError(
                    $"[Chest] Duplicate chestId '{normalizedId}' disabled. Assign a unique id to every placed chest.",
                    this);
                return;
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

            hasDuplicateId = false;
        }

        private void OnValidate()
        {
            interactionIndicatorMargin = Mathf.Max(0f, interactionIndicatorMargin);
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
