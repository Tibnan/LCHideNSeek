using System;
using LethalConfig;
using LethalConfig.ConfigItems;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Remoting.Channels;
using BepInEx.Configuration;
using LCHideAndSeekMod.Enums;
using Unity.Netcode;
using UnityEngine;

namespace LCHideAndSeekMod.Core.Configuration
{
    internal class ConfigProcessor
    {
        private static ConfigFile ModConfig;
        
        private ClientConfiguration clientConfig = new ClientConfiguration();
        private ServerConfiguration serverConfig = new ServerConfiguration();

        private ServerConfiguration ownConfig = new ServerConfiguration();

        public static ConfigProcessor Config;

        private static Coroutine networkSyncCoroutine = null;

        public static event Action ServerConfigurationChanged; 

        public static void AddConfigItems()
        {
            ModConfig = new ConfigFile(Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "LCHideNSeekConfig"), true);
            
            var leaveConfig = ModConfig.Bind<bool>("Gameplay", "Start Ship Early", true, "Makes the ship leave early when only 1 hider is left.");
            leaveConfig.SettingChanged += (obj, args) =>
            {
                Config.ServerConfig.StartShipEarly = leaveConfig.Value;
                ConfigProcessor.Config.StartDelayedSync();
            };

            var UIShowConfig = ModConfig.Bind<bool>("Gameplay", "Show Custom UI Elements", true, "Shows UI elements related to current player role and game status.");
            UIShowConfig.SettingChanged += (obj, args) => Config.ClientConfig.UIShow = UIShowConfig.Value;

            var displayWarn = ModConfig.Bind<bool>("Gameplay", "Display Gamemode Warning", true, "Displays a warning when entering the game.");
            displayWarn.SettingChanged += (obj, args) => Config.ClientConfig.DisplayWarning = displayWarn.Value;

            var alwaysShowClock = ModConfig.Bind<bool>("Gameplay", "Always Show Clock", true, "Always shows the clock, even in the facility.");
            alwaysShowClock.SettingChanged += (obj, args) => Config.ClientConfig.AlwaysShowClock = alwaysShowClock.Value;

            var quickRefreshClock = ModConfig.Bind<bool>("Gameplay", "Swift Clock Refresh", true, "Refresh the clock every second instead of every 4 seconds.");
            quickRefreshClock.SettingChanged += (obj, args) => Config.ClientConfig.QuickRefreshClock = quickRefreshClock.Value;

            var seekerDeathConfig = ModConfig.Bind<bool>("Gameplay", "Allow Seeker Death", true, "Allows the seeker to die.");
            seekerDeathConfig.SettingChanged += (obj, args) =>
            {
                Config.ServerConfig.CanSeekerDie = seekerDeathConfig.Value;
                ConfigProcessor.Config.StartDelayedSync();
            };

            var seekerCamSwitchConfig = ModConfig.Bind<bool>("Gameplay", "Allow Seeker To Change Camera", false, "Allows the seeker to switch the map screen camera.");
            seekerCamSwitchConfig.SettingChanged += (obj, args) =>
            {
                Config.ServerConfig.LetSeekerSwitchCam = seekerCamSwitchConfig.Value;
                ConfigProcessor.Config.StartDelayedSync();
            };

            var useCustomClothes = ModConfig.Bind<bool>("Suits", "Use Custom Suits", true, "Use custom suit selection for roles using the enum dropdown menu. If disabled, the default suits will be used.");
            useCustomClothes.SettingChanged += (obj, args) =>
            {
                Config.ServerConfig.UseCustomSuits = useCustomClothes.Value;
                ConfigProcessor.Config.StartDelayedSync();
            };

            var seekerSuitConfig = ModConfig.Bind<Suit>("Suits", "Seeker Suit", Suit.Purple, "The suit the seeker will use in game.");
            seekerSuitConfig.SettingChanged += (obj, args) =>
            {
                Config.ServerConfig.SeekerSuit = seekerSuitConfig.Value;
                ConfigProcessor.Config.StartDelayedSync();
            };

            var hiderSuitConfig = ModConfig.Bind<Suit>("Suits", "Hider Suit", Suit.Orange, "The suit the hiders will use in game.");
            hiderSuitConfig.SettingChanged += (obj, args) =>
            {
                Config.ServerConfig.HiderSuit = hiderSuitConfig.Value;
                ConfigProcessor.Config.StartDelayedSync();
            };

