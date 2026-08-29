using System;
using UnityEngine;

namespace EchoAfterlight.Player
{
    [Serializable]
    public sealed class PlayerAbilityState
    {
        [SerializeField] private PlayerAbilityId id;
        [SerializeField, Min(0)] private int level;

        public PlayerAbilityId Id => id;
        public int Level => level;

        public PlayerAbilityState(PlayerAbilityId id, int level)
        {
            this.id = id;
            this.level = level;
        }

        internal void SetLevel(int value)
        {
            level = value;
        }
    }
}
