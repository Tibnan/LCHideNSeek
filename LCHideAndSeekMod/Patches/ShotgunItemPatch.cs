using HarmonyLib;
using LCHideAndSeekMod.Core;
using UnityEngine;

namespace LCHideAndSeekMod.Patches
{
    [HarmonyPatch(typeof(ShotgunItem))]
    internal class ShotgunItemPatch
    {
        [HarmonyPatch(nameof(ShotgunItem.ShootGun))]
        [HarmonyPostfix]
        public static void ResetShells(ShotgunItem __instance)
        {
            __instance.shellsLoaded = 2;
        }

        [HarmonyPatch(nameof(ShotgunItem.ShootGun))]
        [HarmonyPostfix]
        public static void TryHitDoor(ShotgunItem __instance, ref Vector3 shotgunPosition, ref Vector3 shotgunForward)
        {
            RaycastHit hit;
            if (Physics.Raycast(new Ray(shotgunPosition, shotgunForward), out hit, 10f, 2816, QueryTriggerInteraction.Collide))
            {
                DoorLockShotgunInteract comp = hit.transform.GetComponentInChildren<DoorLockShotgunInteract>();
                if (comp != null)
                {
                    comp.Hit(__instance.playerHeldBy);
                }
            }
        }
    }
}
