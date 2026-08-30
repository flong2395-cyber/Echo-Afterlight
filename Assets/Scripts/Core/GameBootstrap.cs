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
    }
}
