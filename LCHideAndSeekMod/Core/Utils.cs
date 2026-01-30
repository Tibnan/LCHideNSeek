using GameNetcodeStuff;
using LCHideAndSeekMod.Core.PlayerStats;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LCHideAndSeekMod.Core
{
    internal static class Utils
    {
        public static string CalcTime(float timeNormalized, float numberOfHours)
        {
            int num = (int)(timeNormalized * (60f * numberOfHours)) + 360;
            int num2 = (int)Mathf.Floor((float)(num / 60));
            string amPM;
            if (num2 >= 24)
            {
                return "12:00 AM";
            }
            if (num2 < 12)
            {
                amPM = "AM";
            }
            else
            {
                amPM = "PM";
            }
            if (num2 > 12)
            {
                num2 %= 12;
            }
            int num3 = num % 60;
            string text = String.Format("{0:00}:{1:00}", num2, num3).TrimStart('0') + amPM;
            return text;
        }

        public static int CalcHour(float timeNormalized, float numberOfHours)
        {
            int num = (int)(timeNormalized * (60f * numberOfHours)) + 360;
            int num2 = (int)Mathf.Floor((float)(num / 60));
            return num2;
        }

        public static T Retrieve<T>(this List<StatBase> list) where T : StatBase
        {
            return (T)list.FirstOrDefault(x => x is T);
        }

        public static T RetrieveFor<T>(this List<StatBase> list, PlayerControllerB player) where T : StatBase
        {
            return (T)list.FirstOrDefault(x => x is T && x.Player == player);
        }

        public static List<StatBase> RetrieveAll<T>(this List<StatBase> list) where T : StatBase
        {
            return list.FindAll(x => x is T);
        }

        public static bool WasWinnerThisRound(this PlayerControllerB player)
        {
            return (int)player.gameObject.GetComponent<HNSPlayerComponent>().Role == GameManager.Instance.Result;
        }
    }
}
