using UnityEngine;

namespace EchoAfterlight.Camera
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(200)]
    public sealed class FogDrift : MonoBehaviour
    {
        [Header("Drift Speed (Units Per Second)")]
        [SerializeField] private float horizontalSpeed = 0.15f;
        [SerializeField] private float verticalSpeed;

        private Vector2 appliedOffset;
        private Vector3 lastWrittenPosition;
        private ParallaxLayer parallaxLayer;
        private double accumulatedHorizontalOffset;
        private double accumulatedVerticalOffset;
        private bool hasAppliedOffset;

        private void Awake()
        {
            parallaxLayer = GetComponent<ParallaxLayer>();
            lastWrittenPosition = transform.position;
        }

        private void LateUpdate()
        {
            Vector3 basePosition = transform.position;

            if (!IsParallaxDrivingPosition()
                && hasAppliedOffset
                && HasNotMovedSinceLastFrame(basePosition))
            {
                basePosition.x -= appliedOffset.x;
                basePosition.y -= appliedOffset.y;
            }

            double deltaTime = Time.deltaTime;
            accumulatedHorizontalOffset += horizontalSpeed * deltaTime;
            accumulatedVerticalOffset += verticalSpeed * deltaTime;
            Vector2 currentOffset = new Vector2(
                (float)accumulatedHorizontalOffset,
                (float)accumulatedVerticalOffset);

            Vector3 nextPosition = basePosition;
            nextPosition.x += currentOffset.x;
            nextPosition.y += currentOffset.y;
            transform.position = nextPosition;

            appliedOffset = currentOffset;
            lastWrittenPosition = nextPosition;
            hasAppliedOffset = true;
        }

        private bool IsParallaxDrivingPosition()
        {
            return parallaxLayer != null
                && parallaxLayer.isActiveAndEnabled
                && UnityEngine.Camera.main != null;
        }

        private bool HasNotMovedSinceLastFrame(Vector3 currentPosition)
        {
            const float positionTolerance = 0.000001f;
            return Mathf.Abs(currentPosition.x - lastWrittenPosition.x) <= positionTolerance
                && Mathf.Abs(currentPosition.y - lastWrittenPosition.y) <= positionTolerance;
        }
    }
}
