using UnityEngine;

namespace EchoAfterlight.Camera
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    public sealed class ParallaxLayer : MonoBehaviour
    {
        [Header("Camera")]
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private bool useFixedCameraReference;
        [SerializeField] private Vector3 fixedCameraReferencePosition;

        [Header("Parallax")]
        [SerializeField, Range(0f, 1f)] private float horizontalParallax = 0.03f;
        [SerializeField, Range(0f, 1f)] private float verticalParallax = 0.02f;

        private Vector3 initialLayerPosition;
        private Vector3 initialCameraPosition;
        private Transform referenceCameraTransform;
        private bool hasCameraReference;

        private void Awake()
        {
            initialLayerPosition = transform.position;
            TryResolveCamera();
        }

        private void LateUpdate()
        {
            if (!TryResolveCamera())
            {
                return;
            }

            Vector3 cameraDelta = cameraTransform.position - initialCameraPosition;
            Vector3 nextPosition = transform.position;
            nextPosition.x = initialLayerPosition.x + cameraDelta.x * horizontalParallax;
            nextPosition.y = initialLayerPosition.y + cameraDelta.y * verticalParallax;
            transform.position = nextPosition;
        }

        private bool TryResolveCamera()
        {
            if (cameraTransform == null)
            {
                if (hasCameraReference)
                {
                    RebaseAtCurrentPosition();
                }

                UnityEngine.Camera mainCamera = UnityEngine.Camera.main;
                if (mainCamera == null)
                {
                    return false;
                }

                cameraTransform = mainCamera.transform;
            }

            if (!hasCameraReference || referenceCameraTransform != cameraTransform)
            {
                if (hasCameraReference)
                {
                    initialLayerPosition = transform.position;
                }

                initialCameraPosition = useFixedCameraReference
                    ? fixedCameraReferencePosition
                    : cameraTransform.position;
                referenceCameraTransform = cameraTransform;
                hasCameraReference = true;
            }

            return true;
        }

        private void RebaseAtCurrentPosition()
        {
            initialLayerPosition = transform.position;
            initialCameraPosition = Vector3.zero;
            referenceCameraTransform = null;
            hasCameraReference = false;
        }

        private void OnValidate()
        {
            horizontalParallax = Mathf.Clamp01(horizontalParallax);
            verticalParallax = Mathf.Clamp01(verticalParallax);
        }
    }
}
