using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using VanPursuit.Lobby;
#if UNITY_TVOS
using UnityEngine.tvOS;
#endif

namespace VanPursuit.Gameplay
{
    public class RoleInputRouter : MonoBehaviour
    {
        [SerializeField] private CharacterRole localRole = CharacterRole.None;
        [SerializeField] private VehicleController percyVehicle;
        [SerializeField] private VehicleController tangoVehicle;
        [SerializeField] private VehicleController bravoVehicle;
        [SerializeField] private BanditThrowController banditThrowController;
        [SerializeField] private GadgetCooldown gadgetCooldown;

        [Header("tvOS Direct Control")]
        [Tooltip("Pojazd sterowany bezposrednio przez pilota tvOS gdy brak roli z lobby")]
        [SerializeField] private VehicleController tvOsDirectVehicle;
        [Tooltip("Opcjonalnie: gdy podlaczony, sterowanie z telefonu (UDP) ma pierwszenstwo nad pilotem")]
        [SerializeField] private UdpControllerReceiver udpControllerReceiver;
        [Tooltip("Pojazd sterowany z telefonu (UDP). Przypisz np. Bravo – gdy ustawione, telefon steruje tylko tym pojazdem.")]
        [SerializeField] private VehicleController udpPhoneVehicle;

        [Header("Debug")]
        [SerializeField] private bool showDebugOverlay = true;

        private float _lastSteerInput;
        private Text _debugText;
        private string _cachedLocalIp = "";
        private float _lastIpRefreshTime = -1f;
        private const float IpRefreshInterval = 2f;

        private void Awake()
        {
#if UNITY_TVOS
            Remote.reportAbsoluteDpadValues = true;
            Remote.touchesEnabled = false;
#endif
        }

        private void Start()
        {
            if (showDebugOverlay && (Application.isEditor || Application.platform == RuntimePlatform.tvOS))
            {
                CreateDebugOverlay();
            }
        }

        private void Update()
        {
            bool isTvOs = Application.platform == RuntimePlatform.tvOS;
            bool isEditor = Application.isEditor;

            // UDP dziala na kazdej platformie – sprawdz niezaleznie od roli
            bool useUdp = udpControllerReceiver != null && udpControllerReceiver.IsConnected;

            // Wejscie z pilota / klawiatury
            float steer = ReadSteer();
            bool jumpPressed = ReadJump();
            bool throwPressed = ReadThrow();
            bool gadgetPressed = ReadGadget();
            _lastSteerInput = steer;

            // Sterowanie pilotowe (rola z lobby lub tryb bezposredni tvOS/editor)
            if (localRole == CharacterRole.None)
            {
                if (isTvOs || isEditor)
                {
                    tvOsDirectVehicle?.SetSteerInput(steer);
                    if (jumpPressed) tvOsDirectVehicle?.TryJump();
                }
            }
            else
            {
                switch (localRole)
                {
                    case CharacterRole.PercyDriver:
                        percyVehicle?.SetSteerInput(steer);
                        if (jumpPressed) percyVehicle?.TryJump();
                        break;
                    case CharacterRole.Tango:
                        tangoVehicle?.SetSteerInput(steer);
                        if (jumpPressed) tangoVehicle?.TryJump();
                        if (gadgetPressed) gadgetCooldown?.TryActivateSlowdown();
                        break;
                    case CharacterRole.Bravo:
                        bravoVehicle?.SetSteerInput(steer);
                        if (jumpPressed) bravoVehicle?.TryJump();
                        if (gadgetPressed) gadgetCooldown?.TryActivateSlowdown();
                        break;
                    case CharacterRole.BanditA:
                    case CharacterRole.BanditB:
                        if (throwPressed) banditThrowController?.TryThrow();
                        break;
                }
            }

            // UDP phone vehicle – ZAWSZE NA KONCU, zeby nadpisac sterowanie pilotowe dla telefonu.
            // Nie zalezne od platformy ani roli – jesli pakiety przychodza, telefon steruje.
            if (useUdp && udpPhoneVehicle != null)
            {
                udpPhoneVehicle.SetSteerInput(udpControllerReceiver.Steer);
                if (udpControllerReceiver.JumpTriggered) udpPhoneVehicle.TryJump();
            }

            RefreshDebugOverlay();
        }

        // ── Public API ────────────────────────────────────────────────────────

        public void SetLocalRole(CharacterRole role) => localRole = role;

        public void SetUdpControllerReceiver(UdpControllerReceiver receiver)
        {
            udpControllerReceiver = receiver;
        }

        public void Configure(
            VehicleController percy,
            VehicleController tango,
            VehicleController bravo,
            BanditThrowController banditThrow,
            GadgetCooldown gadget,
            VehicleController tvOsDirect = null,
            VehicleController udpPhone = null)
        {
            percyVehicle = percy;
            tangoVehicle = tango;
            bravoVehicle = bravo;
            banditThrowController = banditThrow;
            gadgetCooldown = gadget;
            if (tvOsDirectVehicle == null)
            {
                tvOsDirectVehicle = tvOsDirect ?? tango;
            }
            if (udpPhoneVehicle == null && udpPhone != null)
            {
                udpPhoneVehicle = udpPhone;
            }
        }

        // ── Input reading ─────────────────────────────────────────────────────

