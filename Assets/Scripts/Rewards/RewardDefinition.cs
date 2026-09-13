using EchoAfterlight.Player;
using UnityEngine;

namespace EchoAfterlight.Rewards
{
    [CreateAssetMenu(
        fileName = "NewReward",
        menuName = "ECHO Afterlight/Rewards/Reward Definition")]
    public sealed class RewardDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string rewardId = string.Empty;
        [SerializeField] private string displayName = "New Reward";
        [SerializeField, TextArea(2, 5)] private string description = string.Empty;
        [SerializeField] private Sprite icon;

        [Header("Reward")]
        [SerializeField] private RewardType rewardType;
        [SerializeField, Min(0f)] private float amount = 1f;

        [Header("Optional Unlock Reference")]
        [SerializeField] private PlayerAbilityId abilityId;
        [SerializeField] private string unlockId = string.Empty;

        public string RewardId => NormalizeId(rewardId);
        public string DisplayName => string.IsNullOrWhiteSpace(displayName)
            ? name
            : displayName.Trim();
        public string Description => description ?? string.Empty;
        public Sprite Icon => icon;
        public RewardType Type => rewardType;
        public float Amount => Mathf.Max(0f, amount);
        public PlayerAbilityId AbilityId => abilityId;
        public string UnlockId => NormalizeId(unlockId);

        private void OnValidate()
        {
            rewardId = NormalizeId(rewardId);
            displayName = displayName?.Trim() ?? string.Empty;
            unlockId = NormalizeId(unlockId);
            amount = Mathf.Max(0f, amount);
        }

        private static string NormalizeId(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
        }
    }
}
