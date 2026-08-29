using EchoAfterlight.Gameplay;
using UnityEngine;

namespace EchoAfterlight.Camera
{
    public sealed class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 1.5f, -10f);
        [SerializeField] private float followSharpness = 12f;
        [SerializeField] private PlayerHealth damageSource;
        [SerializeField] private float damageShakeIntensity = 0.025f;
        [SerializeField] private float damageShakeDuration = 0.05f;

        private Vector3 followPosition;
        private float shakeIntensity;
        private float shakeEndsAt;

        private void Awake()
        {
            followPosition = transform.position;
        }

        private void OnEnable()
        {
            if (damageSource != null)
            {
                damageSource.Damaged += OnPlayerDamaged;
            }
        }

        private void OnDisable()
        {
            if (damageSource != null)
            {
                damageSource.Damaged -= OnPlayerDamaged;
            }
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

        private void OnPlayerDamaged()
        {
            Shake(damageShakeIntensity, damageShakeDuration);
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
