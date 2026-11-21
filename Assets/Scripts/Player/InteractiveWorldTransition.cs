using System.Collections.Generic;
using EchoAfterlight.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EchoAfterlight.Player
{
    internal static class PlayerInteractionInput
    {
        private static int consumedFrame = -1;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private static int developmentResetConsumedFrame = -1;
#endif

        public static bool TryConsumePressedThisFrame()
        {
            bool wasPressed =
                (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
                || (Gamepad.current != null
                    && Gamepad.current.buttonSouth.wasPressedThisFrame);
            if (!wasPressed || consumedFrame == Time.frameCount)
            {
                return false;
            }

            consumedFrame = Time.frameCount;
            return true;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public static bool TryConsumeDevelopmentResetPressedThisFrame()
        {
            bool wasPressed = Keyboard.current != null
                && Keyboard.current.f9Key.wasPressedThisFrame;
            if (!wasPressed || developmentResetConsumedFrame == Time.frameCount)
            {
                return false;
            }

            developmentResetConsumedFrame = Time.frameCount;
            return true;
        }
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeState()
        {
            consumedFrame = -1;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            developmentResetConsumedFrame = -1;
#endif
        }
    }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class InteractiveWorldTransition : MonoBehaviour
    {
        [SerializeField] private string targetScene = string.Empty;
        [SerializeField] private WorldZoneId targetZoneId = WorldZoneId.None;
        [SerializeField] private string targetSpawnId = string.Empty;
        [SerializeField] private Animator animator;
        [SerializeField] private string activationTrigger = "Activate";
        [SerializeField] private bool showInteractionPrompt = true;
        [SerializeField] private GameObject interactionPrompt;

        private readonly HashSet<Collider2D> overlappingPlayerColliders =
            new HashSet<Collider2D>();
        private WorldTransitionManager nearbyTransitionManager;
        private WorldTransitionManager activeTransitionManager;
        private bool isTransitioning;
        private bool eventConsumed;

        private void Reset()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
            animator = GetComponent<Animator>();
        }

        private void Awake()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
            if (animator == null)
            {
                animator = GetComponent<Animator>();
            }

            UpdateInteractionPrompt();
        }

        private void OnEnable()
        {
            UpdateInteractionPrompt();
        }

        private void OnDisable()
        {
            overlappingPlayerColliders.Clear();
            nearbyTransitionManager = null;
            activeTransitionManager = null;
            isTransitioning = false;
            eventConsumed = false;
            UpdateInteractionPrompt();
        }

        private void Update()
        {
            UpdateInteractionPrompt();

            // A successful transition stays latched until the Player leaves this trigger.
            if (isTransitioning && eventConsumed
                && overlappingPlayerColliders.Count == 0
                && (activeTransitionManager == null || !activeTransitionManager.IsTransitioning))
            {
                isTransitioning = false;
                activeTransitionManager = null;
            }

            if (isTransitioning
                || nearbyTransitionManager == null
                || overlappingPlayerColliders.Count == 0
                || nearbyTransitionManager.IsTransitioning
                || IsPlayerInteractionLocked()
                || !PlayerInteractionInput.TryConsumePressedThisFrame())
            {
                return;
            }

            activeTransitionManager = nearbyTransitionManager;
            isTransitioning = true;
            eventConsumed = false;
            UpdateInteractionPrompt();

            if (HasActivationTrigger())
            {
                animator.SetTrigger(activationTrigger);
            }
            else
            {
                // An unanimated prefab remains usable without an Animator Controller.
                ExecuteTransition();
            }
        }

        private bool IsPlayerInteractionLocked()
        {
            PlayerController controller = nearbyTransitionManager != null
                ? nearbyTransitionManager.GetComponent<PlayerController>()
                : null;
            return controller != null && controller.IsExternalControlLocked;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TrackPlayer(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TrackPlayer(other);
        }

        private void TrackPlayer(Collider2D other)
        {
            WorldTransitionManager candidate =
                other.GetComponentInParent<WorldTransitionManager>();
            if (candidate == null
                || (nearbyTransitionManager != null && candidate != nearbyTransitionManager))
            {
                return;
            }

            nearbyTransitionManager = candidate;
            if (overlappingPlayerColliders.Add(other))
            {
                UpdateInteractionPrompt();
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!overlappingPlayerColliders.Remove(other))
            {
                return;
            }

            if (overlappingPlayerColliders.Count == 0)
            {
                nearbyTransitionManager = null;
            }

            UpdateInteractionPrompt();
        }

        // Place this Animation Event on the activation clip's transition frame.
        public void ExecuteTransition()
        {
            if (!isTransitioning || eventConsumed)
            {
                return;
            }

            eventConsumed = true;
            bool accepted = activeTransitionManager != null
                && activeTransitionManager.TryBeginTransition(
                    targetZoneId,
                    targetScene,
                    targetSpawnId,
                    gameObject.scene.name);

            if (accepted)
            {
                return;
            }

            // A rejected request can be retried with another interaction.
            isTransitioning = false;
            activeTransitionManager = null;
            UpdateInteractionPrompt();
        }

        private bool HasActivationTrigger()
        {
            if (animator == null
                || animator.runtimeAnimatorController == null
                || string.IsNullOrWhiteSpace(activationTrigger))
            {
                return false;
            }

            AnimatorControllerParameter[] parameters = animator.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].type == AnimatorControllerParameterType.Trigger
                    && parameters[i].name == activationTrigger)
                {
                    return true;
                }
            }

            return false;
        }

        private void UpdateInteractionPrompt()
        {
            if (interactionPrompt == null || interactionPrompt == gameObject)
            {
                return;
            }

            bool shouldShow = isActiveAndEnabled
                && showInteractionPrompt
                && !isTransitioning
                && nearbyTransitionManager != null
                && overlappingPlayerColliders.Count > 0
                && !nearbyTransitionManager.IsTransitioning;

            if (interactionPrompt.activeSelf != shouldShow)
            {
                interactionPrompt.SetActive(shouldShow);
            }
        }

    }
}
