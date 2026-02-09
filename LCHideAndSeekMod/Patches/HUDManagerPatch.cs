using System;
using HarmonyLib;
using LCHideAndSeekMod.Core.Configuration;
using LCHideAndSeekMod.Core;
using GameNetcodeStuff;
using System.Linq;
using Unity.Netcode;
using System.Reflection;
using System.Text;
using LCHideAndSeekMod.Enums;
using LCHideAndSeekMod.Extensions;
using TMPro;
using Unity.Collections;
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

        [HarmonyPatch(nameof(HUDManager.AddTextToChatOnServer))]
        [HarmonyPrefix]
        public static bool HandleWhisperMessage(ref string chatMessage, ref int playerId, HUDManager __instance)
        {
            PlayerControllerB playerSending = StartOfRound.Instance.allPlayerScripts[playerId];
            if (chatMessage.StartsWith("/w "))
            {
                string strippedMsg = chatMessage.Remove(0, 3);
                string targetPlayerName = strippedMsg.TakeWhile((c) => c != ' ').Aggregate("", (a, b) => a + b);

                ModBase.mls.LogError("Target: " + targetPlayerName);

                PlayerControllerB targetPlayer = null;
                foreach (PlayerControllerB player in StartOfRound.Instance.allPlayerScripts)
                {
                    if (player.playerUsername.ToLower().Contains(targetPlayerName.ToLower()))
                    {
                        ModBase.mls.LogError("Found target player");
                        targetPlayer = player;
                        break;
                    }
                }
                    
                if (targetPlayer == null)
                {
                    SendWhisper(strippedMsg, playerSending.playerClientId, ulong.MaxValue, WhisperFailReason.TargetNotFound);
                    return false;
                }
                    
                if (targetPlayer == playerSending)
                {
                    SendWhisper(strippedMsg, playerSending.playerClientId, targetPlayer.playerClientId, WhisperFailReason.SendingToSelf);
                    return false;
                }
                    
                if (!StartOfRound.Instance.inShipPhase)
                {
                    if (targetPlayer.AsHNSPlayer().Role == PlayerRole.Seeker)
                    {
                        SendWhisper(strippedMsg, playerSending.playerClientId, targetPlayer.playerClientId, WhisperFailReason.SendingToSeeker);
                        return false;
                    }
                    
                    if (playerSending.AsHNSPlayer().Role == PlayerRole.Seeker)
                    {
                        SendWhisper(strippedMsg, playerSending.playerClientId, targetPlayer.playerClientId, WhisperFailReason.SendingAsSeeker);
                        return false;
                    }
                }
                
                SendWhisper(strippedMsg, playerSending.playerClientId, targetPlayer.playerClientId);
                return false;
            }

            return true;
        }

        private static void SendWhisper(string msg, ulong playerSending, ulong targetPlayer, WhisperFailReason failReason = WhisperFailReason.NoError)
        {
            FastBufferWriter writer = new FastBufferWriter(sizeof(char) * msg.Length + sizeof(ulong) * 2 + sizeof(WhisperFailReason) + sizeof(int), Allocator.Temp, -1);
            writer.WriteValueSafe(msg.Length);
            foreach (char c in msg)
            {
                writer.WriteValueSafe(c);
            }
            writer.WriteValueSafe(playerSending);
            writer.WriteValueSafe(targetPlayer);
            writer.WriteValueSafe(failReason);
            
            if (NetworkManager.Singleton.IsServer)
            {
                if (failReason != WhisperFailReason.NoError)
                {
                    NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("Tibnan.hnsmod_" + "ClientWrongWhisper", StartOfRound.Instance.allPlayerScripts[playerSending].actualClientId, writer, NetworkDelivery.Reliable);
                }
                else
                {
                    NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("Tibnan.hnsmod_" + "ClientAddWhisper", StartOfRound.Instance.allPlayerScripts[targetPlayer].actualClientId, writer, NetworkDelivery.Reliable);
                    AddWhisperToChat(msg, playerSending, failReason);
                }
            }
            else
            {
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("Tibnan.hnsmod_" + "ServerAddWhisper", 0UL, writer, NetworkDelivery.Reliable);
            }
        }

        private static void AddWhisperToChat(string chatMessage, ulong playerSending, WhisperFailReason failReason = WhisperFailReason.NoError)
        {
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
                string item = "";

                string nameOfUserWhoTyped = StartOfRound.Instance.allPlayerScripts[playerSending].playerUsername;
                if (string.IsNullOrEmpty(nameOfUserWhoTyped))
                {
                    item = "<color=#7069ff>" + chatMessage + "</color>";
                }
                else
                {
                    if (failReason != WhisperFailReason.NoError)
                    {
                        switch (failReason)
                        {
                            case WhisperFailReason.SendingAsSeeker:
                            {
                                item = String.Format("<color=FF0000>{0}</color>", "You can't send whispers as the seeker.");
                                break;
                            }
                            case WhisperFailReason.SendingToSeeker:
                            {
                                item = String.Format("<color=FF0000>{0}</color>", "You can't send whispers to the seeker.");
                                break;
                            }
                            case WhisperFailReason.TargetNotFound:
                            {
                                item = String.Format("<color=FF0000>{0}</color>", "No whisper target was found.");
                                break;
                            }
                        }
                    }
                    else
                    {
                        item = string.Concat(new string[]
                        {
                            "<color=#FF0000>",
                            nameOfUserWhoTyped,
                            "</color>: <color=#00FF00>'",
                            chatMessage,
                            "'</color>"
                        });
                    }
                }
                HUDManager.Instance.ChatMessageHistory.Add(item);
                HUDManager.Instance.chatText.text = "";
                for (int i = 0; i < HUDManager.Instance.ChatMessageHistory.Count; i++)
                {
                    TextMeshProUGUI textMeshProUGUI = HUDManager.Instance.chatText;
                    textMeshProUGUI.text = textMeshProUGUI.text + "\n" + HUDManager.Instance.ChatMessageHistory[i];
                }
        }

        public static void ClientAddWhisper(ulong _, FastBufferReader reader)
        {
            reader.ReadValueSafe(out int length);
            string msg = "";
            for (int i = 0; i < length; i++)
            {
                reader.ReadValueSafe(out char c);
                msg += c;
            }
            reader.ReadValueSafe(out ulong playerSending);
            reader.ReadValueSafe(out ulong targetPlayer);
            reader.ReadValueSafe(out WhisperFailReason failReason);
            
            AddWhisperToChat(msg, playerSending, failReason);
        }

        public static void ServerAddWhisper(ulong _, FastBufferReader reader)
        {
            reader.ReadValueSafe(out int length);
            string msg = "";
            for (int i = 0; i < length; i++)
            {
                reader.ReadValueSafe(out char c);
                msg += c;
            }
            reader.ReadValueSafe(out ulong playerSending);
            reader.ReadValueSafe(out ulong targetPlayer);
            reader.ReadValueSafe(out WhisperFailReason failReason);
            
            SendWhisper(msg, playerSending, targetPlayer, failReason);
        }

        public static void ClientWrongWhisper(ulong _, FastBufferReader reader)
        {
            reader.ReadValueSafe(out int length);
            string msg = "";
            for (int i = 0; i < length; i++)
            {
                reader.ReadValueSafe(out char c);
                msg += c;
            }
            reader.ReadValueSafe(out ulong playerSending);
            reader.ReadValueSafe(out ulong targetPlayer);
            reader.ReadValueSafe(out WhisperFailReason failReason);
            
            AddWhisperToChat(msg, GameNetworkManager.Instance.localPlayerController.playerClientId, failReason);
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
