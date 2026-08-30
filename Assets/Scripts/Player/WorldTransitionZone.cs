using UnityEngine;
using EchoAfterlight.World;

namespace EchoAfterlight.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class WorldTransitionZone : MonoBehaviour
    {
        [SerializeField] private string targetScene = string.Empty;
        [SerializeField] private WorldZoneId targetZoneId = WorldZoneId.None;
        [SerializeField] private string targetSpawnId = string.Empty;

        private bool hasAttempted;

        private void Reset()
        {
            Collider2D zoneCollider = GetComponent<Collider2D>();
            zoneCollider.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryTrigger(other, true);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryTrigger(other, false);
        }

        private void TryTrigger(Collider2D other, bool logEntry)
        {
            if (hasAttempted)
            {
                return;
            }

            WorldTransitionManager transitionManager =
                other.GetComponentInParent<WorldTransitionManager>();
            if (transitionManager == null)
            {
                return;
            }

            if (logEntry)
            {
                Debug.Log(
                    $"[WorldTransition] Player entered transition to '{targetZoneId}'.", this);
            }

            hasAttempted = true;
            transitionManager.TryBeginTransition(
                targetZoneId,
                targetScene,
                targetSpawnId);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponentInParent<WorldTransitionManager>() != null)
            {
                hasAttempted = false;
            }
        }
    }
}
