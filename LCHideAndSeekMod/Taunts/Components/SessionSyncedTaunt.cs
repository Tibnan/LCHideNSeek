using Unity.Netcode;
using UnityEngine;

namespace LCHideAndSeekMod.Taunts.Components
{
    public class SessionSyncedTaunt : INetworkSerializable
    {
        private ulong originPlayer;
        private int clipIndex;
        private AudioClip clip;

        public ulong OriginPlayer => originPlayer;
        public int ClipIndex => clipIndex;
        public AudioClip Clip => clip;
        public string OriginPlayerUsername => StartOfRound.Instance.allPlayerScripts[originPlayer].playerUsername;

        public int NetworkSize => sizeof(ulong) + sizeof(int);
        
        public SessionSyncedTaunt(ulong originPlayer, int clipIndex, AudioClip clip)
        {
            this.originPlayer = originPlayer;
            this.clipIndex = clipIndex;
            this.clip = clip;
        }
        
        public SessionSyncedTaunt() { }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref originPlayer);
            serializer.SerializeValue(ref clipIndex);
        }
    }
}