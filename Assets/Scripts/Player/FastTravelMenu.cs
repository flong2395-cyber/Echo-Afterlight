using System;
using System.Collections.Generic;
using EchoAfterlight.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EchoAfterlight.Player
{
    [DisallowMultipleComponent]
    public sealed class FastTravelMenu : MonoBehaviour
    {
        private sealed class Destination
        {
            public readonly string StationId;
            public readonly Transform RespawnPoint;

            public Destination(string stationId, Transform respawnPoint)
            {
                StationId = stationId;
                RespawnPoint = respawnPoint;
            }
        }

        [SerializeField] private PlayerController playerController;
        [SerializeField] private float panelWidth = 420f;
        [SerializeField] private float rowHeight = 42f;

        private readonly List<Destination> destinations = new List<Destination>();
        private readonly HashSet<string> uniqueDestinationIds =
            new HashSet<string>(StringComparer.Ordinal);
        private PlayerRespawn playerRespawn;
        private PlayerHealth playerHealth;
        private int selectedIndex;
        private int openedFrame = -1;
        private int stationInteractionBlockedThroughFrame = -1;

        public bool IsOpen { get; private set; }
        public bool BlocksStationInteraction => IsOpen
            || Time.frameCount <= stationInteractionBlockedThroughFrame;

        private void Awake()
        {
            playerController ??= GetComponent<PlayerController>();
            playerHealth = GetComponent<PlayerHealth>();
        }

        private void OnEnable()
        {
            if (playerHealth != null)
            {
                playerHealth.Died += HandlePlayerDied;
            }
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.Died -= HandlePlayerDied;
            }
            Close();
        }

        private void Update()
        {
            if (!IsOpen || Time.frameCount == openedFrame)
            {
                return;
            }

            if (WasCancelPressedThisFrame())
            {
                Close();
                return;
            }

            if (destinations.Count == 0)
            {
                return;
            }

            if (WasPreviousPressedThisFrame())
            {
                selectedIndex = (selectedIndex - 1 + destinations.Count) % destinations.Count;
            }
            else if (WasNextPressedThisFrame())
            {
                selectedIndex = (selectedIndex + 1) % destinations.Count;
            }

            if (WasSubmitPressedThisFrame())
            {
                TravelTo(selectedIndex);
            }
        }

        private void OnGUI()
        {
            if (!IsOpen)
            {
                return;
            }

            float width = Mathf.Min(panelWidth, Screen.width - 32f);
            float height = 104f + Mathf.Max(1, destinations.Count) * rowHeight + 46f;
            Rect panel = new Rect(
                (Screen.width - width) * 0.5f,
                (Screen.height - height) * 0.5f,
                width,
                height);

            GUI.Box(panel, "FAST TRAVEL");
            float contentX = panel.x + 20f;
            float contentWidth = panel.width - 40f;
            float rowY = panel.y + 38f;

            if (destinations.Count == 0)
            {
                GUI.Label(
                    new Rect(contentX, rowY, contentWidth, rowHeight),
                    "No discovered destinations available");
                rowY += rowHeight;
            }
            else
            {
                for (int i = 0; i < destinations.Count; i++)
                {
                    string prefix = i == selectedIndex ? "> " : "  ";
                    if (GUI.Button(
                        new Rect(contentX, rowY, contentWidth, rowHeight - 6f),
                        prefix + destinations[i].StationId))
                    {
                        TravelTo(i);
                        return;
                    }

                    rowY += rowHeight;
                }
            }

            if (GUI.Button(
                new Rect(contentX, panel.yMax - 44f, contentWidth, 30f),
                "Cancel"))
            {
                Close();
            }
        }

        public bool Open(PlayerRespawn sourceRespawn, string sourceStationId)
        {
            if (IsOpen || sourceRespawn == null || playerController == null)
            {
                return false;
            }

            playerRespawn = sourceRespawn;
            BuildDestinationList(sourceStationId);
            selectedIndex = 0;
            openedFrame = Time.frameCount;
            IsOpen = true;
            playerController.SetExternalControlLocked(true);
            return true;
        }

        public void Close()
        {
            if (!IsOpen && destinations.Count == 0)
            {
                return;
            }

            IsOpen = false;
            stationInteractionBlockedThroughFrame = Time.frameCount;
            destinations.Clear();
            uniqueDestinationIds.Clear();
            playerRespawn = null;
            if (playerController != null)
            {
                playerController.SetExternalControlLocked(false);
            }
        }

        private void BuildDestinationList(string sourceStationId)
        {
            destinations.Clear();
            uniqueDestinationIds.Clear();

            IReadOnlyList<string> discoveredIds = playerRespawn.DiscoveredStationIds;
            for (int i = 0; i < discoveredIds.Count; i++)
            {
                string stationId = NormalizeStationId(discoveredIds[i]);
                if (string.IsNullOrEmpty(stationId)
                    || string.Equals(stationId, sourceStationId, StringComparison.Ordinal)
                    || !uniqueDestinationIds.Add(stationId)
                    || !SaveStation.TryResolveRespawnPoint(stationId, out Transform respawnPoint))
                {
                    continue;
                }

                destinations.Add(new Destination(stationId, respawnPoint));
            }
        }

        private void TravelTo(int destinationIndex)
        {
            if (!IsOpen
                || playerRespawn == null
                || destinationIndex < 0
                || destinationIndex >= destinations.Count)
            {
                return;
            }

            Destination destination = destinations[destinationIndex];
            IsOpen = false;
            stationInteractionBlockedThroughFrame = Time.frameCount;
            bool traveled = playerRespawn.FastTravelToSaveStation(
                destination.StationId,
                destination.RespawnPoint);
            if (traveled)
            {
                SaveStation.RefreshRegisteredStates();
            }

            Close();
        }

        private static bool WasCancelPressedThisFrame()
        {
            return (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
        }

        private static bool WasSubmitPressedThisFrame()
        {
            return (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame)
                || (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);
        }

        private static bool WasPreviousPressedThisFrame()
        {
            return (Keyboard.current != null
                    && (Keyboard.current.upArrowKey.wasPressedThisFrame
                        || Keyboard.current.wKey.wasPressedThisFrame))
                || (Gamepad.current != null && Gamepad.current.dpad.up.wasPressedThisFrame);
        }

        private static bool WasNextPressedThisFrame()
        {
            return (Keyboard.current != null
                    && (Keyboard.current.downArrowKey.wasPressedThisFrame
                        || Keyboard.current.sKey.wasPressedThisFrame))
                || (Gamepad.current != null && Gamepad.current.dpad.down.wasPressedThisFrame);
        }

        private static string NormalizeStationId(string stationId)
        {
            return string.IsNullOrWhiteSpace(stationId) ? string.Empty : stationId.Trim();
        }

        private void HandlePlayerDied()
        {
            Close();
        }
    }
}
