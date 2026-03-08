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
        [Tooltip("Pojazd sterowany bezpośrednio przez pilota tvOS gdy brak roli z lobby")]
        [SerializeField] private VehicleController tvOsDirectVehicle;

        [Header("Debug")]
        [SerializeField] private bool showDebugOverlay = true;

        private float _lastSteerInput;
        private Text _debugText;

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

            if (localRole == CharacterRole.None && !isTvOs && !isEditor)
            {
                return;
            }

            float steer = ReadSteer();
            bool jumpPressed = ReadJump();
            bool throwPressed = ReadThrow();
            bool gadgetPressed = ReadGadget();

            _lastSteerInput = steer;

            // Na tvOS bez roli z lobby – steruj pojazdem ustawionym bezpośrednio.
            if (localRole == CharacterRole.None && Application.platform == RuntimePlatform.tvOS)
            {
                tvOsDirectVehicle?.SetSteerInput(steer);
                if (jumpPressed) tvOsDirectVehicle?.TryJump();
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

            RefreshDebugOverlay();
        }

        // ── Public API ────────────────────────────────────────────────────────

        public void SetLocalRole(CharacterRole role) => localRole = role;

        public void Configure(
            VehicleController percy,
            VehicleController tango,
            VehicleController bravo,
            BanditThrowController banditThrow,
            GadgetCooldown gadget,
            VehicleController tvOsDirect = null)
        {
            percyVehicle = percy;
            tangoVehicle = tango;
            bravoVehicle = bravo;
            banditThrowController = banditThrow;
            gadgetCooldown = gadget;
            // Jeśli nie ustawiono ręcznie w inspektorze, użyj przekazanego (domyślnie tango).
            if (tvOsDirectVehicle == null)
            {
                tvOsDirectVehicle = tvOsDirect ?? tango;
            }
        }

        // ── Input reading ─────────────────────────────────────────────────────

        private float ReadSteer()
        {
            // Check every connected gamepad (Apple TV remote registers as one).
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

            // Keyboard fallback for editor.
            var kb = Keyboard.current;
            if (kb == null)
            {
                return 0f;
            }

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
            if (_debugText == null)
            {
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine($"=== INPUT DEBUG  t={Time.unscaledTime:0.0} ===");
            sb.AppendLine($"Role: {localRole}   Steer: {_lastSteerInput:0.000}");
            string directName = tvOsDirectVehicle != null ? tvOsDirectVehicle.name : "null";
            sb.AppendLine($"tvOS direct vehicle: {directName}");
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
                sb.AppendLine($"    S={gp.buttonSouth.isPressed} N={gp.buttonNorth.isPressed} " +
                              $"E={gp.buttonEast.isPressed} W={gp.buttonWest.isPressed}");
            }

#if UNITY_TVOS
            sb.AppendLine();
            sb.AppendLine($"AbsoluteDpad={Remote.reportAbsoluteDpadValues}  TouchesEnabled={Remote.touchesEnabled}");
#endif

            _debugText.text = sb.ToString();
        }
    }
}
