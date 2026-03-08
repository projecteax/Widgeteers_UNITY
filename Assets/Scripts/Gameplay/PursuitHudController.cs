using UnityEngine;
using UnityEngine.UI;

namespace VanPursuit.Gameplay
{
    public class PursuitHudController : MonoBehaviour
    {
        [SerializeField] private MatchStateController matchState;
        [SerializeField] private Text tangoDistanceText;
        [SerializeField] private Text bravoDistanceText;
        [SerializeField] private Text rangeHintText;
        [SerializeField] private Text timerText;

        private void Update()
        {
            if (matchState == null)
            {
                return;
            }

            if (tangoDistanceText != null)
            {
                tangoDistanceText.text = $"Tango: {Mathf.CeilToInt(matchState.TangoDistanceMeters)}m";
            }

            if (bravoDistanceText != null)
            {
                bravoDistanceText.text = $"Bravo: {Mathf.CeilToInt(matchState.BravoDistanceMeters)}m";
            }

            if (rangeHintText != null)
            {
                bool inRange = matchState.TangoInDeactivateRange || matchState.BravoInDeactivateRange;
                rangeHintText.text = inRange ? "DEACTIVATE RANGE: ON" : "DEACTIVATE RANGE: OFF";
                rangeHintText.color = inRange ? new Color(0.22f, 0.95f, 0.4f) : new Color(1f, 0.78f, 0.22f);
            }

            if (timerText != null)
            {
                float timeLeft = matchState.TimeLeft;
                int minutes = Mathf.FloorToInt(timeLeft / 60f);
                int seconds = Mathf.FloorToInt(timeLeft % 60f);
                timerText.text = $"Time: {minutes:00}:{seconds:00}";
            }
        }
    }
}
