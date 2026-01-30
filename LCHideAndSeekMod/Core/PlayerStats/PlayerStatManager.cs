using GameNetcodeStuff;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

namespace LCHideAndSeekMod.Core.PlayerStats
{
    internal class PlayerStatManager : MonoBehaviour
    {
        public static PlayerStatManager Instance;
        private GameManager manager;
        private List<StatBase> playerStats = new List<StatBase>();

        private Coroutine lastHiderCoroutine;
        private Coroutine roundWonCoroutine;
        private Coroutine vcCoroutine;
        private Coroutine seekerKillCoroutine;

        public delegate void StatsUpdatedDelegate();
        public event StatsUpdatedDelegate StatProcessingDone;

        private static List<RoundsWonStat> roundsWonStats = new List<RoundsWonStat>();

        private int matchSeconds = 0;

        public void Awake()
        {
            Instance = this;
            this.manager = GameManager.Instance;
        }

        public void Start()
        {
            this.playerStats = this.playerStats.Union(roundsWonStats).ToList();
            this.StartCoroutine(TryDeterminePlayerStats());
            this.StartCoroutine(CountMatchTime());
            manager.GameEnded += () => this.StartCoroutine(this.WaitUntilThisIsWorking());
        }

        private void LogInfo(string msg)
        {
            ModBase.mls.LogInfo(String.Format("[PLAYER STAT MANAGER]: {0}", msg));
        }

        private IEnumerator CountMatchTime()
        {
            while (manager.GameRunning)
            {
                yield return new WaitForSeconds(1f);
                this.matchSeconds += 1;
            }
        }

        private IEnumerator TryDeterminePlayerStats()
        {
            yield return new WaitUntil(() => Utils.CalcHour(TimeOfDay.Instance.normalizedTimeOfDay, TimeOfDay.Instance.numberOfHours) >= 10); /*new WaitForSeconds(80f);*/

            while (manager.GameRunning)
            {
                //LogInfo("Stats count before cycle start: " + playerStats.Count);

                DetermineClosestToSeeker();
                DetermineLongestHider();
                DetermineWhoWonRound();
                DetermineSeekerKills();

                //DetermineWhoVoiceChattedMost();

                yield return new WaitForSeconds(0.5f);
            }
            yield break;
        }

        private IEnumerator WaitUntilThisIsWorking()
        {
            yield return new WaitWhile(() => this.IsBusy);
            this.ProcessStats();
        }

        private void ProcessStats()
        {
            LogInfo(String.Format("-----BEGIN PROCESSING STAT LIST ({0})-----", this.playerStats.Count));
            this.RemoveOnDeathStats();
            this.RemoveDuplicates();
            this.KeepBestForAll();
            this.AddMiscStatsAtEndOfGame();
            this.SelectTopFive();
            this.StatProcessingDone?.Invoke();
            this.StartCoroutine(this.NetworkTransferStats());
            LogInfo(String.Format("-----END ({0})-----", this.playerStats.Count));
        }

        private void SelectTopFive()
        {
            this.playerStats = this.playerStats.OrderByDescending(x => x.GetTier()).Take(5).ToList();
        }

        private void KeepBestForAll()
        {
            foreach (PlayerControllerB player in manager.Players)
            {
                StatBase best = this.playerStats.FindAll(x => x.Player == player).OrderByDescending(x => x.GetTier()).FirstOrDefault();

                LogInfo(String.Format("BEST FOR: {0}, {1}", player.playerUsername, best == null ? "NULL" : best.GetComment()));

                this.playerStats.RemoveAll(x => x.Player == player && x != best);
            }
        }

        private void KeepBest<T>() where T : StatBase
        {
            List<StatBase> stats = this.playerStats.RetrieveAll<T>();
            StatBase best = /*this.playerStats.Retrieve<T>();*/ stats.FirstOrDefault();

            if (stats.Count == 1) return;

            foreach (T s in stats)
            {
                if (s == best) continue;

                if (s.IsBetterThan(best))
                {
                    this.playerStats.Remove(best);
                    best = s;
                }
                else this.playerStats.Remove(s); //ADDED THIS LINE
            }
        }

