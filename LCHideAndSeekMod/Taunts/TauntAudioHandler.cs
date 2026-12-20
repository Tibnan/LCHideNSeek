using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using LCHideAndSeekMod.Core.Configuration;
using LCHideAndSeekMod.Extensions;
using LCHideAndSeekMod.Taunts.Components;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Networking;

namespace LCHideAndSeekMod.Taunts
{
    public static class TauntAudioHandler
    {
        private static int audiosToSync = 0;

        private static bool audiosCached = false;
        private static bool loaded = false;
        private static bool audiosSynced = false;
        private static List<AudioClip> localAudios = new List<AudioClip>();
        private static Dictionary<ulong, List<SessionSyncedTaunt>> sessionTaunts = new Dictionary<ulong, List<SessionSyncedTaunt>>();
        private static Dictionary<ulong, int> incomingSyncCounts = new Dictionary<ulong, int>();

        public static event Action<SessionSyncedTaunt> ClipAdded;

        public static void LoadLocalAudios()
        {
            if (ConfigProcessor.Config.UseCustomTaunts)
            {
                if (!loaded)
                {
                    ModBase.mls.LogError("Loading Taunts");
                    string path = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "Taunts");
                    ModBase.mls.LogError("Loading from: " + path);

                    string[] files = Directory.GetFiles(path);

                    foreach (string file in files)
                    {
                        string ext = Path.GetExtension(file).ToLowerInvariant();
                    
                        AudioType type = AudioType.UNKNOWN;
                        switch (ext)
                        {
                            case ".wav":
                            {
                                type = AudioType.WAV;
                                break;
                            }
                            case ".mp3":
                            {
                                type = AudioType.MPEG;
                                break;
                            }
                        }

                        ModBase.Instance.StartCoroutine(GetAudio(file, type));
                    }
                    loaded = true;
                }
            }
        }

        public static void AddSessionTaunt(ulong playerId, AudioClip clip)
        {
            SessionSyncedTaunt taunt;
            if (sessionTaunts.TryGetValue(playerId, out List<SessionSyncedTaunt> clips))
            {
                taunt = new SessionSyncedTaunt(playerId, clips.Count, clip);
                clips.Add(taunt);
            }
            else
            {
                taunt = new SessionSyncedTaunt(playerId, 0, clip);
                List<SessionSyncedTaunt> playerClips = new List<SessionSyncedTaunt>() { taunt };
                sessionTaunts.Add(playerId, playerClips);
            }
            
            ClipAdded?.Invoke(taunt);
        }

        public static void AddSessionTaunt(ulong playerId, IEnumerable<AudioClip> clips)
        {
            foreach (AudioClip clip in clips)
            {
                AddSessionTaunt(playerId, clip);
            }
        }

        public static void AddOwnTaunts()
        {
            if (!audiosCached)
            {
                foreach (AudioClip clip in localAudios)
                {
                    AddSessionTaunt(GameNetworkManager.Instance.localPlayerController.playerClientId, clip);
                }

                audiosCached = true;
            }
        }

        public static void PlayAudio(ulong player, SessionSyncedTaunt taunt)
        {
            FastBufferWriter fbw = new FastBufferWriter(sizeof(ulong) + taunt.NetworkSize, Allocator.Temp, -1);
            fbw.WriteValueSafe(player);
            fbw.WriteValueSafe(taunt);
            if (NetworkManager.Singleton.IsServer)
            {
                //Sync playlist id, and clip id to clients and play
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("Tibnan.hnsmod_" + "ClientPlayTaunt", fbw, NetworkDelivery.Reliable);
                PlayAudioOnPlayer(player, taunt);
            }
            else
            {
                //Request play from server with playlist id, and clip id
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("Tibnan.hnsmod_" + "ServerReceiveTauntPlayRequest", 0UL, fbw, NetworkDelivery.Reliable);
            }
        }

