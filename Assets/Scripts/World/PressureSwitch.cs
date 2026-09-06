using System.Collections.Generic;
using EchoAfterlight.Gameplay;
using UnityEngine;

namespace EchoAfterlight.World
{
    [DisallowMultipleComponent]
    public sealed class PressureSwitch : MonoBehaviour
    {
        [SerializeField] private List<TimedBarrier> targets = new List<TimedBarrier>();
        [SerializeField] private float pressedVisualOffset = 0.05f;

        private readonly Dictionary<Component, HashSet<Collider2D>> activatorColliders =
            new Dictionary<Component, HashSet<Collider2D>>();

        private Transform visual;
        private Vector3 releasedVisualPosition;
        private bool isPressed;

        public bool IsPressed => isPressed;

        private void Awake()
        {
            visual = transform.Find("Visual");
            if (visual != null)
            {
                releasedVisualPosition = visual.localPosition;
            }

            ApplyVisual(false);
        }

        private void OnDisable()
        {
            activatorColliders.Clear();
            SetPressed(false);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            Component activator = FindActivator(other);
            if (activator == null)
            {
                return;
            }

            if (!activatorColliders.TryGetValue(activator, out HashSet<Collider2D> colliders))
            {
                colliders = new HashSet<Collider2D>();
                activatorColliders.Add(activator, colliders);
            }

            if (colliders.Add(other) && activatorColliders.Count == 1)
            {
                SetPressed(true);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            Component activator = FindActivator(other);
            if (activator == null
                || !activatorColliders.TryGetValue(activator, out HashSet<Collider2D> colliders))
            {
                return;
            }

            colliders.Remove(other);
            if (colliders.Count != 0)
            {
                return;
            }

            activatorColliders.Remove(activator);
            if (activatorColliders.Count == 0)
            {
                SetPressed(false);
            }
        }

        private static Component FindActivator(Collider2D other)
        {
            if (other == null)
            {
                return null;
            }

            PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
            if (player != null)
            {
                return player;
            }

            return other.GetComponentInParent<MovableBlock>();
        }

        private void SetPressed(bool pressed)
        {
            if (isPressed == pressed)
            {
                return;
            }

            isPressed = pressed;
            if (pressed)
            {
                PressTargets();
            }
            else
            {
                ReleaseTargets();
            }

            ApplyVisual(pressed);
        }

        private void PressTargets()
        {
            for (int i = 0; i < targets.Count; i++)
            {
                targets[i]?.Press(this);
            }
        }

        private void ReleaseTargets()
        {
            for (int i = 0; i < targets.Count; i++)
            {
                targets[i]?.Release(this);
            }
        }

        private void OnValidate()
        {
            pressedVisualOffset = Mathf.Max(0f, pressedVisualOffset);

            HashSet<TimedBarrier> uniqueTargets = new HashSet<TimedBarrier>();
            for (int i = targets.Count - 1; i >= 0; i--)
            {
                TimedBarrier target = targets[i];
                if (target != null && !uniqueTargets.Add(target))
                {
                    targets.RemoveAt(i);
                }
            }
        }

        private void ApplyVisual(bool pressed)
        {
            if (visual != null)
            {
                visual.localPosition = releasedVisualPosition
                    + (pressed ? Vector3.down * pressedVisualOffset : Vector3.zero);
            }
        }

        [ContextMenu("Debug Press")]
        private void DebugPress()
        {
            SetPressed(true);
        }

        [ContextMenu("Debug Release")]
        private void DebugRelease()
        {
            SetPressed(false);
        }
    }
}
