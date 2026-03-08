using UnityEngine;
using UnityEngine.UI;

namespace VanPursuit.Gameplay
{
    public class FpsCounterUI : MonoBehaviour
    {
        [SerializeField] private Text fpsText;
        [SerializeField] private float refreshInterval = 0.25f;

        private float _accumulatedDelta;
        private int _frameCount;
        private float _nextRefreshAt;

        private void Update()
        {
            _accumulatedDelta += Time.unscaledDeltaTime;
            _frameCount++;

            if (Time.unscaledTime < _nextRefreshAt || fpsText == null)
            {
                return;
            }

            _nextRefreshAt = Time.unscaledTime + refreshInterval;
            float averageDelta = _frameCount > 0 ? _accumulatedDelta / _frameCount : 0f;
            float fps = averageDelta > 0f ? 1f / averageDelta : 0f;
            fpsText.text = $"FPS: {Mathf.RoundToInt(fps)}";
            _accumulatedDelta = 0f;
            _frameCount = 0;
        }
    }
}
