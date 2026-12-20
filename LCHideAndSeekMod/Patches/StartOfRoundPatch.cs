using HarmonyLib;
using LCHideAndSeekMod.Core;
using Unity.Netcode;
using GameNetcodeStuff;
using UnityEngine;
using System;
using LCHideAndSeekMod.Core.Configuration;
using LCHideAndSeekMod.Taunts;

namespace LCHideAndSeekMod.Patches
{
    [HarmonyPatch(typeof(StartOfRound))]    
    internal class StartOfRoundPatch
    {
        [HarmonyPatch(nameof(StartOfRound.StartGame))]
        [HarmonyPrefix]
        public static void SyncAudiosToClients()
        {
            if (NetworkManager.Singleton.IsServer)
            {
                ModBase.Instance.StartCoroutine(TauntAudioHandler.SyncAudiosToClients());
            }
        }
        
        [HarmonyPatch(nameof(StartOfRound.StartGame))]
        [HarmonyPostfix]
        public static void StartHNS(StartOfRound __instance)
        {
            StartOfRound.Instance.currentLevel.Enemies.ForEach(x => x.enemyType.spawningDisabled = true);

            if (NetworkManager.Singleton.IsServer)
            {
                GameManager.StartGame(StartOfRound.Instance.connectedPlayersAmount);
            }
        }

        [HarmonyPatch(nameof(StartOfRound.EndOfGameClientRpc))]
        [HarmonyPostfix]
        public static void ResetPlayers(StartOfRound __instance)
        {
            foreach (PlayerControllerB player in StartOfRound.Instance.allPlayerScripts)
            {
                HNSPlayerComponent hnsComp = player.gameObject.GetComponent<HNSPlayerComponent>();
                if (hnsComp != null) hnsComp.Role = PlayerRole.None;
            }
            TimeOfDay.Instance.timeUntilDeadline = 1080F * 3F;
            HNSValues.TPMines.Clear();
            HNSValues.FirstWeaponReceived = false;
        }

        [HarmonyPatch(nameof(StartOfRound.ShipLeaveAutomatically))]
        [HarmonyPrefix]
        public static void GrabShipLeaveTime(ref bool leavingOnMidnight)
        {
            //GameManager.Instance.ShipLeavingTime = Utils.CalcTime(TimeOfDay.Instance.normalizedTimeOfDay + (leavingOnMidnight ? 0f : 0.2f), TimeOfDay.Instance.numberOfHours);
            GameManager.Instance.ShipLeavingEarly = true;
        }

        [HarmonyPatch("OnShipLandedMiscEvents")]
        [HarmonyPostfix]
        public static void AddDoorComponents()
        {
            ModBase.mls.LogInfo("Adding door interact components.");
            DoorLock[] locks = GameObject.FindObjectsOfType<DoorLock>();

            foreach (DoorLock dLock in locks)
            {
                dLock.gameObject.AddComponent<DoorLockShotgunInteract>();
            }

            if (ConfigProcessor.Config.TPToEntranceEnabled)
            {
                RoundManager.FindMainEntranceScript().TeleportPlayer();   
            }
        }

        [HarmonyPatch(nameof(StartOfRound.ReviveDeadPlayers))]
        [HarmonyPostfix]
        public static void SwitchSuits()
        {
            UnlockableSuit.SwitchSuitForAllPlayers(0);

            if (ConfigProcessor.Config.StatsEnabled)
            {
                try
                {
                    EndGameStatsUI.Instance.Display();
                }
                catch (Exception ex)
                {
                    return;
                }
            }
        }

        [HarmonyPatch(nameof(StartOfRound.OnClientConnect))]
        [HarmonyPostfix]
        public static void SendServerConfiguration(ref ulong clientId)
        {
            if (NetworkManager.Singleton.IsServer)
            {
                GameNetworkManager.Instance.StartCoroutine(ConfigProcessor.Config.TransferConfigTo(clientId));
            }
        }

        [HarmonyPatch(nameof(StartOfRound.OnClientDisconnect))]
        [HarmonyPostfix]
        public static void SubtractRemainingSyncCount(ref ulong clientId)
        {
            TauntAudioHandler.SubtractIncomingAudioCount(clientId);
        }
    }
}