            var spawnTPMineConfig = ModConfig.Bind<bool>("Gameplay", "Spawn Teleport Mines", true, "Enables teleport mine spawning in the facility.");
            spawnTPMineConfig.SettingChanged += (obj, args) =>
            {
                Config.ServerConfig.SpawnTPMines = spawnTPMineConfig.Value;
                ConfigProcessor.Config.StartDelayedSync();
            };

            var chanceBasedSeekerConfig = ModConfig.Bind<bool>("Gameplay", "Chance Based Seeker Choosing", true, "Enables the seeker to be chosen based on a calculated chance. This ensures a more fair gameplay, but has not been tested thoroughly. If disabled, the old fully random system will be used.");
            chanceBasedSeekerConfig.SettingChanged += (obj, args) =>
            {
                Config.ServerConfig.ChanceBasedSeeker = chanceBasedSeekerConfig.Value;
                ConfigProcessor.Config.StartDelayedSync();
            };

            var doorHitConfig = ModConfig.Bind<int>("Gameplay", "Door Health", 3, "The amount of shotgun hits required to open a locked door.");
            doorHitConfig.SettingChanged += (obj, args) =>
            {
                Config.ServerConfig.DoorHits = doorHitConfig.Value;
                ConfigProcessor.Config.StartDelayedSync();
            };

            var doorLockConfig = ModConfig.Bind<bool>("Gameplay", "Can Keys Lock Doors", true, "Allows keys to lock doors.");
            doorLockConfig.SettingChanged += (obj, args) =>
            {
                Config.ServerConfig.DoorLockEnabled = doorLockConfig.Value;
                ConfigProcessor.Config.StartDelayedSync();
            };

            var endOfGameUIConfig = ModConfig.Bind<EndGameUIStyle>("Gameplay", "End Game Stat UI Style", EndGameUIStyle.Orange, "The UI style to use for the end of game screen.");
            endOfGameUIConfig.SettingChanged += (obj, args) => Config.ClientConfig.EndGameUIStyle = endOfGameUIConfig.Value;

            var seekerWeaponConfig = ModConfig.Bind<SeekerWeapon>("Gamemode Options", "Seeker Weapon", SeekerWeapon.Shotgun, "The weapon the seeker will use in game.");
            seekerWeaponConfig.SettingChanged += (obj, args) =>
            {
                Config.ServerConfig.SeekerWeapon = seekerWeaponConfig.Value;
                ConfigProcessor.Config.StartDelayedSync();
            };

            var gamemodeConfig = ModConfig.Bind<GamemodeOption>("Gamemode Options", "Weapon Grant Time", GamemodeOption.InstantWeapon, "This determines how the weapon(s) are distributed to the seeker. If set to DelayedWeapon, the seeker is only allowed to use the shovel until 12:00, otherwise the weapon(s) are given to the seeker at the start of the game.");
            gamemodeConfig.SettingChanged += (obj, args) =>
            {
                Config.ServerConfig.GamemodeOption = gamemodeConfig.Value;
                ConfigProcessor.Config.StartDelayedSync();
            };

            var statConfig = ModConfig.Bind<bool>("Gameplay", "EXPERIMENTAL: Enable Statistics", false, "EXPERIMENTAL: Enables statistics at the end of the game screen. Visual or logic errors may occur.");
            statConfig.SettingChanged += (obj, args) =>
            {
                Config.ServerConfig.StatsEnabled = statConfig.Value;
                ConfigProcessor.Config.StartDelayedSync();
            };

            var disguiseConfig = ModConfig.Bind<bool>("Gameplay", "Disguising", true, "Enables hiders the ability to disguise themselves as items using the key H.");
            disguiseConfig.SettingChanged += (sender, args) =>
            {
                Config.ServerConfig.DisguiseEnabled = disguiseConfig.Value;
                ConfigProcessor.Config.StartDelayedSync();
            };

            var tpToEntranceConfig = ModConfig.Bind<bool>("Gameplay", "Teleport to Entrance", true, "Teleports players to the entrance when the ship lands.");
            tpToEntranceConfig.SettingChanged += (sender, args) =>
            {
                Config.ServerConfig.TPToEntranceEnabled = tpToEntranceConfig.Value;
                ConfigProcessor.Config.StartDelayedSync();
            };

            var mineSpawnConfig = ModConfig.Bind<MineSpawnAmount>("Gameplay", "Mine Spawn Amount", MineSpawnAmount.SlightlyMore, "Sets the amount of both landmines and teleport mines to spawn.");
            mineSpawnConfig.SettingChanged += (sender, args) =>
            {
                Config.ServerConfig.MineAmount = mineSpawnConfig.Value;
                ConfigProcessor.Config.StartDelayedSync();
            };

