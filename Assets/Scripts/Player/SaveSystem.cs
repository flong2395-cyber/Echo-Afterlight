using System;
using System.Collections.Generic;
using System.IO;
using EchoAfterlight.Core;
using EchoAfterlight.Gameplay;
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
        private const int CurrentVersion = 1;

        [SerializeField] private int version = CurrentVersion;
        [SerializeField] private SaveData checkpointData = new SaveData();
        [SerializeField] private int currentHealth;
        [SerializeField] private float currentEnergy;
        [SerializeField] private string sceneName = string.Empty;
        [SerializeField] private List<AbilityLevelSaveData> abilityLevels =
            new List<AbilityLevelSaveData>();

        public bool IsSupported => version == CurrentVersion && checkpointData != null;
        public SaveData CheckpointData => checkpointData;
        public int CurrentHealth => currentHealth;
        public float CurrentEnergy => currentEnergy;
        public string SceneName => sceneName;
        public IReadOnlyList<AbilityLevelSaveData> AbilityLevels =>
            abilityLevels ?? (abilityLevels = new List<AbilityLevelSaveData>());

        public static SaveGameData Capture(
            SaveData checkpointSnapshot,
            PlayerHealth playerHealth,
            PlayerEnergy playerEnergy,
            PlayerAbilitySystem abilitySystem)
        {
            SaveGameData data = new SaveGameData
            {
                checkpointData = checkpointSnapshot?.CreateSnapshot() ?? new SaveData(),
                currentHealth = playerHealth.CurrentHealth,
                currentEnergy = playerEnergy.CurrentEnergy,
                sceneName = SceneManager.GetActiveScene().name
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
    public sealed class SaveSystem : MonoBehaviour
    {
        [SerializeField] private string fileName = "echo_afterlight_save.json";
        [SerializeField] private bool loadOnStart = true;
        [SerializeField] private string initialCheckpointId = "prototype_checkpoint";
        [SerializeField] private Transform initialCheckpoint;
        [SerializeField] private PlayerRespawn playerRespawn;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private PlayerEnergy playerEnergy;
        [SerializeField] private PlayerAbilitySystem abilitySystem;

        public string SavePath => Path.Combine(Application.persistentDataPath, fileName);

        private void Awake()
        {
            playerRespawn ??= GetComponent<PlayerRespawn>();
            playerHealth ??= GetComponent<PlayerHealth>();
            playerEnergy ??= GetComponent<PlayerEnergy>();
            abilitySystem ??= GetComponent<PlayerAbilitySystem>();
        }

        private void OnEnable()
        {
            playerRespawn.SaveRequested += HandleSaveRequested;
        }

        private void Start()
        {
            if (loadOnStart)
            {
                Load();
            }
        }

        private void OnDisable()
        {
            playerRespawn.SaveRequested -= HandleSaveRequested;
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
                    abilitySystem);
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

            try
            {
                string json = File.ReadAllText(SavePath);
                SaveGameData data = JsonUtility.FromJson<SaveGameData>(json);
                if (data == null || !data.IsSupported)
                {
                    throw new InvalidDataException("Unsupported or incomplete save data.");
                }

                SaveData normalizedCheckpointData = new SaveData();
                normalizedCheckpointData.CopyFrom(data.CheckpointData);
                Transform resolvedCheckpoint = ResolveCheckpoint(normalizedCheckpointData);

                playerRespawn.ApplySaveData(normalizedCheckpointData, resolvedCheckpoint);
                playerHealth.RestoreHealthTo(data.CurrentHealth);
                playerEnergy.RestoreEnergyTo(data.CurrentEnergy);
                RestoreAbilityLevels(data.AbilityLevels);
                SaveStation.RefreshRegisteredStates();

                Debug.Log($"[SaveSystem] Load completed: {SavePath}");
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"[SaveSystem] Save is corrupt or unreadable; using scene defaults. {exception.Message}");
                return false;
            }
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
                $"[SaveSystem] Checkpoint '{checkpointId}' was not found; using '{initialCheckpointId}'.");
            return initialCheckpoint;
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
