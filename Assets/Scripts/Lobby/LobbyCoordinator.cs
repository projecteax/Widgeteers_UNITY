using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace VanPursuit.Lobby
{
    [DisallowMultipleComponent]
    public class LobbyCoordinator : NetworkBehaviour
    {
        public static LobbyCoordinator Instance { get; private set; }

        [Header("Limits")]
        [SerializeField] private int minPlayers = 1;
        [SerializeField] private int maxPlayers = 5;

        [Header("Scene Flow")]
        [SerializeField] private string gameplaySceneName = "Gameplay";
        [SerializeField] private bool autoStartOnAllReady = true;

        private readonly NetworkList<PlayerSlotState> _players = new();

        public event Action LobbyChanged;
        public IReadOnlyList<PlayerSlotState> Players => BuildPlayersSnapshot();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        public override void OnNetworkSpawn()
        {
            _players.OnListChanged += OnPlayersChanged;

            if (IsServer)
            {
                NetworkManager.OnClientConnectedCallback += OnClientConnected;
                NetworkManager.OnClientDisconnectCallback += OnClientDisconnected;
            }

            LobbyChanged?.Invoke();
        }

        public override void OnNetworkDespawn()
        {
            _players.OnListChanged -= OnPlayersChanged;

            if (NetworkManager != null && IsServer)
            {
                NetworkManager.OnClientConnectedCallback -= OnClientConnected;
                NetworkManager.OnClientDisconnectCallback -= OnClientDisconnected;
            }
        }

        [Rpc(SendTo.Server)]
        public void SetRoleServerRpc(CharacterRole role, RpcParams rpcParams = default)
        {
            if (!IsServer)
            {
                return;
            }

            ulong sender = rpcParams.Receive.SenderClientId;
            SetRole(sender, role);
            MarkReady(sender, false);
        }

        [Rpc(SendTo.Server)]
        public void SetReadyServerRpc(bool ready, RpcParams rpcParams = default)
        {
            if (!IsServer)
            {
                return;
            }

            ulong sender = rpcParams.Receive.SenderClientId;
            MarkReady(sender, ready);
            TryAutoStart();
        }

        [Rpc(SendTo.Server)]
        public void RequestGameStartServerRpc(RpcParams rpcParams = default)
        {
            if (!IsServer)
            {
                return;
            }

            TryAutoStart(force: true);
        }

        public bool IsRoleAvailable(CharacterRole role)
        {
            for (int i = 0; i < _players.Count; i++)
            {
                if (_players[i].Role == role)
                {
                    return false;
                }
            }

            return true;
        }

        public bool AreHumansReady()
        {
            int humanCount = 0;
            for (int i = 0; i < _players.Count; i++)
            {
                var player = _players[i];
                if (player.IsAi)
                {
                    continue;
                }

                humanCount++;
                if (!player.IsReady || player.Role == CharacterRole.None)
                {
                    return false;
                }
            }

            return humanCount >= minPlayers;
        }

        public void EnsureAiFill()
        {
            if (!IsServer)
            {
                return;
            }

            var requiredRoles = new[]
            {
                CharacterRole.PercyDriver,
                CharacterRole.BanditA,
                CharacterRole.BanditB,
                CharacterRole.Tango,
                CharacterRole.Bravo
            };

            foreach (var role in requiredRoles)
            {
                bool alreadyAssigned = false;
                for (int i = 0; i < _players.Count; i++)
                {
                    if (_players[i].Role == role)
                    {
                        alreadyAssigned = true;
                        break;
                    }
                }

                if (alreadyAssigned)
                {
                    continue;
                }

                AddOrUpdate(new PlayerSlotState
                {
                    ClientId = ulong.MaxValue - (ulong)role,
                    Role = role,
                    IsReady = true,
                    IsAi = true,
                    DisplayName = $"AI-{role}"
                });
            }
        }

        private void OnClientConnected(ulong clientId)
        {
            if (!IsServer || _players.Count >= maxPlayers)
            {
                return;
            }

            bool alreadyExists = false;
            for (int i = 0; i < _players.Count; i++)
            {
                if (_players[i].ClientId == clientId)
                {
                    alreadyExists = true;
                    break;
                }
            }

            if (alreadyExists)
            {
                return;
            }

            AddOrUpdate(new PlayerSlotState
            {
                ClientId = clientId,
                Role = CharacterRole.None,
                IsReady = false,
                IsAi = false,
                DisplayName = $"P{clientId}"
            });
        }

        private void OnClientDisconnected(ulong clientId)
        {
            if (!IsServer)
            {
                return;
            }

            for (int i = _players.Count - 1; i >= 0; i--)
            {
                if (_players[i].ClientId == clientId)
                {
                    _players.RemoveAt(i);
                }
            }
        }

        private void SetRole(ulong clientId, CharacterRole role)
        {
            for (int i = 0; i < _players.Count; i++)
            {
                var item = _players[i];
                if (item.ClientId != clientId)
                {
                    continue;
                }

                item.Role = role;
                _players[i] = item;
                return;
            }
        }

        private void MarkReady(ulong clientId, bool ready)
        {
            for (int i = 0; i < _players.Count; i++)
            {
                var item = _players[i];
                if (item.ClientId != clientId)
                {
                    continue;
                }

                item.IsReady = ready;
                _players[i] = item;
                return;
            }
        }

        private void AddOrUpdate(PlayerSlotState state)
        {
            for (int i = 0; i < _players.Count; i++)
            {
                if (_players[i].ClientId != state.ClientId)
                {
                    continue;
                }

                _players[i] = state;
                return;
            }

            _players.Add(state);
        }

        private void TryAutoStart(bool force = false)
        {
            if (!IsServer)
            {
                return;
            }

            if (!force && !autoStartOnAllReady)
            {
                return;
            }

            if (!AreHumansReady())
            {
                return;
            }

            EnsureAiFill();
            NetworkManager.SceneManager.LoadScene(gameplaySceneName, LoadSceneMode.Single);
        }

        private void OnPlayersChanged(NetworkListEvent<PlayerSlotState> changed)
        {
            LobbyChanged?.Invoke();
        }

        private IReadOnlyList<PlayerSlotState> BuildPlayersSnapshot()
        {
            var copy = new List<PlayerSlotState>(_players.Count);
            for (int i = 0; i < _players.Count; i++)
            {
                copy.Add(_players[i]);
            }

            return copy;
        }
    }
}
