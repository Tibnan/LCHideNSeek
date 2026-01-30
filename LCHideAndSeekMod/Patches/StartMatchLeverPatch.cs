using HarmonyLib;
using LCHideAndSeekMod.Core;

namespace LCHideAndSeekMod.Patches
{
    [HarmonyPatch(typeof(StartMatchLever))]
    internal class StartMatchLeverPatch
    {
        [HarmonyPatch(nameof(StartMatchLever.LeverAnimation))]
        [HarmonyPrefix]
        public static bool CheckPlayerCount(StartMatchLever __instance)
        {
            ModBase.mls.LogWarning("Checking player count... " + (StartOfRound.Instance.connectedPlayersAmount + 1).ToString());
            bool canStart = StartOfRound.Instance.connectedPlayersAmount > 0;

            if (!canStart) GameNetworkManager.Instance.localPlayerController.gameObject.GetComponent<CustomUI>().ShowLocalMessage("<color=red>At least 2 players are required to start.</color>", 2);
            return canStart;
        }
    }
}