        private float ReadSteer()
        {
            foreach (var gp in Gamepad.all)
            {
                float dpad = gp.dpad.x.ReadValue();
                float stick = gp.leftStick.x.ReadValue();
                float value = Mathf.Abs(dpad) >= Mathf.Abs(stick) ? dpad : stick;
                if (Mathf.Abs(value) > 0.05f)
                {
                    return value;
                }
            }

            var kb = Keyboard.current;
            if (kb == null) return 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) return -1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) return 1f;
            return 0f;
        }

        private bool ReadJump()
        {
            foreach (var gp in Gamepad.all)
            {
                if (gp.dpad.up.wasPressedThisFrame) return true;
            }
            return Keyboard.current != null && Keyboard.current.upArrowKey.wasPressedThisFrame;
        }

        private bool ReadThrow()
        {
            foreach (var gp in Gamepad.all)
            {
                if (gp.buttonNorth.wasPressedThisFrame) return true;
            }
            return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        }

        private bool ReadGadget()
        {
            foreach (var gp in Gamepad.all)
            {
                if (gp.buttonWest.wasPressedThisFrame) return true;
            }
            return Keyboard.current != null && Keyboard.current.leftShiftKey.wasPressedThisFrame;
        }

        // ── Debug overlay ─────────────────────────────────────────────────────

        private void CreateDebugOverlay()
        {
            var root = new GameObject("InputDebugCanvas");
            root.transform.SetParent(transform, false);

            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 9999;
            root.AddComponent<CanvasScaler>();
            root.AddComponent<GraphicRaycaster>();

            var panel = new GameObject("Panel");
            panel.transform.SetParent(root.transform, false);
            var img = panel.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0.78f);
            var pr = panel.GetComponent<RectTransform>();
            pr.anchorMin = new Vector2(0f, 1f);
            pr.anchorMax = new Vector2(0f, 1f);
            pr.pivot = new Vector2(0f, 1f);
            pr.anchoredPosition = new Vector2(20f, -20f);
            pr.sizeDelta = new Vector2(860f, 640f);

            var textObj = new GameObject("Text");
            textObj.transform.SetParent(panel.transform, false);
            _debugText = textObj.AddComponent<Text>();
            _debugText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _debugText.fontSize = 24;
            _debugText.color = Color.white;
            _debugText.alignment = TextAnchor.UpperLeft;
            _debugText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _debugText.verticalOverflow = VerticalWrapMode.Overflow;
            var tr = textObj.GetComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(16f, 16f);
            tr.offsetMax = new Vector2(-16f, -16f);
        }

        private void RefreshDebugOverlay()
        {
            if (_debugText == null) return;

            if (Time.unscaledTime - _lastIpRefreshTime >= IpRefreshInterval)
            {
                _cachedLocalIp = GetLocalIpAddresses();
                _lastIpRefreshTime = Time.unscaledTime;
            }

            var sb = new StringBuilder();
            sb.AppendLine($"=== INPUT DEBUG  t={Time.unscaledTime:0.0} ===");
            sb.AppendLine($"Role: {localRole}   Steer: {_lastSteerInput:0.000}");
            string directName = tvOsDirectVehicle != null ? tvOsDirectVehicle.name : "null";
            sb.AppendLine($"tvOS direct vehicle: {directName}");

            if (udpControllerReceiver == null)
            {
                sb.AppendLine("UDP: BRAK UdpControllerReceiver w scenie!");
                sb.AppendLine($"Lacze z telefonu: {_cachedLocalIp}:8888");
            }
            else
            {
                bool listening = udpControllerReceiver.IsListening;
                int packets = udpControllerReceiver.PacketsReceivedTotal;
                bool udpOn = udpControllerReceiver.IsConnected;
                string vehicleName = udpPhoneVehicle != null ? udpPhoneVehicle.name : "BRAK pojazdu!";
                sb.AppendLine($"UDP: listening={(listening ? "OK" : "NIE")}  pakiety={packets}  phone={(udpOn ? "CONNECTED" : "OFF")}  pojazd={vehicleName}");
                sb.AppendLine($"Lacze z telefonu: {_cachedLocalIp}:{udpControllerReceiver.ListenPort}");
            }
            sb.AppendLine();

            sb.AppendLine($"InputSystem devices ({InputSystem.devices.Count}):");
            foreach (var dev in InputSystem.devices)
            {
                sb.AppendLine($"  [{dev.deviceId}] {dev.displayName} ({dev.GetType().Name})");
            }

            sb.AppendLine();
            sb.AppendLine($"Gamepads ({Gamepad.all.Count}):");
            foreach (var gp in Gamepad.all)
            {
                float dx = gp.dpad.x.ReadValue();
                float dy = gp.dpad.y.ReadValue();
                float sx = gp.leftStick.x.ReadValue();
                float sy = gp.leftStick.y.ReadValue();
                sb.AppendLine($"  {gp.displayName}");
                sb.AppendLine($"    dpad   x={dx:0.00} y={dy:0.00}");
                sb.AppendLine($"    lstick x={sx:0.00} y={sy:0.00}");
                sb.AppendLine($"    S={gp.buttonSouth.isPressed} N={gp.buttonNorth.isPressed} E={gp.buttonEast.isPressed} W={gp.buttonWest.isPressed}");
            }

#if UNITY_TVOS
            sb.AppendLine();
            sb.AppendLine($"AbsoluteDpad={Remote.reportAbsoluteDpadValues}  TouchesEnabled={Remote.touchesEnabled}");
#endif

            _debugText.text = sb.ToString();
        }

        private static string GetLocalIpAddresses()
        {
            try
            {
                var host = Dns.GetHostEntry(Dns.GetHostName());
                foreach (var addr in host.AddressList)
                {
                    if (addr.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(addr))
                    {
                        return addr.ToString();
                    }
                }
            }
            catch { /* ignore */ }

            try
            {
                using (var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, 0))
                {
                    socket.Connect(IPAddress.Parse("8.8.8.8"), 65530);
                    var endPoint = socket.LocalEndPoint as IPEndPoint;
                    if (endPoint != null) return endPoint.Address.ToString();
                }
            }
            catch { /* ignore */ }

            return "?";
        }
    }
}
