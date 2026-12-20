using GameNetcodeStuff;
using LCHideAndSeekMod.Core;
using LCHideAndSeekMod.Taunts;

namespace LCHideAndSeekMod.Extensions
{
    public static class PlayerControllerBExtensions
    {
        public static HNSPlayerComponent AsHNSPlayer(this PlayerControllerB player)
        {
            return player.gameObject.GetComponent<HNSPlayerComponent>();
        }

        public static TauntSyncOverlay SyncOverlay(this PlayerControllerB player)
        {
            return player.gameObject.GetComponent<TauntSyncOverlay>();
        }
    }
}