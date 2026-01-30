using GameNetcodeStuff;
using Unity.Netcode;

namespace LCHideAndSeekMod.Core.PlayerStats
{
    internal class LongestHiderStat : StatBase, INetworkSerializable
    {
        public string comment = "Hid for the longest time.";
        public int tier = 2;
        public bool deleteOnDeath = false;
        private int seconds;

        private int typeID = 2;

        public LongestHiderStat(PlayerControllerB player, int seconds) : base(player)
        {
            this.seconds = seconds;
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
            return !(other is LongestHiderStat) || this.seconds >= ((LongestHiderStat)other).seconds;
        }

        public override void NetworkSerialize<T>(BufferSerializer<T> serializer)
        {
            serializer.SerializeValue(ref this.typeID);
            base.NetworkSerialize(serializer);
            serializer.SerializeValue(ref this.seconds);
        }

        public int Seconds
        {
            get { return this.seconds; }
        }
    }
}
