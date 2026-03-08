using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace VanPursuit.Gameplay
{
    /// <summary>
    /// Ustaw poziom antialiasingu (MSAA) z Inspektora lub w runtime.
    /// Dodaj do dowolnego obiektu w scenie (np. GameplaySystems lub osobny "Settings").
    /// </summary>
    public class AntialiasingController : MonoBehaviour
    {
        public enum MsaaLevel
        {
            Off = 1,
            _2x = 2,
            _4x = 4,
            _8x = 8
        }

        [Tooltip("Poziom MSAA: Off (1), 2x, 4x, 8x. Zmiana w Play Mode działa od razu.")]
        [SerializeField] private MsaaLevel msaaLevel = MsaaLevel._4x;

        [Tooltip("Zastosuj ustawienie przy starcie sceny.")]
        [SerializeField] private bool applyOnStart = true;

        private void Start()
        {
            if (applyOnStart)
            {
                Apply();
            }
        }

        private void OnValidate()
        {
            if (Application.isPlaying)
            {
                Apply();
            }
        }

        /// <summary>
        /// Ustaw aktualny poziom MSAA (można wywołać z UI lub kodu).
        /// </summary>
        public void Apply()
        {
            ApplyMsaa((int)msaaLevel);
        }

        /// <summary>
        /// Ustaw poziom MSAA po wartości (1 = off, 2, 4, 8).
        /// </summary>
        public void SetMsaaLevel(int samples)
        {
            samples = Mathf.Clamp(samples, 1, 8);
            if (samples != 2 && samples != 4 && samples != 8)
            {
                samples = 1;
            }

            msaaLevel = samples switch
            {
                2 => MsaaLevel._2x,
                4 => MsaaLevel._4x,
                8 => MsaaLevel._8x,
                _ => MsaaLevel.Off
            };
            ApplyMsaa(samples);
        }

        public void SetMsaaLevelFromEnum(MsaaLevel level)
        {
            msaaLevel = level;
            Apply();
        }

        public MsaaLevel CurrentLevel => msaaLevel;

        private void ApplyMsaa(int sampleCount)
        {
            // QualitySettings – działa wszędzie
            QualitySettings.antiAliasing = sampleCount;

            // URP – ustaw na aktywnym pipeline asset
            RenderPipelineAsset pipeline = GraphicsSettings.currentRenderPipeline;
            if (pipeline != null)
            {
                SetUrpMsaa(pipeline, sampleCount);
            }
        }

        private static void SetUrpMsaa(RenderPipelineAsset asset, int sampleCount)
        {
            if (asset is UniversalRenderPipelineAsset urp)
            {
                urp.msaaSampleCount = sampleCount;
                return;
            }
            var type = asset.GetType();
            var prop = type.GetProperty("msaaSampleCount");
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(asset, sampleCount);
            }
        }
    }
}
