using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoAfterlight.Core
{
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private string initialSceneLabel = "GameplayPersistent";
        [SerializeField] private string worldStartSceneLabel = "Zone01_ImpactSite";
        [SerializeField] private string worldStartSpawnId = "Zone01_Initial";

        private static GameBootstrap instance;

        public string InitialSceneLabel => initialSceneLabel;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private IEnumerator Start()
        {
            if (!string.IsNullOrWhiteSpace(initialSceneLabel)
                && SceneManager.GetActiveScene().name != initialSceneLabel)
            {
                AsyncOperation loadOperation = SceneManager.LoadSceneAsync(initialSceneLabel);
                while (loadOperation != null && !loadOperation.isDone)
                {
                    yield return null;
                }

                // SaveSystem owns checkpoint restoration and reports its completion explicitly.
                GameObject persistentPlayer = GameObject.FindGameObjectWithTag("Player");
                ICheckpointRestoreStatus restoreStatus = FindRestoreStatus(persistentPlayer);
                while (restoreStatus != null && !restoreStatus.IsInitialLoadComplete)
                {
                    yield return null;
                }

                if (restoreStatus != null && restoreStatus.HasRestoredCheckpoint)
                {
                    yield break;
                }
            }

            if (SceneManager.GetActiveScene().name != initialSceneLabel)
            {
                yield break;
            }

            if (string.IsNullOrWhiteSpace(worldStartSceneLabel)
                || SceneManager.GetActiveScene().name == worldStartSceneLabel
                || !Application.CanStreamedLevelBeLoaded(worldStartSceneLabel))
            {
                yield break;
            }

            Scene worldScene = SceneManager.GetSceneByName(worldStartSceneLabel);
            if (!worldScene.isLoaded)
            {
                AsyncOperation loadWorldOperation = SceneManager.LoadSceneAsync(
                    worldStartSceneLabel,
                    LoadSceneMode.Additive);
                while (loadWorldOperation != null && !loadWorldOperation.isDone)
                {
                    yield return null;
                }

                worldScene = SceneManager.GetSceneByName(worldStartSceneLabel);
            }

            if (!worldScene.IsValid() || !worldScene.isLoaded)
            {
                yield break;
            }

            SceneManager.SetActiveScene(worldScene);
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null && !string.IsNullOrWhiteSpace(worldStartSpawnId))
            {
                player.SendMessage(
                    "PlaceAtSpawnId",
                    worldStartSpawnId,
                    SendMessageOptions.DontRequireReceiver);
            }
        }

        private static ICheckpointRestoreStatus FindRestoreStatus(GameObject player)
        {
            if (player == null)
            {
                return null;
            }

            MonoBehaviour[] components = player.GetComponents<MonoBehaviour>();
            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] is ICheckpointRestoreStatus restoreStatus)
                {
                    return restoreStatus;
                }
            }

            return null;
        }
    }
}
