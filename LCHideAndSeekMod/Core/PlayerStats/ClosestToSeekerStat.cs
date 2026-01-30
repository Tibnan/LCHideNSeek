using GameNetcodeStuff;
using Unity.Netcode;

namespace LCHideAndSeekMod.Core.PlayerStats
{
    internal sealed class ClosestToSeekerStat : StatBase, INetworkSerializable
    {
        public string comment = "Got closest to the seeker.";
        public int tier = 1;
        public bool deleteOnDeath = false;
        private float distance;

        private int typeID = 1;

        public ClosestToSeekerStat(PlayerControllerB player, float distance) : base(player)
        {
            this.distance = distance;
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
            return sizeof(int) + base.NetworkSize() + sizeof(float);
        }

        //True if other should be removed
        public override bool IsBetterThan(StatBase other)
        {
            return !(other is ClosestToSeekerStat) || this.distance <= ((ClosestToSeekerStat)other).distance;
        }

        public override void NetworkSerialize<T>(BufferSerializer<T> serializer)
        {
            serializer.SerializeValue(ref typeID);
            base.NetworkSerialize(serializer);
            serializer.SerializeValue(ref this.distance);
        }

        public float Distance
        {
            get { return this.distance; }
        }
    }
}
