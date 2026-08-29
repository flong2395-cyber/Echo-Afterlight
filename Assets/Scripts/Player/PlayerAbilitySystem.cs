using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoAfterlight.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerAbilitySystem : MonoBehaviour
    {
        [SerializeField] private List<PlayerAbilityState> abilities = new List<PlayerAbilityState>
        {
            new PlayerAbilityState(PlayerAbilityId.EnergySlash, 1),
            new PlayerAbilityState(PlayerAbilityId.ChargedEnergyBeam, 1),
            new PlayerAbilityState(PlayerAbilityId.ChargedEnergySlash, 1),
            new PlayerAbilityState(PlayerAbilityId.GroundSlam, 0),
            new PlayerAbilityState(PlayerAbilityId.Teleport, 0),
            new PlayerAbilityState(PlayerAbilityId.BladeSpin, 0),
            new PlayerAbilityState(PlayerAbilityId.MagneticPull, 0),
            new PlayerAbilityState(PlayerAbilityId.TimePulse, 0),
            new PlayerAbilityState(PlayerAbilityId.EnergyShield, 0)
        };

        public event Action<PlayerAbilityId, int> AbilityChanged;

        private void Awake()
        {
            NormalizeAbilityStates();
        }

        private void OnValidate()
        {
            NormalizeAbilityStates();
        }

        public bool IsUnlocked(PlayerAbilityId id)
        {
            return GetLevel(id) > 0;
        }

        public int GetLevel(PlayerAbilityId id)
        {
            PlayerAbilityState state = FindState(id);
            return state != null ? state.Level : 0;
        }

        public bool Unlock(PlayerAbilityId id)
        {
            if (IsUnlocked(id))
            {
                return false;
            }

            return SetLevel(id, 1);
        }

        public bool SetLevel(PlayerAbilityId id, int level)
        {
            int clampedLevel = Mathf.Clamp(level, 0, GetMaxLevel(id));
            PlayerAbilityState state = FindState(id);
            if (state == null)
            {
                state = new PlayerAbilityState(id, clampedLevel);
                abilities.Add(state);
                AbilityChanged?.Invoke(id, clampedLevel);
                return true;
            }

            if (state.Level == clampedLevel)
            {
                return false;
            }

            state.SetLevel(clampedLevel);
            AbilityChanged?.Invoke(id, clampedLevel);
            return true;
        }

        public bool Upgrade(PlayerAbilityId id)
        {
            int currentLevel = GetLevel(id);
            if (currentLevel >= GetMaxLevel(id))
            {
                return false;
            }

            return SetLevel(id, currentLevel + 1);
        }

        private PlayerAbilityState FindState(PlayerAbilityId id)
        {
            for (int i = 0; i < abilities.Count; i++)
            {
                PlayerAbilityState state = abilities[i];
                if (state != null && state.Id == id)
                {
                    return state;
                }
            }

            return null;
        }

        private void NormalizeAbilityStates()
        {
            if (abilities == null)
            {
                abilities = new List<PlayerAbilityState>();
            }

            Array ids = Enum.GetValues(typeof(PlayerAbilityId));
            foreach (PlayerAbilityId id in ids)
            {
                PlayerAbilityState state = FindState(id);
                if (state == null)
                {
                    abilities.Add(new PlayerAbilityState(id, 0));
                    continue;
                }

                state.SetLevel(Mathf.Clamp(state.Level, 0, GetMaxLevel(id)));
            }
        }

        private static int GetMaxLevel(PlayerAbilityId id)
        {
            return id == PlayerAbilityId.EnergySlash
                || id == PlayerAbilityId.ChargedEnergyBeam
                || id == PlayerAbilityId.ChargedEnergySlash
                ? 4
                : 1;
        }
    }
}
