using System;
using System.Collections.Generic;
using EchoAfterlight.Gameplay;
using EchoAfterlight.Player;
using UnityEngine;

namespace EchoAfterlight.Rewards
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerHealth))]
    [RequireComponent(typeof(PlayerEnergy))]
    [RequireComponent(typeof(PlayerAbilitySystem))]
    public sealed class PlayerRewardInventory : MonoBehaviour
    {
        [SerializeField, Min(0)] private int currency;
        [SerializeField] private List<string> keyItemIds = new List<string>();
        [SerializeField] private List<string> powerUpgradeIds = new List<string>();
        [SerializeField] private List<string> specialRewardIds = new List<string>();

        private PlayerHealth playerHealth;
        private PlayerEnergy playerEnergy;
        private PlayerAbilitySystem abilitySystem;

        public int Currency => currency;
        public IReadOnlyList<string> KeyItemIds => keyItemIds;
        public IReadOnlyList<string> PowerUpgradeIds => powerUpgradeIds;
        public IReadOnlyList<string> SpecialRewardIds => specialRewardIds;
        public event Action InventoryChanged;

        private void Awake()
        {
            playerHealth = GetComponent<PlayerHealth>();
            playerEnergy = GetComponent<PlayerEnergy>();
            abilitySystem = GetComponent<PlayerAbilitySystem>();
            NormalizeCollections();

            if (GetComponent<LastResortAbility>() == null)
            {
                gameObject.AddComponent<LastResortAbility>();
            }
        }

        public bool TryGrant(RewardDefinition reward)
        {
            if (reward == null)
            {
                return false;
            }

            bool granted = reward.Type switch
            {
                RewardType.Health => playerHealth.RestoreHealth(ToPositiveInt(reward.Amount)),
                RewardType.Energy => playerEnergy.RestoreEnergy(reward.Amount),
                RewardType.MaxHealthUpgrade =>
                    playerHealth.IncreaseMaxHealth(ToPositiveInt(reward.Amount)),
                RewardType.MaxEnergyUpgrade => playerEnergy.IncreaseMaxEnergy(reward.Amount),
                RewardType.ExtraLife => playerHealth.RestoreAttempts(ToPositiveInt(reward.Amount)),
                RewardType.Currency => AddCurrency(ToPositiveInt(reward.Amount)),
                RewardType.Ability => abilitySystem.Unlock(reward.AbilityId),
                RewardType.PowerUpgrade => GrantPowerUpgrade(reward),
                RewardType.KeyItem => AddUnique(keyItemIds, GetPersistentRewardId(reward)),
                RewardType.Special => AddUnique(specialRewardIds, GetPersistentRewardId(reward)),
                _ => false
            };

            if (granted)
            {
                InventoryChanged?.Invoke();
            }

            return granted;
        }

        public bool HasKeyItem(string id)
        {
            return ContainsId(keyItemIds, id);
        }

        public bool HasPowerUpgrade(string id)
        {
            return ContainsId(powerUpgradeIds, id);
        }

        public bool HasSpecialReward(string id)
        {
            return ContainsId(specialRewardIds, id);
        }

        public RewardInventorySaveData CreateSaveData()
        {
            return new RewardInventorySaveData(
                currency,
                keyItemIds,
                powerUpgradeIds,
                specialRewardIds);
        }

        public void ApplySaveData(RewardInventorySaveData data)
        {
            currency = data?.Currency ?? 0;
            ReplaceIds(keyItemIds, data?.KeyItemIds);
            ReplaceIds(powerUpgradeIds, data?.PowerUpgradeIds);
            ReplaceIds(specialRewardIds, data?.SpecialRewardIds);
            InventoryChanged?.Invoke();
        }

        private bool AddCurrency(int amount)
        {
            if (amount <= 0 || currency > int.MaxValue - amount)
            {
                return false;
            }

            currency += amount;
            return true;
        }

        private bool GrantPowerUpgrade(RewardDefinition reward)
        {
            if (!abilitySystem.Upgrade(reward.AbilityId))
            {
                return false;
            }

            string persistentId = GetPersistentRewardId(reward);
            if (!string.IsNullOrEmpty(persistentId))
            {
                AddUnique(powerUpgradeIds, persistentId);
            }

            return true;
        }

        private static int ToPositiveInt(float value)
        {
            return Mathf.Max(1, Mathf.RoundToInt(value));
        }

        private static string GetPersistentRewardId(RewardDefinition reward)
        {
            return !string.IsNullOrEmpty(reward.UnlockId)
                ? reward.UnlockId
                : reward.RewardId;
        }

        private static bool AddUnique(List<string> target, string id)
        {
            string normalizedId = NormalizeId(id);
            if (string.IsNullOrEmpty(normalizedId) || target.Contains(normalizedId))
            {
                return false;
            }

            target.Add(normalizedId);
            return true;
        }

        private static bool ContainsId(List<string> source, string id)
        {
            string normalizedId = NormalizeId(id);
            return !string.IsNullOrEmpty(normalizedId) && source.Contains(normalizedId);
        }

        private static void ReplaceIds(List<string> target, IReadOnlyList<string> source)
        {
            target.Clear();
            if (source == null)
            {
                return;
            }

            for (int i = 0; i < source.Count; i++)
            {
                AddUnique(target, source[i]);
            }
        }

        private void NormalizeCollections()
        {
            keyItemIds ??= new List<string>();
            powerUpgradeIds ??= new List<string>();
            specialRewardIds ??= new List<string>();
            currency = Mathf.Max(0, currency);
        }

        private static string NormalizeId(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
        }
    }
}
