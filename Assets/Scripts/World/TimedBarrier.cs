using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EchoAfterlight.World
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class TimedBarrier : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float reactivationDelay = 2f;
        [SerializeField, Min(0.01f)] private float closeRetryInterval = 0.1f;

        private readonly HashSet<PressureSwitch> activeSwitches = new HashSet<PressureSwitch>();
        private BoxCollider2D solidCollider;
        private SpriteRenderer visual;
        private Coroutine closeRoutine;

        private void Awake()
        {
            solidCollider = GetComponent<BoxCollider2D>();
            visual = GetComponentInChildren<SpriteRenderer>(true);
            SetClosed();
        }

        private void OnDisable()
        {
            StopCloseRoutine();
            activeSwitches.Clear();
        }

        public void Press(PressureSwitch source)
        {
            if (source == null)
            {
                return;
            }

            activeSwitches.Add(source);
            SetOpen();
        }

        public void Release(PressureSwitch source)
        {
            if (source == null || !activeSwitches.Remove(source))
            {
                return;
            }

            if (activeSwitches.Count == 0)
            {
                BeginCloseCountdown();
            }
        }

        private void SetOpen()
        {
            StopCloseRoutine();
            if (solidCollider != null)
            {
                solidCollider.enabled = false;
            }

            if (visual != null)
            {
                visual.enabled = false;
            }
        }

        private void BeginCloseCountdown()
        {
            if (solidCollider != null && solidCollider.enabled)
            {
                return;
            }

            StopCloseRoutine();
            closeRoutine = StartCoroutine(CloseWhenClear());
        }

        private IEnumerator CloseWhenClear()
        {
            yield return new WaitForSeconds(reactivationDelay);

            while (activeSwitches.Count == 0 && IsVolumeOccupied())
            {
                yield return new WaitForSeconds(closeRetryInterval);
            }

            closeRoutine = null;
            if (activeSwitches.Count != 0)
            {
                SetOpen();
            }
            else
            {
                SetClosed();
            }
        }

        private void SetClosed()
        {
            StopCloseRoutine();
            if (solidCollider != null)
            {
                solidCollider.enabled = true;
            }

            if (visual != null)
            {
                visual.enabled = true;
            }
        }

        private bool IsVolumeOccupied()
        {
            if (solidCollider == null)
            {
                return false;
            }

            Transform root = solidCollider.transform;
            Vector2 size = Vector2.Scale(
                solidCollider.size,
                new Vector2(Mathf.Abs(root.lossyScale.x), Mathf.Abs(root.lossyScale.y)));
            Vector2 center = root.TransformPoint(solidCollider.offset);
            Collider2D[] overlaps = Physics2D.OverlapBoxAll(center, size, root.eulerAngles.z);

            for (int i = 0; i < overlaps.Length; i++)
            {
                Collider2D candidate = overlaps[i];
                if (candidate == null || candidate.isTrigger || candidate.transform.IsChildOf(transform))
                {
                    continue;
                }

                if (candidate.attachedRigidbody != null)
                {
                    return true;
                }
            }

            return false;
        }

        private void StopCloseRoutine()
        {
            if (closeRoutine != null)
            {
                StopCoroutine(closeRoutine);
                closeRoutine = null;
            }
        }

        private void OnValidate()
        {
            reactivationDelay = Mathf.Max(0f, reactivationDelay);
            closeRetryInterval = Mathf.Max(0.01f, closeRetryInterval);
        }

        [ContextMenu("Debug Open")]
        private void DebugOpen()
        {
            SetOpen();
        }

        [ContextMenu("Debug Close")]
        private void DebugClose()
        {
            activeSwitches.Clear();
            SetClosed();
        }
    }
}
