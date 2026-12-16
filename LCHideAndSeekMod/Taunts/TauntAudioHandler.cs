using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using LCHideAndSeekMod.Extensions;
using Microsoft.Win32.SafeHandles;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.PlayerLoop;

namespace LCHideAndSeekMod.Taunts
{
    public static class TauntAudioHandler
    {
        private static int audiosToSync = 0;
        
        private static bool loaded = false;
        private static List<AudioClip> localAudios = new List<AudioClip>();
        private static Dictionary<ulong, List<AudioClip>> sessionTaunts = new Dictionary<ulong, List<AudioClip>>();

        public static event Action<ulong, AudioClip> ClipAdded;

        public static void LoadLocalAudios()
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

        public static void AddSessionTaunt(ulong playerId, AudioClip clip)
        {
            if (sessionTaunts.TryGetValue(playerId, out List<AudioClip> clips))
            {
                clips.Add(clip);
            }
            else
            {
                List<AudioClip> playerClips = new List<AudioClip>();
                playerClips.Add(clip);
                sessionTaunts.Add(playerId, playerClips);
            }
            
            ClipAdded?.Invoke(playerId, clip);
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
            foreach (AudioClip clip in localAudios)
            {
                AddSessionTaunt(GameNetworkManager.Instance.localPlayerController.playerClientId, clip);
            }
        }

        public static void PlayAudio(string name)
        {
            GameNetworkManager.Instance.localPlayerController.movementAudio.PlayOneShot(GetAudio(name));
        }

        public static void SyncAudiosToServer()
        {
            ModBase.mls.LogError("Beginning sync to server with " + localAudios.Count + " audios");

            using (FastBufferWriter w = new FastBufferWriter(sizeof(int), Allocator.Temp, -1))
            {
                w.WriteValueSafe(localAudios.Count);
                
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("Tibnan.hnsmod_" + "ServerReceiveTauntAudioCount", 0UL, w, NetworkDelivery.Reliable);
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
            }
        }

        public static void ServerReceiveTauntAudio(ulong _, FastBufferReader reader)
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
            UpdateSyncOverlay();
        }

        public static void ServerReceiveTauntAudioCount(ulong _, FastBufferReader reader)
        {
            reader.ReadValueSafe<int>(out int audioCount);
            ModBase.mls.LogError("Received that " + audioCount + " audios will be synced");
            audiosToSync += audioCount;
            
            UpdateSyncOverlay();
        }

        private static void UpdateSyncOverlay()
        {
            ModBase.mls.LogError("Updating overlay: " + audiosToSync);
            
            TauntSyncOverlay overlay = GameNetworkManager.Instance.localPlayerController.SyncOverlay();
            if (audiosToSync > 0)
            {
                ModBase.mls.LogError("There are " + audiosToSync + " more audios to be synced");
                overlay.Show(String.Format("<color=red>Syncing {0} more taunts with clients...</color>", audiosToSync));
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

        private static AudioClip GetAudio(string name)
        {
            foreach (var item in sessionTaunts.Values)
            {
                var clip = item.FirstOrDefault(x => x.name == name);
                if (clip != null) return clip;
            }

            return null;
        }
    }
}