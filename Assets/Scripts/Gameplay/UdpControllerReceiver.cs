using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

namespace VanPursuit.Gameplay
{
    /// <summary>
    /// Odbiera komendy sterowania (lewo/prawo/jump) po UDP z aplikacji na telefonie.
    /// Protokół: jedna wiadomość na pakiet, UTF-8. Zob. Docs/UDP_PHONE_PROTOCOL.md
    /// </summary>
    public class UdpControllerReceiver : MonoBehaviour
    {
        [Header("UDP")]
        [Tooltip("Port na którym Unity/tvOS nasłuchuje (telefon wysyła na IP Apple TV + ten port)")]
        [SerializeField] private ushort listenPort = 8888;

        [Header("Timeout")]
        [Tooltip("Po ilu sekundach braku pakietów uznajemy, że telefon się rozłączył (steer → 0)")]
        [SerializeField] private float connectionTimeoutSeconds = 2f;

        /// <summary>Wartość steru z ostatniego pakietu STEER (-1..1). 0 gdy timeout.</summary>
        public float Steer { get; private set; }

        /// <summary>Czy w tej klatce otrzymano JUMP (odczyt raz na klatkę, potem false).</summary>
        public bool JumpTriggered => _jumpTriggered;

        /// <summary>Czy ostatnio otrzymano jakikolwiek pakiet w ciągu connectionTimeoutSeconds.</summary>
        public bool IsConnected => _lastReceivedTime > 0f && (Time.time - _lastReceivedTime) < connectionTimeoutSeconds;

        /// <summary>Port na którym nasłuchujemy (do wyświetlania w UI).</summary>
        public ushort ListenPort => listenPort;

        /// <summary>Czy gniazdo nasłuchuje (po udanym Start).</summary>
        public bool IsListening => _udp != null && _running;

        /// <summary>Liczba odebranych pakietów (do diagnostyki w overlayu).</summary>
        public int PacketsReceivedTotal => _packetsReceivedTotal;

        private UdpClient _udp;
        private Thread _receiveThread;
        private readonly ConcurrentQueue<string> _incoming = new ConcurrentQueue<string>();
        private volatile bool _running;
        private bool _jumpTriggered;
        private float _lastReceivedTime = -1f;
        private int _packetsReceivedTotal;

        private void Start()
        {
            try
            {
                var localEp = new IPEndPoint(IPAddress.Any, listenPort);
                _udp = new UdpClient(localEp);
#if !UNITY_WEBGL && !NETFX_CORE
                if (_udp.Client != null)
                {
                    _udp.Client.ReceiveTimeout = 500;
                }
#endif
                _running = true;
                _receiveThread = new Thread(ReceiveLoop) { IsBackground = true };
                _receiveThread.Start();
                Debug.Log($"[UdpController] Listening on 0.0.0.0:" + listenPort + ". Send STEER,x and JUMP from phone.");
            }
            catch (Exception e)
            {
                _udp = null;
                Debug.LogError($"[UdpController] Failed to bind port {listenPort}: {e.Message}");
            }
        }

        private void OnDestroy()
        {
            _running = false;
            _receiveThread?.Join(1500);
            try
            {
                _udp?.Close();
            }
            catch { /* ignore */ }
        }

        private void ReceiveLoop()
        {
            var endPoint = new IPEndPoint(IPAddress.Any, 0);

            while (_running && _udp != null)
            {
                try
                {
                    byte[] received = _udp.Receive(ref endPoint);
                    if (received != null && received.Length > 0)
                    {
                        Interlocked.Increment(ref _packetsReceivedTotal);
                        string message = Encoding.UTF8.GetString(received).Trim();
                        if (!string.IsNullOrEmpty(message))
                        {
                            _incoming.Enqueue(message);
                        }
                    }
                }
                catch (SocketException)
                {
                    if (!_running) break;
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (Exception e)
                {
                    if (_running)
                    {
                        Debug.LogWarning($"[UdpController] Receive error: {e.Message}");
                    }
                }
            }
        }

        private void Update()
        {
            _jumpTriggered = false;

            while (_incoming.TryDequeue(out string message))
            {
                _lastReceivedTime = Time.time;
                ParseMessage(message);
            }

            if (!IsConnected)
            {
                Steer = 0f;
            }
        }

        private void ParseMessage(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return;

            int comma = message.IndexOf(',');
            string cmd = comma >= 0 ? message.Substring(0, comma).Trim().ToUpperInvariant() : message.Trim().ToUpperInvariant();
            string arg = comma >= 0 ? message.Substring(comma + 1).Trim() : "";

            switch (cmd)
            {
                case "STEER":
                    if (float.TryParse(arg, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float value))
                    {
                        Steer = Mathf.Clamp(value, -1f, 1f);
                    }
                    break;
                case "JUMP":
                    _jumpTriggered = true;
                    break;
                default:
                    break;
            }
        }
    }
}
