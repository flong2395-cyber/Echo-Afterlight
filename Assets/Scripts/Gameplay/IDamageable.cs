using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    public interface IDamageable
    {
        bool TakeDamage(DamageInfo damageInfo);
    }

    public interface IMagneticPullTarget
    {
        bool CanBeMagneticallyPulled { get; }

        bool TryBeginMagneticPull(
            Transform source,
            Collider2D sourceCollider,
            float distance,
            float duration,
            float minimumSeparation);
    }

    public enum TimePulseTargetType
    {
        Enemy,
        Projectile
    }

    public interface ITimePulseTarget
    {
        bool CanBeAffectedByTimePulse { get; }
        TimePulseTargetType TargetType { get; }
        void SetTimePulseScale(float timeScale);
    }

    internal sealed class EnemyLocalClock
    {
        private float localTimeScale = 1f;
        private float localScaledTime;
        private float localUnscaledTime;
        private float lastScaledTime;
        private float lastUnscaledTime;
        private bool initialized;

        public float time => localScaledTime;
        public float unscaledTime => localUnscaledTime;
        public float fixedDeltaTime => UnityEngine.Time.fixedDeltaTime * localTimeScale;
        public float unscaledDeltaTime => UnityEngine.Time.unscaledDeltaTime * localTimeScale;

        public void Initialize()
        {
            localScaledTime = UnityEngine.Time.time;
            localUnscaledTime = UnityEngine.Time.unscaledTime;
            lastScaledTime = localScaledTime;
            lastUnscaledTime = localUnscaledTime;
            initialized = true;
        }

        public void Refresh()
        {
            if (!initialized)
            {
                Initialize();
                return;
            }

            float currentScaledTime = UnityEngine.Time.time;
            float currentUnscaledTime = UnityEngine.Time.unscaledTime;
            localScaledTime += Mathf.Max(0f, currentScaledTime - lastScaledTime) * localTimeScale;
            localUnscaledTime += Mathf.Max(0f, currentUnscaledTime - lastUnscaledTime) * localTimeScale;
            lastScaledTime = currentScaledTime;
            lastUnscaledTime = currentUnscaledTime;
        }

        public void SetTimeScale(float timeScale)
        {
            Refresh();
            float newTimeScale = Mathf.Max(0f, timeScale);
            if (Mathf.Approximately(localTimeScale, newTimeScale))
            {
                return;
            }

            localTimeScale = newTimeScale;
        }
    }
}
