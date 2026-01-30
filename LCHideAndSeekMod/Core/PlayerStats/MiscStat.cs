using GameNetcodeStuff;
using System;
using System.Collections.Generic;
using Unity.Netcode;

namespace LCHideAndSeekMod.Core.PlayerStats
{
    internal class MiscStat : StatBase, INetworkSerializable
    {
        public string comment;
        public int tier = 0;
        public bool deleteOnDeath = false;

        private int typeID = 5;

        private static string[] DeadComments = { "Ventured too far and got caught in the wild.", "Gave it their all, but the seeker was relentless.", "Played with heart, but luck wasn't on their side.", "Gave it their best shot, but the seeker prevailed.", "Embraced the challenge, even if it ended in capture." };
        private static string[] AliveComments = { "Your hiding spots were pure genius.", "You watched the game unfold from the perfect vantage point.", "Your presence was felt, but never seen.", "You blended in so well, even the walls were jealous.", "You moved like a shadow in the night." };

        private static List<int> availableDeadComments = new List<int>();
        private static List<int> availableAliveComments = new List<int>();

        public MiscStat(PlayerControllerB player) : base(player)
        {
            //ModBase.mls.LogError("ADDING MISC STAT!!! " + player.playerUsername);

            if (player.isPlayerDead)
            {
                int num = UnityEngine.Random.Range(0, availableDeadComments.Count);

                this.comment = DeadComments[availableDeadComments[num]];
                availableDeadComments.Remove(availableDeadComments[num]);
            }
            else
            {
                int num = UnityEngine.Random.Range(0, availableAliveComments.Count);

                this.comment = AliveComments[availableAliveComments[num]];
                availableAliveComments.Remove(num);
            }
        }

        public static void Reset()
        {
            availableAliveComments.Clear();
            availableDeadComments.Clear();

            for (int i = 0; i < AliveComments.Length; i++)
            {
                availableAliveComments.Add(i);
            }
            for (int i = 0; i < DeadComments.Length; i++)
            {
                availableDeadComments.Add(i);
            }
        }

        public MiscStat(PlayerControllerB player, string comment) : base(player)
        {
            this.comment = comment;
        }

        public override int GetTier()
        {
            return this.tier;
        }

        public override string GetComment()
        {
            return this.comment;
        }

        public override bool GetDeleteOnDeath()
        {
            return this.deleteOnDeath;
        }
        public override int NetworkSize()
        {
            return base.NetworkSize() + sizeof(int) * 2 + this.comment.Length * sizeof(char);
        }

        public override bool IsBetterThan(StatBase other)
        {
            throw new NotImplementedException();
        }

        public override void NetworkSerialize<T>(BufferSerializer<T> serializer)
        {
            serializer.SerializeValue(ref this.typeID);
            base.NetworkSerialize(serializer);

            int num = this.comment.Length;
            serializer.SerializeValue(ref num);
            foreach (char c in this.comment)
            {
                char c2 = c;
                serializer.SerializeValue<char>(ref c2);
            }
            //serializer.SerializeValue(ref this.comment);
        }
    }
}
