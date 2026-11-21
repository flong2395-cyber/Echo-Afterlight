using UnityEngine;

namespace EchoAfterlight.Visuals
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ParticleSystem), typeof(ParticleSystemRenderer))]
    public sealed class CameraLightSpores : MonoBehaviour
    {
        private const float MinimumRange = 0.001f;
        private const float FadeDuration = 1.25f;

        [Header("System")]
        [SerializeField] private bool sporesEnabled = true;
        [SerializeField, Range(1, 100)] private int particleCount = 32;
        [SerializeField] private UnityEngine.Camera targetCamera;
        [SerializeField] private bool adaptToCameraSize = true;

        [Header("Appearance")]
        [SerializeField, Min(0.001f)] private float minimumSize = 0.025f;
        [SerializeField, Min(0.001f)] private float maximumSize = 0.09f;
        [SerializeField, Range(0f, 1f)] private float minimumOpacity = 0.25f;
        [SerializeField, Range(0f, 1f)] private float maximumOpacity = 0.75f;
        [SerializeField] private Color[] colors =
        {
            new Color(1.15f, 1.04f, 0.9f, 1f),
            new Color(0.88f, 1.04f, 1.15f, 1f),
            new Color(0.48f, 1.04f, 1.18f, 1f),
            new Color(0.82f, 0.68f, 1.12f, 1f)
        };

        [Header("Motion")]
        [SerializeField, Min(0f)] private float minimumSpeed = 0.05f;
        [SerializeField, Min(0f)] private float maximumSpeed = 0.25f;
        [SerializeField, Range(0f, 2f)] private float randomMotionIntensity = 0.65f;
        [SerializeField, Min(0.01f)] private float randomMotionFrequency = 0.12f;
        [SerializeField, Min(0f)] private float screenMargin = 0.8f;

        [Header("Lifetime")]
        [SerializeField, Min(0.1f)] private float minimumLifetime = 8f;
        [SerializeField, Min(0.1f)] private float maximumLifetime = 16f;

        private ParticleSystem particleSystemComponent;
        private ParticleSystem.Particle[] particles;
        private Vector2 fixedHalfExtents;
        private uint nextSeed = 1u;

        public bool SporesEnabled
        {
            get => sporesEnabled;
            set
            {
                sporesEnabled = value;
                ApplyEnabledState();
            }
        }

        private void Awake()
        {
            particleSystemComponent = GetComponent<ParticleSystem>();
            ConfigureParticleSystem();
            ResolveCamera();
        }

        private void OnEnable()
        {
            if (particleSystemComponent == null)
            {
                particleSystemComponent = GetComponent<ParticleSystem>();
            }

            ConfigureParticleSystem();
            ApplyEnabledState();
        }

        private void OnDisable()
        {
            if (particleSystemComponent != null)
            {
                particleSystemComponent.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

        }

        private void OnValidate()
        {
            particleCount = Mathf.Max(1, particleCount);
            maximumSize = Mathf.Max(minimumSize, maximumSize);
            maximumSpeed = Mathf.Max(minimumSpeed, maximumSpeed);
            maximumOpacity = Mathf.Max(minimumOpacity, maximumOpacity);
            maximumLifetime = Mathf.Max(minimumLifetime, maximumLifetime);
            screenMargin = Mathf.Max(0f, screenMargin);
            randomMotionFrequency = Mathf.Max(0.01f, randomMotionFrequency);

            if (Application.isPlaying && particleSystemComponent != null)
            {
                ConfigureParticleSystem();
                ApplyEnabledState();
            }
        }

        private void LateUpdate()
        {
            if (!sporesEnabled)
            {
                return;
            }

            if (!ResolveCamera() || !targetCamera.orthographic)
            {
                return;
            }

            if (!particleSystemComponent.isPlaying)
            {
                particleSystemComponent.Play(false);
            }

            Rect visibleRect = GetVisibleRect();
            EnsurePopulation(visibleRect);
            UpdateParticles(visibleRect);
        }

        private bool ResolveCamera()
        {
            if (targetCamera == null || !targetCamera.isActiveAndEnabled)
            {
                targetCamera = UnityEngine.Camera.main;
            }

            if (targetCamera == null)
            {
                return false;
            }

            if (fixedHalfExtents == Vector2.zero)
            {
                fixedHalfExtents = GetCameraHalfExtents();
            }

            return true;
        }

        private void ConfigureParticleSystem()
        {
            if (particleSystemComponent == null)
            {
                return;
            }

            ParticleSystem.MainModule main = particleSystemComponent.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Local;
            main.maxParticles = Mathf.Max(1, particleCount);
            main.startLifetime = new ParticleSystem.MinMaxCurve(minimumLifetime, maximumLifetime);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(minimumSize, maximumSize);
            main.gravityModifier = 0f;

            ParticleSystem.EmissionModule emission = particleSystemComponent.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = particleSystemComponent.shape;
            shape.enabled = false;
            ParticleSystem.NoiseModule noise = particleSystemComponent.noise;
            noise.enabled = false;
            ParticleSystem.CollisionModule collision = particleSystemComponent.collision;
            collision.enabled = false;
            ParticleSystem.TrailModule trails = particleSystemComponent.trails;
            trails.enabled = false;

            ParticleSystemRenderer particleRenderer = GetComponent<ParticleSystemRenderer>();
            particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            particleRenderer.alignment = ParticleSystemRenderSpace.View;
            particleRenderer.sortingLayerName = "Default";
            particleRenderer.sortingOrder = 5;
            particleRenderer.enableGPUInstancing = true;
        }

        private void ApplyEnabledState()
        {
            if (particleSystemComponent == null)
            {
                return;
            }

            if (!sporesEnabled)
            {
                particleSystemComponent.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                return;
            }

            if (!particleSystemComponent.isPlaying)
            {
                particleSystemComponent.Play(false);
            }
        }

        private Rect GetVisibleRect()
        {
            Vector2 halfExtents = adaptToCameraSize ? GetCameraHalfExtents() : fixedHalfExtents;
            Vector3 cameraPosition = targetCamera.transform.position;
            return new Rect(
                cameraPosition.x - halfExtents.x,
                cameraPosition.y - halfExtents.y,
                halfExtents.x * 2f,
                halfExtents.y * 2f);
        }

        private Vector2 GetCameraHalfExtents()
        {
            float halfHeight = Mathf.Max(MinimumRange, targetCamera.orthographicSize);
            return new Vector2(halfHeight * Mathf.Max(MinimumRange, targetCamera.aspect), halfHeight);
        }

        private void EnsurePopulation(Rect visibleRect)
        {
            int desiredCount = Mathf.Max(1, particleCount);
            if (particles == null || particles.Length != desiredCount)
            {
                particles = new ParticleSystem.Particle[desiredCount];
            }

            ParticleSystem.MainModule main = particleSystemComponent.main;
            if (main.maxParticles != desiredCount)
            {
                main.maxParticles = desiredCount;
            }

            int currentCount = particleSystemComponent.GetParticles(particles);
            currentCount = Mathf.Min(currentCount, desiredCount);
            for (int i = currentCount; i < desiredCount; i++)
            {
                particles[i] = CreateParticle(RandomPoint(visibleRect), true);
            }

            if (currentCount != desiredCount)
            {
                particleSystemComponent.SetParticles(particles, desiredCount);
            }
        }

        private void UpdateParticles(Rect visibleRect)
        {
            int count = particleSystemComponent.GetParticles(particles);
            Rect recycleRect = Expand(visibleRect, screenMargin);
            float time = Time.time * randomMotionFrequency;

            for (int i = 0; i < count; i++)
            {
                ParticleSystem.Particle particle = particles[i];
                if (particle.remainingLifetime <= 0.15f)
                {
                    particle = CreateParticle(RandomPoint(visibleRect), false);
                }
                else if (!recycleRect.Contains(particle.position))
                {
                    particle = CreateParticle(RandomPoint(visibleRect), false);
                }

                float speed = Mathf.Lerp(minimumSpeed, maximumSpeed, Hash01(particle.randomSeed, 11u));
                float noiseX = Mathf.PerlinNoise(
                    Hash01(particle.randomSeed, 23u) * 37f + time,
                    Hash01(particle.randomSeed, 29u) * 37f) - 0.5f;
                float noiseY = Mathf.PerlinNoise(
                    Hash01(particle.randomSeed, 31u) * 41f,
                    Hash01(particle.randomSeed, 37u) * 41f + time) - 0.5f;
                Vector2 organicDirection = new Vector2(noiseX, noiseY).normalized;
                Vector2 currentDirection = particle.velocity.sqrMagnitude > MinimumRange
                    ? ((Vector2)particle.velocity).normalized
                    : organicDirection;
                Vector2 desiredDirection = Vector2.Lerp(
                    currentDirection,
                    organicDirection,
                    randomMotionIntensity).normalized;
                Vector2 desiredVelocity = desiredDirection * speed;
                Vector2 velocity = Vector2.Lerp(
                    particle.velocity,
                    desiredVelocity,
                    1f - Mathf.Exp(-2f * Time.deltaTime));
                float velocityMagnitude = velocity.magnitude;
                if (velocityMagnitude < minimumSpeed)
                {
                    velocity = desiredDirection * minimumSpeed;
                }
                else if (velocityMagnitude > maximumSpeed)
                {
                    velocity = velocity / velocityMagnitude * maximumSpeed;
                }

                particle.velocity = velocity;

                float age = particle.startLifetime - particle.remainingLifetime;
                float fade = Mathf.Min(
                    Mathf.Clamp01(age / FadeDuration),
                    Mathf.Clamp01(particle.remainingLifetime / FadeDuration));
                particle.startColor = GetParticleColor(particle.randomSeed, fade);
                particles[i] = particle;
            }

            particleSystemComponent.SetParticles(particles, count);
        }

        private ParticleSystem.Particle CreateParticle(Vector3 position, bool randomizeAge)
        {
            uint seed = NextSeed();
            float lifetime = Mathf.Lerp(minimumLifetime, maximumLifetime, Hash01(seed, 3u));
            float angle = Hash01(seed, 5u) * Mathf.PI * 2f;
            float speed = Mathf.Lerp(minimumSpeed, maximumSpeed, Hash01(seed, 7u));
            float remainingLifetime = randomizeAge
                ? lifetime * Mathf.Lerp(0.25f, 1f, Hash01(seed, 9u))
                : lifetime;

            return new ParticleSystem.Particle
            {
                position = position,
                velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * speed,
                startLifetime = lifetime,
                remainingLifetime = remainingLifetime,
                startSize = Mathf.Lerp(minimumSize, maximumSize, Hash01(seed, 13u)),
                startColor = GetParticleColor(seed, randomizeAge ? 1f : 0f),
                randomSeed = seed,
                rotation = Hash01(seed, 17u) * 360f
            };
        }

        private Color32 GetParticleColor(uint seed, float fade)
        {
            Color baseColor = colors != null && colors.Length > 0
                ? colors[Mathf.Min(colors.Length - 1, Mathf.FloorToInt(Hash01(seed, 19u) * colors.Length))]
                : Color.white;
            baseColor.a = Mathf.Lerp(minimumOpacity, maximumOpacity, Hash01(seed, 43u)) * fade;
            return baseColor;
        }

        private Vector3 RandomPoint(Rect rect)
        {
            uint seed = NextSeed();
            return new Vector3(
                Mathf.Lerp(rect.xMin, rect.xMax, Hash01(seed, 47u)),
                Mathf.Lerp(rect.yMin, rect.yMax, Hash01(seed, 53u)),
                transform.position.z);
        }

        private uint NextSeed()
        {
            nextSeed = nextSeed * 1664525u + 1013904223u;
            return nextSeed == 0u ? 1u : nextSeed;
        }

        private static Rect Expand(Rect rect, float amount)
        {
            return new Rect(
                rect.xMin - amount,
                rect.yMin - amount,
                rect.width + amount * 2f,
                rect.height + amount * 2f);
        }

        private static float Hash01(uint seed, uint salt)
        {
            uint value = seed ^ (salt * 747796405u + 2891336453u);
            value ^= value >> 16;
            value *= 2246822519u;
            value ^= value >> 13;
            return (value & 0x00ffffffu) / 16777215f;
        }
    }
}
