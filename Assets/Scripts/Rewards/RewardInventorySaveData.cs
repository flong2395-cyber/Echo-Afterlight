using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoAfterlight.Rewards
{
    [Serializable]
    public sealed class RewardInventorySaveData
    {
        [SerializeField] private int currency;
        [SerializeField] private List<string> keyItemIds = new List<string>();
        [SerializeField] private List<string> powerUpgradeIds = new List<string>();
        [SerializeField] private List<string> specialRewardIds = new List<string>();

        public int Currency => Mathf.Max(0, currency);
        public IReadOnlyList<string> KeyItemIds => keyItemIds ??= new List<string>();
        public IReadOnlyList<string> PowerUpgradeIds => powerUpgradeIds ??= new List<string>();
        public IReadOnlyList<string> SpecialRewardIds => specialRewardIds ??= new List<string>();

        public RewardInventorySaveData(
            int savedCurrency,
            IEnumerable<string> savedKeyItemIds,
            IEnumerable<string> savedPowerUpgradeIds,
            IEnumerable<string> savedSpecialRewardIds)
        {
            currency = Mathf.Max(0, savedCurrency);
            keyItemIds = CopyIds(savedKeyItemIds);
            powerUpgradeIds = CopyIds(savedPowerUpgradeIds);
            specialRewardIds = CopyIds(savedSpecialRewardIds);
        }

        private static List<string> CopyIds(IEnumerable<string> source)
        {
            List<string> copy = new List<string>();
            if (source == null)
            {
                return copy;
            }

            foreach (string id in source)
            {
                string normalizedId = NormalizeId(id);
                if (!string.IsNullOrEmpty(normalizedId) && !copy.Contains(normalizedId))
                {
                    copy.Add(normalizedId);
                }
            }

            return copy;
        }

        private static string NormalizeId(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
        }
    }
}
