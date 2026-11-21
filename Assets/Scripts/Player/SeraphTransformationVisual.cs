using System.Collections;
using UnityEngine;

namespace EchoAfterlight.Player
{
    /// <summary>
    /// Plays the short white-gold Seraph activation burst without delaying logical activation.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EssencePowerAbility), typeof(PlayerController))]
    public sealed class SeraphTransformationVisual : MonoBehaviour
    {
        [SerializeField, Range(0.25f, 0.35f)] private float effectDuration = 0.3f;
        [SerializeField] private Color whiteColor = new Color(1f, 1f, 0.94f, 0.95f);
        [SerializeField] private Color goldColor = new Color(1f, 0.72f, 0.18f, 0.9f);
        [SerializeField, Min(0.1f)] private float burstRadius = 0.85f;
        [SerializeField] private int sortingOrder = 30;

        private EssencePowerAbility essencePower;
        private PlayerController playerController;
        private ParticleSystem coreParticles;
        private ParticleSystem burstParticles;
        private ParticleSystem glowParticles;
        private Material particleMaterial;
        private Texture2D particleTexture;
        private Coroutine controlLockRoutine;
        private bool ownsControlLock;

        private void Awake()
        {
            essencePower = GetComponent<EssencePowerAbility>();
            playerController = GetComponent<PlayerController>();
            CreateEffectObjects();
        }

        private void OnEnable()
        {
            essencePower.TransformationStarted += HandleTransformationStarted;
        }

        private void OnDisable()
        {
            if (essencePower != null)
            {
                essencePower.TransformationStarted -= HandleTransformationStarted;
            }

            ReleaseControlLock();
        }

        private void OnDestroy()
        {
            if (particleMaterial != null)
            {
                Destroy(particleMaterial);
            }

            if (particleTexture != null)
            {
                Destroy(particleTexture);
            }
        }

        private void HandleTransformationStarted(bool toSeraph, float ignoredDuration)
        {
            if (!toSeraph)
            {
                return;
            }

            PlayBurst(coreParticles);
            PlayBurst(burstParticles);
            PlayBurst(glowParticles);

            if (controlLockRoutine != null)
            {
                StopCoroutine(controlLockRoutine);
                ReleaseControlLock();
            }

            controlLockRoutine = StartCoroutine(BrieflyLockIncompatibleInput());
        }

        private IEnumerator BrieflyLockIncompatibleInput()
        {
            ownsControlLock = !playerController.IsExternalControlLocked;
            if (ownsControlLock)
            {
                playerController.SetExternalControlLocked(true);
            }

            float endsAt = Time.unscaledTime + effectDuration;
            while (Time.unscaledTime < endsAt && isActiveAndEnabled)
            {
                yield return null;
            }

            ReleaseControlLock();
            controlLockRoutine = null;
        }

        private void ReleaseControlLock()
        {
            if (ownsControlLock && playerController != null)
            {
                playerController.SetExternalControlLocked(false);
            }

            ownsControlLock = false;
        }

        private void CreateEffectObjects()
        {
            particleTexture = CreateSoftParticleTexture();
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            particleMaterial = new Material(shader)
            {
                name = "Seraph Transformation Particles (Runtime)",
                mainTexture = particleTexture
            };
            if (particleMaterial.HasProperty("_BaseMap"))
            {
                particleMaterial.SetTexture("_BaseMap", particleTexture);
            }

            coreParticles = CreateEmitter("Seraph Burst Core", 12, 0.2f, 0.65f, 0.15f, whiteColor, 0.05f);
            burstParticles = CreateEmitter("Seraph Burst Rays", 26, 0.32f, 0.22f, 3.2f, goldColor, burstRadius * 0.25f);
            glowParticles = CreateEmitter("Seraph Burst Glow", 18, 0.3f, 0.38f, 1.25f, whiteColor, burstRadius * 0.55f);
        }

        private ParticleSystem CreateEmitter(
            string objectName,
            short count,
            float lifetime,
            float size,
            float speed,
            Color color,
            float radius)
        {
            GameObject effectObject = new GameObject(objectName);
            effectObject.transform.SetParent(transform, false);

            ParticleSystem particles = effectObject.AddComponent<ParticleSystem>();
            // A newly-added ParticleSystem starts immediately with Unity's defaults.
            // Stop and clear it before changing duration, which Unity does not permit
            // while the system is active.
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = effectDuration;
            main.startLifetime = lifetime;
            main.startSpeed = speed;
            main.startSize = size;
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = count;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;

            ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particles.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(goldColor, 1f) },
                new[] { new GradientAlphaKey(color.a, 0f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = gradient;

            ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = particles.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.35f, 1f, 1.8f));

            ParticleSystemRenderer particleRenderer = particles.GetComponent<ParticleSystemRenderer>();
            particleRenderer.material = particleMaterial;
            particleRenderer.sortingOrder = sortingOrder;
            return particles;
        }

        private static void PlayBurst(ParticleSystem particles)
        {
            if (particles == null)
            {
                return;
            }

            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particles.Play(true);
        }

        private static Texture2D CreateSoftParticleTexture()
        {
            const int size = 32;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Seraph Soft Particle (Runtime)",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Color[] pixels = new Color[size * size];
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float radius = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), center) / radius;
                    float alpha = Mathf.Clamp01(1f - distance);
                    alpha *= alpha;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void OnValidate()
        {
            effectDuration = Mathf.Clamp(effectDuration, 0.25f, 0.35f);
            burstRadius = Mathf.Max(0.1f, burstRadius);
        }
    }
}
