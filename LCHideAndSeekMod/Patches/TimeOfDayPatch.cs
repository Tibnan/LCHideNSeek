using HarmonyLib;
using LCHideAndSeekMod.Core;

namespace LCHideAndSeekMod.Patches
{
    [HarmonyPatch(typeof(TimeOfDay))]
    internal class TimeOfDayPatch
    {
        [HarmonyPatch(nameof(TimeOfDay.UpdateProfitQuotaCurrentTime))]
        [HarmonyPrefix]
        public static bool StopUpdateProfitQuotaCurrentTime(TimeOfDay __instance)
        {
            return false;
        }

        [HarmonyPatch(nameof(TimeOfDay.SetShipLeaveEarlyClientRpc))]
        [HarmonyPrefix]
        public static bool StopShipLeaveEarly()
        {
            return !GameManager.Instance.ShipLeavingEarly;
        }
    }
}
