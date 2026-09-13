using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoAfterlight.Rewards
{
    public static class ChestStateService
    {
        private static readonly HashSet<string> OpenedChestIds =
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

        public static List<string> CreateSnapshot()
        {
            List<string> snapshot = new List<string>(OpenedChestIds);
            snapshot.Sort(StringComparer.Ordinal);
            return snapshot;
        }

        public static void Restore(IEnumerable<string> openedChestIds)
        {
            OpenedChestIds.Clear();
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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeState()
        {
            OpenedChestIds.Clear();
            saveRequester = null;
            StateChanged = null;
        }

        private static string NormalizeId(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
        }
    }
}
