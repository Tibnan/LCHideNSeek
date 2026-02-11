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
        
        public override NetworkBehaviour GetOwningNetworkBehaviour()
        {
            return gameObject.GetComponent<PlayerControllerB>();
        }
    }
}