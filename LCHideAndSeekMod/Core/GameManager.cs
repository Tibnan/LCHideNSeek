using GameNetcodeStuff;
using HarmonyLib;
using LCHideAndSeekMod.Core.PlayerStats;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using Unity.Netcode;
using UnityEngine;
using LCHideAndSeekMod.Core.Configuration;
using LCHideAndSeekMod.Enums;
using LCHideAndSeekMod.Extensions;

namespace LCHideAndSeekMod.Core
{
    internal class GameManager : MonoBehaviour
    {
        public delegate void GameEndedHandler();
        public event GameEndedHandler GameEnded;


        private GameObject obj;
        private PlayerControllerB seeker;
        private List<PlayerControllerB> hiders = new List<PlayerControllerB>();
        private GameState gameState = GameState.WaitingForPlayers;
        private GameResult gameResult = GameResult.None;
        private bool shipLeavingEarly = false;
        private bool twoPlayerMode;
        private string shipLeavingTime = "";

        private List<PlayerControllerB> activePlayers = new List<PlayerControllerB>();

        public static GameManager Instance = new GameManager();

        public static int RoundCount = 1;

        public void Update()
        {
            //ModBase.mls.LogError(TimeOfDay.Instance.normalizedTimeOfDay);

            switch (this.gameState)
            {
                case GameState.WaitingForPlayers: return;
                case GameState.InGame:
                    {
                        this.hiders.RemoveAll(x => 
                        {
                            if (x.disconnectedMidGame) this.activePlayers.Remove(x);

                            return x.isPlayerDead || x.disconnectedMidGame;
                        });

                        if (this.seeker.isPlayerDead || this.seeker.disconnectedMidGame)
                        {
                            this.gameResult = GameResult.HiderWin;
                            if (this.hiders.Count < 1) this.gameResult = GameResult.Draw;
                            this.gameState = GameState.GameOver;
                        }
                        else if (this.hiders.Count < 1)
                        {
                            this.gameResult = GameResult.SeekerWin;
                            this.gameState = GameState.GameOver;
                        }

                        if (StartOfRound.Instance.shipIsLeaving || StartOfRound.Instance.shipLeftAutomatically)
                        {
                            this.gameResult = GameResult.HiderWin;
                            this.gameState = GameState.GameOver;
                        }

                        if (ConfigProcessor.Config.StartShipEarly && (this.hiders.Count == 1 && !this.shipLeavingEarly && !this.twoPlayerMode))
                        {
                            this.MakeShipLeaveEarly();
                        }

                        return;
                    }
                case GameState.GameOver:
                    {
                        GameManager.Instance.StopGame();
                        return;
                    }
            }
        }

        private void MakeShipLeaveEarly()
        {
            TimeOfDay.Instance.SetShipLeaveEarlyClientRpc(TimeOfDay.Instance.normalizedTimeOfDay + 0.2f, 0);
            this.shipLeavingTime = Utils.CalcTime(TimeOfDay.Instance.normalizedTimeOfDay + 0.2f, TimeOfDay.Instance.numberOfHours);

            FastBufferWriter writer = new FastBufferWriter(4, Unity.Collections.Allocator.Temp, -1);
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("Tibnan.hnsmod_" + "RecalcTime", this.seeker.actualClientId, writer, NetworkDelivery.Reliable); //seeker.playerClientId
            this.shipLeavingEarly = true;
        }

        private void StopGame()
        {
            if ((this.gameState == GameState.GameOver && GameObject.FindObjectOfType<StartMatchLever>().triggerScript.interactable) || (StartOfRound.Instance.shipIsLeaving || StartOfRound.Instance.shipLeftAutomatically)) //CHANGED HEAVILY
            {
                ModBase.mls.LogInfo("SENDING END MESSAGE WITH RESULT " + this.gameResult);

                FastBufferWriter writer = new FastBufferWriter(sizeof(GameResult), Unity.Collections.Allocator.Temp, -1);
                writer.WriteValueSafe<GameResult>(this.gameResult);
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("Tibnan.hnsmod_" + "EndGame", writer, NetworkDelivery.Reliable);


                StartOfRound.Instance.EndGameClientRpc((int)GameNetworkManager.Instance.localPlayerController.playerClientId); //0, 1, StartOfRound.Instance.connectedPlayersAmount, StartOfRound.Instance.scrapCollectedLastRound
                this.gameState = GameState.WaitingForPlayers;

                this.EndGame(this.gameResult);
            }
        }

