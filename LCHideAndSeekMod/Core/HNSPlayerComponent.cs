using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GameNetcodeStuff;
using LCHideAndSeekMod.Extensions;
using MoreCompany.Cosmetics;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace LCHideAndSeekMod.Core
{
    public enum PlayerRole { Hider, Seeker, None }
    public class HNSPlayerComponent : MonoBehaviour
    {
        public PlayerRole Role = PlayerRole.None;
        private float seekerChance = 0.5f;
        private GrabbableObject disguise;
        private Vector3 origRotationOffset;
        private Quaternion rotOffset;
        private bool disguiseLocked = false;
        
        private AudioSource disguiseTauntAudio;
        private List<AudioClip> disguiseAudios;

        public PlayerControllerB player;

        public void Awake()
        {
            this.player = GetComponent<PlayerControllerB>();
            this.disguiseTauntAudio = this.player.gameObject.AddComponent<AudioSource>();
        }

        public void Update()
        {
            if (!player.isPlayerDead && this.IsDisguised)
            {
                this.disguise.targetFloorPosition = player.transform.position;
                this.disguise.transform.position = player.transform.position;

                if (!this.disguiseLocked)
                {
                    Vector3 rot = this.disguise.transform.rotation.eulerAngles;
                    rot.y = player.transform.rotation.eulerAngles.y;
                    this.disguise.transform.rotation = Quaternion.Euler(rot);   
                }
            }
        }

        public void SetDisguised(GrabbableObject disguise)
        {
            if (!this.IsDisguised)
            {
                FastBufferWriter writer = new FastBufferWriter(sizeof(ulong) * 2, Allocator.Temp, -1);
                writer.WriteValueSafe<ulong>(player.playerClientId);
                writer.WriteValueSafe<ulong>(disguise.NetworkObjectId);
                if (NetworkManager.Singleton.IsServer)
                {
                    NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("Tibnan.hnsmod_" + "DisguiseClient", writer, NetworkDelivery.Reliable);
                    SetPlayerDisguised(disguise);
                }
                else
                {
                    NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("Tibnan.hnsmod_" + "ServerDisguiseClient", 0UL, writer, NetworkDelivery.Reliable);
                }
            }
        }

        private void SetPlayerDisguised(GrabbableObject disguise)
        {
            this.player.DropAllHeldItems();
            this.disguise = disguise;
            this.disguise.grabbable = false;
            this.origRotationOffset = this.disguise.itemProperties.rotationOffset;
            this.disguiseAudios = this.AudiosInGrabbable(disguise);
            
            Quaternion startQ = disguise.transform.rotation;
            Quaternion forwardQ = Quaternion.FromToRotation(player.transform.forward, disguise.transform.forward);
            Vector3 rotatedRightV = forwardQ * player.transform.right;
            Quaternion rightQ = Quaternion.FromToRotation(rotatedRightV, disguise.transform.right);
            Quaternion finalQ = rightQ * forwardQ /** startQ*/;
            rotOffset = finalQ;

            /*this.disguise.transform.rotation = finalQ * this.disguise.transform.rotation;
            this.disguise.itemProperties.rotationOffset = this.disguise.transform.localRotation.eulerAngles;
            */
            
            this.disguise.parentObject = player.transform;
            this.SetPlayerMeshes(false);
        }

        public void SetUndisguised()
        {
            if (this.IsDisguised)
            {
                FastBufferWriter writer = new FastBufferWriter(sizeof(ulong), Allocator.Temp, -1);
                writer.WriteValueSafe<ulong>(player.playerClientId);
                if (NetworkManager.Singleton.IsServer)
                {
                    NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("Tibnan.hnsmod_" + "UnDisguiseClient", writer, NetworkDelivery.Reliable);
                    SetPlayerUnDisguised();
                }
                else
                {
                    NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("Tibnan.hnsmod_" + "ServerUnDisguiseClient", 0UL, writer, NetworkDelivery.Reliable);
                }
            }
        }

        private void SetPlayerUnDisguised()
        {
            this.disguise.startFallingPosition = this.disguise.transform.localPosition;
            this.disguise.FallToGround(false, false, this.disguise.transform.localPosition + Vector3.up * 0.5F);
            this.disguise.parentObject = null;
            this.disguise.itemProperties.rotationOffset = origRotationOffset;
            this.SetRotationLock(false);
            this.disguise.grabbable = true;
            this.disguise = null;
            this.SetPlayerMeshes(true);
        }

        public void ToggleDisguiseRotation()
        {
            SetDisguiseRotationLock(!this.disguiseLocked);
        }

        private void SetDisguiseRotationLock(bool enable)
        {
            FastBufferWriter writer = new FastBufferWriter(sizeof(ulong) + sizeof(bool), Allocator.Temp, -1);
            writer.WriteValueSafe<ulong>(this.player.playerClientId);
            writer.WriteValueSafe<bool>(enable);
            if (NetworkManager.Singleton.IsServer)
            {
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("Tibnan.hnsmod_" + "ClientLockDisguiseRot", writer, NetworkDelivery.Reliable);
                SetRotationLock(enable);
            }
            else
            {
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("Tibnan.hnsmod_" + "ServerLockDisguiseRot", 0UL, writer, NetworkDelivery.Reliable);
            }
        }

        private void SetRotationLock(bool enable)
        {
            if (this.IsDisguised)
            {
                this.disguiseLocked = enable;
            }
        }

        public static void DisguiseClient(ulong _, FastBufferReader reader)
        {
            ulong playerID;
            ulong objectID;
            
            reader.ReadValueSafe<ulong>(out playerID);
            reader.ReadValueSafe<ulong>(out objectID);

            var item = NetworkManager.Singleton.SpawnManager.SpawnedObjects[objectID].gameObject.GetComponent<GrabbableObject>();
            
            StartOfRound.Instance.allPlayerScripts[playerID].AsHNSPlayer().SetPlayerDisguised(item);
        }

        public static void ServerDisguiseClient(ulong _, FastBufferReader reader)
        {
            ulong playerID;
            ulong objectID;
            
            reader.ReadValueSafe<ulong>(out playerID);
            reader.ReadValueSafe<ulong>(out objectID);
            
            StartOfRound.Instance.allPlayerScripts[playerID].AsHNSPlayer().SetDisguised(NetworkManager.Singleton.SpawnManager.SpawnedObjects[objectID].gameObject.GetComponent<GrabbableObject>());
        }

        public static void UnDisguiseClient(ulong _, FastBufferReader reader)
        {
            ulong playerID;
            
            reader.ReadValueSafe<ulong>(out playerID);
            
            StartOfRound.Instance.allPlayerScripts[playerID].AsHNSPlayer().SetPlayerUnDisguised();
        }

        public static void ServerUnDisguiseClient(ulong _, FastBufferReader reader)
        {
            ulong playerID;
            
            reader.ReadValueSafe<ulong>(out playerID);
            
            StartOfRound.Instance.allPlayerScripts[playerID].AsHNSPlayer().SetUndisguised();
        }

        public static void ClientLockDisguiseRotation(ulong _, FastBufferReader reader)
        {
            ulong playerID;
            bool locked;
            
            reader.ReadValueSafe<ulong>(out playerID);
            reader.ReadValueSafe<bool>(out locked);
            
            StartOfRound.Instance.allPlayerScripts[playerID].AsHNSPlayer().SetRotationLock(locked);
        }

        public static void ServerLockDisguiseRotation(ulong _, FastBufferReader reader)
        {
            ulong playerID;
            bool locked;

            reader.ReadValueSafe<ulong>(out playerID);
            reader.ReadValueSafe<bool>(out locked);
            
            StartOfRound.Instance.allPlayerScripts[playerID].AsHNSPlayer().SetRotationLock(locked);

            FastBufferWriter writer = new FastBufferWriter(sizeof(ulong) + sizeof(bool), Allocator.Temp, -1);
            writer.WriteValueSafe<ulong>(playerID);
            writer.WriteValueSafe<bool>(locked);
            
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("Tibnan.hnsmod_" + "ClientLockDisguiseRot", writer, NetworkDelivery.Reliable);
        }

        public void SetPlayerMeshes(bool enable)
        {
            player.thisPlayerModel.enabled = enable;
            if (GameNetworkManager.Instance.localPlayerController == this.player)
            {
                player.thisPlayerModelArms.enabled = enable;
            }
            else
            {
                player.usernameBillboardText.enabled = enable;
            }
            player.thisPlayerModelLOD1.enabled = enable;
            player.thisPlayerModelLOD2.enabled = enable;
            player.playerBetaBadgeMesh.enabled = enable;
            player.playerBadgeMesh.gameObject.GetComponent<MeshRenderer>().enabled = enable;

            if (ModBase.MoreCompanyPresent)
            {
                SetMCMeshes(enable);
            }
        }

        private void SetMCMeshes(bool enable)
        {
            if (player.transform
                .Find("ScavengerModel")
                .Find("metarig")
                .gameObject.TryGetComponent<CosmeticApplication>(out CosmeticApplication cosmetic))
            {
                foreach (CosmeticInstance instance in cosmetic.spawnedCosmetics)
                {
                    instance.gameObject.SetActive(enable);
                }
            }
        }

        private List<AudioClip> AudiosInGrabbable(GrabbableObject grabbableObject)
        {
            List<AudioClip> clips = new List<AudioClip>();

            Type type = grabbableObject.GetType();

            foreach (var field in type.GetFields(BindingFlags.Public
                                                        | BindingFlags.NonPublic
                                                        | BindingFlags.Instance))
            {
                if (field.FieldType == typeof(AudioClip))
                {
                    AudioClip clip = field.GetValue(grabbableObject) as AudioClip;

                    if (clip != null)
                    {
                        clips.Add(clip);
                    }
                }
            }

            ModBase.mls.LogError(String.Format("Got {0} audio clips associated with {1}.", clips.Count, grabbableObject.itemProperties.itemName));
            return clips;
        }

        public void PlayRandomTaunt()
        {
            if (this.IsDisguised && this.DisguiseHasAudio)
            {
                this.disguiseTauntAudio.PlayOneShot(this.disguiseAudios.ElementAt(new System.Random().Next(0, this.disguiseAudios.Count)));   
            }
        }

        public float SeekerChance
        {
            get { return this.seekerChance; }
            set { this.seekerChance = value; }
        }

        public bool IsDisguised
        {
            get { return disguise != null; }
        }

        public bool DisguiseUnRotatable
        {
            get { return this.disguiseLocked; }
        }

        public string DisguiseName
        {
            get { return this.disguise.itemProperties.itemName; }
        }

        public GrabbableObject DisguiseObject
        {
            get { return this.disguise; }
        }

        public bool DisguiseHasAudio
        {
            get { return this.disguiseAudios.Count > 0; }
        }
    }
}
