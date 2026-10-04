using EchoAfterlight.Player;
using UnityEngine;

namespace EchoAfterlight.Camera
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(150)]
    public sealed class CinematicParallaxLayer : MonoBehaviour
    {
        [Header("State")]
        [SerializeField] private bool enableParallax = true;

        [Header("Runtime References (Optional)")]
        [SerializeField] private UnityEngine.Camera cameraComponent;
        [SerializeField] private Transform playerTransform;

        [Header("Reference Frame")]
        [SerializeField] private bool useCustomCameraReference;
        [SerializeField] private Vector3 customCameraReferencePosition;

        [Header("Influence")]
        [SerializeField, Range(0f, 1f)] private float horizontalInfluence = 0.05f;
        [SerializeField, Range(0f, 1f)] private float verticalInfluence = 0.005f;
        [SerializeField, Min(0f)] private float focusStrength = 3f;

        [Header("Smoothing")]
        [SerializeField, Min(0.01f)] private float positionSmoothTime = 0.28f;
        [SerializeField, Min(0.01f)] private float focusSmoothTime = 0.32f;

        [Header("Limits From Initial Position")]
        [SerializeField, Min(0f)] private float maxHorizontalOffset = 0.8f;
        [SerializeField, Min(0f)] private float maxVerticalOffset = 0.12f;

        [Header("Debug")]
        [SerializeField] private bool debugGizmos;

        private Vector3 initialPosition;
        private Vector3 referenceCameraPosition;
        private Vector2 currentOffset;
        private Vector2 positionVelocity;
        private float smoothedFocusOffset;
        private float focusVelocity;
        private bool hasInitialPosition;
        private bool hasReferenceFrame;

        private void Awake()
        {
            CaptureInitialPosition();
            TryResolveReferences();
        }

        private void OnEnable()
        {
            if (!hasInitialPosition)
            {
                CaptureInitialPosition();
            }

            ResetMotion();
            TryResolveReferences();
        }

        private void LateUpdate()
        {
            if (!enableParallax)
            {
                RestoreInitialPosition();
                ResetMotion();
                return;
            }

            if (!TryResolveReferences())
            {
                return;
            }

            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f)
            {
                return;
            }

            Vector3 cameraDelta = cameraComponent.transform.position - referenceCameraPosition;
            float targetFocusOffset = CalculateNormalizedFocusOffset();
            smoothedFocusOffset = Mathf.SmoothDamp(
                smoothedFocusOffset,
                targetFocusOffset,
                ref focusVelocity,
                focusSmoothTime,
                Mathf.Infinity,
                deltaTime);

            Vector2 targetOffset = new Vector2(
                -cameraDelta.x * horizontalInfluence
                    - smoothedFocusOffset * focusStrength * horizontalInfluence,
                -cameraDelta.y * verticalInfluence);
            targetOffset.x = Mathf.Clamp(
                targetOffset.x,
                -maxHorizontalOffset,
                maxHorizontalOffset);
            targetOffset.y = Mathf.Clamp(
                targetOffset.y,
                -maxVerticalOffset,
                maxVerticalOffset);

            currentOffset = Vector2.SmoothDamp(
                currentOffset,
                targetOffset,
                ref positionVelocity,
                positionSmoothTime,
                Mathf.Infinity,
                deltaTime);
            currentOffset.x = Mathf.Clamp(
                currentOffset.x,
                -maxHorizontalOffset,
                maxHorizontalOffset);
            currentOffset.y = Mathf.Clamp(
                currentOffset.y,
                -maxVerticalOffset,
                maxVerticalOffset);

            transform.position = new Vector3(
                initialPosition.x + currentOffset.x,
                initialPosition.y + currentOffset.y,
                initialPosition.z);
        }

        private void OnDisable()
        {
            RestoreInitialPosition();
            ResetMotion();
        }

        private bool TryResolveReferences()
        {
            if (cameraComponent == null)
            {
                cameraComponent = UnityEngine.Camera.main;
                hasReferenceFrame = false;
            }

            if (playerTransform == null)
            {
                PlayerController player = FindAnyObjectByType<PlayerController>();
                playerTransform = player != null ? player.transform : null;
            }

            if (cameraComponent == null || playerTransform == null)
            {
                return false;
            }

            if (!hasReferenceFrame)
            {
                referenceCameraPosition = useCustomCameraReference
                    ? customCameraReferencePosition
                    : cameraComponent.transform.position;
                hasReferenceFrame = true;
            }

            return true;
        }

        private float CalculateNormalizedFocusOffset()
        {
            if (!cameraComponent.orthographic)
            {
                return 0f;
            }

            float halfWidth = cameraComponent.orthographicSize * cameraComponent.aspect;
            if (halfWidth <= Mathf.Epsilon)
            {
                return 0f;
            }

            float playerOffset = playerTransform.position.x
                - cameraComponent.transform.position.x;
            return Mathf.Clamp(playerOffset / halfWidth, -1f, 1f);
        }

        private void CaptureInitialPosition()
        {
            initialPosition = transform.position;
            hasInitialPosition = true;
        }

        private void RestoreInitialPosition()
        {
            if (hasInitialPosition)
            {
                transform.position = initialPosition;
            }
        }

        private void ResetMotion()
        {
            currentOffset = Vector2.zero;
            positionVelocity = Vector2.zero;
            smoothedFocusOffset = 0f;
            focusVelocity = 0f;
        }

        private void OnValidate()
        {
            horizontalInfluence = Mathf.Clamp01(horizontalInfluence);
            verticalInfluence = Mathf.Clamp01(verticalInfluence);
            focusStrength = Mathf.Max(0f, focusStrength);
            positionSmoothTime = Mathf.Max(0.01f, positionSmoothTime);
            focusSmoothTime = Mathf.Max(0.01f, focusSmoothTime);
            maxHorizontalOffset = Mathf.Max(0f, maxHorizontalOffset);
            maxVerticalOffset = Mathf.Max(0f, maxVerticalOffset);
        }

        private void OnDrawGizmosSelected()
        {
            if (!debugGizmos)
            {
                return;
            }

            Vector3 center = hasInitialPosition ? initialPosition : transform.position;
            Gizmos.color = new Color(0.35f, 0.85f, 1f, 0.8f);
            Gizmos.DrawWireCube(
                center,
                new Vector3(
                    maxHorizontalOffset * 2f,
                    maxVerticalOffset * 2f,
                    0f));
        }
    }
}
