using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LCHideAndSeekMod.Taunts
{
    public class TauntMenuScript : MonoBehaviour
    {
        private TMP_Dropdown[] dropdowns;
        private Button[] buttons;

        public void Awake()
        {
            Canvas ca = gameObject.GetComponentInChildren<Canvas>();
            dropdowns = gameObject.GetComponentsInChildren<TMP_Dropdown>();
            buttons = gameObject.GetComponentsInChildren<Button>();

            for (int i = 0; i < buttons.Length; i++)
            {
                int btnIdx = i;
                buttons[i].onClick.AddListener(() => PlayAudio(btnIdx));
                TauntAudioHandler.ClipAdded += (c => dropdowns[btnIdx].options.Add(new TMP_Dropdown.OptionData(c.name)));
            }
        }

        private void PlayAudio(int btnIdx)
        {
            TauntAudioHandler.PlayAudio(dropdowns[btnIdx].itemText.text);
        }
    }
}