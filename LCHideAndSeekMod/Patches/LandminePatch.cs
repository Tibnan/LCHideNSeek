using GameNetcodeStuff;
using HarmonyLib;
using LCHideAndSeekMod.Core;
using LCHideAndSeekMod.Core.Configuration;
using System.Collections;
using System.Linq;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace LCHideAndSeekMod.Patches
{
    [HarmonyPatch(typeof(Landmine))]
    internal class LandminePatch
    {
        [HarmonyPatch("Start")]
        [HarmonyPostfix]
        public static void RollTPMineChance(Landmine __instance)
        {
            if (!ConfigProcessor.Config.SpawnTPMines) return;

            if (NetworkManager.Singleton.IsServer && !HNSValues.TPMines.Contains(__instance.NetworkObjectId) && new System.Random().Next(1, 3) == 2)
            {
                GameObject mine = GameObject.Instantiate<GameObject>(ModBase.TPMine, __instance.transform.position, Quaternion.identity);
                mine.GetComponentInChildren<NetworkObject>().Spawn(true);
                HNSValues.TPMines.Add(mine.GetComponentInChildren<Landmine>().NetworkObjectId);

                if (__instance.NetworkObject.IsSpawned) __instance.NetworkObject.Despawn(true);


                Landmine tpMine = mine.GetComponentInChildren<Landmine>();

                tpMine.mineAnimator.speed *= 10;
                tpMine.mineAudio.volume = 0.25F;
                tpMine.mineFarAudio.volume = 0.25F;

                FastBufferWriter writer = new FastBufferWriter(sizeof(ulong), Unity.Collections.Allocator.Temp, -1);
                writer.WriteValueSafe<ulong>(tpMine.NetworkObjectId);
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("Tibnan.hnsmod_" + "TPMineSpawned", writer, NetworkDelivery.Reliable);
            } 
        }

        [HarmonyPatch(nameof(Landmine.PressMineServerRpc))]
        [HarmonyPostfix]
        public static void StopExplosionSpawnIfSpecial(Landmine __instance)
        {
            if (HNSValues.TPMines.Contains(__instance.NetworkObjectId))
            {
                GameNetworkManager.Instance.StartCoroutine(TPPlayerToRandomPos(__instance, StartOfRound.Instance.allPlayerScripts.OrderBy(x => Vector3.Distance(__instance.transform.position, x.transform.position)).First()));
            }
        }

        [HarmonyPatch(nameof(Landmine.SetOffMineAnimation))]
        [HarmonyPrefix]
        public static bool StopExplosion(Landmine __instance)
        {
            return !HNSValues.TPMines.Contains(__instance.NetworkObjectId);
        }

        public static IEnumerator TPPlayerToRandomPos(Landmine mine, PlayerControllerB player)
        {
            for (int i = 0; i < 3; i++)
            {
                GameObject explosion = GameObject.Instantiate<GameObject>(ModBase.TPMineExplosion, mine.transform.position, Quaternion.identity, RoundManager.Instance.mapPropsContainer.transform);

                explosion.SetActive(true);
                yield return new WaitForSeconds(0.5f);
            }
            System.Random rnd = new System.Random();
            Vector3 vec = RoundManager.Instance.insideAINodes[rnd.Next(0, RoundManager.Instance.insideAINodes.Length)].transform.position;
            Vector3 tpPos = RoundManager.Instance.GetRandomNavMeshPositionInBoxPredictable(vec, 10f, default(NavMeshHit), rnd, -1);

            player.TeleportPlayer(tpPos);

            if (NetworkManager.Singleton.IsServer && mine.NetworkObject.IsSpawned)
            {
                mine.NetworkObject.Despawn();
            }
        }

        public static void AddMineToList(ulong _, FastBufferReader reader)
        {
            ulong id;

            reader.ReadValueSafe<ulong>(out id);

            Landmine mine = NetworkManager.Singleton.SpawnManager.SpawnedObjects[id].gameObject.GetComponentInChildren<Landmine>();

            mine.mineAnimator.speed *= 10;
            mine.mineAudio.volume = 0.25F;
            mine.mineFarAudio.volume = 0.25F;

            HNSValues.TPMines.Add(mine.NetworkObjectId);
        }
    }
}
