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

        [Header("Jump")]
        [SerializeField] private float jumpHeight = 2.5f;
        [SerializeField] private float jumpDuration = 0.5f;

        private float _steerInput;
        private float _speedModifier = 1f;
        private float _currentTilt;

        private bool _isJumping;
        private float _jumpTime;
        private float _groundY;

        public float CurrentForwardSpeed => forwardSpeed * _speedModifier;

        public void SetSteerInput(float value)
        {
            _steerInput = Mathf.Clamp(value, -1f, 1f);
        }

        public void SetSpeedModifier(float multiplier)
        {
            _speedModifier = Mathf.Clamp(multiplier, 0.2f, 2.0f);
        }

        public void TryJump()
        {
            if (_isJumping) return;
            _groundY = transform.position.y;
            _isJumping = true;
            _jumpTime = 0f;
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

            if (_isJumping)
            {
                _jumpTime += dt;
                float t = _jumpTime / jumpDuration;
                // Parabola: 0 → szczyt → 0
                float yOffset = jumpHeight * 4f * t * (1f - t);
                Vector3 pos = transform.position;
                pos.y = _groundY + yOffset;
                transform.position = pos;

                if (_jumpTime >= jumpDuration)
                {
                    pos.y = _groundY;
                    transform.position = pos;
                    _isJumping = false;
                }
            }

            float targetTilt = -_steerInput * maxTiltAngle;
            _currentTilt = Mathf.Lerp(_currentTilt, targetTilt, dt * tiltSmooth);
            float pitch = CurrentForwardSpeed * pitchFromSpeed;
            transform.rotation = Quaternion.Euler(pitch, 0f, _currentTilt);
        }
    }
}
