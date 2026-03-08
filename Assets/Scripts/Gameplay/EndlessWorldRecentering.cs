using UnityEngine;

namespace VanPursuit.Gameplay
{
    public class EndlessWorldRecentering : MonoBehaviour
    {
        [SerializeField] private Transform anchorTarget;
        [SerializeField] private Transform[] rootsToShift;
        [SerializeField] private float recenterThresholdZ = 180f;
        [SerializeField] private float recenterStepZ = 120f;

        private void LateUpdate()
        {
            if (anchorTarget == null || rootsToShift == null || rootsToShift.Length == 0)
            {
                return;
            }

            if (anchorTarget.position.z < recenterThresholdZ)
            {
                return;
            }

            Vector3 shift = new(0f, 0f, recenterStepZ);
            for (int i = 0; i < rootsToShift.Length; i++)
            {
                if (rootsToShift[i] != null)
                {
                    rootsToShift[i].position -= shift;
                }
            }
        }

        public void Configure(Transform target, Transform[] shiftRoots)
        {
            anchorTarget = target;
            rootsToShift = shiftRoots;
        }
    }
}
