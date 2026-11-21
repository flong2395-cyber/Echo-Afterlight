using UnityEngine;

namespace EchoAfterlight.Player
{
    /// <summary>
    /// Applies a cosmetic local-space offset to the player's visual child while Seraph is active.
    /// Physics, colliders and the player root transform are never modified.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SeraphLevitationVisual : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float verticalAmplitude = 0.06f;
        [SerializeField, Min(0.01f)] private float period = 2f;
        [SerializeField, Min(0f)] private float secondaryIdleLift = 0.035f;
        [SerializeField, Min(0.01f)] private float secondaryIdleBlendTime = 0.18f;

        private EssencePowerAbility essencePower;
        private float appliedOffset;
        private float phaseElapsed;
        private float secondaryLift;
        private float secondaryLiftVelocity;
        private bool secondaryIdleActive;

        public float VerticalAmplitude => verticalAmplitude;
        public float Period => period;
        public float SecondaryIdleLift => secondaryIdleLift;

        private void Awake()
        {
            essencePower = GetComponentInParent<EssencePowerAbility>();
        }

        private void OnEnable()
        {
            phaseElapsed = 0f;
            appliedOffset = 0f;
            secondaryLift = 0f;
            secondaryLiftVelocity = 0f;
        }

        private void LateUpdate()
        {
            // Recover the position supplied by any other visual system before applying this frame's offset.
            Vector3 basePosition = transform.localPosition - Vector3.up * appliedOffset;
            bool active = essencePower != null && essencePower.IsSeraphActive;
            if (!active)
            {
                appliedOffset = 0f;
                phaseElapsed = 0f;
                secondaryLift = 0f;
                secondaryLiftVelocity = 0f;
                transform.localPosition = basePosition;
                return;
            }

            phaseElapsed = Mathf.Repeat(phaseElapsed + Time.deltaTime, period);
            float phase = phaseElapsed / period * Mathf.PI * 2f;
            float hoverOffset = verticalAmplitude * 0.5f * (1f + Mathf.Sin(phase));
            float targetLift = secondaryIdleActive ? secondaryIdleLift : 0f;
            secondaryLift = Mathf.SmoothDamp(
                secondaryLift,
                targetLift,
                ref secondaryLiftVelocity,
                secondaryIdleBlendTime);

            appliedOffset = hoverOffset + secondaryLift;
            transform.localPosition = basePosition + Vector3.up * appliedOffset;
        }

        private void OnDisable()
        {
            RestoreBasePosition();
        }

        public void SetSecondaryIdleActive(bool active)
        {
            secondaryIdleActive = active;
        }

        private void RestoreBasePosition()
        {
            if (!Mathf.Approximately(appliedOffset, 0f))
            {
                transform.localPosition -= Vector3.up * appliedOffset;
            }

            appliedOffset = 0f;
            phaseElapsed = 0f;
            secondaryLift = 0f;
            secondaryLiftVelocity = 0f;
            secondaryIdleActive = false;
        }

        private void OnValidate()
        {
            verticalAmplitude = Mathf.Max(0f, verticalAmplitude);
            period = Mathf.Max(0.01f, period);
            secondaryIdleLift = Mathf.Max(0f, secondaryIdleLift);
            secondaryIdleBlendTime = Mathf.Max(0.01f, secondaryIdleBlendTime);
        }
    }
}
