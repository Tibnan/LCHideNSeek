using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;
using GameNetcodeStuff;
using System;
using LCHideAndSeekMod.Core.Configuration;

namespace LCHideAndSeekMod.Core
{
    internal class CustomUI : NetworkBehaviour
    {
        private GameObject canvasObject;
        private GameObject canvasTextObject;
        private Text canvasText;
        private Coroutine fadeCoroutine;
        private PlayerControllerB ownerPlayer;
        private bool updateOverridden = false;
        private HNSPlayerComponent localHNSComponent;

        private void Awake()
        {
            this.canvasObject = new GameObject();
            this.canvasObject.transform.parent = base.transform;
            this.canvasObject.name = "CustomUICanvas";
            Canvas canvasText = this.canvasObject.AddComponent<Canvas>();
            this.canvasObject.SetActive(false);
            canvasText.renderMode = RenderMode.ScreenSpaceOverlay;
            this.canvasObject.AddComponent<CanvasScaler>();
            CanvasGroup canvasGroup = this.canvasObject.AddComponent<CanvasGroup>();
            canvasGroup.blocksRaycasts = false;
            this.canvasObject.AddComponent<GraphicRaycaster>();
            this.canvasTextObject = new GameObject();
            this.canvasTextObject.name = "CustomUICanvasText";
            Text text = this.canvasTextObject.AddComponent<Text>();
            this.canvasText = text;
            this.canvasTextObject.transform.localPosition = new Vector3(canvasText.GetComponent<RectTransform>().rect.width / 2f - 10f, canvasText.GetComponent<RectTransform>().rect.height / 2f - 75f, 0f); //2f-50f Width: 2f-20f
            text.text = "";
            text.font = ModBase.ModFont;
            text.alignment = TextAnchor.LowerCenter;
            text.rectTransform.sizeDelta = new Vector2(500f, 400f);
            text.fontSize = 22; //24
            text.transform.parent = this.canvasObject.transform;
            text.supportRichText = true;
            this.ownerPlayer = GameNetworkManager.Instance.localPlayerController;

            this.StartCoroutine(WaitForHNSComponent());
        }

        private IEnumerator WaitForHNSComponent()
        {
            yield return new WaitUntil(() => this.ownerPlayer.gameObject.GetComponent<HNSPlayerComponent>() != null);
            ModBase.mls.LogInfo("Assigning hns comp to ui");
            this.localHNSComponent = this.ownerPlayer.gameObject.GetComponent<HNSPlayerComponent>();
        }

        public static void BroadcastMessage(string msg, int fadeDuration = 0, bool includeServer = true)
        {
            if (NetworkManager.Singleton.IsServer)
            {
                char[] chars = msg.ToCharArray();

                FastBufferWriter fastBufferWriter = new FastBufferWriter(sizeof(int) + sizeof(char) * chars.Length + sizeof(int), Unity.Collections.Allocator.Temp, -1);
                fastBufferWriter.WriteValueSafe<int>(chars.Length);

                for (int i = 0; i < chars.Length; i++)
                {
                    fastBufferWriter.WriteValueSafe<char>(chars[i]);
                }

                fastBufferWriter.WriteValueSafe<int>(fadeDuration);

                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("Tibnan.hnsmod_" + "ClientReceivesBroadcastMsg", fastBufferWriter, NetworkDelivery.Reliable);

                if (includeServer)
                {
                    CustomUI playerUI = GameNetworkManager.Instance.localPlayerController.gameObject.GetComponent<CustomUI>();
                    playerUI.ShowLocalMessage(msg, fadeDuration);
                }
            }
        }

        public static void BroadcastMessage(string msg, int fadeDuration = 0, bool includeServer = true, params ulong[] clients)
        {
            if (NetworkManager.Singleton.IsServer)
            {
                char[] chars = msg.ToCharArray();

                FastBufferWriter fastBufferWriter = new FastBufferWriter(sizeof(int) + sizeof(char) * chars.Length + sizeof(int), Unity.Collections.Allocator.Temp, -1);
                fastBufferWriter.WriteValueSafe<int>(chars.Length);

                for (int i = 0; i < chars.Length; i++)
                {
                    fastBufferWriter.WriteValueSafe<char>(chars[i]);
                }

                fastBufferWriter.WriteValueSafe<int>(fadeDuration);

                foreach (ulong client in clients)
                {
                    NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("Tibnan.hnsmod_" + "ClientReceivesBroadcastMsg", client, fastBufferWriter, NetworkDelivery.Reliable);
                }

                if (includeServer)
                {
                    CustomUI playerUI = GameNetworkManager.Instance.localPlayerController.gameObject.GetComponent<CustomUI>();
                    playerUI.ShowLocalMessage(msg, fadeDuration);
                }
            }
        }

