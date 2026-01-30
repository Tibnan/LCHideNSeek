using System.Linq;
using HarmonyLib;
using LCHideAndSeekMod.Core;
using LCHideAndSeekMod.Extensions;

namespace LCHideAndSeekMod.Patches
{
    [HarmonyPatch(typeof(GrabbableObject))]
    public class GrabbableObjectPatch
    {
        [HarmonyPatch(nameof(GrabbableObject.LateUpdate))]
        [HarmonyPrefix]
        public static bool StopLateUpdate(GrabbableObject __instance)
        {
            if (!StartOfRound.Instance.inShipPhase)
            {
                return GameManager.Instance.Players.All(x => x.AsHNSPlayer().DisguiseObject != __instance);

                /*foreach (PlayerControllerB player in GameManager.Instance.Players)
                {
                    return player.AsHNSPlayer().DisguiseObject != __instance;
                }*/
            }
            return true;
        }
    }
}