using System;
using System.Collections.Generic;
using EchoAfterlight.World;
using UnityEngine;

namespace EchoAfterlight.Player
{
    public enum SaveStationContext
    {
        Gameplay,
        Prototype
    }

    [CreateAssetMenu(
        fileName = "SaveStationCatalog",
        menuName = "Echo Afterlight/Save Station Catalog")]
    public sealed class SaveStationCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            [SerializeField] private string stationId = string.Empty;
            [SerializeField] private string sceneName = string.Empty;
            [SerializeField] private SaveStationContext context = SaveStationContext.Gameplay;
            [SerializeField] private WorldZoneId zoneId = WorldZoneId.None;

            public string StationId => Normalize(stationId);
            public string SceneName => Normalize(sceneName);
            public SaveStationContext Context => context;
            public WorldZoneId ZoneId => zoneId;
        }

        [SerializeField] private List<Entry> stations = new List<Entry>();

        public bool TryResolve(string stationId, out Entry entry)
        {
            string normalizedId = Normalize(stationId);
            for (int i = 0; i < stations.Count; i++)
            {
                Entry candidate = stations[i];
                if (candidate != null
                    && string.Equals(candidate.StationId, normalizedId, StringComparison.Ordinal)
                    && !string.IsNullOrEmpty(candidate.SceneName))
                {
                    entry = candidate;
                    return true;
                }
            }

            entry = null;
            return false;
        }

        public bool TryResolveScene(string stationId, out string sceneName)
        {
            if (TryResolve(stationId, out Entry entry))
            {
                sceneName = entry.SceneName;
                return true;
            }

            sceneName = string.Empty;
            return false;
        }

        public bool TryResolveContext(string stationId, out SaveStationContext context)
        {
            if (TryResolve(stationId, out Entry entry))
            {
                context = entry.Context;
                return true;
            }

            context = SaveStationContext.Gameplay;
            return false;
        }

        private void OnValidate()
        {
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < stations.Count; i++)
            {
                Entry entry = stations[i];
                if (entry == null
                    || string.IsNullOrEmpty(entry.StationId)
                    || string.IsNullOrEmpty(entry.SceneName)
                    || !ids.Add(entry.StationId))
                {
                    Debug.LogWarning("[SaveStationCatalog] Entries must use unique IDs and scene names.", this);
                    return;
                }
            }
        }

        private static string Normalize(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
        }
    }
}
