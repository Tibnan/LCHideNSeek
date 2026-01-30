using HarmonyLib;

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
    }
}
