using UnityEngine;

namespace VanPursuit.Gameplay
{
    public class ObstacleHitPenalty : MonoBehaviour
    {
        [SerializeField] private MatchStateController matchStateController;
        [SerializeField] private float sharedSlowMultiplier = 0.72f;
        [SerializeField] private float sharedSlowDurationSeconds = 1.8f;
        [SerializeField] private float lifetimeSeconds = 10f;

        private bool _consumed;

        private void Start()
        {
            Destroy(gameObject, lifetimeSeconds);
        }

        public void SetMatchController(MatchStateController controller)
        {
            matchStateController = controller;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_consumed)
            {
                return;
            }

            string otherName = collision.collider.name;
            bool hitsChaser = otherName.Contains("TangoVehicle") || otherName.Contains("BravoVehicle");
            if (!hitsChaser)
            {
                return;
            }

            _consumed = true;
            if (matchStateController != null)
            {
                matchStateController.ApplySharedChaserPenalty(sharedSlowMultiplier, sharedSlowDurationSeconds);
            }

            Destroy(gameObject);
        }
    }
}
