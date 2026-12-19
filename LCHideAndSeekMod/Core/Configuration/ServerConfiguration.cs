using System;
using LCHideAndSeekMod.Enums;
using Unity.Netcode;

namespace LCHideAndSeekMod.Core.Configuration
{
    public class ServerConfiguration : INetworkSerializable
    {
        private static readonly Func<bool> CanChangeSetting = () => { return GameNetworkManager.Instance.localPlayerController == null || (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer); };
        
        public ServerConfiguration()
        {
            
        }
        
        private bool startShipEarly;
        private bool canSeekerDie;
        private bool letSeekerSwitchCam;
        private bool useCustomSuits;
        private bool spawnTPMines;
        private bool chanceBasedSeeker;
        private bool canKeysLockDoors;
        private bool statsEnabled;
        private bool disguiseEnabled;
        private bool teleportToEntrance;
        private bool enableCustomTaunts;
        
        private int doorHitsRequired;

        private SeekerWeapon seekerWeapon;
        private GamemodeOption gamemodeOption;
        private Suit seekerSuit;
        private Suit hiderSuit;
        private MineSpawnAmount mineAmount;
        private ScrapSpawnAmount scrapAmount;

        //private bool startShipEarly = true;
        //private bool canSeekerDie = true;
        //private bool letSeekerSwitchCam = false;
        //private bool useCustomSuits = true;
        //private bool spawnTPMines = true;
        //private bool chanceBasedSeeker = true;
        //private bool canKeysLockDoors = true;
        //private int doorHitsRequired = 3;

        //private SeekerWeapon seekerWeapon = SeekerWeapon.Shotgun;
        //private GamemodeOption gamemodeOption = GamemodeOption.InstantWeapon;
        //private Suit seekerSuit = Suit.Purple;
        //private Suit hiderSuit = Suit.Orange;

        public ServerConfiguration(bool startShipEarly = true,
                                   bool canSeekerDie = true,
                                   bool letSeekerSwitchCams = false,
                                   bool useCustomSuits = true,
                                   bool spawnTPMines = true,
                                   bool chanceBasedSeeker = true,
                                   bool canKeysLockDoors = true,
                                   int doorHitsRequired = 3,
                                   SeekerWeapon seekerWeapon = SeekerWeapon.Shotgun,
                                   GamemodeOption gamemodeOption = GamemodeOption.InstantWeapon,
                                   Suit seekerSuit = Suit.Purple,
                                   Suit hiderSuit = Suit.Orange,
                                   bool statsEnabled = false,
                                   bool disguiseEnabled = true,
                                   bool teleportToEntrance = true,
                                   MineSpawnAmount mineAmount = MineSpawnAmount.SlightlyMore,
                                   ScrapSpawnAmount scrapAmount = ScrapSpawnAmount.SlightlyMore,
                                   bool enableCustomTaunts = true)
        {
            this.startShipEarly = startShipEarly;
            this.canSeekerDie = canSeekerDie;
            this.letSeekerSwitchCam = letSeekerSwitchCams;
            this.useCustomSuits = useCustomSuits;
            this.spawnTPMines = spawnTPMines;
            this.chanceBasedSeeker = chanceBasedSeeker;
            this.canKeysLockDoors = canKeysLockDoors;
            this.doorHitsRequired = doorHitsRequired;
            this.seekerWeapon = seekerWeapon;
            this.gamemodeOption = gamemodeOption;
            this.seekerSuit = seekerSuit;
            this.hiderSuit = hiderSuit;
            this.statsEnabled = statsEnabled;
            this.disguiseEnabled = disguiseEnabled;
            this.teleportToEntrance = teleportToEntrance;
            this.mineAmount = mineAmount;
            this.scrapAmount = scrapAmount;
            this.enableCustomTaunts = enableCustomTaunts;
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref startShipEarly);
            serializer.SerializeValue(ref canSeekerDie);
            serializer.SerializeValue(ref letSeekerSwitchCam);
            serializer.SerializeValue(ref useCustomSuits);
            serializer.SerializeValue(ref spawnTPMines);
            serializer.SerializeValue(ref chanceBasedSeeker);
            serializer.SerializeValue(ref canKeysLockDoors);
            serializer.SerializeValue(ref doorHitsRequired);
            serializer.SerializeValue(ref seekerWeapon);
            serializer.SerializeValue(ref gamemodeOption);
            serializer.SerializeValue(ref seekerSuit);
            serializer.SerializeValue(ref hiderSuit);
            serializer.SerializeValue(ref statsEnabled);
            serializer.SerializeValue(ref disguiseEnabled);
            serializer.SerializeValue(ref teleportToEntrance);
            serializer.SerializeValue(ref mineAmount);
            serializer.SerializeValue(ref scrapAmount);
            serializer.SerializeValue(ref enableCustomTaunts);
        }

