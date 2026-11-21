using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoAfterlight.Rewards
{
    public static class ChestStateService
    {
        private static readonly HashSet<string> OpenedChestIds =
            new HashSet<string>(StringComparer.Ordinal);
        private static readonly HashSet<string> CollectedChestIds =
            new HashSet<string>(StringComparer.Ordinal);
        private static Action saveRequester;

        public static event Action StateChanged;

        public static bool IsOpened(string chestId)
        {
            string normalizedId = NormalizeId(chestId);
            return !string.IsNullOrEmpty(normalizedId) && OpenedChestIds.Contains(normalizedId);
        }

        public static bool TryMarkOpened(string chestId)
        {
            string normalizedId = NormalizeId(chestId);
            if (string.IsNullOrEmpty(normalizedId) || !OpenedChestIds.Add(normalizedId))
            {
                return false;
            }

            StateChanged?.Invoke();
            saveRequester?.Invoke();
            return true;
        }

        public static bool IsRewardCollected(string chestId)
        {
            string normalizedId = NormalizeId(chestId);
            return !string.IsNullOrEmpty(normalizedId)
                && CollectedChestIds.Contains(normalizedId);
        }

        public static bool TryMarkRewardCollected(string chestId)
        {
            string normalizedId = NormalizeId(chestId);
            if (string.IsNullOrEmpty(normalizedId)
                || !OpenedChestIds.Contains(normalizedId)
                || !CollectedChestIds.Add(normalizedId))
            {
                return false;
            }

            StateChanged?.Invoke();
            saveRequester?.Invoke();
            return true;
        }

        public static List<string> CreateOpenedSnapshot()
        {
            List<string> snapshot = new List<string>(OpenedChestIds);
            snapshot.Sort(StringComparer.Ordinal);
            return snapshot;
        }

        public static List<string> CreateCollectedSnapshot()
        {
            List<string> snapshot = new List<string>(CollectedChestIds);
            snapshot.Sort(StringComparer.Ordinal);
            return snapshot;
        }

        public static void Restore(
            IEnumerable<string> openedChestIds,
            IEnumerable<string> collectedChestIds,
            bool treatOpenedAsCollected)
        {
            OpenedChestIds.Clear();
            CollectedChestIds.Clear();
            if (openedChestIds != null)
            {
                foreach (string chestId in openedChestIds)
                {
                    string normalizedId = NormalizeId(chestId);
                    if (!string.IsNullOrEmpty(normalizedId))
                    {
                        OpenedChestIds.Add(normalizedId);
                    }
                }
            }

            if (treatOpenedAsCollected)
            {
                CollectedChestIds.UnionWith(OpenedChestIds);
            }
            else if (collectedChestIds != null)
            {
                foreach (string chestId in collectedChestIds)
                {
                    string normalizedId = NormalizeId(chestId);
                    if (!string.IsNullOrEmpty(normalizedId)
                        && OpenedChestIds.Contains(normalizedId))
                    {
                        CollectedChestIds.Add(normalizedId);
                    }
                }
            }

            StateChanged?.Invoke();
        }

        public static void SetSaveRequester(Action requester)
        {
            saveRequester = requester;
        }

        public static void ClearSaveRequester(Action requester)
        {
            if (saveRequester == requester)
            {
                saveRequester = null;
            }
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public static bool TryResetDevelopmentChest(string chestId)
        {
            string normalizedId = NormalizeId(chestId);
            if (string.IsNullOrEmpty(normalizedId))
            {
                return false;
            }

            bool changed = OpenedChestIds.Remove(normalizedId);
            changed |= CollectedChestIds.Remove(normalizedId);
            if (!changed)
            {
                return false;
            }

            StateChanged?.Invoke();
            saveRequester?.Invoke();
            return true;
        }
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeState()
        {
            OpenedChestIds.Clear();
            CollectedChestIds.Clear();
            saveRequester = null;
            StateChanged = null;
        }

        private static string NormalizeId(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
        }
    }
}
