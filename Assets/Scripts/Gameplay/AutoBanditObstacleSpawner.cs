using UnityEngine;

namespace VanPursuit.Gameplay
{
    public class AutoBanditObstacleSpawner : MonoBehaviour
    {
        [SerializeField] private BanditThrowController throwController;
        [SerializeField] private float throwEverySeconds = 2.2f;

        private float _nextThrowAt;

        private void Start()
        {
            _nextThrowAt = Time.time + throwEverySeconds;
        }

        private void Update()
        {
            if (throwController == null || Time.time < _nextThrowAt)
            {
                return;
            }

            _nextThrowAt = Time.time + throwEverySeconds;
            throwController.TryThrow();
        }
    }
}
