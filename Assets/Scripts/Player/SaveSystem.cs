using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using EchoAfterlight.Core;
using EchoAfterlight.Gameplay;
using EchoAfterlight.Rewards;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoAfterlight.Player
{
    [Serializable]
    internal sealed class AbilityLevelSaveData
    {
        [SerializeField] private int abilityId;
        [SerializeField] private int level;

        public int AbilityId => abilityId;
        public int Level => level;

        public AbilityLevelSaveData(PlayerAbilityId id, int abilityLevel)
        {
            abilityId = (int)id;
            level = abilityLevel;
        }
    }

    [Serializable]
    internal sealed class SaveGameData
    {
        private const int CurrentVersion = 3;

        [SerializeField] private int version = CurrentVersion;
        [SerializeField] private SaveData checkpointData = new SaveData();
        [SerializeField] private int currentHealth;
        [SerializeField] private float currentEnergy;
        [SerializeField] private float currentEssence;
        [SerializeField] private int maxHealth;
        [SerializeField] private float maxEnergy;
        [SerializeField] private bool circuitCityPowerShutdown;
        [SerializeField] private string sceneName = string.Empty;
        [SerializeField] private RewardInventorySaveData rewardInventory;
        [SerializeField] private List<string> openedChestIds = new List<string>();
        [SerializeField] private List<string> collectedChestIds = new List<string>();
        [SerializeField] private List<AbilityLevelSaveData> abilityLevels =
            new List<AbilityLevelSaveData>();

        public bool IsSupported => version >= 1
            && version <= CurrentVersion
            && checkpointData != null;
        public bool UsesLegacyChestState => version < 2;
        public SaveData CheckpointData => checkpointData;
        public int CurrentHealth => currentHealth;
        public float CurrentEnergy => currentEnergy;
        public float CurrentEssence => currentEssence;
        public int MaxHealth => maxHealth;
        public float MaxEnergy => maxEnergy;
        public bool CircuitCityPowerShutdown => circuitCityPowerShutdown;
        public string SceneName => sceneName;
        public RewardInventorySaveData RewardInventory => rewardInventory;
        public IReadOnlyList<string> OpenedChestIds =>
            openedChestIds ?? (openedChestIds = new List<string>());
        public IReadOnlyList<string> CollectedChestIds =>
            collectedChestIds ?? (collectedChestIds = new List<string>());
        public IReadOnlyList<AbilityLevelSaveData> AbilityLevels =>
            abilityLevels ?? (abilityLevels = new List<AbilityLevelSaveData>());

        public static SaveGameData Capture(
            SaveData checkpointSnapshot,
            PlayerHealth playerHealth,
            PlayerEnergy playerEnergy,
            PlayerAbilitySystem abilitySystem,
            PlayerRewardInventory playerRewardInventory)
        {
            SaveGameData data = new SaveGameData
            {
                checkpointData = checkpointSnapshot?.CreateSnapshot() ?? new SaveData(),
                currentHealth = playerHealth.CurrentHealth,
                currentEnergy = playerEnergy.CurrentEnergy,
                currentEssence = abilitySystem.GetComponent<EssencePowerAbility>()?.CurrentEssence ?? 0f,
                maxHealth = playerHealth.MaxHealth,
                maxEnergy = playerEnergy.MaxEnergy,
                circuitCityPowerShutdown = CircuitCityPowerState.CircuitCityPowerShutdown,
                sceneName = SceneManager.GetActiveScene().name,
                rewardInventory = playerRewardInventory?.CreateSaveData(),
                openedChestIds = ChestStateService.CreateOpenedSnapshot(),
                collectedChestIds = ChestStateService.CreateCollectedSnapshot()
            };

            Array ids = Enum.GetValues(typeof(PlayerAbilityId));
            foreach (PlayerAbilityId id in ids)
            {
                data.abilityLevels.Add(new AbilityLevelSaveData(id, abilitySystem.GetLevel(id)));
            }

            return data;
        }
    }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerRespawn))]
    [RequireComponent(typeof(PlayerEnergy))]
    [RequireComponent(typeof(PlayerAbilitySystem))]
    [RequireComponent(typeof(PlayerHealth))]
    public sealed class SaveSystem : MonoBehaviour, ICheckpointRestoreStatus
    {
        [SerializeField] private string fileName = "echo_afterlight_save.json";
        [SerializeField] private bool loadOnStart = true;
        [SerializeField] private string initialCheckpointId = "zone01_initial";
        [SerializeField] private Transform initialCheckpoint;
        [SerializeField] private SaveStationCatalog stationCatalog;
        [SerializeField] private PlayerRespawn playerRespawn;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private PlayerEnergy playerEnergy;
        [SerializeField] private PlayerAbilitySystem abilitySystem;

        private PlayerRewardInventory playerRewardInventory;

        public string SavePath => Path.Combine(Application.persistentDataPath, fileName);
        public SaveStationCatalog StationCatalog => stationCatalog;
        public bool IsInitialLoadComplete { get; private set; }
        public bool HasRestoredCheckpoint { get; private set; }

        private void Awake()
        {
            playerRespawn ??= GetComponent<PlayerRespawn>();
            playerHealth ??= GetComponent<PlayerHealth>();
            playerEnergy ??= GetComponent<PlayerEnergy>();
            abilitySystem ??= GetComponent<PlayerAbilitySystem>();
            playerRewardInventory = GetComponent<PlayerRewardInventory>();
            if (playerRewardInventory == null)
            {
                playerRewardInventory = gameObject.AddComponent<PlayerRewardInventory>();
            }

        }

        private void OnEnable()
        {
            playerRespawn.SaveRequested += HandleSaveRequested;
            abilitySystem.AbilityChanged += HandleAbilityChanged;
            CircuitCityPowerState.Changed += HandlePowerStateChanged;
            ChestStateService.SetSaveRequester(HandleChestStateChanged);
        }

        private IEnumerator Start()
        {
            if (loadOnStart)
            {
                yield return LoadRoutine();
            }
            else
            {
                CircuitCityPowerState.Initialize(false);
                IsInitialLoadComplete = true;
            }
        }

        private void OnDisable()
        {
            playerRespawn.SaveRequested -= HandleSaveRequested;
            abilitySystem.AbilityChanged -= HandleAbilityChanged;
            CircuitCityPowerState.Changed -= HandlePowerStateChanged;
            ChestStateService.ClearSaveRequester(HandleChestStateChanged);
        }

        public bool HasSave()
        {
            return File.Exists(SavePath);
        }

        public bool Save(SaveData checkpointSnapshot)
        {
            if (playerHealth == null
                || playerEnergy == null
                || abilitySystem == null
                || playerRespawn == null)
            {
                return false;
            }

            try
            {
                SaveData snapshot = checkpointSnapshot ?? playerRespawn.CreateSaveSnapshot();
                SaveGameData data = SaveGameData.Capture(
                    snapshot,
                    playerHealth,
                    playerEnergy,
                    abilitySystem,
                    playerRewardInventory);
                string json = JsonUtility.ToJson(data, true);
                string temporaryPath = SavePath + ".tmp";

                Directory.CreateDirectory(Application.persistentDataPath);
                File.WriteAllText(temporaryPath, json);
                if (File.Exists(SavePath))
                {
                    File.Delete(SavePath);
                }

                File.Move(temporaryPath, SavePath);
                Debug.Log($"[SaveSystem] Save completed: {SavePath}");
                return true;
            }
            catch (Exception)
            {
                DeleteTemporaryFile();
                return false;
            }
        }

        public bool Load()
        {
            if (!HasSave())
            {
                return false;
            }

            StartCoroutine(LoadRoutine());
            return true;
        }

        private IEnumerator LoadRoutine()
        {
            IsInitialLoadComplete = false;
            HasRestoredCheckpoint = false;
            if (!HasSave())
            {
                CircuitCityPowerState.Initialize(false);
                ChestStateService.Restore(null, null, false);
                IsInitialLoadComplete = true;
                yield break;
            }

            if (!TryReadSaveGameData(out SaveGameData data))
            {
                CircuitCityPowerState.Initialize(false);
                ChestStateService.Restore(null, null, false);
                IsInitialLoadComplete = true;
                yield break;
            }

            CircuitCityPowerState.Initialize(data.CircuitCityPowerShutdown);
            ChestStateService.Restore(
                data.OpenedChestIds,
                data.CollectedChestIds,
                data.UsesLegacyChestState);

            SaveData normalizedCheckpointData = new SaveData();
            normalizedCheckpointData.CopyFrom(data.CheckpointData);
            Debug.Log(
                $"[SaveSystem] Loaded checkpoint: {normalizedCheckpointData.CurrentCheckpointId}");
            yield return LoadCheckpointScene(normalizedCheckpointData);
            Transform resolvedCheckpoint = ResolveCheckpoint(normalizedCheckpointData);

            if (resolvedCheckpoint == null)
            {
                Debug.LogWarning("[SaveSystem] Fallback: no checkpoint transform was available.");
                IsInitialLoadComplete = true;
                yield break;
            }

            playerRespawn.ApplySaveData(normalizedCheckpointData, resolvedCheckpoint);
            if (data.MaxHealth > 0)
            {
                playerHealth.SetMaxHealth(data.MaxHealth);
            }
            if (data.MaxEnergy > 0f)
            {
                playerEnergy.SetMaxEnergy(data.MaxEnergy);
            }
            playerHealth.RestoreHealthTo(data.CurrentHealth);
            playerEnergy.RestoreEnergyTo(data.CurrentEnergy);
            RestoreAbilityLevels(data.AbilityLevels);
            EssencePowerAbility essencePower = GetComponent<EssencePowerAbility>();
            if (essencePower != null)
            {
                // Transformations are never resumed; a mid-Seraph save already contains zero essence.
                essencePower.RestoreEssenceTo(data.CurrentEssence);
            }
            // Re-broadcast the restored chest state after ability levels are loaded so an
            // already-open chest can migrate a changed permanent ability reward safely.
            ChestStateService.Restore(
                data.OpenedChestIds,
                data.CollectedChestIds,
                data.UsesLegacyChestState);
            playerRewardInventory.ApplySaveData(data.RewardInventory);
            SaveStation.RefreshRegisteredStates();
            HasRestoredCheckpoint = !string.Equals(
                normalizedCheckpointData.CurrentCheckpointId,
                initialCheckpointId,
                StringComparison.Ordinal);
            Debug.Log(
                $"[SaveSystem] Checkpoint resolved: {normalizedCheckpointData.CurrentCheckpointId}");
            Debug.Log($"[SaveSystem] Restore completed: {resolvedCheckpoint.position}");
            IsInitialLoadComplete = true;
        }

        private bool TryReadSaveGameData(out SaveGameData data)
        {
            try
            {
                string json = File.ReadAllText(SavePath);
                data = JsonUtility.FromJson<SaveGameData>(json);
                if (data != null && data.IsSupported)
                {
                    return true;
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"[SaveSystem] Fallback: save is corrupt or unreadable. {exception.Message}");
            }

            data = null;
            Debug.LogWarning("[SaveSystem] Fallback: save data is unsupported or incomplete.");
            return false;
        }

        public bool DeleteSave()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    File.Delete(SavePath);
                }

                DeleteTemporaryFile();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private void HandleSaveRequested(SaveData checkpointSnapshot)
        {
            Save(checkpointSnapshot);
        }

        private void HandlePowerStateChanged(bool shutdown)
        {
            if (IsInitialLoadComplete && playerRespawn != null)
            {
                Save(playerRespawn.CreateSaveSnapshot());
            }
        }

        private void HandleAbilityChanged(PlayerAbilityId id, int level)
        {
            if (IsInitialLoadComplete && playerRespawn != null)
            {
                Save(playerRespawn.CreateSaveSnapshot());
            }
        }

        private void HandleChestStateChanged()
        {
            if (IsInitialLoadComplete && playerRespawn != null)
            {
                Save(playerRespawn.CreateSaveSnapshot());
            }
        }

        private Transform ResolveCheckpoint(SaveData checkpointData)
        {
            string checkpointId = checkpointData.CurrentCheckpointId;
            if (string.Equals(checkpointId, initialCheckpointId, StringComparison.Ordinal))
            {
                return initialCheckpoint;
            }

            if (SaveStation.TryResolveRespawnPoint(checkpointId, out Transform stationCheckpoint))
            {
                return stationCheckpoint;
            }

            checkpointData.SetCurrentCheckpointId(initialCheckpointId);
            Debug.LogWarning(
                $"[SaveSystem] Fallback: checkpoint '{checkpointId}' was not found; using {initialCheckpointId}.");
            return initialCheckpoint;
        }

        private IEnumerator LoadCheckpointScene(SaveData checkpointData)
        {
            string checkpointId = checkpointData.CurrentCheckpointId;
            if (string.Equals(checkpointId, initialCheckpointId, StringComparison.Ordinal))
            {
                yield break;
            }

            if (stationCatalog == null
                || !stationCatalog.TryResolve(checkpointId, out SaveStationCatalog.Entry station)
                || station.Context != SaveStationContext.Gameplay)
            {
                checkpointData.SetCurrentCheckpointId(initialCheckpointId);
                Debug.LogWarning(
                    $"[SaveSystem] Fallback: station '{checkpointId}' has no valid gameplay scene.");
                yield break;
            }

            string sceneName = station.SceneName;
            Debug.Log($"[SaveSystem] Destination scene: {sceneName}");
            Scene checkpointScene = SceneManager.GetSceneByName(sceneName);
            if (!checkpointScene.isLoaded)
            {
                if (!Application.CanStreamedLevelBeLoaded(sceneName))
                {
                    checkpointData.SetCurrentCheckpointId(initialCheckpointId);
                    Debug.LogWarning(
                        $"[SaveSystem] Fallback: scene '{sceneName}' is unavailable.");
                    yield break;
                }

                Debug.Log($"[SaveSystem] Waiting for station: {checkpointId}");
                AsyncOperation loadOperation = SceneManager.LoadSceneAsync(
                    sceneName,
                    LoadSceneMode.Additive);
                while (loadOperation != null && !loadOperation.isDone)
                {
                    yield return null;
                }
            }

            float deadline = Time.unscaledTime + 2f;
            while (!SaveStation.TryResolveRespawnPoint(checkpointId, out _)
                   && Time.unscaledTime < deadline)
            {
                yield return null;
            }
        }

        private void RestoreAbilityLevels(IReadOnlyList<AbilityLevelSaveData> savedLevels)
        {
            for (int i = 0; i < savedLevels.Count; i++)
            {
                AbilityLevelSaveData savedLevel = savedLevels[i];
                if (savedLevel == null
                    || !Enum.IsDefined(typeof(PlayerAbilityId), savedLevel.AbilityId))
                {
                    continue;
                }

                abilitySystem.SetLevel(
                    (PlayerAbilityId)savedLevel.AbilityId,
                    savedLevel.Level);
            }
        }

        private void DeleteTemporaryFile()
        {
            string temporaryPath = SavePath + ".tmp";
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }
}
