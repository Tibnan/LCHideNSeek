using GameNetcodeStuff;
using Unity.Netcode;

namespace LCHideAndSeekMod.Core.PlayerStats
{
    internal abstract class StatBase : INetworkSerializable
    {
        private PlayerControllerB player;
        private readonly int typeID = 0;

        public StatBase(PlayerControllerB player)
        {
            this.player = player;
        }

        public abstract string GetComment();

        public abstract int GetTier();

        public abstract bool GetDeleteOnDeath();

        public abstract bool IsBetterThan(StatBase other);

        public virtual int NetworkSize()
        {
            return sizeof(ulong);
        }

        public virtual void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref this.player.playerClientId);
        }

        public PlayerControllerB Player
        {
            get { return this.player; }
        }
    }
}
