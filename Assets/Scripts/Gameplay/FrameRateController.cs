using UnityEngine;

namespace VanPursuit.Gameplay
{
    /// <summary>
    /// Sets target frame rate (default 60). Add to any GameObject in the first loaded scene (e.g. Gameplay).
    /// On 50Hz (PAL) TVs, VSync would cap at 25/50fps — we keep VSync off so targetFrameRate can reach 60.
    /// </summary>
    public class FrameRateController : MonoBehaviour
    {
        [SerializeField] private int targetFrameRate = 60;
        [Tooltip("0 = no VSync (recommended for 60fps on 50Hz TVs). 1 = sync every vblank (60fps on 60Hz).")]
        [SerializeField] private int vSyncCount = 0;

        private void Awake()
        {
            Application.targetFrameRate = targetFrameRate;
            QualitySettings.vSyncCount = vSyncCount;
        }
    }
}
