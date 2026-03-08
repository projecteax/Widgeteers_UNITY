using UnityEngine;

namespace VanPursuit.Gameplay
{
    public class GadgetCooldown : MonoBehaviour
    {
        [SerializeField] private float cooldownSeconds = 6f;
        [SerializeField] private float slowDurationSeconds = 2.5f;
        [SerializeField, Range(0.2f, 1f)] private float slowMultiplier = 0.65f;
        [SerializeField] private MatchStateController matchStateController;

        private float _nextReadyTime;

        public float NormalizedCooldownLeft
        {
            get
            {
                if (Time.time >= _nextReadyTime)
                {
                    return 0f;
                }

                return Mathf.Clamp01((_nextReadyTime - Time.time) / cooldownSeconds);
            }
        }

        public bool TryActivateSlowdown()
        {
            if (Time.time < _nextReadyTime || matchStateController == null)
            {
                return false;
            }

            _nextReadyTime = Time.time + cooldownSeconds;
            matchStateController.ApplyVanSlow(slowMultiplier, slowDurationSeconds);
            return true;
        }
    }
}
