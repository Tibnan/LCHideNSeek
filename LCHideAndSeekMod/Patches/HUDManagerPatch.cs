using HarmonyLib;
using LCHideAndSeekMod.Core.Configuration;
using LCHideAndSeekMod.Core;
using GameNetcodeStuff;
using System.Linq;
using Unity.Netcode;
using System.Reflection;
using System.Text;
using TMPro;

namespace LCHideAndSeekMod.Patches
{
    [HarmonyPatch(typeof(HUDManager))]
    internal class HUDManagerPatch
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

        public static void AddRemoteChatMsg(ulong _, FastBufferReader reader)
        {
            int count;
            string msg = "";
            ulong sender;
            ulong receiver;

            reader.ReadValueSafe(out count);
            for (int i = 0; i < count; i++)
            {
                char c;
                reader.ReadValueSafe(out c);
                msg += c;
            }
            reader.ReadValueSafe<ulong>(out sender);
            reader.ReadValueSafe<ulong>(out receiver);


            PlayerControllerB playerSending = StartOfRound.Instance.allPlayerScripts.FirstOrDefault(x => x.playerClientId == sender);

            typeof(HUDManager).GetMethod("AddChatMessage", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(HUDManager.Instance, new object[] { receiver == ulong.MaxValue ? msg : "/w" + msg, playerSending.playerUsername, playerSending.playerClientId, false });
        }

        [HarmonyPatch("AddChatMessage")]
        [HarmonyPrefix]
        public static bool StopTextChatSrv(ref string chatMessage, ref string nameOfUserWhoTyped, ref int playerWhoSent, ref bool dontRepeat, HUDManager __instance)
        {
            if (!StartOfRound.Instance.inShipPhase && GameNetworkManager.Instance.localPlayerController.GetComponent<HNSPlayerComponent>()?.Role == PlayerRole.Seeker) return false;

            //if (!StartOfRound.Instance.inShipPhase || (GameNetworkManager.Instance.localPlayerController.gameObject.GetComponent<HNSPlayerComponent>()?.Role == PlayerRole.Hider)) return false;


            if (__instance.lastChatMessage == chatMessage)
            {
                return false;
            }
            __instance.lastChatMessage = chatMessage;
            __instance.PingHUDElement(__instance.Chat, 4f, 1f, 0.2f);
            if (__instance.ChatMessageHistory.Count >= 4)
            {
                __instance.chatText.text.Remove(0, __instance.ChatMessageHistory[0].Length);
                __instance.ChatMessageHistory.Remove(__instance.ChatMessageHistory[0]);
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
            else //#00ff00
            {
                item = string.Concat(new string[]
                {
                "<color=#FF0000>",
                nameOfUserWhoTyped,
                chatMessage.StartsWith("/w") ? "</color>: <color=#00FF00>'" : "</color>: <color=#FFFF00>'",
                chatMessage.Replace("/w", ""),
                "'</color>"
                });
            }
            __instance.ChatMessageHistory.Add(item);
            __instance.chatText.text = "";
            for (int i = 0; i < __instance.ChatMessageHistory.Count; i++)
            {
                TextMeshProUGUI textMeshProUGUI = __instance.chatText;
                textMeshProUGUI.text = textMeshProUGUI.text + "\n" + __instance.ChatMessageHistory[i];
            }

            return false;
        }

        [HarmonyPatch(nameof(HUDManager.AddTextToChatOnServer))]
        [HarmonyPrefix]
        public static bool StopTextChatSrv2(ref string chatMessage, ref int playerId)
        {
            if (playerId == -1) return true;

            PlayerControllerB playerSending = StartOfRound.Instance.allPlayerScripts[playerId];

            //ModBase.mls.LogError("Chat msg from: " + playerSending.playerUsername + " " + chatMessage + " " + StartOfRound.Instance.inShipPhase);

            if (StartOfRound.Instance.inShipPhase || playerSending.gameObject.GetComponent<HNSPlayerComponent>()?.Role != PlayerRole.Seeker)
            {
                if (chatMessage.StartsWith("/w "))
                {
                    string name = chatMessage.Substring(3).TakeWhile(c => c != ' ').ToArray().Aggregate("", (a, b) => a + b);

                    ModBase.mls.LogError(name);

                    PlayerControllerB playerToSend = null;
                    foreach (PlayerControllerB player in StartOfRound.Instance.allPlayerScripts)
                    {
                        if (player.playerUsername.ToLower().Contains(name.ToLower()))
                        {
                            playerToSend = player;
                            break;
                        }
                    }

                    //ModBase.mls.LogError("Whisper message to: " + (playerToSend == null ? "null" : playerToSend.playerUsername));

                    if (!StartOfRound.Instance.inShipPhase && (playerToSend == null || playerToSend == playerSending || playerToSend.gameObject.GetComponent<HNSPlayerComponent>()?.Role != PlayerRole.Hider)) return false;

                    string msg = chatMessage.Replace("/w ", "").Replace(name + " ", "");


                    if (playerToSend == GameNetworkManager.Instance.localPlayerController)
                    {
                        typeof(HUDManager).GetMethod("AddChatMessage", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(HUDManager.Instance, new object[] { "/w" + msg, playerSending.playerUsername, playerSending.playerClientId, false });
                        return false; //?
                    }


                    FastBufferWriter writer = new FastBufferWriter(sizeof(int) + msg.Length * sizeof(char) + sizeof(ulong) * 2, Unity.Collections.Allocator.Temp, -1);
                    writer.WriteValueSafe(msg.Length);
                    foreach (char c in msg)
                    {
                        writer.WriteValueSafe(c);
                    }

                    writer.WriteValueSafe(playerSending.playerClientId);
                    writer.WriteValueSafe(playerToSend.playerClientId);
                    if (NetworkManager.Singleton.IsServer)
                    {
                        NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("Tibnan.hnsmod_" + "ClientAddRemoteTextMsg", playerToSend.actualClientId, writer, NetworkDelivery.Reliable);
                    }
                    else
                    {
                        NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("Tibnan.hnsmod_" + "RequestRemoteMsgAddFromServer", 0UL, writer, NetworkDelivery.Reliable);
                    }
                }
                else
                {
                    FastBufferWriter writer = new FastBufferWriter(sizeof(int) + chatMessage.Length * sizeof(char) + sizeof(ulong) * 2, Unity.Collections.Allocator.Temp, -1);
                    writer.WriteValueSafe(chatMessage.Length);
                    foreach (char c in chatMessage)
                    {
                        writer.WriteValueSafe(c);
                    }
                    writer.WriteValueSafe(playerSending.playerClientId);
                    writer.WriteValueSafe(ulong.MaxValue);

                    if (NetworkManager.Singleton.IsServer)
                    {
                        NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("Tibnan.hnsmod_" + "ClientAddRemoteTextMsg", writer, NetworkDelivery.Reliable);
                    }
                    else
                    {
                        NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("Tibnan.hnsmod_" + "RequestRemoteMsgAddFromServer", 0UL, writer, NetworkDelivery.Reliable);
                    }

                    typeof(HUDManager).GetMethod("AddChatMessage", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(HUDManager.Instance, new object[] { chatMessage, playerSending.playerUsername, playerSending.playerClientId, false });
                }
            }

            return false;
        }

        public static void ServerTransmitRemoteMsg(ulong _, FastBufferReader reader)
        {
            int length;
            string msg = "";
            ulong playerSendingID;
            ulong playerToSendID;

            reader.ReadValueSafe(out length);
            for (int i = 0; i < length; i++)
            {
                char c;
                reader.ReadValueSafe(out c);
                msg += c;
            }
            reader.ReadValueSafe(out playerSendingID);
            reader.ReadValueSafe(out playerToSendID);

            FastBufferWriter writer;
            if (playerToSendID != ulong.MaxValue)
            {
                //ModBase.mls.LogError("NETWORKING WHISPER MESSAGE AS SERVER " + playerSendingID + " " + playerToSendID + " /w" + msg + " " + msg.Length);

                writer = new FastBufferWriter(sizeof(int) + (msg.Length + 2) * sizeof(char) + sizeof(ulong) * 2, Unity.Collections.Allocator.Temp, -1);
                writer.WriteValueSafe(msg.Length + 2);
                writer.WriteValueSafe('/');
                writer.WriteValueSafe('w');
            }
            else
            {
                writer = new FastBufferWriter(sizeof(int) + msg.Length * sizeof(char) + sizeof(ulong) * 2, Unity.Collections.Allocator.Temp, -1);
                writer.WriteValueSafe(msg.Length);
            }

            foreach (char c in msg)
            {
                writer.WriteValueSafe(c);
            }

            writer.WriteValueSafe(playerSendingID);
            writer.WriteValueSafe(playerToSendID);

            if ((playerSendingID == GameNetworkManager.Instance.localPlayerController.playerClientId) || playerToSendID == GameNetworkManager.Instance.localPlayerController.playerClientId)
            {
                typeof(HUDManager).GetMethod("AddChatMessage", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(HUDManager.Instance, new object[] { "/w" + msg, StartOfRound.Instance.allPlayerScripts[playerSendingID].playerUsername, playerSendingID, false });
                return;
            }
            else if (playerToSendID != ulong.MaxValue) //yomom
            {
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("Tibnan.hnsmod_" + "ClientAddRemoteTextMsg", playerToSendID, writer, NetworkDelivery.Reliable);
            }
            else
            {
                typeof(HUDManager).GetMethod("AddChatMessage", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(HUDManager.Instance, new object[] { msg, StartOfRound.Instance.allPlayerScripts[playerSendingID].playerUsername, playerSendingID, false });

                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("Tibnan.hnsmod_" + "ClientAddRemoteTextMsg", writer, NetworkDelivery.Reliable);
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
