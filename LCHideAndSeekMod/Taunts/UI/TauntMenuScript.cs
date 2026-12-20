using System;
using System.Collections.Generic;
using System.Linq;
using LCHideAndSeekMod.Taunts.Components;
using LCHideAndSeekMod.Taunts.UI.Display;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LCHideAndSeekMod.Taunts
{
    public class TauntMenuScript : MonoBehaviour
    {
        private static TauntMenuScript instance;

        private ulong[] playListIds = new ulong[5];
        private TMP_Dropdown[] dropdowns;
        private Button[] buttons;
        private bool shown = false;

        public static TauntMenuScript Instance => instance;
        
        public void Awake()
        {
            dropdowns = gameObject.GetComponentsInChildren<TMP_Dropdown>();
            buttons = gameObject.GetComponentsInChildren<Button>();

            TauntAudioHandler.ClipAdded += AddAudioOption;
            for (int i = 0; i < buttons.Length; i++)
            {
                int btnIdx = i;
                buttons[i].onClick.AddListener(() => PlayAudio(btnIdx));
            }

            this.Show(false);
            instance = this;
        }

        public void OnDestroy()
        {
            TauntAudioHandler.ClipAdded -= AddAudioOption;
        }

        public void Toggle()
        {
            if (!StartOfRound.Instance.inShipPhase)
            {
                this.Show(!shown);   
            }
        }

        public void Show(bool toggleOn)
        {
            if (!GameNetworkManager.Instance.localPlayerController.isPlayerDead)
            {
                GameNetworkManager.Instance.localPlayerController.disableLookInput = toggleOn;
                Cursor.visible = toggleOn;
                Cursor.lockState = toggleOn ? CursorLockMode.None : CursorLockMode.Locked;
            
                this.gameObject.SetActive(toggleOn);
                this.shown = toggleOn;   
            }
        }

        private void AddAudioOption(SessionSyncedTaunt taunt)
        {
            foreach (TMP_Dropdown dropdown in dropdowns)
            {
                dropdown.options.Add(new TauntOptionData(taunt));
            }
            ModBase.mls.LogError("Added clip " + taunt.Clip.name + " to dropdowns");
        }

        private void PlayAudio(int btnIdx)
        {
            ModBase.mls.LogError("Trying to play audio of: " + btnIdx + " name: " + dropdowns[btnIdx].captionText.text);

            TMP_Dropdown dropdown = dropdowns[btnIdx];
            TauntAudioHandler.PlayAudio(GameNetworkManager.Instance.localPlayerController.playerClientId, 
                                       (dropdown.options[dropdown.value] as TauntOptionData).Taunt);
        }
    }
}