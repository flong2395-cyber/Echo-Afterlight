using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EchoAfterlight.Player
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class SaveStation : MonoBehaviour
    {
        private static readonly Dictionary<string, SaveStation> Stations =
            new Dictionary<string, SaveStation>(StringComparer.Ordinal);
        private static PlayerRespawn runtimeRespawn;
        private static FastTravelMenu runtimeFastTravelMenu;

        [SerializeField] private string stationId = string.Empty;
        [SerializeField] private Transform respawnPoint;
        [SerializeField] private PlayerRespawn playerRespawn;
        [SerializeField] private SpriteRenderer stationRenderer;
        [SerializeField] private GameObject interactionIndicator;
        [SerializeField] private SpriteRenderer haloRenderer;
        [SerializeField] private FastTravelMenu fastTravelMenu;
        [SerializeField] private Color inactiveColor = new Color(0.2f, 0.42f, 0.44f, 0.8f);
        [SerializeField] private Color nearbyColor = new Color(0.35f, 0.85f, 0.9f, 0.95f);
        [SerializeField] private Color activatedColor = new Color(0.75f, 1f, 1f, 1f);

        private readonly HashSet<Collider2D> playerColliders = new HashSet<Collider2D>();
        private bool isDiscovered;
        private bool isActivated;

        public string StationId => NormalizeStationId(stationId);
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
            Register();
            Bind(runtimeRespawn, runtimeFastTravelMenu);
            UpdateVisualState();
        }

        private void OnDisable()
        {
            Unregister();
            playerColliders.Clear();
            if (interactionIndicator != null)
            {
                interactionIndicator.SetActive(false);
            }
        }

        private void Update()
        {
            if ((fastTravelMenu != null && fastTravelMenu.BlocksStationInteraction)
                || (playerRespawn != null
                    && playerRespawn.GetComponent<PlayerController>() is PlayerController controller
                    && controller.IsExternalControlLocked))
            {
                return;
            }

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

            Bind(candidate, candidate.GetComponent<FastTravelMenu>());
            playerColliders.Add(other);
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
            if (playerRespawn == null || respawnPoint == null)
            {
                return;
            }

            if (isActivated && fastTravelMenu != null)
            {
                if (playerRespawn.ActivateSaveStation(StationId, respawnPoint))
                {
                    isDiscovered = true;
                    UpdateVisualState();
                    fastTravelMenu.Open(playerRespawn, StationId);
                }
                return;
            }

            if (!playerRespawn.ActivateSaveStation(StationId, respawnPoint))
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
                StationId,
                StringComparison.Ordinal);
            isDiscovered = ContainsStationId(playerRespawn.DiscoveredStationIds, StationId);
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

        public static bool TryResolveRespawnPoint(string id, out Transform resolvedRespawnPoint)
        {
            string normalizedId = NormalizeStationId(id);
            if (Stations.TryGetValue(normalizedId, out SaveStation station)
                && station != null
                && station.respawnPoint != null)
            {
                resolvedRespawnPoint = station.respawnPoint;
                return true;
            }

            resolvedRespawnPoint = null;
            return false;
        }

        public static void RefreshRegisteredStates()
        {
            foreach (SaveStation station in Stations.Values)
            {
                if (station == null)
                {
                    continue;
                }

                station.RefreshStateFromSaveData();
                station.UpdateVisualState();
            }
        }

        public static void BindAll(PlayerRespawn respawn, FastTravelMenu fastTravel)
        {
            runtimeRespawn = respawn;
            runtimeFastTravelMenu = fastTravel;
            foreach (SaveStation station in Stations.Values)
            {
                station?.Bind(respawn, fastTravel);
            }
        }

        public void Bind(PlayerRespawn respawn, FastTravelMenu fastTravel)
        {
            if (respawn == null)
            {
                return;
            }

            playerRespawn = respawn;
            fastTravelMenu = fastTravel;
            RefreshStateFromSaveData();
            UpdateVisualState();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry()
        {
            Stations.Clear();
            runtimeRespawn = null;
            runtimeFastTravelMenu = null;
        }

        private void Register()
        {
            string normalizedId = StationId;
            if (!string.IsNullOrEmpty(normalizedId))
            {
                Stations[normalizedId] = this;
                Debug.Log($"[SaveStation] Registered: {normalizedId}", this);
            }
        }

        private void Unregister()
        {
            string normalizedId = StationId;
            if (Stations.TryGetValue(normalizedId, out SaveStation station) && station == this)
            {
                Stations.Remove(normalizedId);
            }
        }

        private static string NormalizeStationId(string id)
        {
            return string.IsNullOrWhiteSpace(id) ? string.Empty : id.Trim();
        }
    }
}
