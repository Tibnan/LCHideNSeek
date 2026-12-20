using System;
using LCHideAndSeekMod.Taunts.Components;
using TMPro;
using UnityEngine;

namespace LCHideAndSeekMod.Taunts.UI.Display
{
    public class TauntOptionData : TMP_Dropdown.OptionData
    {
        private SessionSyncedTaunt taunt;

        public string OriginPlayerName
        {
            get { return StartOfRound.Instance.allPlayerScripts[taunt.OriginPlayer].playerUsername; }
        }

        public AudioClip Audio
        {
            get { return taunt.Clip; }
        }

        public SessionSyncedTaunt Taunt => taunt;

        public TauntOptionData(SessionSyncedTaunt taunt) : base(String.Format("<b>{0}</b>\n<size=80%><i>{1}</i>", taunt.Clip.name, taunt.OriginPlayerUsername))
        {
            this.taunt = taunt;
        }
    }
}