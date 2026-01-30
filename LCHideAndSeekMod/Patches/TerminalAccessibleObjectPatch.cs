using HarmonyLib;

namespace LCHideAndSeekMod.Patches
{
    [HarmonyPatch(typeof(TerminalAccessibleObject))]
    public class TerminalAccessibleObjectPatch
    {
        [HarmonyPatch("Update")]
        [HarmonyPrefix]
        public static bool BlockOriginal(TerminalAccessibleObject __instance)
        {
            return __instance.mapRadarObject != null;
        }
    }
}