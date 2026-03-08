using UnityEngine;

namespace VanPursuit.Gameplay
{
    public class VehicleController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float forwardSpeed = 18f;
        [SerializeField] private float steerSpeed = 7f;
        [SerializeField] private float maxLateralOffset = 6f;
        [SerializeField] private bool autoMoveForward = true;

        [Header("Feel")]
        [SerializeField] private float maxTiltAngle = 15f;
        [SerializeField] private float tiltSmooth = 8f;
        [SerializeField] private float pitchFromSpeed = 0.2f;

        private float _steerInput;
        private float _speedModifier = 1f;
        private float _currentTilt;

        public float CurrentForwardSpeed => forwardSpeed * _speedModifier;

        public void SetSteerInput(float value)
        {
            _steerInput = Mathf.Clamp(value, -1f, 1f);
        }

        public void SetSpeedModifier(float multiplier)
        {
            _speedModifier = Mathf.Clamp(multiplier, 0.2f, 2.0f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (autoMoveForward)
            {
                // Keep runner motion on flat world Z so visual tilt does not push vehicles underground.
                transform.position += Vector3.forward * (CurrentForwardSpeed * dt);
            }

            if (Mathf.Abs(_steerInput) > 0.001f)
            {
                Vector3 position = transform.position;
                position.x += _steerInput * steerSpeed * dt;
                position.x = Mathf.Clamp(position.x, -maxLateralOffset, maxLateralOffset);
                transform.position = position;
            }

            float targetTilt = -_steerInput * maxTiltAngle;
            _currentTilt = Mathf.Lerp(_currentTilt, targetTilt, dt * tiltSmooth);
            float pitch = CurrentForwardSpeed * pitchFromSpeed;
            transform.rotation = Quaternion.Euler(pitch, 0f, _currentTilt);
        }
    }
}
