using System;
using System.Collections;
using GameNetcodeStuff;
using HarmonyLib;
using LCHideAndSeekMod.Core;
using LCHideAndSeekMod.Core.PlayerStats;
using LCHideAndSeekMod.Core.Configuration;
using System.Reflection;
using LCHideAndSeekMod.Enums;
using LCHideAndSeekMod.Extensions;
using LCHideAndSeekMod.Taunts;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LCHideAndSeekMod.Patches
{
    [HarmonyPatch(typeof(PlayerControllerB))]
    public static class PlayerControllerBPatch
    {
        private static bool controlsAdded = false;
        private static bool holdCompleted = false;
        
        [HarmonyPatch(nameof(PlayerControllerB.ConnectClientToPlayerObject))]
        [HarmonyPostfix]
        public static void Setup(PlayerControllerB __instance)
        {
            __instance.gameObject.AddComponent<CustomUI>();

            GameObject hud = GameObject.Instantiate<GameObject>(ConfigProcessor.Config.EndGameUIStyle == EndGameUIStyle.Blue ? ModBase.EndOfGameStatsBlue : ModBase.EndOfGameStatsOrange);
            hud.AddComponent<EndGameStatsUI>();

            GameObject tauntMenu = GameObject.Instantiate<GameObject>(ModBase.TauntMenuPrefab);
            tauntMenu.AddComponent<TauntMenuScript>();

            if (NetworkManager.Singleton.IsServer)
            {
                __instance.gameObject.AddComponent<TauntSyncOverlay>();
                
                MethodInfo info = typeof(StartOfRound).GetMethod("SpawnUnlockable", BindingFlags.NonPublic | BindingFlags.Instance);
                for (int i = 1; i < 8; i++)
                {
                    if (i < 4)
                    {
                        info.Invoke(StartOfRound.Instance, new object[] { i, false });
                    }
                    else
                    {
                        info.Invoke(StartOfRound.Instance, new object[] { i + 20, false });
                    }
                }
                
                NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("Tibnan.hnsmod_" + "ServerLockDoor", new CustomMessagingManager.HandleNamedMessageDelegate(KeyItemPatch.ServerTransmitDoorLock));
                NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("Tibnan.hnsmod_" + "ServerDisguiseClient", new CustomMessagingManager.HandleNamedMessageDelegate(HNSPlayerComponent.ServerDisguiseClient));
                NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("Tibnan.hnsmod_" + "ServerUnDisguiseClient", new CustomMessagingManager.HandleNamedMessageDelegate(HNSPlayerComponent.ServerUnDisguiseClient));
                NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("Tibnan.hnsmod_" + "ServerLockDisguiseRot", new CustomMessagingManager.HandleNamedMessageDelegate(HNSPlayerComponent.ServerLockDisguiseRotation));
                NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("Tibnan.hnsmod_" + "ServerPlayTaunt", new CustomMessagingManager.HandleNamedMessageDelegate(HNSPlayerComponent.ServerPlayTaunt));
                NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("Tibnan.hnsmod_" + "ServerReceiveTauntAudio", new CustomMessagingManager.HandleNamedMessageDelegate(TauntAudioHandler.ReceiveTauntAudio));
                NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("Tibnan.hnsmod_" + "ServerReceiveTauntAudioCount", new CustomMessagingManager.HandleNamedMessageDelegate(TauntAudioHandler.ServerReceiveTauntAudioCount));
                NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("Tibnan.hnsmod_" + "ServerReceiveTauntPlayRequest", new CustomMessagingManager.HandleNamedMessageDelegate(TauntAudioHandler.ServerReceiveTauntPlayRequest));
            }
            else
            {
                NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("Tibnan.hnsmod_" + "ClientReceivesRoleMSG", new CustomMessagingManager.HandleNamedMessageDelegate(GameManager.SetRole));
                NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("Tibnan.hnsmod_" + "ClientRefreshPlayerComps", new CustomMessagingManager.HandleNamedMessageDelegate(GameManager.RefreshPlayerComps));
                NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("Tibnan.hnsmod_" + "ShowRoles", new CustomMessagingManager.HandleNamedMessageDelegate(GameManager.ShowRoles));
                NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("Tibnan.hnsmod_" + "EndGame", new CustomMessagingManager.HandleNamedMessageDelegate(GameManager.EndGameClient));
                NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("Tibnan.hnsmod_" + "ShotgunSpawned", new CustomMessagingManager.HandleNamedMessageDelegate(GameManager.GrabWeaponIfSeeker));
                NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("Tibnan.hnsmod_" + "ClientReceivesBroadcastMsg", new CustomMessagingManager.HandleNamedMessageDelegate(CustomUI.ProcessBroadcastMessage));
                NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("Tibnan.hnsmod_" + "RecalcTime", new CustomMessagingManager.HandleNamedMessageDelegate(GameManager.RecalcTime));
                NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("Tibnan.hnsmod_" + "ClientSwitchSuits", new CustomMessagingManager.HandleNamedMessageDelegate(GameManager.ClientSwitchSuits));
                NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("Tibnan.hnsmod_" + "TPMineSpawned", new CustomMessagingManager.HandleNamedMessageDelegate(LandminePatch.AddMineToList));
                NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("Tibnan.hnsmod_" + "DoorLocked", new CustomMessagingManager.HandleNamedMessageDelegate(KeyItemPatch.ClientLockDoor));
                NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("Tibnan.hnsmod_" + "ClientReceivePlayerStats", new CustomMessagingManager.HandleNamedMessageDelegate(PlayerStatManager.ClientSetPlayerStats));
                NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("Tibnan.hnsmod_" + "ClientReceiveServerConfig", new CustomMessagingManager.HandleNamedMessageDelegate(ConfigProcessor.ClientSetServerConfig));
                NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("Tibnan.hnsmod_" + "DisguiseClient", new CustomMessagingManager.HandleNamedMessageDelegate(HNSPlayerComponent.DisguiseClient));
                NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("Tibnan.hnsmod_" + "UnDisguiseClient", new CustomMessagingManager.HandleNamedMessageDelegate(HNSPlayerComponent.UnDisguiseClient));
                NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("Tibnan.hnsmod_" + "ClientLockDisguiseRot", new CustomMessagingManager.HandleNamedMessageDelegate(HNSPlayerComponent.ClientLockDisguiseRotation));
                NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("Tibnan.hnsmod_" + "ClientPlayRandomTaunt", new CustomMessagingManager.HandleNamedMessageDelegate(HNSPlayerComponent.ClientPlayTaunt));
                NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("Tibnan.hnsmod_" + "ClientPlayTaunt", new CustomMessagingManager.HandleNamedMessageDelegate(TauntAudioHandler.ClientPlayTaunt));
                NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("Tibnan.hnsmod_" + "ClientReceiveTauntAudio", new CustomMessagingManager.HandleNamedMessageDelegate(TauntAudioHandler.ReceiveTauntAudio));
            }

            EditControls();
            
            if (NetworkManager.Singleton.IsServer)
            {
                CacheCustomAudios();
            }
            else
            {
                ConfigProcessor.ServerConfigurationChanged += () =>
                {
                    CacheCustomAudios();
                    ChangeControls();
                    BeginTauntSyncToServer();
                };
            }
            
            if (ConfigProcessor.Config.DisplayWarning)
            {
                HUDManager.Instance.DisplayTip("Caution", string.Format("Playing Hide n Seek. Several core gameplay features disabled.\nVersion: {0}", ModBase.Version));
            }

            
            /*
             * 0-Orange suit
             * 1-Green suit
             * 2-Hazard suit
             * 3-Pajama suit
             * 24-Purple suit
             * 25-Bee suit
             * 26-Bunny suit
             *
             */
        }

        [HarmonyPatch(nameof(PlayerControllerB.KillPlayer))]
        [HarmonyPrefix]
        public static bool StopKillPlayer()
        {
            HNSPlayerComponent comp = GameNetworkManager.Instance.localPlayerController.gameObject.GetComponent<HNSPlayerComponent>();
            
            if (comp.Role == PlayerRole.Hider) comp.SetUndisguised();
            
            return (comp.Role == PlayerRole.Hider) || (comp.Role == PlayerRole.Seeker && ConfigProcessor.Config.CanSeekerDie);
            //return ConfigProcessor.Config.CanSeekerDie;
        }
        
        private static void OnDiscard(InputAction.CallbackContext context)
        {
            if (!ConfigProcessor.Config.DisguiseEnabled || holdCompleted)
            {
                return;
            }
            
            if (!StartOfRound.Instance.inShipPhase)
            {
                HNSPlayerComponent component = GameNetworkManager.Instance.localPlayerController.AsHNSPlayer();

                if (component.Role == PlayerRole.Seeker) return;
                
                component.SetUndisguised();
            }  
        }

        private static void LockDisguiseRotation(InputAction.CallbackContext context)
        {
            if (!ConfigProcessor.Config.DisguiseEnabled) return;
            
            holdCompleted = true;

            if (!StartOfRound.Instance.inShipPhase)
            {
                GameNetworkManager.Instance.localPlayerController.AsHNSPlayer().ToggleDisguiseRotation();
            }
        }
        
        private static void OnItemGrab(InputAction.CallbackContext context)
        {
            if (!ConfigProcessor.Config.DisguiseEnabled || holdCompleted)
            {
                holdCompleted = false;
                return;
            }

            GameNetworkManager.Instance.StartCoroutine(WaitForUndisguiseCoroutine());
        }

        private static IEnumerator WaitForUndisguiseCoroutine()
        {
            if (!StartOfRound.Instance.inShipPhase)
            {
                PlayerControllerB player = GameNetworkManager.Instance.localPlayerController;
                HNSPlayerComponent hnsPlayer = player.AsHNSPlayer();
                
                if (hnsPlayer.Role != PlayerRole.Seeker)
                {
                    RaycastHit hit;
                    if (Physics.Raycast(player.gameplayCamera.transform.position, player.gameplayCamera.transform.forward, out hit, 5F, 1073742656) &&
                        hit.collider.gameObject.layer != 8 &&
                        hit.collider.tag == "PhysicsProp")
                    {
                        {
                            if (GameObjectExtensions.TryGetComponent<GrabbableObject>(hit.collider.gameObject, out GrabbableObject item) && item.grabbable)
                            {
                                item.grabbable = false;
                                yield return new WaitUntil(() => !hnsPlayer.IsDisguised);
                                hnsPlayer.SetDisguised(item);
                            }   
                        }
                    }
                }    
            }
        }

        private static void PlayTauntAudio(InputAction.CallbackContext ctx)
        {
            if (!StartOfRound.Instance.inShipPhase)
            {
                GameNetworkManager.Instance.localPlayerController.AsHNSPlayer().PlayRandomTaunt();
            }
        }

        private static void ToggleTauntMenu(InputAction.CallbackContext ctx)
        {
            TauntMenuScript.Instance.Toggle();
        }

        private static void CacheCustomAudios()
        {
            if (ConfigProcessor.Config.UseCustomTaunts)
            {
                TauntAudioHandler.AddOwnTaunts();   
            }
        }

        private static void BeginTauntSyncToServer()
        {
            if (!NetworkManager.Singleton.IsServer && ConfigProcessor.Config.UseCustomTaunts)
            {
                TauntAudioHandler.SyncAudiosToServer();
            }
        }

        private static void EditControls()
        {
            if (!controlsAdded)
            {
                var map = IngamePlayerSettings.Instance.playerInput.actions.FindActionMap("Movement", false);
            
                map.Disable();

                try
                {
                    var action = map.AddAction("Disguise", InputActionType.Button);
                    action.AddBinding("<Keyboard>/h").WithInteraction("Hold(duration=0.5)");
                    action.canceled += OnDiscard;
                    action.canceled += OnItemGrab;
                    action.performed += LockDisguiseRotation;

                    var tauntAction = map.AddAction("Taunt", InputActionType.Button);
                    tauntAction.AddBinding("<Keyboard>/x");

                    /*if (ConfigProcessor.Config.UseCustomTaunts)
                    {
                        tauntAction.performed += ToggleTauntMenu;
                    }
                    else tauntAction.performed += PlayTauntAudio;*/

                    //tauntAction.performed += ToggleTauntMenu;
                    tauntAction.performed += PlayTauntAudio;
                }
                catch (System.Exception ex)
                {
                    ModBase.mls.LogError(String.Format("Error when editing controls for player: {0}", ex.Message));
                }
                finally
                {
                    map.Enable();    
                }
                
                controlsAdded = true;
            }
        }

        private static void ChangeControls()
        {
            var map = IngamePlayerSettings.Instance.playerInput.actions.FindActionMap("Movement", false);
            map.Disable();

            var tauntAction = map.FindAction("Taunt");
            tauntAction.performed -= PlayTauntAudio;
            tauntAction.performed -= ToggleTauntMenu;

            if (ConfigProcessor.Config.UseCustomTaunts)
            {
                tauntAction.performed += ToggleTauntMenu;
            }
            else tauntAction.performed += PlayTauntAudio;
            
            map.Enable();
        }

        [HarmonyPatch("BeginGrabObject")]
        [HarmonyPrefix]
        public static bool StopGrabObject(PlayerControllerB __instance)
        {
            HNSPlayerComponent hnsPlayer = __instance.AsHNSPlayer();
            return StartOfRound.Instance.inShipPhase || !hnsPlayer.IsDisguised;
        }
    }
}
