using EchoAfterlight.Gameplay;
using UnityEngine;

namespace EchoAfterlight.Camera
{
    public sealed class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float horizontalOffset;
        [SerializeField] private float verticalOffset = 1f;
        [SerializeField] private float cameraDepth = -10f;
        [SerializeField] private float followSharpness = 12f;
        [SerializeField] private PlayerHealth damageSource;
        [SerializeField] private float damageShakeIntensity = 0.025f;
        [SerializeField] private float damageShakeDuration = 0.05f;

        private Vector3 followPosition;
        private float shakeIntensity;
        private float shakeEndsAt;
        private UnityEngine.Camera cameraComponent;
        private BoxCollider2D cameraBounds;

        private void Awake()
        {
            cameraComponent = GetComponent<UnityEngine.Camera>();
            followPosition = target != null
                ? ClampToCameraBounds(GetDesiredPosition())
                : transform.position;
            transform.position = followPosition;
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

        public void ActivateBounds(BoxCollider2D bounds)
        {
            if (bounds == null)
            {
                return;
            }

            cameraBounds = bounds;
            followPosition = ClampToCameraBounds(followPosition);
        }

        public void DeactivateBounds(BoxCollider2D bounds)
        {
            if (cameraBounds == bounds)
            {
                cameraBounds = null;
            }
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

            Vector3 desiredPosition = GetDesiredPosition();
            followPosition = Vector3.Lerp(
                followPosition,
                desiredPosition,
                1f - Mathf.Exp(-followSharpness * Time.deltaTime));
            followPosition = ClampToCameraBounds(followPosition);

            Vector3 cameraPosition = followPosition;

            if (Time.unscaledTime < shakeEndsAt)
            {
                Vector2 shakeOffset = Random.insideUnitCircle * shakeIntensity;
                cameraPosition += new Vector3(shakeOffset.x, shakeOffset.y, 0f);
            }
            else
            {
                shakeIntensity = 0f;
                shakeEndsAt = 0f;
            }

            transform.position = ClampToCameraBounds(cameraPosition);
        }

        private Vector3 GetDesiredPosition()
        {
            return target.position
                + new Vector3(horizontalOffset, verticalOffset, cameraDepth);
        }

        private Vector3 ClampToCameraBounds(Vector3 position)
        {
            if (cameraBounds == null
                || !cameraBounds.isActiveAndEnabled
                || cameraComponent == null
                || !cameraComponent.orthographic)
            {
                return position;
            }

            Bounds bounds = cameraBounds.bounds;
            float halfHeight = cameraComponent.orthographicSize;
            float halfWidth = halfHeight * cameraComponent.aspect;

            position.x = ClampAxis(
                position.x,
                bounds.min.x,
                bounds.max.x,
                halfWidth);
            position.y = ClampAxis(
                position.y,
                bounds.min.y,
                bounds.max.y,
                halfHeight);
            return position;
        }

        private static float ClampAxis(
            float value,
            float boundsMinimum,
            float boundsMaximum,
            float cameraHalfSize)
        {
            if (boundsMaximum - boundsMinimum <= cameraHalfSize * 2f)
            {
                return (boundsMinimum + boundsMaximum) * 0.5f;
            }

            return Mathf.Clamp(
                value,
                boundsMinimum + cameraHalfSize,
                boundsMaximum - cameraHalfSize);
        }
    }
}
