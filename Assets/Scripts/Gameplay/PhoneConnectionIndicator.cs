using UnityEngine;
using UnityEngine.UI;

namespace VanPursuit.Gameplay
{
    /// <summary>
    /// Pokazuje w rogu ekranu, czy telefon jest „podłączony” (wysyła pakiety UDP).
    /// Dodaj do dowolnego obiektu w scenie gameplay – sam znajdzie UdpControllerReceiver.
    /// </summary>
    public class PhoneConnectionIndicator : MonoBehaviour
    {
        [Header("Style")]
        [SerializeField] private int fontSize = 28;
        [SerializeField] private Color colorConnected = new Color(0.2f, 0.95f, 0.35f);
        [SerializeField] private Color colorDisconnected = new Color(0.6f, 0.6f, 0.6f);
        [SerializeField] private Color colorNoReceiver = new Color(0.7f, 0.4f, 0.4f);

        private UdpControllerReceiver _receiver;
        private Text _label;
        private bool _uiCreated;

        private void Start()
        {
            _receiver = FindFirstObjectByType<UdpControllerReceiver>();
            if (_receiver == null)
            {
                CreateLabel("Phone: (no receiver)", colorNoReceiver);
                return;
            }
            CreateLabel("Phone: OFF", colorDisconnected);
        }

        private void CreateLabel(string initialText, Color color)
        {
            if (_uiCreated) return;

            var root = new GameObject("PhoneIndicatorCanvas");
            root.transform.SetParent(transform);

            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            root.AddComponent<CanvasScaler>();
            root.AddComponent<GraphicRaycaster>();

            var panel = new GameObject("Panel");
            panel.transform.SetParent(root.transform, false);
            var img = panel.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0.5f);
            var pr = panel.GetComponent<RectTransform>();
            pr.anchorMin = new Vector2(0f, 0f);
            pr.anchorMax = new Vector2(0f, 0f);
            pr.pivot = new Vector2(0f, 0f);
            pr.anchoredPosition = new Vector2(16f, 16f);
            pr.sizeDelta = new Vector2(220f, 44f);

            var textObj = new GameObject("Text");
            textObj.transform.SetParent(panel.transform, false);
            _label = textObj.AddComponent<Text>();
            _label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _label.fontSize = fontSize;
            _label.color = color;
            _label.text = initialText;
            _label.alignment = TextAnchor.MiddleLeft;
            var tr = textObj.GetComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(12f, 4f);
            tr.offsetMax = new Vector2(-12f, -4f);

            _uiCreated = true;
        }

        private void Update()
        {
            if (_label == null) return;

            if (_receiver == null)
            {
                _receiver = FindFirstObjectByType<UdpControllerReceiver>();
                if (_receiver == null)
                {
                    _label.text = "Phone: (no receiver)";
                    _label.color = colorNoReceiver;
                    return;
                }
            }

            bool connected = _receiver.IsConnected;
            _label.text = connected ? "Phone: ON" : "Phone: OFF";
            _label.color = connected ? colorConnected : colorDisconnected;
        }
    }
}