            var scrapSpawnConfig = ModConfig.Bind<ScrapSpawnAmount>("Gameplay", "Scrap Spawn Amount", ScrapSpawnAmount.SlightlyMore, "Sets the amount of scrap to spawn in the level.");
            scrapSpawnConfig.SettingChanged += (sender, args) =>
            {
                Config.ServerConfig.ScrapAmount = scrapSpawnConfig.Value;
                ConfigProcessor.Config.StartDelayedSync();
            };

            var customTauntsConfig = ModConfig.Bind<bool>("Gameplay", "Custom Taunt Audios", true, "Whether to use the new custom taunt system.\nThis enables the network synchronization of custom audio files from your computer with all clients. The networked audio files never get saved on others' computers, they are kept in memory for the duration of the session. Changing this setting requires a game restart to take effect.");
            customTauntsConfig.SettingChanged += (sender, args) =>
            {
                Config.ServerConfig.EnableCustomTaunts = customTauntsConfig.Value;
                ConfigProcessor.Config.StartDelayedSync();
            };

            Config = new ConfigProcessor
            {
                clientConfig = new ClientConfiguration(UIShowConfig.Value, displayWarn.Value, alwaysShowClock.Value, quickRefreshClock.Value, endOfGameUIConfig.Value),
                serverConfig = new ServerConfiguration(leaveConfig.Value, seekerDeathConfig.Value, seekerCamSwitchConfig.Value, useCustomClothes.Value, spawnTPMineConfig.Value, chanceBasedSeekerConfig.Value, doorLockConfig.Value, doorHitConfig.Value, seekerWeaponConfig.Value, gamemodeConfig.Value, seekerSuitConfig.Value, hiderSuitConfig.Value, statConfig.Value, disguiseConfig.Value, tpToEntranceConfig.Value, mineSpawnConfig.Value, scrapSpawnConfig.Value, customTauntsConfig.Value),

                ownConfig = new ServerConfiguration(leaveConfig.Value, seekerDeathConfig.Value, seekerCamSwitchConfig.Value, useCustomClothes.Value, spawnTPMineConfig.Value, chanceBasedSeekerConfig.Value, doorLockConfig.Value, doorHitConfig.Value, seekerWeaponConfig.Value, gamemodeConfig.Value, seekerSuitConfig.Value, hiderSuitConfig.Value, statConfig.Value, disguiseConfig.Value, tpToEntranceConfig.Value, mineSpawnConfig.Value, scrapSpawnConfig.Value, customTauntsConfig.Value)
            };

            BoolCheckBoxConfigItem leaveEarly = new BoolCheckBoxConfigItem(leaveConfig, false);
            BoolCheckBoxConfigItem uiShow = new BoolCheckBoxConfigItem(UIShowConfig, false);
            BoolCheckBoxConfigItem displayWarning = new BoolCheckBoxConfigItem(displayWarn, false);
            BoolCheckBoxConfigItem showClock = new BoolCheckBoxConfigItem(alwaysShowClock, false);
            BoolCheckBoxConfigItem quickRefresh = new BoolCheckBoxConfigItem(quickRefreshClock, false);
            BoolCheckBoxConfigItem seekerDeath = new BoolCheckBoxConfigItem(seekerDeathConfig, false);
            BoolCheckBoxConfigItem seekerCamSwitch = new BoolCheckBoxConfigItem(seekerCamSwitchConfig, false);
            BoolCheckBoxConfigItem useCustomSuits = new BoolCheckBoxConfigItem(useCustomClothes, false);
            BoolCheckBoxConfigItem spawnTPMines = new BoolCheckBoxConfigItem(spawnTPMineConfig, false);
            BoolCheckBoxConfigItem chanceBasedSeeker = new BoolCheckBoxConfigItem(chanceBasedSeekerConfig, false);
            BoolCheckBoxConfigItem doorLock = new BoolCheckBoxConfigItem(doorLockConfig, false);
            BoolCheckBoxConfigItem stats = new BoolCheckBoxConfigItem(statConfig, false);
            BoolCheckBoxConfigItem disguising = new BoolCheckBoxConfigItem(disguiseConfig, false);
            BoolCheckBoxConfigItem tp = new BoolCheckBoxConfigItem(tpToEntranceConfig, false);
            BoolCheckBoxConfigItem customTaunts = new BoolCheckBoxConfigItem(customTauntsConfig, true);

