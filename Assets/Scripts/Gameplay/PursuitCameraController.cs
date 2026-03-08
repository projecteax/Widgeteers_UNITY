using UnityEngine;

namespace VanPursuit.Gameplay
{
    [DisallowMultipleComponent]
    public class PursuitCameraController : MonoBehaviour
    {
        [SerializeField] private Transform vanTarget;
        [SerializeField] private Transform tangoTarget;
        [SerializeField] private Transform bravoTarget;

        [Header("Framing")]
        [SerializeField] private float baseHeight = 7.5f;
        [SerializeField] private float baseBehindChasers = 15f;
        [SerializeField] private float followSmooth = 7f;
        [SerializeField] private float lateralFollowFactor = 0.25f;
        [SerializeField] private float cameraPitch = 14f;
        [SerializeField] private float fixedFov = 60f;
        [SerializeField] private float fovSmooth = 6f;

        private Camera _camera;

        public void Configure(Transform van, Transform tango, Transform bravo)
        {
            vanTarget = van;
            tangoTarget = tango;
            bravoTarget = bravo;
        }

        private void Awake()
        {
            _camera = GetComponent<Camera>();
        }

        private void LateUpdate()
        {
            if (vanTarget == null || tangoTarget == null || bravoTarget == null)
            {
                return;
            }

            Vector3 chaserMid = (tangoTarget.position + bravoTarget.position) * 0.5f;

            Vector3 desired = new(
                chaserMid.x * lateralFollowFactor,
                baseHeight,
                chaserMid.z - baseBehindChasers
            );

            transform.position = Vector3.Lerp(transform.position, desired, Time.deltaTime * followSmooth);

            // Standard chase camera: fixed pitch, no roll.
            var targetRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * followSmooth);

            if (_camera != null)
            {
                _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, fixedFov, Time.deltaTime * fovSmooth);
            }
        }
    }
}
