using System;
using System.Collections;
using Unity.Netcode;
using UnityEngine;
using VanPursuit.Lobby;

namespace VanPursuit.Gameplay
{
    public class MatchStateController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private VehicleController vanVehicle;
        [SerializeField] private VehicleController tangoVehicle;
        [SerializeField] private VehicleController bravoVehicle;
        [SerializeField] private Transform vanTarget;
        [SerializeField] private Transform tangoTarget;
        [SerializeField] private Transform bravoTarget;
        [SerializeField] private AIFillController aiFillController;

        [Header("Match Rules")]
        [SerializeField] private float matchDurationSeconds = 120f;
        [SerializeField] private float catchDistance = 4.5f;
        [SerializeField] private float deactivateRangeMeters = 12f;

        private float _timeLeft;
        private bool _isEnded;
        private Coroutine _slowRoutine;
        private float _chaserPenaltyUntil;
        private float _chaserPenaltyMultiplier = 1f;
        private float _tangoDistance;
        private float _bravoDistance;

        public event Action<string> MatchEnded;
        public float TimeLeft => _timeLeft;
        public bool IsEnded => _isEnded;
        public float TangoDistanceMeters => _tangoDistance;
        public float BravoDistanceMeters => _bravoDistance;
        public bool TangoInDeactivateRange => _tangoDistance <= deactivateRangeMeters;
        public bool BravoInDeactivateRange => _bravoDistance <= deactivateRangeMeters;

        private void Start()
        {
            _timeLeft = matchDurationSeconds;

            if (LobbyCoordinator.Instance != null && aiFillController != null)
            {
                aiFillController.SyncFromLobby(LobbyCoordinator.Instance.Players);
            }

            EnsureUdpControllerReceiver();
            EnsureRoleInputRouter();
        }

        private void EnsureUdpControllerReceiver()
        {
            if (FindFirstObjectByType<UdpControllerReceiver>() != null)
                return;
            gameObject.AddComponent<UdpControllerReceiver>();
        }

        private void Update()
        {
            if (_isEnded)
            {
                return;
            }

            _timeLeft -= Time.deltaTime;
            if (_timeLeft <= 0f)
            {
                _timeLeft = 0f;
                EndMatch("Van escaped. Time expired.");
                return;
            }

            UpdatePursuitDistances();
            UpdateChaserPenalty();

            if (IsCaught(vanTarget, tangoTarget) || IsCaught(vanTarget, bravoTarget))
            {
                EndMatch("Tango/Bravo caught the van. Deactivation sequence triggered.");
            }
        }

        public void ApplyVanSlow(float multiplier, float durationSeconds)
        {
            if (vanVehicle == null)
            {
                return;
            }

            if (_slowRoutine != null)
            {
                StopCoroutine(_slowRoutine);
            }

            _slowRoutine = StartCoroutine(ApplySlowRoutine(multiplier, durationSeconds));
        }

        public void ApplySharedChaserPenalty(float multiplier, float durationSeconds)
        {
            _chaserPenaltyMultiplier = Mathf.Clamp(multiplier, 0.3f, 1f);
            _chaserPenaltyUntil = Mathf.Max(_chaserPenaltyUntil, Time.time + durationSeconds);
        }

        private IEnumerator ApplySlowRoutine(float multiplier, float durationSeconds)
        {
            vanVehicle.SetSpeedModifier(multiplier);
            yield return new WaitForSeconds(durationSeconds);
            vanVehicle.SetSpeedModifier(1f);
            _slowRoutine = null;
        }

        private void UpdatePursuitDistances()
        {
            _tangoDistance = DistanceOnZ(vanTarget, tangoTarget);
            _bravoDistance = DistanceOnZ(vanTarget, bravoTarget);
        }

        private void UpdateChaserPenalty()
        {
            if (tangoVehicle == null || bravoVehicle == null)
            {
                return;
            }

            bool penaltyActive = Time.time <= _chaserPenaltyUntil;
            float multiplier = penaltyActive ? _chaserPenaltyMultiplier : 1f;
            tangoVehicle.SetSpeedModifier(multiplier);
            bravoVehicle.SetSpeedModifier(multiplier);

            if (!penaltyActive)
            {
                _chaserPenaltyMultiplier = 1f;
            }
        }

        private void EndMatch(string reason)
        {
            _isEnded = true;
            MatchEnded?.Invoke(reason);
            Debug.Log($"[MatchState] {reason}");
        }

        private bool IsCaught(Transform targetA, Transform targetB)
        {
            if (targetA == null || targetB == null)
            {
                return false;
            }

            float distance = Vector3.Distance(targetA.position, targetB.position);
            return distance <= catchDistance;
        }

        private float DistanceOnZ(Transform front, Transform rear)
        {
            if (front == null || rear == null)
            {
                return 999f;
            }

            return Mathf.Max(0f, front.position.z - rear.position.z);
        }

        private void EnsureRoleInputRouter()
        {
            RoleInputRouter router = FindFirstObjectByType<RoleInputRouter>();
            if (router == null)
            {
                router = gameObject.AddComponent<RoleInputRouter>();
            }

            CharacterRole resolvedRole = ResolveLocalRole();

            // Na tvOS bez roli z lobby – pilot steruje bezpośrednio tangoVehicle.
            // Poinformuj AI, że Tango jest kontrolowany przez człowieka.
            VehicleController tvOsDirect = null;
            if (resolvedRole == CharacterRole.None && Application.platform == RuntimePlatform.tvOS)
            {
                tvOsDirect = tangoVehicle;
                if (aiFillController != null)
                {
                    aiFillController.MarkAsHuman(CharacterRole.Tango);
                }
            }

            router.Configure(
                vanVehicle,
                tangoVehicle,
                bravoVehicle,
                FindFirstObjectByType<BanditThrowController>(),
                FindFirstObjectByType<GadgetCooldown>(),
                tvOsDirect,
                bravoVehicle); // telefon (UDP) steruje Bravo
            var udpReceiver = FindFirstObjectByType<UdpControllerReceiver>();
            if (udpReceiver != null)
            {
                router.SetUdpControllerReceiver(udpReceiver);
            }
            router.SetLocalRole(resolvedRole);
        }

        private CharacterRole ResolveLocalRole()
        {
            if (LobbyCoordinator.Instance == null || NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
            {
                return CharacterRole.None;
            }

            ulong localClientId = NetworkManager.Singleton.LocalClientId;
            foreach (var player in LobbyCoordinator.Instance.Players)
            {
                if (!player.IsAi && player.ClientId == localClientId)
                {
                    return player.Role;
                }
            }

            return CharacterRole.None;
        }
    }
}
