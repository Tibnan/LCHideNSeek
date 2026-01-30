using GameNetcodeStuff;
using HarmonyLib;
using LCHideAndSeekMod.Core;
using System.Text.RegularExpressions;

namespace LCHideAndSeekMod.Patches
{
    [HarmonyPatch(typeof(Terminal))]
    internal class TerminalPatch
    {
        private protected static readonly Regex randomRegex = new Regex("(?i)r(a)?n(d)?o(m)?|rand|rnd");

        [HarmonyPatch(nameof(Terminal.OnSubmit))]
        [HarmonyPrefix]
        public static bool CheckForModKeyword(Terminal __instance)
        {
            if (StartOfRound.Instance.inShipPhase)
            {
                string parsedText = __instance.screenText.text.Substring(__instance.screenText.text.Length - __instance.textAdded).ToLower();
                ModBase.mls.LogInfo("PARSED SENTENCE:");
                ModBase.mls.LogInfo(parsedText);

                if (randomRegex.IsMatch(parsedText))
                {
                    int num = new System.Random().Next(1, 13);

                    while (num == 11 || num == 3)
                    {
                        num = new System.Random().Next(1, 13);
                    }

                    StartOfRound.Instance.ChangeLevelServerRpc(num, __instance.groupCredits);
                    __instance.screenText.text = "";
                    __instance.QuitTerminal();
                    return false;
                }
                else
                {
                    return true;
                }
            }
            else
            {
                return true;
            }
        }
    }
}
