using System.Collections.Generic;
using UnityEngine;
using VanPursuit.Lobby;

namespace VanPursuit.Gameplay
{
    public class AIFillController : MonoBehaviour
    {
        [SerializeField] private MatchStateController matchStateController;
        [SerializeField] private VehicleController percyVehicle;
        [SerializeField] private VehicleController tangoVehicle;
        [SerializeField] private VehicleController bravoVehicle;
        [SerializeField] private float laneFollowResponsiveness = 0.55f;
        [SerializeField] private float obstacleLookAhead = 11f;
        [SerializeField] private LayerMask obstacleLayers = ~0;
        [SerializeField] private float percyLaneChangeEveryMin = 1.8f;
        [SerializeField] private float percyLaneChangeEveryMax = 3.8f;

        private readonly HashSet<CharacterRole> _humanRoles = new();
        private float _percyTargetX;
        private float _nextPercyLaneAt;

        public void SyncFromLobby(IReadOnlyList<PlayerSlotState> players)
        {
            _humanRoles.Clear();

            for (int i = 0; i < players.Count; i++)
            {
                if (!players[i].IsAi)
                {
                    _humanRoles.Add(players[i].Role);
                }
            }
        }

        public void MarkAsHuman(CharacterRole role)
        {
            _humanRoles.Add(role);
        }

        private void Start()
        {
            PickPercyLaneTarget();
        }

        private void Update()
        {
            if (!_humanRoles.Contains(CharacterRole.PercyDriver) && percyVehicle != null)
            {
                percyVehicle.SetSteerInput(GetPercySteer());
            }

            if (!_humanRoles.Contains(CharacterRole.Tango) && tangoVehicle != null)
            {
                tangoVehicle.SetSteerInput(GetChaserSteer(tangoVehicle.transform, -1.3f, 0.7f));
            }

            if (!_humanRoles.Contains(CharacterRole.Bravo) && bravoVehicle != null)
            {
                bravoVehicle.SetSteerInput(GetChaserSteer(bravoVehicle.transform, 1.3f, 1.3f));
            }
        }

        private float GetPercySteer()
        {
            if (Time.time >= _nextPercyLaneAt)
            {
                PickPercyLaneTarget();
            }

            float currentX = percyVehicle.transform.position.x;
            float steer = Mathf.Clamp((_percyTargetX - currentX) * laneFollowResponsiveness, -1f, 1f);
            steer += GetObstacleAvoidanceSteer(percyVehicle.transform, 0.7f);
            return Mathf.Clamp(steer, -1f, 1f);
        }

        private float GetChaserSteer(Transform chaser, float laneOffsetFromVan, float noiseSeed)
        {
            if (percyVehicle == null || chaser == null)
            {
                return 0f;
            }

            float desiredX = percyVehicle.transform.position.x + laneOffsetFromVan;
            float currentX = chaser.position.x;
            float steer = Mathf.Clamp((desiredX - currentX) * laneFollowResponsiveness, -1f, 1f);

            steer += GetObstacleAvoidanceSteer(chaser, noiseSeed);
            steer += Mathf.Sin(Time.time * 0.8f + noiseSeed) * 0.08f;
            return Mathf.Clamp(steer, -1f, 1f);
        }

        private float GetObstacleAvoidanceSteer(Transform actor, float seed)
        {
            Vector3 origin = actor.position + Vector3.up * 0.8f;
            if (!Physics.Raycast(origin, Vector3.forward, out RaycastHit hit, obstacleLookAhead, obstacleLayers))
            {
                return 0f;
            }

            // Strongly avoid spawned obstacles and gently avoid static clutter if close.
            bool isThrownObstacle = hit.collider.name.Contains("Obstacle");
            float danger = isThrownObstacle ? 1f : 0.45f;
            float side = hit.point.x >= actor.position.x ? -1f : 1f;
            return side * danger * (0.7f + Mathf.Abs(Mathf.Sin(Time.time + seed)) * 0.3f);
        }

        private void PickPercyLaneTarget()
        {
            _percyTargetX = Random.Range(-3.6f, 3.6f);
            _nextPercyLaneAt = Time.time + Random.Range(percyLaneChangeEveryMin, percyLaneChangeEveryMax);
        }
    }
}
