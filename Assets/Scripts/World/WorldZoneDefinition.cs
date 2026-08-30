using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoAfterlight.World
{
    [Serializable]
    public sealed class WorldZoneDefinition
    {
        [SerializeField] private WorldZoneId zoneId;
        [SerializeField] private string sceneName = string.Empty;
        [SerializeField] private string displayName = string.Empty;
        [SerializeField] private List<WorldConnectionDefinition> outgoingConnections =
            new List<WorldConnectionDefinition>();

        public WorldZoneId ZoneId => zoneId;
        public string SceneName => sceneName;
        public string DisplayName => displayName;
        public IReadOnlyList<WorldConnectionDefinition> OutgoingConnections => outgoingConnections;
    }
}
