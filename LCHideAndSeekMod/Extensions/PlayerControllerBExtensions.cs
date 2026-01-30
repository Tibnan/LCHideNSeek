using GameNetcodeStuff;
using LCHideAndSeekMod.Core;

namespace LCHideAndSeekMod.Extensions
{
    public static class PlayerControllerBExtensions
    {
        public static HNSPlayerComponent AsHNSPlayer(this PlayerControllerB player)
        {
            return player.gameObject.GetComponent<HNSPlayerComponent>();
        }
    }
}