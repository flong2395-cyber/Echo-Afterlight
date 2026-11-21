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
        private const float DeathFinalPoseHoldDuration = 1f;

        [SerializeField] private Transform checkpoint;
        [SerializeField] private float respawnDelay = 1.25f;
        [SerializeField] private SaveData saveData = new SaveData();

        private PlayerHealth playerHealth;
        private PlayerEnergy playerEnergy;
        private PlayerController playerController;
        private EchoIdleVisual deathVisual;
        private Rigidbody2D body;
        private SaveStationCatalog stationCatalog;
        private WorldTransitionManager transitionManager;
        private Vector2 initialPosition;
        private Coroutine respawnRoutine;
        private float gravityScaleBeforeDeath;
        private RigidbodyConstraints2D constraintsBeforeDeath;
        private bool isDeathPhysicsSuspended;

        public string CurrentCheckpointId => saveData.CurrentCheckpointId;
        public IReadOnlyList<string> DiscoveredStationIds => saveData.DiscoveredStationIds;
        public event Action<SaveData> SaveRequested;

        private void Awake()
        {
            playerHealth = GetComponent<PlayerHealth>();
            playerEnergy = GetComponent<PlayerEnergy>();
            playerController = GetComponent<PlayerController>();
            deathVisual = GetComponentInChildren<EchoIdleVisual>(true);
            body = GetComponent<Rigidbody2D>();
            transitionManager = GetComponent<WorldTransitionManager>();
            SaveSystem saveSystem = GetComponent<SaveSystem>();
            stationCatalog = saveSystem != null ? saveSystem.StationCatalog : null;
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
            BeginRespawn(respawnDelay, true, true);
        }

        public bool TryRespawnAfterAttemptLoss()
        {
            if (playerHealth.IsDead || respawnRoutine != null)
            {
                return false;
            }

            Transform respawnTarget = ResolveCurrentRespawnTarget();
            if (respawnTarget != null)
            {
                playerController.enabled = false;
                StopBody();
                CompleteRespawn(respawnTarget, false, false);
                return true;
            }

            BeginRespawn(0f, false, false);
            return true;
        }

        private void BeginRespawn(float delay, bool restoreAttempts, bool restoreEnergy)
        {
            if (respawnRoutine != null)
            {
                return;
            }

            playerController.enabled = false;
            if (playerHealth.IsDead)
            {
                SuspendDeathPhysics();
            }
            else
            {
                StopBody();
            }

            respawnRoutine = StartCoroutine(RespawnAtCheckpoint(
                delay,
                restoreAttempts,
                restoreEnergy));
        }

        private IEnumerator RespawnAtCheckpoint(
            float delay,
            bool restoreAttempts,
            bool restoreEnergy)
        {
            float earliestRespawnTime = Time.unscaledTime + Mathf.Max(0f, delay);
            bool waitForDeathVisual = playerHealth.IsDead && deathVisual != null;

            // Died subscribers run in registration order. Wait one frame so the visual
            // has entered Death before querying its completion state.
            yield return null;

            if (waitForDeathVisual)
            {
                while (!deathVisual.IsDeathAnimationComplete)
                {
                    yield return null;
                }

                float finalPoseReleaseTime = Time.unscaledTime + DeathFinalPoseHoldDuration;
                while (Time.unscaledTime < earliestRespawnTime
                    || Time.unscaledTime < finalPoseReleaseTime)
                {
                    yield return null;
                }
            }
            else
            {
                while (Time.unscaledTime < earliestRespawnTime)
                {
                    yield return null;
                }
            }

            Transform respawnTarget = ResolveCurrentRespawnTarget();
            if (respawnTarget == null)
            {
                yield return RestoreUnloadedCheckpoint();
                respawnTarget = ResolveCurrentRespawnTarget();
            }

            CompleteRespawn(respawnTarget, restoreAttempts, restoreEnergy);
            respawnRoutine = null;
        }

        private void CompleteRespawn(
            Transform respawnTarget,
            bool restoreAttempts,
            bool restoreEnergy)
        {
            SetSceneActive(respawnTarget);
            body.position = respawnTarget != null
                ? (Vector2)respawnTarget.position
                : initialPosition;
            StopBody();
            RestoreDeathPhysics();
            Physics2D.SyncTransforms();
            playerHealth.RestoreFullHealth();
            if (restoreAttempts)
            {
                playerHealth.RestoreFullAttempts();
            }

            if (restoreEnergy)
            {
                playerEnergy.RestoreFullEnergy();
            }

            playerController.enabled = true;
        }

        private Transform ResolveCurrentRespawnTarget()
        {
            Scene currentWorldScene = transitionManager != null
                ? transitionManager.ResolveCurrentWorldScene(string.Empty)
                : default;

            if (BelongsToScene(checkpoint, currentWorldScene))
            {
                return checkpoint;
            }

            Transform currentSpawn = transitionManager != null
                ? transitionManager.CurrentSpawnPoint
                : null;
            if (BelongsToScene(currentSpawn, currentWorldScene))
            {
                return currentSpawn;
            }

            return currentSpawn != null ? currentSpawn : checkpoint;
        }

        private static bool BelongsToScene(Transform target, Scene scene)
        {
            return target != null
                && scene.IsValid()
                && scene.isLoaded
                && target.gameObject.scene.handle == scene.handle;
        }

        private IEnumerator RestoreUnloadedCheckpoint()
        {
            string checkpointId = saveData.CurrentCheckpointId;
            if (stationCatalog == null
                || transitionManager == null
                || !stationCatalog.TryResolve(checkpointId, out SaveStationCatalog.Entry station))
            {
                Debug.LogWarning(
                    $"[PlayerRespawn] Checkpoint '{checkpointId}' could not be resolved; using initial position.",
                    this);
                yield break;
            }

            Scene sourceScene = transitionManager.ResolveCurrentWorldScene(station.SceneName);
            Scene destinationScene = SceneManager.GetSceneByName(station.SceneName);
            bool loadedForThisRespawn = !destinationScene.isLoaded;
            if (!destinationScene.isLoaded)
            {
                if (!Application.CanStreamedLevelBeLoaded(station.SceneName))
                {
                    Debug.LogWarning(
                        $"[PlayerRespawn] Checkpoint scene '{station.SceneName}' is unavailable.",
                        this);
                    yield break;
                }

                Debug.Log($"[PlayerRespawn] Loading checkpoint scene {station.SceneName}", this);
                AsyncOperation loadOperation = SceneManager.LoadSceneAsync(
                    station.SceneName,
                    LoadSceneMode.Additive);
                if (loadOperation == null)
                {
                    Debug.LogWarning(
                        $"[PlayerRespawn] Checkpoint scene '{station.SceneName}' could not be loaded.",
                        this);
                    yield break;
                }

                while (!loadOperation.isDone)
                {
                    yield return null;
                }

                destinationScene = SceneManager.GetSceneByName(station.SceneName);
            }

            float resolveDeadline = Time.unscaledTime + 2f;
            Transform resolvedCheckpoint = null;
            while (Time.unscaledTime < resolveDeadline)
            {
                if (SaveStation.TryResolveRespawnPoint(checkpointId, out resolvedCheckpoint)
                    && resolvedCheckpoint.gameObject.scene.handle == destinationScene.handle)
                {
                    break;
                }

                resolvedCheckpoint = null;
                yield return null;
            }

            if (resolvedCheckpoint == null)
            {
                Debug.LogWarning(
                    $"[PlayerRespawn] Checkpoint '{checkpointId}' was not registered in '{station.SceneName}'.",
                    this);
                if (sourceScene.IsValid() && sourceScene.isLoaded)
                {
                    SceneManager.SetActiveScene(sourceScene);
                }

                if (loadedForThisRespawn
                    && destinationScene.IsValid()
                    && destinationScene.isLoaded)
                {
                    yield return transitionManager.UnloadWorldScene(destinationScene, sourceScene);
                }

                yield break;
            }

            checkpoint = resolvedCheckpoint;
            body.position = resolvedCheckpoint.position;
            StopBody();
            Physics2D.SyncTransforms();
            SceneManager.SetActiveScene(destinationScene);
            Debug.Log($"[PlayerRespawn] Checkpoint resolved: {checkpointId}", this);
            yield return transitionManager.UnloadOtherWorldScenes(destinationScene);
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
            if (moveToCheckpoint)
            {
                body.position = stationCheckpoint.position;
            }
            SetCheckpointSceneActive();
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

        private void SuspendDeathPhysics()
        {
            if (isDeathPhysicsSuspended)
            {
                return;
            }

            gravityScaleBeforeDeath = body.gravityScale;
            constraintsBeforeDeath = body.constraints;
            isDeathPhysicsSuspended = true;

            StopBody();
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeAll;
        }

        private void RestoreDeathPhysics()
        {
            if (!isDeathPhysicsSuspended)
            {
                return;
            }

            body.gravityScale = gravityScaleBeforeDeath;
            body.constraints = constraintsBeforeDeath;
            isDeathPhysicsSuspended = false;
        }

        private void SetCheckpointSceneActive()
        {
            SetSceneActive(checkpoint);
        }

        private static void SetSceneActive(Transform target)
        {
            if (target == null)
            {
                return;
            }

            Scene targetScene = target.gameObject.scene;
            if (targetScene.IsValid() && targetScene.isLoaded)
            {
                SceneManager.SetActiveScene(targetScene);
            }
        }
    }
}
