using System.Collections;
using EchoAfterlight.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoAfterlight.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerController))]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class WorldTransitionManager : MonoBehaviour
    {
        [SerializeField] private float fadeDuration = 0.2f;
        [SerializeField] private float postTransitionLockTime = 0.12f;
        [SerializeField] private WorldStructure worldStructure;

        private PlayerController playerController;
        private Rigidbody2D body;
        private bool isTransitioning;
        private float fadeAlpha;
        private float nextTransitionAllowedAt;

        public bool IsTransitioning => isTransitioning;

        private void Awake()
        {
            playerController = GetComponent<PlayerController>();
            body = GetComponent<Rigidbody2D>();
        }

        private void OnDisable()
        {
            if (playerController != null)
            {
                playerController.SetExternalControlLocked(false);
            }

            isTransitioning = false;
            fadeAlpha = 0f;
        }

        private void OnGUI()
        {
            if (fadeAlpha <= 0f)
            {
                return;
            }

            Color previousColor = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, fadeAlpha);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = previousColor;
        }

        public bool PlaceAtSpawnId(string spawnId)
        {
            if (!WorldSpawnPoint.TryResolve(spawnId, out Transform spawnPoint))
            {
                return false;
            }

            Scene spawnScene = spawnPoint.gameObject.scene;
            if (spawnScene.IsValid() && spawnScene.isLoaded)
            {
                SceneManager.SetActiveScene(spawnScene);
            }

            body.position = spawnPoint.position;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            Physics2D.SyncTransforms();
            return true;
        }

        public bool TryBeginTransition(string targetScene, string targetSpawnId)
        {
            return TryBeginTransition(WorldZoneId.None, targetScene, targetSpawnId);
        }

        public bool TryBeginTransition(
            WorldZoneId targetZoneId,
            string targetScene,
            string targetSpawnId)
        {
            string sceneName = NormalizeValue(targetScene);
            if (targetZoneId != WorldZoneId.None)
            {
                if (worldStructure == null
                    || !worldStructure.TryResolveScene(targetZoneId, out sceneName))
                {
                    Debug.LogWarning(
                        $"[WorldTransition] Could not resolve target zone '{targetZoneId}'.", this);
                    return false;
                }
            }

            string spawnId = NormalizeValue(targetSpawnId);
            if (isTransitioning
                || Time.unscaledTime < nextTransitionAllowedAt
                || string.IsNullOrEmpty(sceneName)
                || string.IsNullOrEmpty(spawnId))
            {
                return false;
            }

            StartCoroutine(TransitionRoutine(sceneName, spawnId));
            return true;
        }

        private IEnumerator TransitionRoutine(string targetScene, string targetSpawnId)
        {
            isTransitioning = true;
            playerController.SetExternalControlLocked(true);
            Debug.Log($"[WorldTransition] Loading {targetScene}", this);
            yield return FadeTo(1f);

            Scene destinationScene = SceneManager.GetSceneByName(targetScene);
            if (!destinationScene.isLoaded)
            {
                // Connected scenes remain loaded so the scene-owned Player and checkpoint stay authoritative.
                if (!Application.CanStreamedLevelBeLoaded(targetScene))
                {
                    yield return CancelTransition(
                        $"Scene '{targetScene}' is not available in Build Settings.");
                    yield break;
                }

                AsyncOperation loadOperation = SceneManager.LoadSceneAsync(
                    targetScene,
                    LoadSceneMode.Additive);
                if (loadOperation == null)
                {
                    yield return CancelTransition(
                        $"Scene '{targetScene}' could not be loaded.");
                    yield break;
                }

                while (!loadOperation.isDone)
                {
                    yield return null;
                }

                destinationScene = SceneManager.GetSceneByName(targetScene);
            }

            if (!destinationScene.IsValid()
                || !destinationScene.isLoaded
                || !WorldSpawnPoint.TryResolve(targetSpawnId, out Transform spawnPoint))
            {
                yield return CancelTransition(
                    $"Spawn '{targetSpawnId}' was not found in scene '{targetScene}'.");
                yield break;
            }

            SceneManager.SetActiveScene(destinationScene);
            Debug.Log($"[WorldTransition] Spawn resolved: {targetSpawnId}", this);
            body.position = spawnPoint.position;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            Physics2D.SyncTransforms();

            float releaseAt = Time.unscaledTime + Mathf.Max(0f, postTransitionLockTime);
            while (Time.unscaledTime < releaseAt)
            {
                yield return null;
            }

            yield return FadeTo(0f);
            FinishTransition();
        }

        private IEnumerator CancelTransition(string message)
        {
            Debug.LogWarning($"[WorldTransition] {message}");
            yield return FadeTo(0f);
            FinishTransition();
        }

        private IEnumerator FadeTo(float targetAlpha)
        {
            float startAlpha = fadeAlpha;
            float duration = Mathf.Max(0f, fadeDuration);
            if (duration <= 0f)
            {
                fadeAlpha = targetAlpha;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                fadeAlpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / duration);
                yield return null;
            }

            fadeAlpha = targetAlpha;
        }

        private void FinishTransition()
        {
            fadeAlpha = 0f;
            nextTransitionAllowedAt = Time.unscaledTime + Mathf.Max(0f, postTransitionLockTime);
            isTransitioning = false;
            playerController.SetExternalControlLocked(false);
        }

        private static string NormalizeValue(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
        }
    }
}
