using System.Collections.Generic;
using EchoAfterlight.Core;
using EchoAfterlight.Gameplay;
using UnityEngine;

namespace EchoAfterlight.World
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider2D))]
    [DefaultExecutionOrder(-100)]
    public sealed class ToxicWater : MonoBehaviour
    {
        [SerializeField, Min(1)] private int damage = 1;
        [SerializeField, Min(0.01f)] private float damageInterval = 0.75f;

        private readonly List<Collider2D> overlaps = new List<Collider2D>(16);
        private readonly HashSet<PlayerHealth> players = new HashSet<PlayerHealth>();
        private readonly Dictionary<PlayerHealth, float> nextDamage = new Dictionary<PlayerHealth, float>();
        private readonly List<PlayerHealth> departedPlayers = new List<PlayerHealth>();
        private readonly HashSet<IWaterMovementTarget> playerControllers = new HashSet<IWaterMovementTarget>();
        private readonly HashSet<IWaterMovementTarget> currentPlayerControllers = new HashSet<IWaterMovementTarget>();
        private readonly List<IWaterMovementTarget> departedPlayerControllers = new List<IWaterMovementTarget>();
        private readonly HashSet<MovableBlock> blocks = new HashSet<MovableBlock>();
        private readonly HashSet<MovableBlock> currentBlocks = new HashSet<MovableBlock>();
        private BoxCollider2D volume;
        private SpriteRenderer visual;

        public float SurfaceY => Volume.bounds.max.y;
        private BoxCollider2D Volume => volume != null ? volume : volume = GetComponent<BoxCollider2D>();

        private void OnEnable()
        {
            Volume.isTrigger = true;
            SyncVisual();
        }

        private void LateUpdate()
        {
            // Collider size/offset is the source of truth, including changes in the editor.
            SyncVisual();
        }

        private void SyncVisual()
        {
            if (visual == null)
            {
                visual = GetComponentInChildren<SpriteRenderer>();
            }

            if (visual == null || visual.sprite == null || visual.transform == transform)
            {
                return;
            }

            Vector2 spriteSize = visual.sprite.bounds.size;
            visual.transform.localPosition = Volume.offset;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = new Vector3(
                Volume.size.x / Mathf.Max(0.001f, spriteSize.x),
                Volume.size.y / Mathf.Max(0.001f, spriteSize.y), 1f);
        }

        public bool Contains(Collider2D candidate)
        {
            return isActiveAndEnabled && Volume.enabled && candidate != null
                && candidate.enabled && candidate.gameObject.activeInHierarchy
                && Volume.Distance(candidate).isOverlapped;
        }

        private void FixedUpdate()
        {
            if (!Application.IsPlaying(gameObject))
            {
                return;
            }

            players.Clear();
            currentPlayerControllers.Clear();
            currentBlocks.Clear();
            if (Volume.enabled)
            {
                Volume.Overlap(new ContactFilter2D { useTriggers = false }, overlaps);
                foreach (Collider2D contact in overlaps)
                {
                    PlayerHealth player = contact.GetComponentInParent<PlayerHealth>();
                    if (player != null && player.isActiveAndEnabled && !player.IsDead)
                    {
                        players.Add(player);
                    }

                    IWaterMovementTarget controller = FindWaterMovementTarget(contact);
                    if (controller != null)
                    {
                        currentPlayerControllers.Add(controller);
                        controller.EnterWater(this);
                    }

                    MovableBlock block = contact.GetComponentInParent<MovableBlock>();
                    if (block != null && block.isActiveAndEnabled)
                    {
                        currentBlocks.Add(block);
                        block.EnterWater(this);
                    }
                }
            }

            // One clock per player, regardless of the number of colliders touching the water.
            foreach (PlayerHealth player in players)
            {
                if (!nextDamage.TryGetValue(player, out float due) || Time.fixedTime >= due)
                {
                    nextDamage[player] = Time.fixedTime + damageInterval;
                    float direction = player.transform.position.x < Volume.bounds.center.x ? -1f : 1f;
                    player.TakeDamage(damage, Vector2.right * direction);
                }
            }

            departedPlayers.Clear();
            foreach (PlayerHealth player in nextDamage.Keys)
            {
                if (!players.Contains(player))
                {
                    departedPlayers.Add(player);
                }
            }
            foreach (PlayerHealth player in departedPlayers)
            {
                nextDamage.Remove(player);
            }

            departedPlayerControllers.Clear();
            foreach (IWaterMovementTarget controller in playerControllers)
            {
                if (controller != null && !currentPlayerControllers.Contains(controller))
                {
                    departedPlayerControllers.Add(controller);
                }
            }
            foreach (IWaterMovementTarget controller in departedPlayerControllers)
            {
                controller.ExitWater(this);
            }
            playerControllers.Clear();
            playerControllers.UnionWith(currentPlayerControllers);

            foreach (MovableBlock block in blocks)
            {
                if (block != null && !currentBlocks.Contains(block))
                {
                    block.ExitWater(this);
                }
            }
            blocks.Clear();
            blocks.UnionWith(currentBlocks);
        }

        private void OnDisable()
        {
            foreach (MovableBlock block in blocks)
            {
                if (block != null)
                {
                    block.ExitWater(this);
                }
            }
            blocks.Clear();
            currentBlocks.Clear();
            foreach (IWaterMovementTarget controller in playerControllers)
            {
                if (controller != null)
                {
                    controller.ExitWater(this);
                }
            }
            playerControllers.Clear();
            currentPlayerControllers.Clear();
            players.Clear();
            nextDamage.Clear();
        }

        private static IWaterMovementTarget FindWaterMovementTarget(Collider2D contact)
        {
            MonoBehaviour[] components = contact.GetComponentsInParent<MonoBehaviour>();
            foreach (MonoBehaviour component in components)
            {
                if (component is IWaterMovementTarget target)
                {
                    return target;
                }
            }

            return null;
        }

        private void OnValidate()
        {
            damage = Mathf.Max(1, damage);
            damageInterval = Mathf.Max(0.01f, damageInterval);
        }
    }
}
