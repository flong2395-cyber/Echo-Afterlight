using System.Collections.Generic;
using UnityEngine;

namespace EchoAfterlight.Visuals
{
    public sealed class HitImpactVFX : MonoBehaviour
    {
        public enum ImpactType
        {
            Attack1 = 1,
            Attack2 = 2,
            Attack3 = 3
        }

        private const float PlaybackDuration = 0.25f;
        private const string PoolRootName = "CombatVFX";

        private static readonly Dictionary<ImpactType, Stack<HitImpactVFX>> Pools =
            new Dictionary<ImpactType, Stack<HitImpactVFX>>();
        private static readonly HashSet<ImpactType> MissingPrefabWarnings =
            new HashSet<ImpactType>();
        private static Transform poolRoot;

        [SerializeField] private ImpactType impactType;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator animator;

        private float playbackEndsAt;
        private bool isPlaying;

        public static void Play(
            ImpactType type,
            Vector2 worldPosition,
            float horizontalDirection)
        {
            HitImpactVFX instance = Acquire(type);
            if (instance == null)
            {
                return;
            }

            instance.PlayInternal(worldPosition, horizontalDirection);
        }

        private static HitImpactVFX Acquire(ImpactType type)
        {
            if (!Pools.TryGetValue(type, out Stack<HitImpactVFX> pool))
            {
                pool = new Stack<HitImpactVFX>();
                Pools.Add(type, pool);
            }

            while (pool.Count > 0)
            {
                HitImpactVFX pooledInstance = pool.Pop();
                if (pooledInstance != null)
                {
                    return pooledInstance;
                }
            }

            HitImpactVFX prefab = Resources.Load<HitImpactVFX>(GetResourcePath(type));
            if (prefab != null)
            {
                HitImpactVFX instance = Instantiate(prefab, GetPoolRoot());
                instance.gameObject.SetActive(false);
                return instance;
            }

            if (MissingPrefabWarnings.Add(type))
            {
                Debug.LogError($"Missing hit impact prefab at Resources/{GetResourcePath(type)}.");
            }

            return null;
        }

        private static Transform GetPoolRoot()
        {
            if (poolRoot != null)
            {
                return poolRoot;
            }

            GameObject root = new GameObject(PoolRootName);
            poolRoot = root.transform;
            return poolRoot;
        }

        private static string GetResourcePath(ImpactType type)
        {
            return $"CombatVFX/HitImpact_A{(int)type}";
        }

        private void Awake()
        {
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }

            if (animator == null)
            {
                animator = GetComponent<Animator>();
            }
        }

        private void Update()
        {
            if (isPlaying && Time.time >= playbackEndsAt)
            {
                Release();
            }
        }

        private void PlayInternal(Vector2 worldPosition, float horizontalDirection)
        {
            transform.SetParent(GetPoolRoot(), false);
            transform.SetPositionAndRotation(worldPosition, Quaternion.identity);
            transform.localScale = Vector3.one;

            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = horizontalDirection < 0f;
            }

            gameObject.SetActive(true);
            isPlaying = true;
            playbackEndsAt = Time.time + PlaybackDuration;

            if (animator != null)
            {
                animator.Rebind();
                animator.Update(0f);
                animator.Play($"HitImpact_A{(int)impactType}", 0, 0f);
            }
        }

        private void Release()
        {
            isPlaying = false;
            gameObject.SetActive(false);

            if (!Pools.TryGetValue(impactType, out Stack<HitImpactVFX> pool))
            {
                pool = new Stack<HitImpactVFX>();
                Pools.Add(impactType, pool);
            }

            pool.Push(this);
        }
    }
}