            EnumDropDownConfigItem<Suit> seekerSuitSelector = new EnumDropDownConfigItem<Suit>(seekerSuitConfig, false);
            EnumDropDownConfigItem<Suit> hiderSuitSelector = new EnumDropDownConfigItem<Suit>(hiderSuitConfig, false);
            EnumDropDownConfigItem<EndGameUIStyle> uiStyleSelector = new EnumDropDownConfigItem<EndGameUIStyle>(endOfGameUIConfig, false);
            EnumDropDownConfigItem<SeekerWeapon> seekerWeaponSelector = new EnumDropDownConfigItem<SeekerWeapon>(seekerWeaponConfig, false);
            EnumDropDownConfigItem<GamemodeOption> gamemodeSelector = new EnumDropDownConfigItem<GamemodeOption>(gamemodeConfig, false);
            EnumDropDownConfigItem<MineSpawnAmount> mineAmountSelector = new EnumDropDownConfigItem<MineSpawnAmount>(mineSpawnConfig, false);
            EnumDropDownConfigItem<ScrapSpawnAmount> scrapAmountSelector = new EnumDropDownConfigItem<ScrapSpawnAmount>(scrapSpawnConfig, false);

            IntInputFieldConfigItem doorHp = new IntInputFieldConfigItem(doorHitConfig, false);

            LethalConfigManager.AddConfigItem(leaveEarly);
            LethalConfigManager.AddConfigItem(uiShow);
            LethalConfigManager.AddConfigItem(displayWarning);
            LethalConfigManager.AddConfigItem(showClock);
            LethalConfigManager.AddConfigItem(quickRefresh);
            LethalConfigManager.AddConfigItem(seekerDeath);
            LethalConfigManager.AddConfigItem(seekerCamSwitch);
            LethalConfigManager.AddConfigItem(useCustomSuits);
            LethalConfigManager.AddConfigItem(seekerSuitSelector);
            LethalConfigManager.AddConfigItem(hiderSuitSelector);
            LethalConfigManager.AddConfigItem(spawnTPMines);
            LethalConfigManager.AddConfigItem(chanceBasedSeeker);
            LethalConfigManager.AddConfigItem(doorHp);
            LethalConfigManager.AddConfigItem(doorLock);
            LethalConfigManager.AddConfigItem(uiStyleSelector);
            LethalConfigManager.AddConfigItem(seekerWeaponSelector);
            LethalConfigManager.AddConfigItem(gamemodeSelector);
            LethalConfigManager.AddConfigItem(stats);
            LethalConfigManager.AddConfigItem(disguising);
            LethalConfigManager.AddConfigItem(tp);
            LethalConfigManager.AddConfigItem(mineAmountSelector);
            LethalConfigManager.AddConfigItem(scrapAmountSelector);
            LethalConfigManager.AddConfigItem(customTaunts);
        }

        public ref ClientConfiguration ClientConfig
        {
            get { return ref this.clientConfig; }
        }

        public ref ServerConfiguration ServerConfig
        {
            get { return ref this.serverConfig; }
        }