        private void RemoveDuplicates()
        {
            this.KeepBest<ClosestToSeekerStat>();
            this.KeepBest<LongestHiderStat>();
            this.KeepBest<MostVCTimeStat>();
            this.KeepBest<RoundsWonStat>();
        }

        private void RemoveOnDeathStats()
        {
            this.playerStats.RemoveAll(x => x.GetDeleteOnDeath());
            this.playerStats.RemoveAll(x => x.Player.disconnectedMidGame); //ADDED
        }

        private void AddMiscStatsAtEndOfGame()
        {
            foreach (PlayerControllerB player in this.manager.Players)
            {
                if (!this.playerStats.Any(x => x.Player == player))
                {
                    this.playerStats.Add(new MiscStat(player));
                }
            }
        }

        private IEnumerator NetworkTransferStats()
        {
            yield return new WaitUntil(() => !this.IsBusy);

            FastBufferWriter writer = new FastBufferWriter(sizeof(int) + this.playerStats.Sum(x => x.NetworkSize()), Unity.Collections.Allocator.Temp, -1);
            writer.WriteValueSafe<int>(this.playerStats.Count);
            foreach (StatBase stat in this.playerStats)
            {
                ModBase.mls.LogInfo(String.Format("SERIALIZING STAT! {0} {1} {2}", stat.Player.playerUsername, stat.GetType().Name, stat.GetComment()));
                writer.WriteValueSafe(stat);
            }

            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("Tibnan.hnsmod_" + "ClientReceivePlayerStats", writer, NetworkDelivery.Reliable);
        }

        public static void ClientSetPlayerStats(ulong _, FastBufferReader reader)
        {
            int count;
            reader.ReadValueSafe(out count);

            List<StatBase> stats = new List<StatBase>();
            for (int i = 0; i < count; i++)
            {
                int type;
                reader.ReadValueSafe(out type);

                ulong id;
                reader.ReadValueSafe(out id);
                switch (type)
                {
                    case 0: break;
                    case 1:
                        {
                            float distance;


                            reader.ReadValueSafe(out distance);

                            stats.Add(new ClosestToSeekerStat(StartOfRound.Instance.allPlayerScripts[(int)id], distance));
                            break;
                        }
                    case 2:
                        {
                            int seconds;

                            //reader.ReadValueSafe(out id);
                            reader.ReadValueSafe(out seconds);

                            stats.Add(new LongestHiderStat(StartOfRound.Instance.allPlayerScripts[(int)id], seconds));
                            break;
                        }
                    case 3:
                        {
                            int seconds;

                            //reader.ReadValueSafe(out id);
                            reader.ReadValueSafe(out seconds);

                            stats.Add(new MostVCTimeStat(StartOfRound.Instance.allPlayerScripts[(int)id], seconds));
                            break;
                        }
                    case 4:
                        {
                            int winCount;

                            //reader.ReadValueSafe(out id);
                            reader.ReadValueSafe(out winCount);

                            stats.Add(new RoundsWonStat(StartOfRound.Instance.allPlayerScripts[(int)id], winCount));
                            break;
                        }
                    case 5:
                        {
                            string comment = "";
                            int num;

                            //reader.ReadValueSafe(out id);
                            reader.ReadValueSafe(out num);

                            for (int j = 0; j < num; j++)
                            {
                                char c;
                                reader.ReadValueSafe(out c);
                                comment += c;
                            }
                            //reader.ReadValueSafe(out comment);

                            stats.Add(new MiscStat(StartOfRound.Instance.allPlayerScripts[(int)id], comment));
                            break;
                        }
                    case 6:
                        {
                            int kills;

                            reader.ReadValueSafe(out kills);
                            stats.Add(new SeekerKillInIntervalStat(StartOfRound.Instance.allPlayerScripts[(int)id], kills));
                            break;
                        }
                }

                if (PlayerStatManager.Instance == null)
                {
                    PlayerStatManager.Instance = new PlayerStatManager();
                }
                PlayerStatManager.Instance.Stats = stats.AsReadOnly();
            }
        }

