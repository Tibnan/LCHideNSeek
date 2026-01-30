using HarmonyLib;
using LCHideAndSeekMod.Core.Configuration;
using Unity.Netcode;
using UnityEngine;

namespace LCHideAndSeekMod.Patches
{
    [HarmonyPatch(typeof(KeyItem))]
    internal class KeyItemPatch
    {
        [HarmonyPatch(nameof(KeyItem.ItemActivate))]
        [HarmonyPrefix]
        public static bool LockDoorAndStopActivate(KeyItem __instance)
        {
            if (!__instance.IsOwner || !ConfigProcessor.Config.DoorLockEnabled) return true;

            RaycastHit raycastHit;
            if (Physics.Raycast(new Ray(__instance.playerHeldBy.gameplayCamera.transform.position, __instance.playerHeldBy.gameplayCamera.transform.forward), out raycastHit, 3f, 2816))
            {
                DoorLock component = raycastHit.transform.GetComponent<DoorLock>();
                if (component != null && !component.isLocked && !component.isPickingLock)
                {
                    component.LockDoor();
                    __instance.playerHeldBy.DespawnHeldObject();

                    if (NetworkManager.Singleton.IsServer)
                    {
                        SendDoorLock(component.NetworkObjectId);
                    }
                    else
                    {
                        RequestDoorLock(component.NetworkObjectId);
                    }

                    return false;
                }
            }
            return true;
        }

        public static void SendDoorLock(ulong id)
        {
            DoorLock doorLock = NetworkManager.Singleton.SpawnManager.SpawnedObjects[id].gameObject.GetComponentInChildren<DoorLock>();
            if (!doorLock.isLocked) doorLock.LockDoor();

            FastBufferWriter writer = new FastBufferWriter(sizeof(ulong), Unity.Collections.Allocator.Temp, -1);
            writer.WriteValueSafe<ulong>(id);
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("Tibnan.hnsmod_" + "DoorLocked", writer, NetworkDelivery.Reliable);
        }

        public static void RequestDoorLock(ulong id)
        {
            FastBufferWriter writer = new FastBufferWriter(sizeof(ulong), Unity.Collections.Allocator.Temp, -1);
            writer.WriteValue<ulong>(id);
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("Tibnan.hnsmod_" + "ServerLockDoor", 0UL, writer, NetworkDelivery.Reliable);
        }

        public static void ServerTransmitDoorLock(ulong _, FastBufferReader reader)
        {
            ulong id;
            reader.ReadValueSafe<ulong>(out id);

            SendDoorLock(id);
        }

        public static void ClientLockDoor(ulong _, FastBufferReader reader)
        {
            ulong id;
            reader.ReadValueSafe<ulong>(out id);

            DoorLock doorLock = NetworkManager.Singleton.SpawnManager.SpawnedObjects[id].gameObject.GetComponentInChildren<DoorLock>();
            if (!doorLock.isLocked) doorLock.LockDoor();
        }
    }
}
