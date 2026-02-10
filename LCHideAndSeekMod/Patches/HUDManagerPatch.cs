using System;
using System.Linq;
using HarmonyLib;
using LCHideAndSeekMod.Core.Configuration;
using System.Reflection;
using System.Text;
using GameNetcodeStuff;
using LCHideAndSeekMod.Core;
using LCHideAndSeekMod.Extensions;
using TMPro;
using UnityEngine;

namespace LCHideAndSeekMod.Patches
{
    [HarmonyPatch(typeof(HUDManager))]
    public class HUDManagerPatch
    {
        [HarmonyPatch(nameof(HUDManager.ApplyPenalty))]
        [HarmonyPrefix]
        public static bool StopPenalty(HUDManager __instance)
        {
            __instance.endgameStatsAnimator.enabled = false;
            __instance.endgameStatsAnimator.Rebind();
            __instance.endgameStatsAnimator.enabled = true;
            return false;
        }

        [HarmonyPatch("AddChatMessage")]
        [HarmonyPrefix]
        public static bool CheckWhisperMessage(ref string chatMessage, ref string nameOfUserWhoTyped, ref int playerWhoSent, ref bool dontRepeat)
        {
            ModBase.mls.LogError(String.Format("{0} from {1} playerID: {2}", chatMessage, nameOfUserWhoTyped, playerWhoSent));
            
            // /w Player #1 amogu
            if (chatMessage.StartsWith("/w "))
            {
                if (!StartOfRound.Instance.inShipPhase)
                {
                    if (GameNetworkManager.Instance.localPlayerController.AsHNSPlayer().Role == PlayerRole.Seeker || (playerWhoSent != -1 && StartOfRound.Instance.allPlayerScripts[playerWhoSent].AsHNSPlayer().Role == PlayerRole.Seeker))
                    {
                        return false;
                    }    
                }
                
                chatMessage = chatMessage.Remove(0, 3);
                //Player #1 amogu
                string targetPlayer = chatMessage.TakeWhile(c => c != ' ').ToArray().Aggregate("", (a, b) => a + b);
                //Player
                chatMessage = chatMessage.Replace(targetPlayer, "");
                
                ModBase.mls.LogError("Target player: " + targetPlayer); //Player

                if (GameNetworkManager.Instance.localPlayerController.playerUsername.ToLower().Contains(targetPlayer) || playerWhoSent == -1)
                {
                    AddWhisperMessage(chatMessage, nameOfUserWhoTyped, playerWhoSent, true);
                }
                
                return false;
            }

            return true;
        }

        [HarmonyPatch("AddPlayerChatMessageClientRpc")]
        [HarmonyPostfix]
        public static void ForceSendMessage(ref string chatMessage, ref int playerId)
        {
            if (playerId != -1)
            {
                if (Vector3.Distance(GameNetworkManager.Instance.localPlayerController.transform.position, StartOfRound.Instance.allPlayerScripts[playerId].transform.position) > 25f)
                {
                    typeof(HUDManager).GetMethod("AddChatMessage", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(HUDManager.Instance, new object[] { chatMessage, StartOfRound.Instance.allPlayerScripts[playerId].playerUsername, playerId, true });   
                }   
            }
        }

        private static void AddWhisperMessage(string chatMessage, string nameOfUserWhoTyped, int playerWhoSent, bool dontRepeat)
        {
            if (dontRepeat && HUDManager.Instance.lastChatMessage == chatMessage)
            {
                return;
            }
            if ((int)GameNetworkManager.Instance.localPlayerController.playerClientId == playerWhoSent)
            {
                return;
            }
            HUDManager.Instance.lastChatMessage = chatMessage;
            HUDManager.Instance.PingHUDElement(HUDManager.Instance.Chat, 4f, 1f, 0.2f);
            if (HUDManager.Instance.ChatMessageHistory.Count >= 4)
            {
                HUDManager.Instance.chatText.text.Remove(0, HUDManager.Instance.ChatMessageHistory[0].Length);
                HUDManager.Instance.ChatMessageHistory.Remove(HUDManager.Instance.ChatMessageHistory[0]);
            }
            StringBuilder stringBuilder = new StringBuilder(chatMessage);
            stringBuilder.Replace("[playerNum0]", StartOfRound.Instance.allPlayerScripts[0].playerUsername);
            stringBuilder.Replace("[playerNum1]", StartOfRound.Instance.allPlayerScripts[1].playerUsername);
            stringBuilder.Replace("[playerNum2]", StartOfRound.Instance.allPlayerScripts[2].playerUsername);
            stringBuilder.Replace("[playerNum3]", StartOfRound.Instance.allPlayerScripts[3].playerUsername);
            chatMessage = stringBuilder.ToString();
            string item;
            if (string.IsNullOrEmpty(nameOfUserWhoTyped))
            {
                item = "<color=#7069ff>" + chatMessage + "</color>";
            }
            else
            {
                item = string.Concat(new string[]
                {
                    "<color=#00FF00>",
                    nameOfUserWhoTyped,
                    ": ",
                    chatMessage,
                    "'</color>"
                });
            }
            HUDManager.Instance.ChatMessageHistory.Add(item);
            HUDManager.Instance.chatText.text = "";
            for (int i = 0; i < HUDManager.Instance.ChatMessageHistory.Count; i++)
            {
                TextMeshProUGUI textMeshProUGUI = HUDManager.Instance.chatText;
                textMeshProUGUI.text = textMeshProUGUI.text + "\n" + HUDManager.Instance.ChatMessageHistory[i];
            }
        }

        [HarmonyPatch("Update")]
        [HarmonyPrefix]
        public static bool Update(ref HUDElement ___Clock)
        {
            if (ConfigProcessor.Config.AlwaysShowClock)
            {
                ___Clock.targetAlpha = 1f;
            }
            if (ConfigProcessor.Config.QuickRefreshClock)
            {
                TimeOfDay.Instance.RefreshClockUI();
            }

            return true;
        }

        [HarmonyPatch(nameof(HUDManager.DisplayDaysLeft))]
        [HarmonyPrefix]
        public static bool StopDisplayDaysLeft(HUDManager __instance)
        {
            return false;
        }
    }
}
