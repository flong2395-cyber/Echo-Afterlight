using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoAfterlight.Core
{
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private string initialSceneLabel = "Prototype";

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

        private void Start()
        {
            if (!string.IsNullOrWhiteSpace(initialSceneLabel)
                && SceneManager.GetActiveScene().name != initialSceneLabel)
            {
                SceneManager.LoadScene(initialSceneLabel);
            }
        }
    }
}