        public override string ToString()
        {
            return String.Format("StartShipEarly: {0}\n" +
                                 "CanSeekerDie: {1}\n" +
                                 "LetSeekerSwitchCam: {2}\n" +
                                 "UseCustomSuits: {3}\n" +
                                 "SpawnTPMines: {4}\n" +
                                 "ChanceBasedSeeker: {5}\n" +
                                 "CanKeysLockDoors: {6}\n" +
                                 "DoorHitsRequired: {7}\n" +
                                 "SeekerWeapon: {8}\n" +
                                 "GamemodeOption: {9}\n" +
                                 "SeekerSuit: {10}\n" +
                                 "HiderSuit: {11}\n" +
                                 "StatsEnabled: {12}\n" +
                                 "DisguiseEnabled: {13}\n" +
                                 "TpToEntrance: {14}\n" +
                                 "MineAmount: {15}\n" +
                                 "ScrapAmount: {16}\n" +
                                 "CustomTaunts: {17}", this.startShipEarly,
                                                       this.canSeekerDie, 
                                                       this.letSeekerSwitchCam,
                                                       this.useCustomSuits,
                                                       this.spawnTPMines,
                                                       this.chanceBasedSeeker,
                                                       this.canKeysLockDoors,
                                                       this.doorHitsRequired,
                                                       this.seekerWeapon,
                                                       this.gamemodeOption,
                                                       this.seekerSuit,
                                                       this.hiderSuit,
                                                       this.statsEnabled,
                                                       this.disguiseEnabled,
                                                       this.teleportToEntrance,
                                                       this.mineAmount,
                                                       this.scrapAmount,
                                                       this.enableCustomTaunts);
        }

        public int NetworkSize
        {
            get { return sizeof(bool) * 11 + sizeof(int) + sizeof(SeekerWeapon) + sizeof(GamemodeOption) + sizeof(Suit) * 2 + sizeof(MineSpawnAmount) + sizeof(ScrapSpawnAmount); }
        }

        public bool StartShipEarly
        {
            get { return this.startShipEarly; }
            set 
            {
                if (CanChangeSetting())
                {
                    this.startShipEarly = value;
                }
            }
        }

        public bool CanSeekerDie
        {
            get { return this.canSeekerDie; }
            set 
            {
                if (CanChangeSetting())
                {
                    this.canSeekerDie = value;
                }
            }
        }

        public bool LetSeekerSwitchCam
        {
            get { return this.letSeekerSwitchCam; }
            set 
            {
                if (CanChangeSetting())
                {
                    this.letSeekerSwitchCam = value;
                }
            }
        }

        public bool UseCustomSuits
        {
            get { return this.useCustomSuits; }
            set 
            {
                if (CanChangeSetting())
                {
                    this.useCustomSuits = value;
                }
            }
        }

        public Suit SeekerSuit
        {
            get { return this.seekerSuit; }
            set 
            {
                if (CanChangeSetting())
                {
                    this.seekerSuit = value;
                }
            }
        }

        public Suit HiderSuit
        {
            get { return this.hiderSuit; }
            set 
            {
                if (CanChangeSetting())
                {
                    this.hiderSuit = value;
                }
            }
        }

        public bool SpawnTPMines
        {
            get { return this.spawnTPMines; }
            set 
            {
                if (CanChangeSetting())
                {
                    this.spawnTPMines = value;
                }
            }
        }

        public bool ChanceBasedSeeker
        {
            get { return this.chanceBasedSeeker; }
            set
            {
                if (CanChangeSetting())
                { 
                    this.chanceBasedSeeker = value; 
                }
            }
        }

        public int DoorHits
        {
            get { return this.doorHitsRequired; }
            set
            {
                if (CanChangeSetting())
                {
                    this.doorHitsRequired = value;
                }
            }
        }

        public bool DoorLockEnabled
        {
            get { return this.canKeysLockDoors; }
            set 
            {
                if (CanChangeSetting())
                {
                    this.canKeysLockDoors = value;
                }
            }
        }

        public SeekerWeapon SeekerWeapon
        {
            get { return this.seekerWeapon; }
            set 
            {
                if (CanChangeSetting())
                {
                    this.seekerWeapon = value;
                }
            }
        }

        public GamemodeOption GamemodeOption
        {
            get { return this.gamemodeOption; }
            set 
            {
                if (CanChangeSetting())
                {
                    this.gamemodeOption = value;
                }
            }
        }

        public bool StatsEnabled
        {
            get { return this.statsEnabled; }
            set
            {
                if (CanChangeSetting())
                {
                    this.statsEnabled = value;
                }
            }
        }

        public bool DisguiseEnabled
        {
            get { return this.disguiseEnabled; }
            set
            {
                if (CanChangeSetting())
                {
                    this.disguiseEnabled = value;
                }
            }
        }

        public bool TPToEntranceEnabled
        {
            get { return this.teleportToEntrance; }
            set
            {
                if (CanChangeSetting())
                {
                    this.teleportToEntrance = value;
                }
            }
        }

        public MineSpawnAmount MineAmount
        {
            get { return this.mineAmount; }
            set
            {
                if (CanChangeSetting())
                {
                    this.mineAmount = value;
                }
            }
        }

        public ScrapSpawnAmount ScrapAmount
        {
            get { return scrapAmount; }
            set
            {
                if (CanChangeSetting())
                {
                    this.scrapAmount = value;
                }
            }
        }

        public bool EnableCustomTaunts
        {
            get { return enableCustomTaunts; }
            set
            {
                if (CanChangeSetting())
                {
                    this.enableCustomTaunts = value;
                }
            }
        }
    }
}
