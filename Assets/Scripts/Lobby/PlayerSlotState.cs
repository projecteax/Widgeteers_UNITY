using System;
using Unity.Collections;
using Unity.Netcode;

namespace VanPursuit.Lobby
{
    public enum CharacterRole : byte
    {
        None = 0,
        PercyDriver = 1,
        BanditA = 2,
        BanditB = 3,
        Tango = 4,
        Bravo = 5
    }

    public struct PlayerSlotState : INetworkSerializable, IEquatable<PlayerSlotState>
    {
        public ulong ClientId;
        public CharacterRole Role;
        public bool IsReady;
        public bool IsAi;
        public FixedString32Bytes DisplayName;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref ClientId);
            serializer.SerializeValue(ref Role);
            serializer.SerializeValue(ref IsReady);
            serializer.SerializeValue(ref IsAi);
            serializer.SerializeValue(ref DisplayName);
        }

        public bool Equals(PlayerSlotState other)
        {
            return ClientId == other.ClientId &&
                   Role == other.Role &&
                   IsReady == other.IsReady &&
                   IsAi == other.IsAi &&
                   DisplayName.Equals(other.DisplayName);
        }
    }
}
