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
        private bool hasLoggedRejection;

        private void Reset()
        {
            Collider2D zoneCollider = GetComponent<Collider2D>();
            zoneCollider.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryTrigger(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryTrigger(other);
        }

        private void TryTrigger(Collider2D other)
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

            bool accepted = transitionManager.TryBeginTransition(
                targetZoneId,
                targetScene,
                targetSpawnId,
                gameObject.scene.name);
            if (!accepted)
            {
                if (!hasLoggedRejection)
                {
                    Debug.Log(
                        $"[WorldTransition] Request to '{targetZoneId}' was temporarily rejected.",
                        this);
                    hasLoggedRejection = true;
                }

                return;
            }

            hasAttempted = true;
            hasLoggedRejection = false;
            Debug.Log($"[WorldTransition] Request accepted for '{targetZoneId}'.", this);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponentInParent<WorldTransitionManager>() != null)
            {
                hasAttempted = false;
                hasLoggedRejection = false;
            }
        }
    }
}
