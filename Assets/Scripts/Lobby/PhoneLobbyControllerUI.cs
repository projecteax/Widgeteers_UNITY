using UnityEngine;
using UnityEngine.UI;
using VanPursuit.Networking;

namespace VanPursuit.Lobby
{
    public class PhoneLobbyControllerUI : MonoBehaviour
    {
        [Header("Connect UI")]
        [SerializeField] private InputField ipInput;
        [SerializeField] private InputField portInput;
        [SerializeField] private Text statusText;

        [Header("Role Buttons")]
        [SerializeField] private Button percyButton;
        [SerializeField] private Button banditAButton;
        [SerializeField] private Button banditBButton;
        [SerializeField] private Button tangoButton;
        [SerializeField] private Button bravoButton;
        [SerializeField] private Button readyButton;

        private void Start()
        {
            BindButtons();
            SetStatus("Enter TV IP and Port.");
        }

        public void Connect()
        {
            if (NetworkBootstrap.Instance == null)
            {
                SetStatus("Network bootstrap not found.");
                return;
            }

            if (ipInput != null)
            {
                NetworkBootstrap.Instance.SetHostAddress(ipInput.text);
            }

            if (portInput != null && ushort.TryParse(portInput.text, out ushort parsedPort))
            {
                NetworkBootstrap.Instance.SetPort(parsedPort);
            }

            bool connected = NetworkBootstrap.Instance.ConnectPhoneClient();
            SetStatus(connected ? "Connecting..." : "Connect failed.");
        }

        public void SetRole(CharacterRole role)
        {
            if (LobbyCoordinator.Instance == null)
            {
                SetStatus("Lobby not available.");
                return;
            }

            LobbyCoordinator.Instance.SetRoleServerRpc(role);
            SetStatus($"Role selected: {role}");
        }

        public void ToggleReady()
        {
            if (LobbyCoordinator.Instance == null)
            {
                SetStatus("Lobby not available.");
                return;
            }

            bool currentReady = GetLocalReadyState();
            LobbyCoordinator.Instance.SetReadyServerRpc(!currentReady);
            SetStatus(!currentReady ? "Ready." : "Not ready.");
        }

        private bool GetLocalReadyState()
        {
            if (LobbyCoordinator.Instance == null || NetworkManagerAccess.LocalClientId == ulong.MaxValue)
            {
                return false;
            }

            foreach (var slot in LobbyCoordinator.Instance.Players)
            {
                if (slot.ClientId == NetworkManagerAccess.LocalClientId)
                {
                    return slot.IsReady;
                }
            }

            return false;
        }

        private void BindButtons()
        {
            if (percyButton != null) percyButton.onClick.AddListener(() => SetRole(CharacterRole.PercyDriver));
            if (banditAButton != null) banditAButton.onClick.AddListener(() => SetRole(CharacterRole.BanditA));
            if (banditBButton != null) banditBButton.onClick.AddListener(() => SetRole(CharacterRole.BanditB));
            if (tangoButton != null) tangoButton.onClick.AddListener(() => SetRole(CharacterRole.Tango));
            if (bravoButton != null) bravoButton.onClick.AddListener(() => SetRole(CharacterRole.Bravo));
            if (readyButton != null) readyButton.onClick.AddListener(ToggleReady);
        }

        private void SetStatus(string text)
        {
            if (statusText != null)
            {
                statusText.text = text;
            }
        }
    }

    internal static class NetworkManagerAccess
    {
        public static ulong LocalClientId
        {
            get
            {
                if (Unity.Netcode.NetworkManager.Singleton == null || !Unity.Netcode.NetworkManager.Singleton.IsListening)
                {
                    return ulong.MaxValue;
                }

                return Unity.Netcode.NetworkManager.Singleton.LocalClientId;
            }
        }
    }
}
