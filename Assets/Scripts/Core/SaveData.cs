using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoAfterlight.Core
{
    [Serializable]
    public sealed class SaveData
    {
        [SerializeField] private string currentCheckpointId = string.Empty;
        [SerializeField] private List<string> discoveredStationIds = new List<string>();

        public string CurrentCheckpointId => currentCheckpointId;
        public IReadOnlyList<string> DiscoveredStationIds
        {
            get
            {
                EnsureDiscoveredStationIds();
                return discoveredStationIds;
            }
        }

        public bool SetCurrentCheckpointId(string checkpointId)
        {
            string normalizedId = NormalizeId(checkpointId);
            if (string.IsNullOrEmpty(normalizedId))
            {
                return false;
            }

            currentCheckpointId = normalizedId;
            return true;
        }

        public bool MarkStationDiscovered(string stationId)
        {
            EnsureDiscoveredStationIds();
            string normalizedId = NormalizeId(stationId);
            if (string.IsNullOrEmpty(normalizedId) || IsStationDiscovered(normalizedId))
            {
                return false;
            }

            discoveredStationIds.Add(normalizedId);
            return true;
        }

        public bool IsStationDiscovered(string stationId)
        {
            EnsureDiscoveredStationIds();
            string normalizedId = NormalizeId(stationId);
            for (int i = 0; i < discoveredStationIds.Count; i++)
            {
                if (string.Equals(discoveredStationIds[i], normalizedId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        public SaveData CreateSnapshot()
        {
            SaveData snapshot = new SaveData();
            snapshot.CopyFrom(this);
            return snapshot;
        }

        public void CopyFrom(SaveData source)
        {
            if (source == null || ReferenceEquals(source, this))
            {
                return;
            }

            EnsureDiscoveredStationIds();
            source.EnsureDiscoveredStationIds();
            currentCheckpointId = NormalizeId(source.currentCheckpointId);
            discoveredStationIds.Clear();
            for (int i = 0; i < source.discoveredStationIds.Count; i++)
            {
                MarkStationDiscovered(source.discoveredStationIds[i]);
            }
        }

        private static string NormalizeId(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
        }

        private void EnsureDiscoveredStationIds()
        {
            discoveredStationIds ??= new List<string>();
        }
    }
}