        public static IEnumerator SyncAudiosToServer()
        {
            ModBase.mls.LogError("Beginning sync to server with " + localAudios.Count + " audios");

            using (FastBufferWriter w = new FastBufferWriter(sizeof(int), Allocator.Temp, -1))
            {
                w.WriteValueSafe(localAudios.Count);
                
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("Tibnan.hnsmod_" + "ReceiveTauntAudioCount", 0UL, w, NetworkDelivery.Reliable);
            }
            
            foreach (AudioClip clip in localAudios)
            {
                float[] samples = new float[clip.samples * clip.channels];
                clip.GetData(samples, 0);
                FastBufferWriter writer = new FastBufferWriter(sizeof(ulong) + sizeof(int) * 3 + samples.Length * sizeof(float) + sizeof(int) + sizeof(char) * clip.name.Length, Unity.Collections.Allocator.Temp, -1);
                
                writer.WriteValueSafe(GameNetworkManager.Instance.localPlayerController.playerClientId);
                ModBase.mls.LogError("player: " + GameNetworkManager.Instance.localPlayerController.playerClientId);
                writer.WriteValueSafe(clip.samples);
                ModBase.mls.LogError("samples: " + clip.samples);
                writer.WriteValueSafe(clip.channels);
                ModBase.mls.LogError("channels: " + clip.channels);
                writer.WriteValueSafe(clip.frequency);
                ModBase.mls.LogError("freq: " + clip.frequency);

                foreach (var val in samples)
                {
                    writer.WriteValueSafe(val);
                }
                
                writer.WriteValueSafe(clip.name.Length);
                foreach (char c in clip.name)
                {
                    writer.WriteValueSafe(c);
                }
                
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("Tibnan.hnsmod_" + "ServerReceiveTauntAudio", 0UL, writer, NetworkDelivery.ReliableFragmentedSequenced);
                yield return new WaitForSeconds(1.5F);
            }
        }

        public static IEnumerator SyncAudiosToClients()
        {
            if (!audiosSynced)
            {
                foreach (var player in NetworkManager.Singleton.ConnectedClientsIds)
                {
                    if (player == 0UL) continue;
                    
                    ModBase.mls.LogError("Sending audios to: " + player);

                    var dict = sessionTaunts.Where(x => x.Key != player)
                                                                .ToDictionary(x => x.Key, x => x.Value);
                    foreach (var kvp in dict)
                    {
                        ModBase.mls.LogError("Player " + kvp.Key + "'s audios...");
                        
                        using (FastBufferWriter w = new FastBufferWriter(sizeof(int), Allocator.Temp, -1)) 
                        { 
                            w.WriteValueSafe(kvp.Value.Count); 
                            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("Tibnan.hnsmod_" + "ReceiveTauntAudioCount", player, w, NetworkDelivery.Reliable); 
                        }
                        
                        foreach (SessionSyncedTaunt taunt in kvp.Value)
                        {
                            SyncAudioToClient(player, taunt);
                            yield return new WaitForSeconds(1.5F);
                        }
                    }
                }
                
                audiosSynced = true;
            }
        }

        public static void Reset()
        {
            sessionTaunts.Clear();
            incomingSyncCounts.Clear();
            audiosSynced = false;
            audiosCached = false;
            audiosToSync = 0;
        }

        public static void SubtractIncomingAudioCount(ulong player)
        {
            if (incomingSyncCounts.TryGetValue(player, out int count))
            {
                audiosToSync -= count;
                incomingSyncCounts.Remove(player);
                UpdateSyncOverlay();
            }
        }

        #region Networking
        
        public static void ReceiveTauntAudio(ulong networkSender, FastBufferReader reader)
        {
            reader.ReadValueSafe<ulong>(out ulong sender);
            reader.ReadValueSafe<int>(out int samples);
            reader.ReadValueSafe<int>(out int channels);
            reader.ReadValueSafe<int>(out int frequency);

            float[] clipSamples = new float[samples * channels];

            for (int i = 0; i < clipSamples.Length; i++)
            {
                reader.ReadValueSafe<float>(out float sample);
                clipSamples[i] = sample;
            }
            
            reader.ReadValueSafe<int>(out int nameLength);
            string name = "";
            for (int i = 0; i < nameLength; i++)
            {
                reader.ReadValueSafe<char>(out char c);
                name += c;
            }
            
            ModBase.mls.LogError("Clip name: " + name);
            AudioClip clip = AudioClip.Create(name, samples, channels, frequency, false);
            clip.SetData(clipSamples, 0);
            
            AddSessionTaunt(sender, clip);
            
            audiosToSync--;
            if (--incomingSyncCounts[networkSender] == 0)
            {
                incomingSyncCounts.Remove(networkSender);
            }
            
            UpdateSyncOverlay();
        }

