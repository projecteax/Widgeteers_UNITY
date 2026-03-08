using System;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace VanPursuit.Networking
{
    public enum AppMode
    {
        Auto = 0,
        TvHost = 1,
        PhoneController = 2
    }

    [DisallowMultipleComponent]
    public class NetworkBootstrap : MonoBehaviour
    {
        public static NetworkBootstrap Instance { get; private set; }

        [Header("Mode")]
        [SerializeField] private AppMode mode = AppMode.Auto;
        [SerializeField] private bool autoStartOnAwake = true;

        [Header("Connection")]
        [SerializeField] private string hostAddress = "127.0.0.1";
        [SerializeField] private ushort port = 7777;

        public AppMode EffectiveMode => ResolveMode();
        public ushort Port => port;

        public event Action<bool> ConnectionStateChanged;

        private bool _started;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (autoStartOnAwake)
            {
                StartNetworkByMode();
            }
        }

        public void SetHostAddress(string ipOrHost)
        {
            if (!string.IsNullOrWhiteSpace(ipOrHost))
            {
                hostAddress = ipOrHost.Trim();
            }
        }

        public void SetPort(ushort newPort)
        {
            port = newPort;
        }

        public void StartNetworkByMode()
        {
            if (_started || NetworkManager.Singleton == null)
            {
                return;
            }

            ConfigureTransport(hostAddress, port);

            switch (ResolveMode())
            {
                case AppMode.TvHost:
                    _started = NetworkManager.Singleton.StartHost();
                    break;
                case AppMode.PhoneController:
                    break;
                default:
                    _started = NetworkManager.Singleton.StartHost();
                    break;
            }

            ConnectionStateChanged?.Invoke(_started);
        }

        public bool ConnectPhoneClient()
        {
            if (NetworkManager.Singleton == null)
            {
                return false;
            }

            if (NetworkManager.Singleton.IsClient || NetworkManager.Singleton.IsHost)
            {
                return true;
            }

            ConfigureTransport(hostAddress, port);
            _started = NetworkManager.Singleton.StartClient();
            ConnectionStateChanged?.Invoke(_started);
            return _started;
        }

        public void ShutdownNetwork()
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                NetworkManager.Singleton.Shutdown();
            }

            _started = false;
            ConnectionStateChanged?.Invoke(false);
        }

        private void ConfigureTransport(string ipOrHost, ushort valuePort)
        {
            var manager = NetworkManager.Singleton;
            if (manager == null)
            {
                return;
            }

            var transport = manager.GetComponent<UnityTransport>();
            if (transport == null)
            {
                Debug.LogError("UnityTransport component is required on the NetworkManager object.");
                return;
            }

            transport.SetConnectionData(ipOrHost, valuePort);
        }

        private AppMode ResolveMode()
        {
            if (mode != AppMode.Auto)
            {
                return mode;
            }

            return Application.platform switch
            {
                RuntimePlatform.tvOS => AppMode.TvHost,
                RuntimePlatform.IPhonePlayer => AppMode.PhoneController,
                _ => AppMode.TvHost
            };
        }
    }
}
