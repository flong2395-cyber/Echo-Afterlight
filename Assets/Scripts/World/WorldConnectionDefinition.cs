using System;
using UnityEngine;

namespace EchoAfterlight.World
{
    public enum WorldConnectionType
    {
        MainPath,
        Refuge,
        Alternate
    }

    [Serializable]
    public sealed class WorldConnectionDefinition
    {
        [SerializeField] private WorldZoneId targetZoneId;
        [SerializeField] private string targetSpawnId = string.Empty;
        [SerializeField] private WorldConnectionType connectionType;

        public WorldZoneId TargetZoneId => targetZoneId;
        public string TargetSpawnId => targetSpawnId;
        public WorldConnectionType ConnectionType => connectionType;
    }
}
