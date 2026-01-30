using GameNetcodeStuff;
using System;
using Unity.Netcode;

namespace LCHideAndSeekMod.Core.PlayerStats
{
    internal class SeekerKillInIntervalStat : StatBase, INetworkSerializable
    {
        public string comment;
        public int tier = 3;
        public int kills;
        public bool deleteOnDeath = true;

        private int typeID = 6;

        public SeekerKillInIntervalStat(PlayerControllerB player, int kills) : base(player)
        {
            this.kills = kills;
            this.comment = String.Format("Killed {0} enemies in 10 seconds.", this.kills);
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

        public override bool IsBetterThan(StatBase other)
        {
            return !(other is SeekerKillInIntervalStat) || this.kills >= ((SeekerKillInIntervalStat)other).kills;
        }

        public override int NetworkSize()
        {
            return base.NetworkSize() + sizeof(int) * 2;
        }

        public override void NetworkSerialize<T>(BufferSerializer<T> serializer)
        {
            serializer.SerializeValue(ref this.typeID);
            base.NetworkSerialize(serializer);
            serializer.SerializeValue(ref this.kills);
        }
    }
}
