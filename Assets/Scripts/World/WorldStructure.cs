using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoAfterlight.World
{
    [CreateAssetMenu(fileName = "WorldStructure", menuName = "Echo Afterlight/World Structure")]
    public sealed class WorldStructure : ScriptableObject
    {
        [SerializeField] private List<WorldZoneDefinition> zones =
            new List<WorldZoneDefinition>();

        public IReadOnlyList<WorldZoneDefinition> Zones => zones;

        public bool TryGetZone(WorldZoneId zoneId, out WorldZoneDefinition zone)
        {
            for (int i = 0; i < zones.Count; i++)
            {
                WorldZoneDefinition candidate = zones[i];
                if (candidate != null && candidate.ZoneId == zoneId)
                {
                    zone = candidate;
                    return true;
                }
            }

            zone = null;
            return false;
        }

        public bool TryResolveScene(WorldZoneId zoneId, out string sceneName)
        {
            if (TryGetZone(zoneId, out WorldZoneDefinition zone))
            {
                sceneName = Normalize(zone.SceneName);
                return !string.IsNullOrEmpty(sceneName);
            }

            sceneName = string.Empty;
            return false;
        }

        [ContextMenu("Validate World Structure")]
        public void ValidateInEditor()
        {
            List<string> errors = Validate();
            for (int i = 0; i < errors.Count; i++)
            {
                Debug.LogError($"[WorldStructure] {errors[i]}", this);
            }

            if (errors.Count == 0)
            {
                Debug.Log("[WorldStructure] Validation passed.", this);
            }
        }

        public List<string> Validate()
        {
            List<string> errors = new List<string>();
            HashSet<WorldZoneId> zoneIds = new HashSet<WorldZoneId>();
            HashSet<string> sceneNames = new HashSet<string>(StringComparer.Ordinal);

            for (int i = 0; i < zones.Count; i++)
            {
                WorldZoneDefinition zone = zones[i];
                if (zone == null)
                {
                    errors.Add($"Zone entry {i} is null.");
                    continue;
                }

                if (zone.ZoneId == WorldZoneId.None || !zoneIds.Add(zone.ZoneId))
                {
                    errors.Add($"ZoneId '{zone.ZoneId}' is duplicated or invalid.");
                }

                string sceneName = Normalize(zone.SceneName);
                if (string.IsNullOrEmpty(sceneName))
                {
                    errors.Add($"Zone '{zone.ZoneId}' has an empty SceneName.");
                }
                else if (!sceneNames.Add(sceneName))
                {
                    errors.Add($"SceneName '{sceneName}' is duplicated.");
                }

                HashSet<string> connectionKeys = new HashSet<string>(StringComparer.Ordinal);
                IReadOnlyList<WorldConnectionDefinition> connections = zone.OutgoingConnections;
                for (int connectionIndex = 0; connectionIndex < connections.Count; connectionIndex++)
                {
                    WorldConnectionDefinition connection = connections[connectionIndex];
                    if (connection == null)
                    {
                        errors.Add($"Zone '{zone.ZoneId}' has a null connection.");
                        continue;
                    }

                    if (connection.TargetZoneId == WorldZoneId.None
                        || !ContainsZoneId(connection.TargetZoneId))
                    {
                        errors.Add(
                            $"Zone '{zone.ZoneId}' points to missing zone '{connection.TargetZoneId}'.");
                    }

                    if (string.IsNullOrEmpty(Normalize(connection.TargetSpawnId)))
                    {
                        errors.Add(
                            $"Connection from '{zone.ZoneId}' to '{connection.TargetZoneId}' has an empty SpawnId.");
                    }

                    string connectionKey = string.Concat(
                        connection.TargetZoneId,
                        "|",
                        Normalize(connection.TargetSpawnId),
                        "|",
                        connection.ConnectionType);
                    if (!connectionKeys.Add(connectionKey))
                    {
                        errors.Add(
                            $"Zone '{zone.ZoneId}' contains duplicate connection '{connectionKey}'.");
                    }
                }
            }

            return errors;
        }

        private bool ContainsZoneId(WorldZoneId zoneId)
        {
            for (int i = 0; i < zones.Count; i++)
            {
                if (zones[i] != null && zones[i].ZoneId == zoneId)
                {
                    return true;
                }
            }

            return false;
        }

        private static string Normalize(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
        }
    }
}
