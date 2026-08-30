using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EchoAfterlight.Player
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class SaveStation : MonoBehaviour
    {
        [SerializeField] private string stationId = "prototype_refuge_01";
        [SerializeField] private Transform respawnPoint;
        [SerializeField] private PlayerRespawn playerRespawn;
        [SerializeField] private SpriteRenderer stationRenderer;
        [SerializeField] private GameObject interactionIndicator;
        [SerializeField] private SpriteRenderer haloRenderer;
        [SerializeField] private Color inactiveColor = new Color(0.2f, 0.42f, 0.44f, 0.8f);
        [SerializeField] private Color nearbyColor = new Color(0.35f, 0.85f, 0.9f, 0.95f);
        [SerializeField] private Color activatedColor = new Color(0.75f, 1f, 1f, 1f);

        private readonly HashSet<Collider2D> playerColliders = new HashSet<Collider2D>();
        private bool isDiscovered;
        private bool isActivated;

        public string StationId => stationId;
        public bool IsDiscovered => isDiscovered;
        public bool IsActivated => isActivated;
        public bool IsPlayerNearby => playerColliders.Count > 0;

        private void Awake()
        {
            Collider2D stationCollider = GetComponent<Collider2D>();
            stationCollider.isTrigger = true;
            RefreshStateFromSaveData();
            UpdateVisualState();
        }

        private void OnEnable()
        {
            UpdateVisualState();
        }

        private void OnDisable()
        {
            playerColliders.Clear();
            if (interactionIndicator != null)
            {
                interactionIndicator.SetActive(false);
            }
        }

        private void Update()
        {
            if (!IsPlayerNearby || !WasInteractPressedThisFrame())
            {
                return;
            }

            Activate();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            PlayerRespawn candidate = other.GetComponentInParent<PlayerRespawn>();
            if (candidate == null || (playerRespawn != null && candidate != playerRespawn))
            {
                return;
            }

            playerRespawn = candidate;
            playerColliders.Add(other);
            RefreshStateFromSaveData();
            UpdateVisualState();
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!playerColliders.Remove(other))
            {
                return;
            }

            UpdateVisualState();
        }

        private void Activate()
        {
            if (playerRespawn == null
                || respawnPoint == null
                || !playerRespawn.ActivateSaveStation(stationId, respawnPoint))
            {
                return;
            }

            isDiscovered = true;
            isActivated = true;
            UpdateVisualState();
        }

        private void RefreshStateFromSaveData()
        {
            if (playerRespawn == null)
            {
                return;
            }

            isActivated = string.Equals(
                playerRespawn.CurrentCheckpointId,
                stationId,
                StringComparison.Ordinal);
            isDiscovered = ContainsStationId(playerRespawn.DiscoveredStationIds, stationId);
        }

        private void UpdateVisualState()
        {
            if (stationRenderer != null)
            {
                stationRenderer.color = isActivated
                    ? activatedColor
                    : IsPlayerNearby ? nearbyColor : inactiveColor;
            }

            if (interactionIndicator != null)
            {
                interactionIndicator.SetActive(IsPlayerNearby);
            }

            if (haloRenderer != null)
            {
                haloRenderer.enabled = isActivated || IsPlayerNearby;
                haloRenderer.color = isActivated ? activatedColor : nearbyColor;
            }
        }

        private static bool WasInteractPressedThisFrame()
        {
            bool keyboardPressed = Keyboard.current != null
                && Keyboard.current.fKey.wasPressedThisFrame;
            bool gamepadPressed = Gamepad.current != null
                && Gamepad.current.buttonSouth.wasPressedThisFrame;
            return keyboardPressed || gamepadPressed;
        }

        private static bool ContainsStationId(IReadOnlyList<string> stationIds, string id)
        {
            for (int i = 0; i < stationIds.Count; i++)
            {
                if (string.Equals(stationIds[i], id, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
