using UnityEngine;

namespace EchoAfterlight.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class WorldTransitionZone : MonoBehaviour
    {
        [SerializeField] private string targetScene = string.Empty;
        [SerializeField] private string targetSpawnId = string.Empty;

        private bool hasTriggered;

        private void Reset()
        {
            Collider2D zoneCollider = GetComponent<Collider2D>();
            zoneCollider.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (hasTriggered)
            {
                return;
            }

            WorldTransitionManager transitionManager =
                other.GetComponentInParent<WorldTransitionManager>();
            if (transitionManager == null)
            {
                return;
            }

            hasTriggered = transitionManager.TryBeginTransition(targetScene, targetSpawnId);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponentInParent<WorldTransitionManager>() != null)
            {
                hasTriggered = false;
            }
        }
    }
}
