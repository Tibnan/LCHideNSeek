using System.Linq;
using HarmonyLib;
using LCHideAndSeekMod.Core.Configuration;
using LCHideAndSeekMod.Enums;
using Unity.Netcode;
using UnityEngine;

namespace LCHideAndSeekMod.Patches
{
    [HarmonyPatch(typeof(RoundManager))]
    internal class RoundManagerPatch
    {
        [HarmonyPatch(nameof(RoundManager.SpawnEnemyFromVent))]
        [HarmonyPrefix]
        public static bool StopSpawnEnemyFromVent(RoundManager __instance)
        {
            return false;
        }

        [HarmonyPatch(nameof(RoundManager.SpawnEnemyOnServer))]
        [HarmonyPrefix]
        public static bool StopSpawnEnemyOnServer(RoundManager __instance)
        {
            return false;
        }

        [HarmonyPatch(nameof(RoundManager.SpawnDaytimeEnemiesOutside))]
        [HarmonyPrefix]
        public static bool StopSpawnDaytimeEnemiesOutside(RoundManager __instance)
        {
            return false;
        }

        [HarmonyPatch(nameof(RoundManager.BeginEnemySpawning))]
        [HarmonyPrefix]
        public static bool StopBeginEnemySpawning(RoundManager __instance)
        {
            return false;
        }

        [HarmonyPatch(nameof(RoundManager.SpawnEnemiesOutside))]
        [HarmonyPrefix]
        public static bool StopSpawnEnemiesOutside(RoundManager __instance)
        {
            return false;
        }

        [HarmonyPatch(nameof(RoundManager.SpawnScrapInLevel))]
        [HarmonyPrefix]
        public static void RandomizeSpawnAmounts(RoundManager __instance)
        {
            if (NetworkManager.Singleton.IsServer && ConfigProcessor.Config.ScrapSpawnAmount != ScrapSpawnAmount.Standard)
            {
                __instance.scrapAmountMultiplier = (int)ConfigProcessor.Config.ScrapSpawnAmount;
            }
        }

        [HarmonyPatch(nameof(RoundManager.SpawnMapObjects))]
        [HarmonyPrefix]
        public static void RandomizeLandmineAmounts(RoundManager __instance)
        {
            if (NetworkManager.Singleton.IsServer && ConfigProcessor.Config.MineSpawnAmount != MineSpawnAmount.Standard)
            {
                AnimationCurve curve = new AnimationCurve();
                curve.AddKey(1, (float)ConfigProcessor.Config.MineSpawnAmount);
                __instance.currentLevel.spawnableMapObjects.ToList().Find(x => x.prefabToSpawn.name.ToLower().Contains("landmine")).numberToSpawn = curve;
            }
        }
    }
}
