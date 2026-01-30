using GameNetcodeStuff;
using System;
using Unity.Netcode;

namespace LCHideAndSeekMod.Core.PlayerStats
{
    internal class RoundsWonStat : StatBase, INetworkSerializable
    {
        private string comment;
        public int tier = 1;
        public bool deleteOnDeath = false;
        private int count;

        private int typeID = 4;

        public RoundsWonStat(PlayerControllerB player, int count) : base(player)
        {
            this.count = count;
            this.comment = String.Format("Won {0} rounds in a row.", this.count);
        }

        public override string GetComment()
        {
            return this.comment;
        }

        public override int GetTier()
        {
            return this.tier;
        }

        public override bool GetDeleteOnDeath()
        {
            return this.deleteOnDeath;
        }

        public override int NetworkSize()
        {
            return base.NetworkSize() + sizeof(int) * 2;
        }

        public override bool IsBetterThan(StatBase other)
        {
            return !(other is RoundsWonStat) || this.count <= ((RoundsWonStat)other).count;
        }

        public override void NetworkSerialize<T>(BufferSerializer<T> serializer)
        {
            serializer.SerializeValue(ref this.typeID);
            base.NetworkSerialize(serializer);
            serializer.SerializeValue(ref this.count);
        }

        public string Comment
        {
            get { return this.comment; }
        }

        public int Count
        {
            get { return this.count; }
        }
    }
}
