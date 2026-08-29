using UnityEngine;

namespace EchoAfterlight.Camera
{
    public sealed class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 1.5f, -10f);
        [SerializeField] private float followSharpness = 12f;

        private Vector3 followPosition;
        private float shakeIntensity;
        private float shakeEndsAt;

        private void Awake()
        {
            followPosition = transform.position;
        }

        public void Shake(float intensity, float duration)
        {
            if (intensity <= 0f || duration <= 0f)
            {
                return;
            }

            shakeIntensity = intensity;
            shakeEndsAt = Time.unscaledTime + duration;
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            Vector3 desiredPosition = target.position + offset;
            followPosition = Vector3.Lerp(
                followPosition,
                desiredPosition,
                1f - Mathf.Exp(-followSharpness * Time.deltaTime));

            if (Time.unscaledTime < shakeEndsAt)
            {
                Vector2 shakeOffset = Random.insideUnitCircle * shakeIntensity;
                transform.position = followPosition + new Vector3(shakeOffset.x, shakeOffset.y, 0f);
                return;
            }

            shakeIntensity = 0f;
            shakeEndsAt = 0f;
            transform.position = followPosition;
        }
    }
}
