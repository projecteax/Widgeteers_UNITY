using UnityEngine;

namespace VanPursuit.Gameplay
{
    public class BanditThrowController : MonoBehaviour
    {
        [SerializeField] private Transform throwOrigin;
        [SerializeField] private GameObject obstaclePrefab;
        [SerializeField] private float throwForce = 12f;
        [SerializeField] private float cooldownSeconds = 1.5f;

        private float _nextThrowTime;

        public void TryThrow()
        {
            if (Time.time < _nextThrowTime || obstaclePrefab == null || throwOrigin == null)
            {
                return;
            }

            _nextThrowTime = Time.time + cooldownSeconds;
            var obstacle = Instantiate(obstaclePrefab, throwOrigin.position, Quaternion.identity);
            obstacle.SetActive(true);

            if (obstacle.TryGetComponent<Rigidbody>(out var rb))
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.AddForce((throwOrigin.forward + Vector3.up * 0.45f) * throwForce, ForceMode.VelocityChange);
            }
        }
    }
}