        private void StartDelayedSync()
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer)
            {
                if (networkSyncCoroutine == null)
                {
                    networkSyncCoroutine = GameNetworkManager.Instance.StartCoroutine(Config.TransferConfigToAll());
                }
                else
                {
                    GameNetworkManager.Instance.StopCoroutine(networkSyncCoroutine);
                    networkSyncCoroutine = GameNetworkManager.Instance.StartCoroutine(Config.TransferConfigToAll());
                }   
            }
        }

        public IEnumerator TransferConfigTo(ulong clientId)
        {
            yield return new WaitForSeconds(1f);
            ModBase.mls.LogInfo("TRANSFERRING CONFIG TO: " + clientId);
            ModBase.mls.LogInfo(this.serverConfig.ToString());

            FastBufferWriter writer = new FastBufferWriter(this.serverConfig.NetworkSize, Unity.Collections.Allocator.Temp, -1);
            writer.WriteValueSafe(this.serverConfig);

            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("Tibnan.hnsmod_" + "ClientReceiveServerConfig", clientId, writer, NetworkDelivery.Reliable);
        }

        public IEnumerator TransferConfigToAll()
        {
            if (GameNetworkManager.Instance.localPlayerController == null) yield break;

            yield return new WaitForSeconds(0.3f);
            ModBase.mls.LogInfo("TRANSFERRING CONFIG TO ALL");
            ModBase.mls.LogInfo(this.serverConfig.ToString());

            FastBufferWriter writer = new FastBufferWriter(this.serverConfig.NetworkSize, Unity.Collections.Allocator.Temp, -1);
            writer.WriteValueSafe(this.serverConfig);

            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("Tibnan.hnsmod_" + "ClientReceiveServerConfig", writer, NetworkDelivery.Reliable);
        }

        public static void ClientSetServerConfig(ulong _, FastBufferReader reader)
        {
            ServerConfiguration config;
            reader.ReadValueSafe<ServerConfiguration>(out config);

            ModBase.mls.LogInfo("READING NETWORK CONFIGURATION:");
            ModBase.mls.LogInfo(config.ToString());

            ConfigProcessor.Config.ServerConfig = config;
            ServerConfigurationChanged?.Invoke();
        }

        public static void Reset()
        {
            ModBase.mls.LogInfo("Dropping network configuration and using local configuration.");
            Config.serverConfig = Config.ownConfig;
        }

        public bool StartShipEarly
        {
            get { return this.serverConfig.StartShipEarly; }
            set { this.serverConfig.StartShipEarly = value; }
        }

        public bool UIShow
        {
            get { return this.clientConfig.UIShow; }
            set { this.clientConfig.UIShow = value; }
        }

        public bool DisplayWarning
        {
            get { return this.clientConfig.DisplayWarning; }
            set { this.clientConfig.DisplayWarning = value; }
        }

        public bool AlwaysShowClock
        {
            get { return this.clientConfig.AlwaysShowClock; }
            set { this.clientConfig.AlwaysShowClock = value; }
        }

        public bool QuickRefreshClock
        {
            get { return this.clientConfig.QuickRefreshClock; }
            set { this.clientConfig.QuickRefreshClock = value; }
        }

        public bool CanSeekerDie
        {
            get { return this.serverConfig.CanSeekerDie; }
            set { this.serverConfig.CanSeekerDie = value; }
        }

        public bool LetSeekerSwitchCam
        {
            get { return this.serverConfig.LetSeekerSwitchCam; }
            set { this.serverConfig.LetSeekerSwitchCam = value; }
        }

        public bool UseCustomSuits
        {
            get { return this.serverConfig.UseCustomSuits; }
            set { this.serverConfig.UseCustomSuits = value; }
        }

        public Suit SeekerSuit
        {
            get { return this.serverConfig.SeekerSuit; }
            set { this.serverConfig.SeekerSuit = value; }
        }

        public Suit HiderSuit
        {
            get { return this.serverConfig.HiderSuit; }
            set { this.serverConfig.HiderSuit = value; }
        }

        public EndGameUIStyle EndGameUIStyle
        {
            get { return this.clientConfig.EndGameUIStyle; }
            set { this.clientConfig.EndGameUIStyle = value; }
        }

        public bool SpawnTPMines
        {
            get { return this.serverConfig.SpawnTPMines; }
            set { this.serverConfig.SpawnTPMines = value; }
        }

        public bool ChanceBasedSeeker
        {
            get { return this.serverConfig.ChanceBasedSeeker; }
            set { this.serverConfig.ChanceBasedSeeker = value; }
        }

        public int DoorHits
        {
            get { return this.serverConfig.DoorHits; }
            set { this.serverConfig.DoorHits = value; }
        }

        public bool DoorLockEnabled
        {
            get { return this.serverConfig.DoorLockEnabled; }
            set { this.serverConfig.DoorLockEnabled = value; }
        }

        public SeekerWeapon SeekerWeapon
        {
            get { return this.serverConfig.SeekerWeapon; }
            set { this.serverConfig.SeekerWeapon = value; }
        }

        public GamemodeOption GamemodeOption
        {
            get { return this.serverConfig.GamemodeOption; }
            set { this.serverConfig.GamemodeOption = value; }
        }

        public bool StatsEnabled
        {
            get { return this.serverConfig.StatsEnabled; }
            set { this.serverConfig.StatsEnabled = value; }
        }

        public bool DisguiseEnabled
        {
            get { return this.serverConfig.DisguiseEnabled; }
            set { this.serverConfig.DisguiseEnabled = value; }
        }

        public bool TPToEntranceEnabled
        {
            get { return this.serverConfig.TPToEntranceEnabled; }
            set { this.serverConfig.TPToEntranceEnabled = value; }
        }

        public MineSpawnAmount MineSpawnAmount
        {
            get { return this.serverConfig.MineAmount; }
            set { this.serverConfig.MineAmount = value; }
        }

        public ScrapSpawnAmount ScrapSpawnAmount
        {
            get { return this.serverConfig.ScrapAmount; }
            set { this.serverConfig.ScrapAmount = value; }
        }

        public bool UseCustomTaunts
        {
            get { return serverConfig.EnableCustomTaunts; }
            set { this.serverConfig.EnableCustomTaunts = value; }
        }
    }
}
