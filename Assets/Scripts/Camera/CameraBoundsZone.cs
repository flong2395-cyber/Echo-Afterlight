using System.Collections.Generic;
using UnityEngine;

namespace EchoAfterlight.Camera
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class CameraBoundsZone : MonoBehaviour
    {
        [SerializeField] private BoxCollider2D boundsCollider;

        private readonly HashSet<Collider2D> playerColliders = new HashSet<Collider2D>();
        private CameraFollow cameraFollow;

        private void Awake()
        {
            if (boundsCollider == null)
            {
                boundsCollider = GetComponent<BoxCollider2D>();
            }
        }

        private void OnDisable()
        {
            playerColliders.Clear();

            if (cameraFollow != null)
            {
                cameraFollow.DeactivateBounds(boundsCollider);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsPlayer(other))
            {
                return;
            }

            playerColliders.Add(other);
            ActivateBounds();
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!IsPlayer(other))
            {
                return;
            }

            playerColliders.Add(other);
            ActivateBounds();
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!playerColliders.Remove(other) || playerColliders.Count > 0)
            {
                return;
            }

            if (cameraFollow != null)
            {
                cameraFollow.DeactivateBounds(boundsCollider);
            }
        }

        private void ActivateBounds()
        {
            if (cameraFollow == null)
            {
                UnityEngine.Camera mainCamera = UnityEngine.Camera.main;
                cameraFollow = mainCamera != null
                    ? mainCamera.GetComponent<CameraFollow>()
                    : null;
            }

            if (cameraFollow != null)
            {
                cameraFollow.ActivateBounds(boundsCollider);
            }
        }

        private static bool IsPlayer(Collider2D other)
        {
            if (other == null)
            {
                return false;
            }

            Transform candidate = other.attachedRigidbody != null
                ? other.attachedRigidbody.transform
                : other.transform.root;
            return candidate.CompareTag("Player");
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (boundsCollider == null)
            {
                boundsCollider = GetComponent<BoxCollider2D>();
            }

            if (boundsCollider != null)
            {
                boundsCollider.isTrigger = true;
            }
        }
#endif
    }
}
