using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using LCHideAndSeekMod.Core.Configuration;
using System.IO;
using System.Reflection;
using LCHideAndSeekMod.Taunts;
using UnityEngine;

namespace LCHideAndSeekMod
{
    [BepInPlugin(Guid, modName, Version)]
    [BepInDependency("ainavt.lc.lethalconfig", BepInDependency.DependencyFlags.HardDependency)]
    [BepInDependency("me.swipez.melonloader.morecompany", BepInDependency.DependencyFlags.SoftDependency)]
    public class ModBase : BaseUnityPlugin
    {
        public const string Guid = "Tibnan.LCHideAndSeekMod";
        private const string modName = "LCHideAndSeekMod";
        public const string Version = "1.4.1";

        public static ManualLogSource mls;

        private readonly Harmony harmony = new Harmony(Guid);

        public static ModBase Instance;

        public static Font ModFont;

        public static GameObject TPMineExplosion;

        public static GameObject TPMine;

        public static GameObject EndOfGameStatsBlue;
        public static GameObject EndOfGameStatsOrange;
        public static GameObject TauntMenuPrefab;
        public static AnimationCurve MineSpawnCurve;

        private static bool moreCompanyPresent = false;

        public void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }

            mls = BepInEx.Logging.Logger.CreateLogSource(modName);

            harmony.PatchAll(Assembly.GetExecutingAssembly());

            AssetBundle assetBundle = AssetBundle.LoadFromFile(Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "lchns"));

            ModFont = assetBundle.LoadAsset<Font>("Assets\\Prefabs\\PerfectDOSVGA437.ttf");
            TPMineExplosion = assetBundle.LoadAsset<GameObject>("Assets\\Prefabs\\TPMineExplosion.prefab");
            TPMine = assetBundle.LoadAsset<GameObject>("Assets\\Custom\\TPMineComplete.prefab");
            EndOfGameStatsBlue = assetBundle.LoadAsset<GameObject>("Assets\\Custom\\EndGameStats_blue.prefab");
            EndOfGameStatsOrange = assetBundle.LoadAsset<GameObject>("Assets\\Custom\\EndGameStats_orange.prefab");
            TauntMenuPrefab = assetBundle.LoadAsset<GameObject>("Assets\\Custom\\TauntMenu.prefab");
            
            moreCompanyPresent = Harmony.HasAnyPatches("me.swipez.melonloader.morecompany");
            
            ConfigProcessor.AddConfigItems();
            TauntAudioHandler.LoadLocalAudios();

            mls.LogInfo("LC Hide and Seek mod loaded.");
        }

        public static bool MoreCompanyPresent
        {
            get { return moreCompanyPresent; }
        }
    }
}
