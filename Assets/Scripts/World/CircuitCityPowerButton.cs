using System.Collections.Generic;
using EchoAfterlight.Core;
using EchoAfterlight.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EchoAfterlight.World
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class CircuitCityPowerButton : MonoBehaviour
    {
        [Header("Visual State")]
        [SerializeField] private Transform visualTransform = null;
        [SerializeField] private SpriteRenderer visualRenderer = null;
        [SerializeField] private GameObject interactionIndicator = null;
        [SerializeField] private Color availableColor = new Color(0.15f, 0.85f, 1f, 1f);
        [SerializeField] private Color activatedColor = new Color(0.18f, 0.22f, 0.25f, 1f);
        [SerializeField, Min(0f)] private float activatedVisualOffset = 0.08f;

        private readonly HashSet<Collider2D> playerColliders = new HashSet<Collider2D>();
        private Vector3 availableVisualPosition;
        private bool isActivated;

        public bool IsActivated => isActivated;
        public bool IsPlayerNearby => playerColliders.Count > 0;

        private void Awake()
        {
            if (visualTransform != null)
            {
                availableVisualPosition = visualTransform.localPosition;
            }

            ApplyPowerState(CircuitCityPowerState.CircuitCityPowerShutdown);
        }

        private void OnEnable()
        {
            CircuitCityPowerState.Changed += ApplyPowerState;
            ApplyPowerState(CircuitCityPowerState.CircuitCityPowerShutdown);
        }

        private void OnDisable()
        {
            CircuitCityPowerState.Changed -= ApplyPowerState;
            playerColliders.Clear();
            UpdateInteractionIndicator();
        }

        private void Update()
        {
            if (IsPlayerNearby && !isActivated && WasInteractPressedThisFrame())
            {
                Activate();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null || other.GetComponentInParent<PlayerHealth>() == null)
            {
                return;
            }

            playerColliders.Add(other);
            UpdateInteractionIndicator();
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other != null && playerColliders.Remove(other))
            {
                UpdateInteractionIndicator();
            }
        }

        [ContextMenu("Debug Activate")]
        public void Activate()
        {
            if (CircuitCityPowerState.CircuitCityPowerShutdown)
            {
                return;
            }

            CircuitCityPowerState.SetCircuitCityPowerShutdown(true);
        }

        private static bool WasInteractPressedThisFrame()
        {
            bool keyboardPressed = Keyboard.current != null
                && Keyboard.current.fKey.wasPressedThisFrame;
            bool gamepadPressed = Gamepad.current != null
                && Gamepad.current.buttonSouth.wasPressedThisFrame;
            return keyboardPressed || gamepadPressed;
        }

        private void ApplyPowerState(bool shutdown)
        {
            isActivated = shutdown;

            if (visualRenderer != null)
            {
                visualRenderer.color = shutdown ? activatedColor : availableColor;
            }

            if (visualTransform != null)
            {
                visualTransform.localPosition = availableVisualPosition
                    + (shutdown ? Vector3.down * activatedVisualOffset : Vector3.zero);
            }

            UpdateInteractionIndicator();
        }

        private void UpdateInteractionIndicator()
        {
            if (interactionIndicator != null)
            {
                interactionIndicator.SetActive(isActiveAndEnabled && IsPlayerNearby && !isActivated);
            }
        }

        private void OnValidate()
        {
            activatedVisualOffset = Mathf.Max(0f, activatedVisualOffset);

            BoxCollider2D detectionArea = GetComponent<BoxCollider2D>();
            if (detectionArea != null)
            {
                detectionArea.isTrigger = true;
            }

            Rigidbody2D body = GetComponent<Rigidbody2D>();
            if (body != null)
            {
                body.bodyType = RigidbodyType2D.Kinematic;
                body.gravityScale = 0f;
                body.constraints = RigidbodyConstraints2D.FreezeRotation;
            }
        }
    }
}
