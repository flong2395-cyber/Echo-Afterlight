using UnityEngine;

namespace EchoAfterlight.Rewards
{
    public static class RewardDeliverySystem
    {
        public static bool TryGrant(GameObject recipient, RewardDefinition reward)
        {
            if (recipient == null || reward == null)
            {
                return false;
            }

            PlayerRewardInventory inventory = recipient.GetComponent<PlayerRewardInventory>();
            if (inventory == null)
            {
                inventory = recipient.AddComponent<PlayerRewardInventory>();
            }

            return inventory.TryGrant(reward);
        }
    }
}