        public static void ReceiveTauntAudioCount(ulong sender, FastBufferReader reader)
        {
            reader.ReadValueSafe<int>(out int audioCount);
            incomingSyncCounts.Add(sender, audioCount);
            ModBase.mls.LogError("Received that " + audioCount + " audios will be synced");
            audiosToSync += audioCount;
            
            UpdateSyncOverlay();
        }

        public static void ClientPlayTaunt(ulong _, FastBufferReader reader)
        {
            reader.ReadValueSafe<ulong>(out ulong player);
            reader.ReadValueSafe<SessionSyncedTaunt>(out SessionSyncedTaunt taunt);
            taunt = sessionTaunts[taunt.OriginPlayer][taunt.ClipIndex];
            PlayAudioOnPlayer(player, taunt);
        }

        public static void ServerReceiveTauntPlayRequest(ulong _, FastBufferReader reader)
        {
            reader.ReadValueSafe<ulong>(out ulong player);
            reader.ReadValueSafe<SessionSyncedTaunt>(out SessionSyncedTaunt taunt);
            taunt = sessionTaunts[taunt.OriginPlayer][taunt.ClipIndex];
            
            PlayAudio(player, taunt);
        }
        
        #endregion

        private static void SyncAudioToClient(ulong player, SessionSyncedTaunt taunt)
        {
            ModBase.mls.LogError("Beginning sync of " + taunt.Clip.name + " to " + player);

            /*using (FastBufferWriter w = new FastBufferWriter(sizeof(int), Allocator.Temp, -1))
            {
                w.WriteValueSafe(localAudios.Count);
                
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("Tibnan.hnsmod_" + "ReceiveTauntAudioCount", player, w, NetworkDelivery.Reliable);
            }*/

            AudioClip clip = taunt.Clip;
            
            float[] samples = new float[clip.samples * clip.channels];
            clip.GetData(samples, 0);
            FastBufferWriter writer = new FastBufferWriter(sizeof(ulong) + sizeof(int) * 3 + samples.Length * sizeof(float) + sizeof(int) + sizeof(char) * clip.name.Length, Unity.Collections.Allocator.Temp, -1);
                
            writer.WriteValueSafe(GameNetworkManager.Instance.localPlayerController.playerClientId);
            ModBase.mls.LogError("player: " + GameNetworkManager.Instance.localPlayerController.playerClientId);
            writer.WriteValueSafe(clip.samples);
            ModBase.mls.LogError("samples: " + clip.samples);
            writer.WriteValueSafe(clip.channels);
            ModBase.mls.LogError("channels: " + clip.channels);
            writer.WriteValueSafe(clip.frequency);
            ModBase.mls.LogError("freq: " + clip.frequency);

            foreach (var val in samples)
            {
                writer.WriteValueSafe(val);
            }
                
            writer.WriteValueSafe(clip.name.Length);
            foreach (char c in clip.name)
            {
                writer.WriteValueSafe(c);
            }
                
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("Tibnan.hnsmod_" + "ClientReceiveTauntAudio", player, writer, NetworkDelivery.ReliableFragmentedSequenced);
        }
        
        private static void UpdateSyncOverlay()
        {
            ModBase.mls.LogError("Updating overlay: " + audiosToSync);
            
            TauntSyncOverlay overlay = GameNetworkManager.Instance.localPlayerController.SyncOverlay();
            if (audiosToSync > 0)
            {
                ModBase.mls.LogError("There are " + audiosToSync + " more audios to be synced");
                overlay.Show(String.Format("<color=red>Synchronizing {0} more taunts...</color>", audiosToSync));
            }
            else
            {
                ModBase.mls.LogError("No audios to sync");
                overlay.Show("<color=green>Finished synchronizing taunts!</color>");
                overlay.Hide(3F);
            }
        }
        
        private static IEnumerator GetAudio(string file, AudioType type)
        {
            var unityWebRequest = UnityWebRequestMultimedia.GetAudioClip(file, type);
            
            yield return unityWebRequest.SendWebRequest();

            AudioClip clip = DownloadHandlerAudioClip.GetContent(unityWebRequest);
            clip.name = Path.GetFileNameWithoutExtension(file);
            localAudios.Add(clip);
            
            ModBase.mls.LogError("Finished loading 1 audio");
            ModBase.mls.LogError(clip.samples);
        }

        private static void PlayAudioOnPlayer(ulong player, SessionSyncedTaunt taunt)
        {
            StartOfRound.Instance.allPlayerScripts[player].AsHNSPlayer().PlayTaunt(taunt);
        }
    }
}