        private void DetermineWhoVoiceChattedMost()
        {
            if (this.vcCoroutine == null)
            {
                this.vcCoroutine = this.StartCoroutine(CountPlayerVCHeld());
            }
        }

        private void DetermineWhoWonRound()
        {
            if (this.roundWonCoroutine == null)
            {
                this.roundWonCoroutine = this.StartCoroutine(AddToCounterAfterRoundEnd());
            }
        }

        private IEnumerator CountPlayerVCHeld()
        {
            Dictionary<PlayerControllerB, int> timeHeld = new Dictionary<PlayerControllerB, int>();

            while (this.manager.GameRunning)
            {       
                foreach (PlayerControllerB player in manager.Players)
                {
                    if (player == GameNetworkManager.Instance.localPlayerController && player.currentVoiceChatAudioSource.isPlaying)
                    {
                        if (timeHeld.ContainsKey(player))
                        {
                            timeHeld[player]++;
                        }
                        else timeHeld.Add(player, 1);
                    }
                    else if (player.voicePlayerState.IsSpeaking) 
                    {
                        if (timeHeld.ContainsKey(player))
                        {
                            timeHeld[player]++;
                        }
                        else timeHeld.Add(player, 1);
                    }
                }

                yield return new WaitForSeconds(1f);
            }

            this.vcCoroutine = null;
        }

        private IEnumerator AddToCounterAfterRoundEnd()
        {
            yield return new WaitUntil(() => !manager.GameRunning);

            foreach (PlayerControllerB player in this.manager.Players)
            {
                if (player.WasWinnerThisRound())
                {
                    RoundsWonStat stat = roundsWonStats.Find(x => x.Player == player);
                    if (stat == null)
                    {
                        //LogInfo("ADDING NEW ROUND STAT FOR " + player.playerUsername);
                        roundsWonStats.Add(new RoundsWonStat(player, 1));
                    }
                    else
                    {
                        //LogInfo("UPDATING STAT FOR " + player.playerUsername);
                        roundsWonStats.Remove(stat);
                        roundsWonStats.Add(new RoundsWonStat(player, stat.Count + 1));
                    }
                }
            }

            this.playerStats = this.playerStats.Union(roundsWonStats).ToList();

            this.roundWonCoroutine = null;
        }

        private Tuple<PlayerControllerB, float> FindClosestHider(PlayerControllerB seeker, ReadOnlyCollection<PlayerControllerB> hiders)
        {
            PlayerControllerB closestHider = null;
            float closestDistance = float.MaxValue;

            foreach (PlayerControllerB hider in hiders)
            {
                float distance = Vector3.Distance(seeker.transform.position, hider.transform.position);
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestHider = hider;
                }
            }

            return new Tuple<PlayerControllerB, float>(closestHider, closestDistance);
        }

        private void DetermineClosestToSeeker()
        {
            //LogInfo("DETERMINING CLOSEST TO SEEKER, HIDER COUNT: " + this.manager.Hiders.Count);
            Tuple<PlayerControllerB, float> closest = FindClosestHider(this.manager.Seeker, this.manager.Hiders);

            PlayerControllerB closestToSeeker = closest.Item1;

            //ModBase.mls.LogError(closestToSeeker.playerUsername);

            float distance = closest.Item2;

            //PlayerControllerB closestToSeeker = this.manager.Hiders.OrderBy(x => {
            //                                                                      distance = Vector3.Distance(x.transform.position, this.manager.Seeker.transform.position);
            //                                                                      return distance;
            //}).FirstOrDefault();

            if (distance < 20f)
            {
                ClosestToSeekerStat stat = playerStats.RetrieveFor<ClosestToSeekerStat>(closestToSeeker);
                if (stat == null)
                {
                    //LogInfo("ADDING NEW CLOSEST STAT FOR " + closestToSeeker.playerUsername);
                    this.playerStats.Add(new ClosestToSeekerStat(closestToSeeker, distance));
                }
                else if (stat.Player == closestToSeeker && distance < stat.Distance)
                {
                    //LogInfo("UPDATING STAT FOR " + closestToSeeker.playerUsername);
                    this.playerStats.Remove(stat);
                    this.playerStats.Add(new ClosestToSeekerStat(closestToSeeker, distance));
                }
            }
        }

