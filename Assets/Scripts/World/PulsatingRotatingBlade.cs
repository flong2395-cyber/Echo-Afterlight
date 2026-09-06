using UnityEngine;

namespace EchoAfterlight.World
{
    [DisallowMultipleComponent]
    public sealed class PulsatingRotatingBlade : MonoBehaviour
    {
        private enum PulseState
        {
            Expanding,
            Contracting
        }

        [SerializeField, Min(0.01f)] private float minRadius = 0.6f;
        [SerializeField, Min(0.01f)] private float maxRadius = 1.8f;
        [SerializeField, Min(0.01f)] private float expandDuration = 1f;
        [SerializeField, Min(0.01f)] private float contractDuration = 1f;

        private Transform rotatingBody;
        private Vector3 baseBodyScale;
        private float baseColliderRadius;
        private float phaseElapsed;
        private PulseState pulseState;

        private void Awake()
        {
            CacheRotatingBody();
        }

        private void OnEnable()
        {
            if (rotatingBody == null)
            {
                CacheRotatingBody();
            }

            pulseState = PulseState.Expanding;
            phaseElapsed = 0f;
            ApplyRadius(minRadius);
        }

        private void Update()
        {
            if (rotatingBody == null)
            {
                return;
            }

            phaseElapsed += Time.deltaTime;
            float duration = CurrentDuration;
            while (phaseElapsed >= duration)
            {
                phaseElapsed -= duration;
                pulseState = pulseState == PulseState.Expanding
                    ? PulseState.Contracting
                    : PulseState.Expanding;
                duration = CurrentDuration;
            }

            float normalizedTime = Mathf.Clamp01(phaseElapsed / duration);
            float smoothTime = Mathf.SmoothStep(0f, 1f, normalizedTime);
            float currentRadius = pulseState == PulseState.Expanding
                ? Mathf.Lerp(minRadius, maxRadius, smoothTime)
                : Mathf.Lerp(maxRadius, minRadius, smoothTime);
            ApplyRadius(currentRadius);
        }

        private float CurrentDuration => pulseState == PulseState.Expanding
            ? expandDuration
            : contractDuration;

        private void CacheRotatingBody()
        {
            RotatingBlade rotatingBlade = GetComponentInChildren<RotatingBlade>(true);
            CircleCollider2D damageTrigger = rotatingBlade != null
                ? rotatingBlade.GetComponent<CircleCollider2D>()
                : null;

            if (damageTrigger == null || damageTrigger.radius <= 0f)
            {
                rotatingBody = null;
                enabled = false;
                return;
            }

            rotatingBody = rotatingBlade.transform;
            baseBodyScale = rotatingBody.localScale;
            baseColliderRadius = damageTrigger.radius;
        }

        private void ApplyRadius(float radius)
        {
            if (rotatingBody == null)
            {
                return;
            }

            float uniformScale = radius / baseColliderRadius;
            rotatingBody.localScale = new Vector3(
                baseBodyScale.x * uniformScale,
                baseBodyScale.y * uniformScale,
                baseBodyScale.z);
        }

        private void OnValidate()
        {
            minRadius = Mathf.Max(0.01f, minRadius);
            maxRadius = Mathf.Max(minRadius, maxRadius);
            expandDuration = Mathf.Max(0.01f, expandDuration);
            contractDuration = Mathf.Max(0.01f, contractDuration);
        }
    }
}
