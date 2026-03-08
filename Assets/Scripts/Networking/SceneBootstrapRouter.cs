using UnityEngine;
using UnityEngine.SceneManagement;

namespace VanPursuit.Networking
{
    public class SceneBootstrapRouter : MonoBehaviour
    {
        [SerializeField] private string tvLobbySceneName = "TVLobby";
        [SerializeField] private string phoneSceneName = "PhoneController";
        [SerializeField] private bool runOnlyInBootstrapScene = true;

        private void Start()
        {
            if (runOnlyInBootstrapScene && SceneManager.GetActiveScene().name != "Bootstrap")
            {
                return;
            }

            if (NetworkBootstrap.Instance == null)
            {
                return;
            }

            var mode = NetworkBootstrap.Instance.EffectiveMode;
            switch (mode)
            {
                case AppMode.TvHost:
                    SceneManager.LoadScene(tvLobbySceneName);
                    break;
                case AppMode.PhoneController:
                    SceneManager.LoadScene(phoneSceneName);
                    break;
                default:
                    SceneManager.LoadScene(tvLobbySceneName);
                    break;
            }
        }
    }
}