        private void DetermineLongestHider()
        {
            if (this.lastHiderCoroutine == null)
            {
                this.lastHiderCoroutine = this.StartCoroutine(CountPlayerHideSeconds());
            }
        }

        private IEnumerator CountPlayerHideSeconds()
        {
            Dictionary<PlayerControllerB, int> hiderTimes = new Dictionary<PlayerControllerB, int>();
            while (manager.GameRunning)
            {
                //ModBase.mls.LogError("HIDER COUNT: " + manager.Hiders.Count);

                foreach (PlayerControllerB player in manager.Hiders)
                {
                    if (hiderTimes.ContainsKey(player))
                    {
                        hiderTimes[player]++;
                    }
                    else
                    {
                        hiderTimes.Add(player, 1);
                    }
                    //ModBase.mls.LogError("HIDER SECONDS: " + hiderTimes[player]);
                }
                yield return new WaitForSeconds(1);
            }

            foreach (KeyValuePair<PlayerControllerB, int> kvp in hiderTimes)
            {
                //ModBase.mls.LogError(kvp.Key.playerUsername + " " + kvp.Value);
                this.playerStats.Add(new LongestHiderStat(kvp.Key, kvp.Value));
            }

            this.lastHiderCoroutine = null;
        }

        private void DetermineSeekerKills()
        {
            if (this.seekerKillCoroutine == null)
            {
                this.seekerKillCoroutine = this.StartCoroutine(CountSeekerKills());
            }
        }

        private IEnumerator CountSeekerKills()
        {
            int highestKills = 0;
            while (manager.GameRunning)
            {
                int killCount = 0;
                int seconds = 0;
                int playersAtStart = manager.Hiders.Count;

                while (seconds < 10)
                {
                    killCount = playersAtStart - manager.Hiders.Count;
                    seconds++;
                    yield return new WaitForSeconds(1);
                }

                if (killCount > 1 && killCount > highestKills)
                {
                    highestKills = killCount;
                }
            }

            if (highestKills > 0)
            {
                this.playerStats.Add(new SeekerKillInIntervalStat(manager.Seeker, highestKills));
            }

            this.seekerKillCoroutine = null;
        }

        public static void Reset()
        {
            roundsWonStats.Clear();
        }

        public ReadOnlyCollection<StatBase> Stats
        {
            get { return this.playerStats.AsReadOnly(); }
            set 
            {
                if (!NetworkManager.Singleton.IsServer)
                {
                    this.playerStats = value.ToList();
                }
            }
        }

        public bool IsBusy
        {
            get { return this.lastHiderCoroutine != null || this.roundWonCoroutine != null || this.vcCoroutine != null || this.seekerKillCoroutine != null; }
        }

        public string MatchTime
        {
            get 
            {
                //string time  = "";

                int minutes;
                int seconds;

                minutes = this.matchSeconds / 60;
                seconds = this.matchSeconds % 60;

                return (minutes < 10 ? "0" + minutes.ToString() : minutes.ToString()) + (seconds < 10 ? ":0" + seconds.ToString() : ":" + seconds.ToString());

                //if (minutes < 10)
                //{
                //    time += "0" + minutes.ToString();
                //}
                //else
                //{
                //    time += minutes.ToString();
                //}

                //if (seconds < 10)
                //{
                //    time += ":0" + seconds.ToString();
                //}
                //else
                //{
                //    time += ":" + seconds.ToString();
                //}

                //return time;
            }
        }
    }
}
