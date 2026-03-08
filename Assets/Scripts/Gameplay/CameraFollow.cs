using UnityEngine;

namespace VanPursuit.Gameplay
{
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new(0f, 6f, -12f);
        [SerializeField] private float followSmooth = 7f;
        [SerializeField] private bool lookAtTarget = true;
        [SerializeField] private Vector3 lookAtOffset = new(0f, 1.5f, 0f);

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            Vector3 desiredPosition = target.position + offset;
            transform.position = Vector3.Lerp(transform.position, desiredPosition, Time.deltaTime * followSmooth);

            if (lookAtTarget)
            {
                transform.LookAt(target.position + lookAtOffset);
            }
        }
    }
}
