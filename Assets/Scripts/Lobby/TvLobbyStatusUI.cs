using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace VanPursuit.Lobby
{
    public class TvLobbyStatusUI : MonoBehaviour
    {
        [SerializeField] private Text playersText;
        [SerializeField] private Text readyStateText;

        private void OnEnable()
        {
            if (LobbyCoordinator.Instance != null)
            {
                LobbyCoordinator.Instance.LobbyChanged += Render;
            }

            Render();
        }

        private void OnDisable()
        {
            if (LobbyCoordinator.Instance != null)
            {
                LobbyCoordinator.Instance.LobbyChanged -= Render;
            }
        }

        private void Render()
        {
            if (LobbyCoordinator.Instance == null)
            {
                return;
            }

            var builder = new StringBuilder();
            foreach (var player in LobbyCoordinator.Instance.Players)
            {
                string ai = player.IsAi ? "[AI] " : string.Empty;
                builder.AppendLine($"{ai}{player.DisplayName} - {player.Role} - {(player.IsReady ? "Ready" : "Not Ready")}");
            }

            if (playersText != null)
            {
                playersText.text = builder.ToString();
            }

            if (readyStateText != null)
            {
                readyStateText.text = LobbyCoordinator.Instance.AreHumansReady()
                    ? "All human players ready. Starting..."
                    : "Waiting for players to choose roles and press Ready.";
            }
        }
    }
}
