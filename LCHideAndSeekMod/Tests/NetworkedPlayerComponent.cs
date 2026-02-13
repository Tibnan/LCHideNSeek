using GameNetcodeStuff;
using HarmonyNetcodeRPC.Attributes;
using HarmonyNetcodeRPC.Components;
using Unity.Netcode;

namespace LCHideAndSeekMod.Tests
{
    public class NetworkedPlayerComponent : ModNetworkBehaviour
    {

        [ModServer]
        public void ServerSayHello()
        {
            ModBase.mls.LogError("Say Hello on server?");
        }

        [ModServer]
        public void ServerSayInteger(int num)
        {
            ModBase.mls.LogError($"Say Integer on server? -> {num}");
        }
        
        public override NetworkBehaviour GetOwningNetworkBehaviour()
        {
            return gameObject.GetComponent<PlayerControllerB>();
        }
    }
}