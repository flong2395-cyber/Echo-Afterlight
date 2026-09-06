using System;
using System.Collections;
using System.Collections.Generic;
using EchoAfterlight.Core;
using EchoAfterlight.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoAfterlight.Player
{
    [RequireComponent(typeof(PlayerHealth))]
    [RequireComponent(typeof(PlayerEnergy))]
    [RequireComponent(typeof(PlayerController))]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerRespawn : MonoBehaviour
    {
        [SerializeField] private Transform checkpoint;
        [SerializeField] private float respawnDelay = 1.25f;
        [SerializeField] private SaveData saveData = new SaveData();

        private PlayerHealth playerHealth;
        private PlayerEnergy playerEnergy;
        private PlayerController playerController;
        private Rigidbody2D body;
        private Vector2 initialPosition;
        private Coroutine respawnRoutine;

        public string CurrentCheckpointId => saveData.CurrentCheckpointId;
        public IReadOnlyList<string> DiscoveredStationIds => saveData.DiscoveredStationIds;
        public event Action<SaveData> SaveRequested;

        private void Awake()
        {
            playerHealth = GetComponent<PlayerHealth>();
            playerEnergy = GetComponent<PlayerEnergy>();
            playerController = GetComponent<PlayerController>();
            body = GetComponent<Rigidbody2D>();
            initialPosition = body.position;
            saveData ??= new SaveData();
            SaveStation.BindAll(this, GetComponent<FastTravelMenu>());
        }

        private void OnEnable()
        {
            playerHealth.Died += HandleDeath;
        }

        private void OnDisable()
        {
            playerHealth.Died -= HandleDeath;
        }

        private void HandleDeath()
        {
            if (respawnRoutine != null)
            {
                return;
            }

            playerController.enabled = false;
            StopBody();
            respawnRoutine = StartCoroutine(RespawnAfterDelay());
        }

        private IEnumerator RespawnAfterDelay()
        {
            yield return new WaitForSecondsRealtime(respawnDelay);

            SetCheckpointSceneActive();
            body.position = checkpoint != null
                ? (Vector2)checkpoint.position
                : initialPosition;
            StopBody();
            playerHealth.RestoreFullHealth();
            playerHealth.RestoreFullAttempts();
            playerEnergy.RestoreFullEnergy();
            playerController.enabled = true;
            respawnRoutine = null;
        }

        public bool ActivateSaveStation(string stationId, Transform stationCheckpoint)
        {
            return ActivateSaveStationInternal(stationId, stationCheckpoint, false);
        }

        public bool FastTravelToSaveStation(string stationId, Transform stationCheckpoint)
        {
            if (!saveData.IsStationDiscovered(stationId))
            {
                return false;
            }

            return ActivateSaveStationInternal(stationId, stationCheckpoint, true);
        }

        private bool ActivateSaveStationInternal(
            string stationId,
            Transform stationCheckpoint,
            bool moveToCheckpoint)
        {
            if (playerHealth.IsDead
                || stationCheckpoint == null
                || !saveData.SetCurrentCheckpointId(stationId))
            {
                return false;
            }

            checkpoint = stationCheckpoint;
            saveData.MarkStationDiscovered(stationId);
            SetCheckpointSceneActive();
            if (moveToCheckpoint)
            {
                body.position = stationCheckpoint.position;
            }
            StopBody();
            playerHealth.RestoreFullHealth();
            playerHealth.RestoreFullAttempts();
            playerEnergy.RestoreFullEnergy();
            SaveRequested?.Invoke(saveData.CreateSnapshot());
            return true;
        }

        public bool ApplySaveData(SaveData loadedData, Transform resolvedCheckpoint)
        {
            if (loadedData == null)
            {
                return false;
            }

            saveData.CopyFrom(loadedData);
            playerHealth.RestoreFullAttempts();
            if (resolvedCheckpoint != null)
            {
                checkpoint = resolvedCheckpoint;
                SetCheckpointSceneActive();
                body.position = resolvedCheckpoint.position;
                StopBody();
            }

            return true;
        }

        public SaveData CreateSaveSnapshot()
        {
            return saveData.CreateSnapshot();
        }

        private void StopBody()
        {
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
        }

        private void SetCheckpointSceneActive()
        {
            if (checkpoint == null)
            {
                return;
            }

            Scene checkpointScene = checkpoint.gameObject.scene;
            if (checkpointScene.IsValid() && checkpointScene.isLoaded)
            {
                SceneManager.SetActiveScene(checkpointScene);
            }
        }
    }
}
