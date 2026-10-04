using System.Collections;
using System.Collections.Generic;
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
        private Transform currentSpawnPoint;
        private readonly HashSet<WorldZoneId> unresolvedZoneWarnings =
            new HashSet<WorldZoneId>();

        public bool IsTransitioning => isTransitioning;
        public Transform CurrentSpawnPoint => currentSpawnPoint;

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
            currentSpawnPoint = spawnPoint;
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
            return TryBeginTransition(
                targetZoneId,
                targetScene,
                targetSpawnId,
                string.Empty);
        }

        public bool TryBeginTransition(
            WorldZoneId targetZoneId,
            string targetScene,
            string targetSpawnId,
            string sourceSceneName)
        {
            string sceneName = NormalizeValue(targetScene);
            if (targetZoneId != WorldZoneId.None)
            {
                if (worldStructure == null
                    || !worldStructure.TryResolveScene(targetZoneId, out sceneName))
                {
                    if (unresolvedZoneWarnings.Add(targetZoneId))
                    {
                        Debug.LogWarning(
                            $"[WorldTransition] Could not resolve target zone '{targetZoneId}'.",
                            this);
                    }
                    return false;
                }

                unresolvedZoneWarnings.Remove(targetZoneId);
            }

            string spawnId = NormalizeValue(targetSpawnId);
            if (isTransitioning
                || Time.unscaledTime < nextTransitionAllowedAt
                || string.IsNullOrEmpty(sceneName)
                || string.IsNullOrEmpty(spawnId))
            {
                return false;
            }

            Scene sourceScene = ResolveCurrentWorldScene(
                sceneName,
                NormalizeValue(sourceSceneName));
            StartCoroutine(TransitionRoutine(sourceScene, sceneName, spawnId));
            return true;
        }

        public Scene ResolveCurrentWorldScene(
            string destinationSceneName,
            string preferredSourceSceneName = "")
        {
            string preferredName = NormalizeValue(preferredSourceSceneName);
            if (!string.IsNullOrEmpty(preferredName))
            {
                Scene preferredScene = SceneManager.GetSceneByName(preferredName);
                if (IsLoadedWorldScene(preferredScene))
                {
                    return preferredScene;
                }
            }

            Scene activeScene = SceneManager.GetActiveScene();
            if (IsLoadedWorldScene(activeScene))
            {
                return activeScene;
            }

            string destinationName = NormalizeValue(destinationSceneName);
            Scene destinationFallback = default;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene loadedScene = SceneManager.GetSceneAt(i);
                if (!IsLoadedWorldScene(loadedScene))
                {
                    continue;
                }

                if (!string.Equals(
                        loadedScene.name,
                        destinationName,
                        System.StringComparison.Ordinal))
                {
                    return loadedScene;
                }

                destinationFallback = loadedScene;
            }

            return destinationFallback;
        }

        public IEnumerator UnloadOtherWorldScenes(Scene destinationScene)
        {
            if (!IsLoadedWorldScene(destinationScene))
            {
                yield break;
            }

            List<Scene> scenesToUnload = new List<Scene>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene loadedScene = SceneManager.GetSceneAt(i);
                if (loadedScene.handle != destinationScene.handle
                    && IsLoadedWorldScene(loadedScene))
                {
                    scenesToUnload.Add(loadedScene);
                }
            }

            for (int i = 0; i < scenesToUnload.Count; i++)
            {
                yield return UnloadWorldScene(scenesToUnload[i], destinationScene);
            }
        }

        public IEnumerator UnloadWorldScene(Scene sceneToUnload, Scene sceneToKeep)
        {
            if (!IsLoadedWorldScene(sceneToUnload)
                || (sceneToKeep.IsValid() && sceneToUnload.handle == sceneToKeep.handle))
            {
                yield break;
            }

            Debug.Log($"[WorldTransition] Unloading {sceneToUnload.name}", this);
            AsyncOperation unloadOperation = SceneManager.UnloadSceneAsync(sceneToUnload);
            if (unloadOperation == null)
            {
                Debug.LogWarning(
                    $"[WorldTransition] Scene '{sceneToUnload.name}' could not be unloaded.",
                    this);
                yield break;
            }

            while (!unloadOperation.isDone)
            {
                yield return null;
            }
        }

        private IEnumerator TransitionRoutine(
            Scene sourceScene,
            string targetScene,
            string targetSpawnId)
        {
            isTransitioning = true;
            playerController.SetExternalControlLocked(true);
            Debug.Log($"[WorldTransition] Loading {targetScene}", this);
            yield return FadeTo(1f);

            Scene destinationScene = SceneManager.GetSceneByName(targetScene);
            bool loadedForThisTransition = !destinationScene.isLoaded;
            if (!destinationScene.isLoaded)
            {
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

            Transform spawnPoint = null;
            if (destinationScene.IsValid() && destinationScene.isLoaded)
            {
                float resolveDeadline = Time.unscaledTime + 2f;
                while (!TryResolveSpawnInScene(
                           targetSpawnId,
                           destinationScene,
                           out spawnPoint)
                       && Time.unscaledTime < resolveDeadline)
                {
                    yield return null;
                }
            }

            if (!destinationScene.IsValid()
                || !destinationScene.isLoaded
                || spawnPoint == null)
            {
                if (sourceScene.IsValid() && sourceScene.isLoaded)
                {
                    SceneManager.SetActiveScene(sourceScene);
                }

                if (loadedForThisTransition
                    && destinationScene.IsValid()
                    && destinationScene.isLoaded)
                {
                    yield return UnloadWorldScene(destinationScene, sourceScene);
                }

                yield return CancelTransition(
                    $"Spawn '{targetSpawnId}' was not found in scene '{targetScene}'.");
                yield break;
            }

            body.position = spawnPoint.position;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            Physics2D.SyncTransforms();
            currentSpawnPoint = spawnPoint;
            SceneManager.SetActiveScene(destinationScene);
            Debug.Log($"[WorldTransition] Spawn resolved: {targetSpawnId}", this);

            yield return UnloadOtherWorldScenes(destinationScene);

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

        private bool IsLoadedWorldScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || worldStructure == null)
            {
                return false;
            }

            IReadOnlyList<WorldZoneDefinition> zones = worldStructure.Zones;
            for (int i = 0; i < zones.Count; i++)
            {
                WorldZoneDefinition zone = zones[i];
                if (zone != null
                    && string.Equals(
                        NormalizeValue(zone.SceneName),
                        scene.name,
                        System.StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool TryResolveSpawnInScene(
            string spawnId,
            Scene destinationScene,
            out Transform spawnPoint)
        {
            if (WorldSpawnPoint.TryResolve(spawnId, out spawnPoint)
                && spawnPoint.gameObject.scene.handle == destinationScene.handle)
            {
                return true;
            }

            spawnPoint = null;
            return false;
        }

        private static string NormalizeValue(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
        }
    }
}