        private IEnumerator GrantSeekerWeapons(SeekerWeapon weapon, GamemodeOption gamemode)
        {
            GameObject shovel = null;
            GameObject shotgun = null;

            NetworkObject shovelNO = null;
            NetworkObject shotgunNO = null;

            if (weapon == SeekerWeapon.Both)
            {
                shovel = GameObject.Instantiate<GameObject>(StartOfRound.Instance.allItemsList.itemsList.Find(x => x.itemName == "Shovel").spawnPrefab, GameNetworkManager.Instance.localPlayerController.transform.position, Quaternion.identity);
                shotgun = GameObject.Instantiate<GameObject>(StartOfRound.Instance.allItemsList.itemsList.Find(x => x.itemName == "Shotgun").spawnPrefab, GameNetworkManager.Instance.localPlayerController.transform.position, Quaternion.identity);
            }
            else if (weapon == SeekerWeapon.Shovel)
            {
                shovel = GameObject.Instantiate<GameObject>(StartOfRound.Instance.allItemsList.itemsList.Find(x => x.itemName == "Shovel").spawnPrefab, GameNetworkManager.Instance.localPlayerController.transform.position, Quaternion.identity);
            }
            else shotgun = GameObject.Instantiate<GameObject>(StartOfRound.Instance.allItemsList.itemsList.Find(x => x.itemName == "Shotgun").spawnPrefab, GameNetworkManager.Instance.localPlayerController.transform.position, Quaternion.identity);


            //GameObject shotgun = GameObject.Instantiate<GameObject>(StartOfRound.Instance.allItemsList.itemsList.Find(x => x.itemName == "Shotgun").spawnPrefab, GameNetworkManager.Instance.localPlayerController.transform.position, Quaternion.identity);

            if (shovel != null)
            {
                shovelNO = shovel.GetComponent<NetworkObject>();
                shovelNO.Spawn(false);

                FastBufferWriter writer = new FastBufferWriter(sizeof(ulong), Unity.Collections.Allocator.Temp, -1);
                writer.WriteValueSafe<ulong>(shovelNO.NetworkObjectId);

                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("Tibnan.hnsmod_" + "ShotgunSpawned", writer, NetworkDelivery.Reliable);
            }

            if (shotgun != null)
            {
                shotgunNO = shotgun.GetComponent<NetworkObject>();
                shotgunNO.Spawn(false);

                FastBufferWriter writer = new FastBufferWriter(sizeof(ulong), Unity.Collections.Allocator.Temp, -1);
                writer.WriteValueSafe<ulong>(shotgunNO.NetworkObjectId);

                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("Tibnan.hnsmod_" + "ShotgunSpawned", writer, NetworkDelivery.Reliable);
            }

            PlayerControllerB player = GameNetworkManager.Instance.localPlayerController;
            if (player.AsHNSPlayer().Role == PlayerRole.Seeker)
            {
                ModBase.mls.LogInfo("Grabbing weapon(s) on server");

                if (shovel != null)
                {
                    Traverse trav = Traverse.Create(player);
                    trav.Field("currentlyGrabbingObject").SetValue(shovel.GetComponent<GrabbableObject>());

                    (typeof(PlayerControllerB).GetField("currentlyGrabbingObject", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(player) as GrabbableObject).InteractItem();

                    typeof(PlayerControllerB).GetMethod("GrabObjectServerRpc", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(player, new object[] { new NetworkObjectReference(shovelNO) });

                    MethodInfo mInfo = typeof(PlayerControllerB).GetMethod("GrabObject", BindingFlags.NonPublic | BindingFlags.Instance);
                    IEnumerator coroutine = (IEnumerator)mInfo.Invoke(player, null);

                    this.StartCoroutine(coroutine);
                }
                yield return new WaitForSeconds(0.5f);

                if (shotgun != null)
                {
                    if (gamemode == GamemodeOption.DelayedWeapon) yield return new WaitUntil(() => Utils.CalcHour(TimeOfDay.Instance.normalizedTimeOfDay, TimeOfDay.Instance.numberOfHours) >= 12);

                    Traverse trav = Traverse.Create(player);
                    trav.Field("currentlyGrabbingObject").SetValue(shotgun.GetComponent<GrabbableObject>());

                    (typeof(PlayerControllerB).GetField("currentlyGrabbingObject", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(player) as GrabbableObject).InteractItem();

                    typeof(PlayerControllerB).GetMethod("GrabObjectServerRpc", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(player, new object[] { new NetworkObjectReference(shotgunNO) });

                    MethodInfo mInfo = typeof(PlayerControllerB).GetMethod("GrabObject", BindingFlags.NonPublic | BindingFlags.Instance);
                    IEnumerator coroutine = (IEnumerator)mInfo.Invoke(player, null);

                    this.StartCoroutine(coroutine);
                }

            }

        }

        public static void StartGame(int playerCount)
        {
            GameManager.Instance.obj = new GameObject("HNSManager");
            GameManager.Instance = GameManager.Instance.obj.AddComponent<GameManager>();
            GameManager.Instance.twoPlayerMode = playerCount == 1;

            if (ConfigProcessor.Config.StatsEnabled) MiscStat.Reset();

            FastBufferWriter decoy = new FastBufferWriter(4, Unity.Collections.Allocator.Temp, -1);

            foreach (PlayerControllerB player in StartOfRound.Instance.allPlayerScripts)
            {
                if (!player.isPlayerControlled && !player.isPlayerDead) continue;

                if (player.AsHNSPlayer() == null) player.gameObject.AddComponent<HNSPlayerComponent>();
            }

            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("Tibnan.hnsmod_" + "ClientRefreshPlayerComps", decoy, NetworkDelivery.Reliable);

            Instance.activePlayers = StartOfRound.Instance.allPlayerScripts.ToList().FindAll(x => GameObjectExtensions.TryGetComponent<HNSPlayerComponent>(x.gameObject, out var _) /*x.gameObject.GetComponent<HNSPlayerComponent>() != null*/);

            foreach (PlayerControllerB player in GameManager.Instance.activePlayers)
            {
                ModBase.mls.LogError(player.playerUsername + " " + player.AsHNSPlayer().Role + " CHANCE BEFORE SEEKER CHOOSE: " + player.AsHNSPlayer().SeekerChance);
            }

            GameManager.Instance.ChooseSeeker();
            //Instance.seeker = Instance.activePlayers.ElementAt(new System.Random().Next(0, Instance.activePlayers.Count)); --old method
            
            /*Instance.seeker.AsHNSPlayer().Role = PlayerRole.Seeker;*/

            ModBase.mls.LogWarning("Choosing seeker: " + Instance.seeker.playerUsername + " " + Instance.seeker.AsHNSPlayer().Role + " " + Instance.seeker.AsHNSPlayer().SeekerChance);

            SendRoleMessage(Instance.seeker.playerClientId, PlayerRole.Seeker);

            Instance.activePlayers.ForEach(x =>
            {
                HNSPlayerComponent hnsComp = x.AsHNSPlayer();
                if (hnsComp.Role != PlayerRole.Seeker)
                {
                    hnsComp.Role = PlayerRole.Hider;
                    Instance.hiders.Add(x);
                    SendRoleMessage(x.playerClientId, PlayerRole.Hider);
                }
            });

            GameManager.Instance.AdjustChances();

            GameManager.Instance.StartCoroutine(GameManager.Instance.GrantSeekerWeapons(ConfigProcessor.Config.SeekerWeapon, ConfigProcessor.Config.GamemodeOption));
            GameManager.Instance.SwitchSuits(ConfigProcessor.Config.SeekerSuit, ConfigProcessor.Config.HiderSuit);

            GameManager.Instance.gameState = GameState.InGame;

            StartOfRound.Instance.mapScreen.SwitchRadarTargetClientRpc((int)Instance.seeker.playerClientId);
            
            if (ConfigProcessor.Config.StatsEnabled)
            {
                GameManager.Instance.gameObject.AddComponent<PlayerStatManager>();
            }

            if (ConfigProcessor.Config.UIShow)
            {
                CustomUI localUI = GameNetworkManager.Instance.localPlayerController.gameObject.GetComponent<CustomUI>();
                HNSPlayerComponent hns = GameNetworkManager.Instance.localPlayerController.AsHNSPlayer();
                localUI.ShowLocalMessage(hns.Role == PlayerRole.Seeker ? "<color=red>You are a seeker.</color>" : "<color=white>You are a hider.</color>", 10);
            }
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("Tibnan.hnsmod_" + "ShowRoles", decoy, NetworkDelivery.Reliable);
        }

        private static void SendRoleMessage(ulong id, PlayerRole role)
        {
            FastBufferWriter writer = new FastBufferWriter(sizeof(ulong) + sizeof(PlayerRole), Unity.Collections.Allocator.Temp, -1);
            writer.WriteValueSafe<ulong>(id);
            writer.WriteValueSafe<PlayerRole>(role);

            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("Tibnan.hnsmod_" + "ClientReceivesRoleMSG", writer, NetworkDelivery.Reliable);
        }

        public static void SetRole(ulong _, FastBufferReader reader)
        {
            ulong id;
            PlayerRole role;

            reader.ReadValue<ulong>(out id);
            reader.ReadValue<PlayerRole>(out role);

            PlayerControllerB player = StartOfRound.Instance.allPlayerScripts[id];
            player.AsHNSPlayer().Role = role;

            ModBase.mls.LogError(player.playerUsername + " " + player.gameObject.GetComponent<HNSPlayerComponent>().Role);

            if (role == PlayerRole.Seeker)
            {
                Instance.seeker = player;
            }
            else
            {
                Instance.hiders.Add(player);
            }
        }

        public static void ClientSwitchSuits(ulong _, FastBufferReader reader)
        {
            Suit seekerSuit;
            Suit hiderSuit;

            reader.ReadValue<Suit>(out seekerSuit);
            reader.ReadValue<Suit>(out hiderSuit);

            GameManager.Instance.SwitchSuits(seekerSuit, hiderSuit, issuedByServer: true);
        }

        private void SwitchSuits(Suit seekerSuit, Suit hiderSuit, bool issuedByServer = false)
        {
            if (ConfigProcessor.Config.UseCustomSuits || issuedByServer)
            {
                int suitID = (int)seekerSuit;
                UnlockableSuit.SwitchSuitForPlayer(this.seeker, suitID > 3 ? suitID + 20 : suitID);

                suitID = (int)hiderSuit;
                foreach (PlayerControllerB player in this.hiders)
                {
                    UnlockableSuit.SwitchSuitForPlayer(player, suitID > 3 ? suitID + 20 : suitID);
                }

                if (NetworkManager.Singleton.IsServer)
                {
                    FastBufferWriter writer = new FastBufferWriter(sizeof(Suit) * 2, Unity.Collections.Allocator.Temp, -1);
                    writer.WriteValueSafe<Suit>(seekerSuit);
                    writer.WriteValueSafe<Suit>(hiderSuit);
                    NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("Tibnan.hnsmod_" + "ClientSwitchSuits", writer, NetworkDelivery.Reliable);
                }
            }
        }

        private void ChooseSeeker()
        {
            this.activePlayers.RemoveAll(x => x.disconnectedMidGame);

            if (ConfigProcessor.Config.ChanceBasedSeeker)
            {
                float totalChance = this.activePlayers.Sum(x => x.gameObject.GetComponent<HNSPlayerComponent>().SeekerChance);

                float randomChance = UnityEngine.Random.Range(0.065f, totalChance);
                float currentChance = 0f;
                foreach (PlayerControllerB player in this.activePlayers)
                {
                    currentChance += player.AsHNSPlayer().SeekerChance;
                    if (currentChance >= randomChance)
                    {
                        this.seeker = player;
                        break;
                    }
                }
            }
            else
            {
                this.seeker = this.activePlayers.ElementAt(new System.Random().Next(0, this.activePlayers.Count));
            }

            this.seeker.AsHNSPlayer().Role = PlayerRole.Seeker;
        }

        private void AdjustChances()
        {
            if (ConfigProcessor.Config.ChanceBasedSeeker)
            {
                foreach (PlayerControllerB player in this.activePlayers)
                {
                    HNSPlayerComponent comp = player.AsHNSPlayer();
                    if (comp.Role == PlayerRole.Seeker)
                    {
                        comp.SeekerChance -= 0.3f;
                        if (comp.SeekerChance < 0) comp.SeekerChance = 0;
                    }
                    else comp.SeekerChance += 0.065f;

                    ModBase.mls.LogWarning("CHANCE AFTER ADJUSTMENT: " + player.playerUsername + " " + comp.Role + " " + comp.SeekerChance);
                }
            }
        }

        private void ShowEndGameMessage(GameResult result)
        {
            CustomUI localUI = GameNetworkManager.Instance.localPlayerController.gameObject.GetComponent<CustomUI>();
            HNSPlayerComponent comp = GameNetworkManager.Instance.localPlayerController.AsHNSPlayer();

            GameObject.FindObjectsOfType<HNSPlayerComponent>().ToList().ForEach(x => ModBase.mls.LogWarning(x.player.playerUsername + " " + x.Role));

            switch (result)
            {
                case GameResult.Draw:
                    {
                        localUI.ShowLocalMessage("<color=yellow>The game result was a draw!</color>", 5);
                        break;
                    }
                case GameResult.SeekerWin:
                    {
                        if (comp.Role == PlayerRole.Seeker)
                        {
                            localUI.ShowLocalMessage("<color=green>You won as the seeker!</color>", 5);
                        }
                        else
                        {
                            localUI.ShowLocalMessage("<color=red>The seeker won this round!</color>", 5);
                        }
                        break;
                    }
                case GameResult.HiderWin:
                    {
                        if (comp.Role == PlayerRole.Hider)
                        {
                            localUI.ShowLocalMessage("<color=green>You won as one of the hiders!</color>", 5);
                        }
                        else
                        {
                            localUI.ShowLocalMessage("<color=red>The hiders won this round!</color>", 5);
                        }
                        break;
                    }
            }
        }

        public static void EndGameClient(ulong _, FastBufferReader reader)
        {
            GameResult result;
            reader.ReadValueSafe<GameResult>(out result);
            GameManager.Instance.gameState = GameState.WaitingForPlayers;
            GameManager.Instance.gameResult = result;
            GameManager.Instance.EndGame(result);
        }

        private void EndGame(GameResult result)
        {
            foreach (PlayerControllerB player in GameManager.Instance.activePlayers)
            {
                if (player != null && !player.isPlayerDead)
                {
                    if (NetworkManager.Singleton.IsServer)
                    {
                        player.AsHNSPlayer().SetUndisguised();   
                    }
                    player.DropAllHeldItems();
                    player.TeleportPlayer(StartOfRound.Instance.playerSpawnPositions[(int)player.playerClientId].position, false);
                }
            }

            if (NetworkManager.Singleton.IsServer)
            {
                ShotgunItem[] shotguns = GameObject.FindObjectsOfType<ShotgunItem>();
                foreach (ShotgunItem sg in shotguns)
                {
                    sg.NetworkObject.Despawn();
                }

                Shovel[] shovels = GameObject.FindObjectsOfType<Shovel>();
                foreach (Shovel s in shovels)
                {
                    s.NetworkObject.Despawn();
                }

                this.GameEnded?.Invoke();
            }

            if (ConfigProcessor.Config.UIShow)
            {
                GameManager.Instance.ShowEndGameMessage(result);
                GameNetworkManager.Instance.localPlayerController.gameObject.GetComponent<CustomUI>().WaitUntilFadeThenDo(() => GameManager.RoundCount++, 5);
            }
            else GameManager.RoundCount++;

            this.hiders.Clear();
            this.shipLeavingTime = "";
        }

        public static void RefreshPlayerComps(ulong _, FastBufferReader __)
        {
            foreach (PlayerControllerB player in StartOfRound.Instance.allPlayerScripts)
            {
                if (!player.isPlayerControlled && !player.isPlayerDead) continue;

                if (player.AsHNSPlayer() == null)
                {
                    player.gameObject.AddComponent<HNSPlayerComponent>();

                    if (!GameManager.Instance.activePlayers.Contains(player))
                    {
                        GameManager.Instance.activePlayers.Add(player);   
                    }
                }
            }
        }

        public static void ShowRoles(ulong _, FastBufferReader __)
        {
            if (ConfigProcessor.Config.UIShow)
            {
                CustomUI localUI = GameNetworkManager.Instance.localPlayerController.gameObject.GetComponent<CustomUI>();
                HNSPlayerComponent hns = GameNetworkManager.Instance.localPlayerController.AsHNSPlayer();
                localUI.ShowLocalMessage(hns.Role == PlayerRole.Seeker ? "<color=red>You are a seeker.</color>" : "<color=white>You are a hider.</color>", 10);
            }

            GameManager.Instance.gameState = GameState.InGame;
        }

        public static void GrabWeaponIfSeeker(ulong _, FastBufferReader reader)
        {
            ulong id;
            reader.ReadValueSafe<ulong>(out id);

            NetworkObject nObject = NetworkManager.Singleton.SpawnManager.SpawnedObjects[id];
            GameObject weapon = nObject.gameObject;

            ModBase.mls.LogError(weapon.name);

            PlayerControllerB player = GameNetworkManager.Instance.localPlayerController;
            if (player.gameObject.GetComponent<HNSPlayerComponent>().Role == PlayerRole.Seeker)
            {
                if (!HNSValues.FirstWeaponReceived)
                {
                    GameNetworkManager.Instance.StartCoroutine(GrabWeapon(player, nObject, weapon, delay: false));
                    HNSValues.FirstWeaponReceived = true;
                }
                else
                {
                    GameNetworkManager.Instance.StartCoroutine(GrabWeapon(player, nObject, weapon, delay: true));
                }
            }
        }

        private static IEnumerator GrabWeapon(PlayerControllerB player, NetworkObject nObject, GameObject weapon, bool delay)
        {
            if (delay)
            {
                if (ConfigProcessor.Config.GamemodeOption == GamemodeOption.DelayedWeapon)
                {
                    yield return new WaitUntil(() => Utils.CalcHour(TimeOfDay.Instance.normalizedTimeOfDay, TimeOfDay.Instance.numberOfHours) >= 12);
                }
                else
                {
                    yield return new WaitForSeconds(0.5f);
                }
            }

            ModBase.mls.LogInfo("Trying to grab spawned weapon on client");
            Traverse trav = Traverse.Create(player);
            trav.Field("currentlyGrabbingObject").SetValue(weapon.GetComponent<GrabbableObject>());

            (typeof(PlayerControllerB).GetField("currentlyGrabbingObject", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(player) as GrabbableObject).InteractItem();

            typeof(PlayerControllerB).GetMethod("GrabObjectServerRpc", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(player, new object[] { new NetworkObjectReference(nObject) });

            MethodInfo mInfo = typeof(PlayerControllerB).GetMethod("GrabObject", BindingFlags.NonPublic | BindingFlags.Instance);
            IEnumerator coroutine = (IEnumerator)mInfo.Invoke(player, null);

            GameNetworkManager.Instance.StartCoroutine(coroutine);
        }

        public static void RecalcTime(ulong _, FastBufferReader __)
        {
            GameManager.Instance.shipLeavingTime = Utils.CalcTime(TimeOfDay.Instance.normalizedTimeOfDay + 0.2f, TimeOfDay.Instance.numberOfHours);
        }

        public bool GameRunning
        {
            get { return this.gameState == GameState.InGame; }
        }

        public int HidersCount
        {
            get
            {
                if (NetworkManager.Singleton.IsServer)
                {
                    return this.hiders.Count;
                }
                else
                {
                    return this.hiders.Count(x => !x.isPlayerDead && !x.disconnectedMidGame);
                }
            }
        }

        public string ShipLeavingTime
        {
            get { return this.shipLeavingTime; }
            set { this.shipLeavingTime = value; }
        }

        public bool ShipLeavingEarly
        {
            get { return this.shipLeavingEarly; }
            set { this.shipLeavingEarly = value; }
        }

        public bool SeekerInTerminal
        {
            get { return this.seeker.inTerminalMenu; }
        }

        public ReadOnlyCollection<PlayerControllerB> Hiders
        {
            get { return this.hiders.AsReadOnly(); }
        }

        public PlayerControllerB Seeker
        {
            get { return this.seeker; }
        }

        public int Result
        {
            get { return (int)this.gameResult; }
        }

        public ReadOnlyCollection<PlayerControllerB> Players
        {
            get { return this.activePlayers.AsReadOnly(); }
        }
    }
}