        public static void ProcessBroadcastMessage(ulong _, FastBufferReader reader)
        {
            int arrayLength;
            string msg = "";
            char c;
            int duration;

            reader.ReadValueSafe<int>(out arrayLength);

            for (int i = 0; i < arrayLength; i++)
            {
                reader.ReadValueSafe<char>(out c);
                msg += c;
            }

            reader.ReadValueSafe<int>(out duration);

            CustomUI playerUI = GameNetworkManager.Instance.localPlayerController.gameObject.GetComponent<CustomUI>();
            playerUI.ShowLocalMessage(msg, duration);
        }

        private void Update()
        {
            if (this.updateOverridden || !(ConfigProcessor.Config?.UIShow ?? false)) return;

            if (GameManager.Instance.GameRunning)
            {
                if (this.localHNSComponent.Role == PlayerRole.Hider)
                {
                    if (ConfigProcessor.Config.DisguiseEnabled)
                    {
                        this.SetText(String.Format("<color=white>{0}\nPress H to {1}\nHold H to lock rotation: {2} \nRound {3}: Hiders left: {4}</color>", this.localHNSComponent.IsDisguised ?
                                                                                                                                                           String.Format("Disguised as {0}:", this.localHNSComponent.DisguiseName) :
                                                                                                                                                           "Undisguised.", this.localHNSComponent.IsDisguised ? "Undisguise, X to taunt" : "Disguise",
                                                                                                                                                            this.localHNSComponent.DisguiseUnRotatable ? "<color=red>LOCKED</color>" : "<color=green>UNLOCKED</color>",
                                                                                                                                                            GameManager.RoundCount,
                                                                                                                                                            GameManager.Instance.HidersCount), overrideUpdate: false);    
                    }
                    else
                    {
                        this.SetText(String.Format("<color=white>Round {0}: Hiders left: {1}</color>", GameManager.RoundCount, GameManager.Instance.HidersCount), overrideUpdate: false);   
                    }
                    
                    this.Show(true);
                }
                else if (this.localHNSComponent.Role == PlayerRole.Seeker && TimeOfDay.Instance.shipLeavingAlertCalled)
                {
                    this.SetText(String.Format("<color=red>Round {0}: Hiders left: {1}\nShip leaving at: {2}</color>", GameManager.RoundCount, GameManager.Instance.HidersCount, GameManager.Instance.ShipLeavingTime), overrideUpdate: false);
                    this.Show(true);
                }
            }
        }

        public void WaitUntilFadeThenDo(Action action, int duration = -1)
        {
            this.StartCoroutine(WaitForFade(action, duration));
        }

        private IEnumerator WaitForFade(Action action, int duration)
        {
            this.FadeOut(duration);
            yield return new WaitUntil(() => !this.canvasObject.activeInHierarchy);
            action();
        }

        public void SetText(string text, bool overrideUpdate = true)
        {
            this.canvasText.text = text;
            this.updateOverridden = overrideUpdate;
        }

        public void Show(bool show)
        {
            this.canvasObject.SetActive(show);
        }

        public void FadeOut(int duration = -1)
        {
            if (duration == -1) return;

            if (this.fadeCoroutine != null)
            {
                this.StopCoroutine(fadeCoroutine);
            }
            this.fadeCoroutine = this.StartCoroutine(FadeTextOutCoroutine(duration));
        }

        public void ShowLocalMessage(string msg, int duration = 0)
        {
            this.SetText(msg);
            this.Show(true);
            this.FadeOut(duration);
        }

        private IEnumerator FadeTextOutCoroutine(int duration)
        {
            float alpha = 1f;
            this.canvasText.canvasRenderer.SetAlpha(alpha);
            yield return new WaitForSeconds(duration);
            while (alpha > 0f)
            {
                alpha -= 0.01f;
                this.canvasText.canvasRenderer.SetAlpha(alpha);
                yield return null;
            }
            this.Show(false);
            this.canvasText.canvasRenderer.SetAlpha(1f);
            this.updateOverridden = false;
            yield break;
        }
    }
}
