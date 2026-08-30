using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoAfterlight.Player
{
    [DisallowMultipleComponent]
    public sealed class WorldSpawnPoint : MonoBehaviour
    {
        private static readonly Dictionary<string, WorldSpawnPoint> SpawnPoints =
            new Dictionary<string, WorldSpawnPoint>(StringComparer.Ordinal);

        [SerializeField] private string spawnId = string.Empty;

        public string SpawnId => NormalizeId(spawnId);

        private void OnEnable()
        {
            string normalizedId = SpawnId;
            if (string.IsNullOrEmpty(normalizedId))
            {
                return;
            }

            SpawnPoints[normalizedId] = this;
        }

        private void OnDisable()
        {
            string normalizedId = SpawnId;
            if (!string.IsNullOrEmpty(normalizedId)
                && SpawnPoints.TryGetValue(normalizedId, out WorldSpawnPoint registered)
                && registered == this)
            {
                SpawnPoints.Remove(normalizedId);
            }
        }

        public static bool TryResolve(string spawnId, out Transform spawnPoint)
        {
            string normalizedId = NormalizeId(spawnId);
            if (SpawnPoints.TryGetValue(normalizedId, out WorldSpawnPoint registered)
                && registered != null
                && registered.isActiveAndEnabled)
            {
                spawnPoint = registered.transform;
                return true;
            }

            SpawnPoints.Remove(normalizedId);
            spawnPoint = null;
            return false;
        }

        private static string NormalizeId(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.2f, 1f, 0.95f, 0.9f);
            Gizmos.DrawWireSphere(transform.position, 0.3f);
            Gizmos.DrawLine(transform.position, transform.position + Vector3.up * 0.8f);
        }
#endif
    }
}
