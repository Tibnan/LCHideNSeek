using Unity.Netcode;
using HarmonyLib;
using LCHideAndSeekMod.Core;
using LCHideAndSeekMod.Core.PlayerStats;
using LCHideAndSeekMod.Core.Configuration;
using LCHideAndSeekMod.Taunts;

namespace LCHideAndSeekMod.Patches
{
    [HarmonyPatch(typeof(GameNetworkManager))]
    internal class GameNetworkManagerPatch
    {
        [HarmonyPatch("Start")]
        [HarmonyPostfix]
        public static void AddPrefabs(ref GameNetworkManager __instance)
        {
            __instance.gameObject.GetComponent<NetworkManager>().AddNetworkPrefab(ModBase.TPMine);
        }

        [HarmonyPatch(nameof(GameNetworkManager.Disconnect))]
        [HarmonyPrefix]
        public static void Reset()
        {
            HNSValues.TPMines.Clear();
            GameManager.Instance = new GameManager();
            GameManager.RoundCount = 1;
            PlayerStatManager.Instance = null;
            ConfigProcessor.Reset();
            PlayerStatManager.Reset();
            TauntAudioHandler.Reset();
            HNSValues.FirstWeaponReceived = false;
            ConfigProcessor.ServerConfigurationChanged -= PlayerControllerBPatch.RunInitSyncTasks;
        }
    }
}
